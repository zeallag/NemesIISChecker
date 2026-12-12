using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Xml;

namespace NemesIISChecker
{
    internal static class CompromiseScanner
    {
        private const int LookbackDays = 14;
        private static readonly string[] Shells = { "cmd.exe", "powershell.exe", "pwsh.exe" };
        private static readonly string[] Recon = { "whoami.exe", "hostname.exe", "ipconfig.exe", "tasklist.exe", "netstat.exe", "net.exe", "route.exe", "certutil.exe", "mshta.exe", "wscript.exe", "cscript.exe", "bitsadmin.exe" };
        private static readonly string[] Noise = { "cvtres.exe", "conhost.exe", "werfault.exe", "wermgr.exe", "splwow64.exe" };
        private static readonly string[] WebShellNames = { "shell.aspx", "cmd.aspx", "cmdasp.aspx", "aspxspy.aspx" };

        public static CompromiseResult Scan(InspectionResult host)
        {
            var findings = new List<TraceFinding>();
            var limits = new List<string>();
            var processOk = false;
            var securityOk = false;
            var defenderOk = false;
            var filesOk = false;
            var logsOk = false;
            var cutoff = DateTime.UtcNow.AddDays(-LookbackDays);

            processOk = ScanLiveProcesses(findings, limits);
            securityOk = ScanSecurityLog(findings, limits, cutoff);
            ScanSysmon(findings, cutoff);
            defenderOk = ScanDefender(findings, limits, cutoff);
            filesOk = ScanCompiledFiles(findings, limits, cutoff);
            logsOk = ScanIisLogs(host, findings, limits);
            ScanWebShellNames(findings);

            var level = Rollup(host.IisInstalled == true, processOk || securityOk || defenderOk || filesOk || logsOk, findings);
            return Describe(level, host.IisInstalled == true, findings, limits);
        }

        internal static TraceLevel Rollup(bool iisInstalled, bool anyCheckCompleted, IList<TraceFinding> findings)
        {
            var highest = TraceLevel.None;
            if (findings != null)
            {
                foreach (var finding in findings)
                {
                    if (finding.Level == TraceLevel.Suspicious) return TraceLevel.Suspicious;
                    if (finding.Level == TraceLevel.Lead) highest = TraceLevel.Lead;
                }
            }
            if (highest == TraceLevel.Lead) return TraceLevel.Lead;
            if (!iisInstalled) return TraceLevel.None;
            if (!anyCheckCompleted) return TraceLevel.Unknown;
            return TraceLevel.None;
        }

        internal static ChildKind ClassifyChild(string image, string commandLine)
        {
            var name = FileName(image);
            if (name.Length == 0) return ChildKind.Ignore;
            if (name == "vbc.exe" || name == "csc.exe") return ChildKind.Compiler;
            if (Contains(Noise, name)) return ChildKind.Ignore;
            if (Contains(Shells, name) || Contains(Recon, name) || CommandLooksLikeRecon(commandLine))
                return ChildKind.Suspicious;
            return ChildKind.Unexpected;
        }

        internal static string DefenderFamily(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            if (text.IndexOf("IISNemes", StringComparison.OrdinalIgnoreCase) >= 0) return "IISNemes";
            if (text.IndexOf("IISMemLeak", StringComparison.OrdinalIgnoreCase) >= 0) return "IISMemLeak";
            if (text.IndexOf("IISAuthBypass", StringComparison.OrdinalIgnoreCase) >= 0) return "IISAuthBypass";
            return null;
        }

        internal static bool IsSuspiciousPath(string uriStem)
        {
            if (string.IsNullOrEmpty(uriStem)) return false;
            var path = uriStem;
            var query = path.IndexOf('?');
            if (query >= 0) path = path.Substring(0, query);
            var lower = path.ToLowerInvariant();
            if (lower.IndexOf("%e2%80%a8", StringComparison.Ordinal) >= 0) return true;
            if (lower.IndexOf("%e2%80%a9", StringComparison.Ordinal) >= 0) return true;
            if (lower.IndexOf("%22", StringComparison.Ordinal) >= 0) return true;
            if (lower.IndexOf("%27", StringComparison.Ordinal) >= 0) return true;
            if (lower.IndexOf("%0a", StringComparison.Ordinal) >= 0) return true;
            if (lower.IndexOf("%0d", StringComparison.Ordinal) >= 0) return true;
            if (path.IndexOf('\u2028') >= 0 || path.IndexOf('\u2029') >= 0) return true;
            if (path.IndexOf('\uFF02') >= 0 || path.IndexOf('\u201C') >= 0 || path.IndexOf('\u201D') >= 0) return true;
            return false;
        }

        internal static string Shorten(string value, int max)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= max) return value ?? "";
            return value.Substring(0, max) + "…";
        }

        private static bool ScanLiveProcesses(List<TraceFinding> findings, List<string> limits)
        {
            try
            {
                var processes = new List<Proc>();
                using (var searcher = new ManagementObjectSearcher("SELECT ProcessId, ParentProcessId, Name, CommandLine, CreationDate FROM Win32_Process"))
                {
                    searcher.Options.Timeout = TimeSpan.FromSeconds(12);
                    foreach (ManagementObject item in searcher.Get())
                    {
                        using (item)
                        {
                            processes.Add(new Proc
                            {
                                Id = ToInt(item["ProcessId"]),
                                ParentId = ToInt(item["ParentProcessId"]),
                                Name = item["Name"] as string,
                                CommandLine = item["CommandLine"] as string,
                                Started = ToDate(item["CreationDate"])
                            });
                        }
                    }
                }

                var names = new Dictionary<int, string>();
                foreach (var process in processes)
                {
                    if (!names.ContainsKey(process.Id) && !string.IsNullOrEmpty(process.Name))
                        names.Add(process.Id, process.Name);
                }

                foreach (var process in processes)
                {
                    string parent;
                    if (!names.TryGetValue(process.ParentId, out parent) || !IsIisWorker(parent)) continue;
                    AddChildFinding(findings, process.Name, process.CommandLine, process.Started, L.Get("ChildLive"));
                }
                return true;
            }
            catch
            {
                limits.Add(L.Get("LimitProcess"));
                return false;
            }
        }

        private static bool ScanSecurityLog(List<TraceFinding> findings, List<string> limits, DateTime cutoffUtc)
        {
            EnableSecurityPrivilege();
            try
            {
                var sawEvent = false;
                var sawParent = false;
                var hits = 0;
                var started = Environment.TickCount;
                var xpath = "*[System[(EventID=4688)]]";
                var query = new EventLogQuery("Security", PathType.LogName, xpath) { ReverseDirection = true };
                using (var reader = new EventLogReader(query))
                {
                    for (var i = 0; i < 4000; i++)
                    {
                        if (unchecked(Environment.TickCount - started) > 8000) break;
                        EventRecord record = null;
                        try
                        {
                            record = reader.ReadEvent();
                            if (record == null) break;
                            if (record.TimeCreated.HasValue && record.TimeCreated.Value.ToUniversalTime() < cutoffUtc) break;
                            sawEvent = true;
                            var xml = record.ToXml();
                            if (xml.IndexOf("ParentProcessName", StringComparison.Ordinal) >= 0) sawParent = true;
                            if (xml.IndexOf("w3wp.exe", StringComparison.OrdinalIgnoreCase) < 0 && xml.IndexOf("iisexpress.exe", StringComparison.OrdinalIgnoreCase) < 0)
                                continue;
                            var data = ReadEventData(xml);
                            string parent;
                            if (!data.TryGetValue("ParentProcessName", out parent) || !IsIisWorker(parent)) continue;
                            AddFromEvent(findings, record, "Security");
                            hits++;
                            if (hits >= 40) break;
                        }
                        catch (EventLogException)
                        {
                            continue;
                        }
                        finally
                        {
                            if (record != null) record.Dispose();
                        }
                    }
                }
                if (sawEvent && !sawParent)
                    limits.Add(L.Get("LimitNoParent"));
                return true;
            }
            catch
            {
                limits.Add(L.Get(IsElevated() ? "LimitEventLogElevated" : "LimitEventLog"));
                return false;
            }
        }

        internal static bool IsElevated()
        {
            try
            {
                var identity = WindowsIdentity.GetCurrent();
                if (identity == null) return false;
                return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }

        private static void EnableSecurityPrivilege()
        {
            var token = IntPtr.Zero;
            try
            {
                if (!OpenProcessToken(System.Diagnostics.Process.GetCurrentProcess().Handle, 0x0028, out token)) return;
                Luid luid;
                if (!LookupPrivilegeValue(null, "SeSecurityPrivilege", out luid)) return;
                var privileges = new TokenPrivileges { PrivilegeCount = 1, Luid = luid, Attributes = 2 };
                AdjustTokenPrivileges(token, false, ref privileges, 0, IntPtr.Zero, IntPtr.Zero);
            }
            catch
            {
            }
            finally
            {
                if (token != IntPtr.Zero) CloseHandle(token);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Luid
        {
            public uint LowPart;
            public int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TokenPrivileges
        {
            public uint PrivilegeCount;
            public Luid Luid;
            public uint Attributes;
        }

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr processHandle, uint desiredAccess, out IntPtr tokenHandle);

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool LookupPrivilegeValue(string systemName, string name, out Luid luid);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool AdjustTokenPrivileges(IntPtr tokenHandle, bool disableAllPrivileges, ref TokenPrivileges newState, uint bufferLength, IntPtr previousState, IntPtr returnLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        private static void ScanSysmon(List<TraceFinding> findings, DateTime cutoffUtc)
        {
            try
            {
                var xpath = "*[System[(EventID=1) and TimeCreated[timediff(@SystemTime) <= 1209600000]]] and *[EventData[Data[@Name='ParentImage'] and (contains(., 'w3wp.exe') or contains(., 'iisexpress.exe'))]]";
                ReadEvents("Microsoft-Windows-Sysmon/Operational", xpath, 40, cutoffUtc, delegate(EventRecord record)
                {
                    AddFromEvent(findings, record, "Sysmon");
                });
            }
            catch
            {
                // Sysmon is optional. Its absence is not a failed check.
            }
        }

        private static bool ScanDefender(List<TraceFinding> findings, List<string> limits, DateTime cutoffUtc)
        {
            try
            {
                var xpath = "*[System[(EventID=1116 or EventID=1117) and TimeCreated[timediff(@SystemTime) <= 1209600000]]]";
                ReadEvents("Microsoft-Windows-Windows Defender/Operational", xpath, 80, cutoffUtc, delegate(EventRecord record)
                {
                    var family = DefenderFamily(record.ToXml());
                    if (family == null) return;
                    var when = record.TimeCreated.HasValue ? record.TimeCreated.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : L.Get("Unknown");
                    findings.Add(new TraceFinding
                    {
                        Level = TraceLevel.Suspicious,
                        Text = L.Format("FindingDefender", family, when)
                    });
                });
                return true;
            }
            catch
            {
                limits.Add(L.Get("LimitDefender"));
                return false;
            }
        }

        private static bool ScanCompiledFiles(List<TraceFinding> findings, List<string> limits, DateTime cutoffUtc)
        {
            try
            {
                var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                var runtimes = new[] { "Framework", "Framework64", "FrameworkArm64" };
                var versions = new[] { "v2.0.50727", "v4.0.30319" };
                var hits = 0;
                foreach (var runtime in runtimes)
                {
                    foreach (var version in versions)
                    {
                        var root = Path.Combine(windows, "Microsoft.NET", runtime, version, "Temporary ASP.NET Files");
                        Walk(root, 0, cutoffUtc, findings, ref hits);
                    }
                }
                return true;
            }
            catch
            {
                limits.Add(L.Get("LimitFiles"));
                return false;
            }
        }

        private static void Walk(string dir, int depth, DateTime cutoffUtc, List<TraceFinding> findings, ref int hits)
        {
            if (depth > 8 || hits >= 8 || string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
            IEnumerable<string> files;
            try { files = Directory.EnumerateFiles(dir, "App_Web_*.dll"); }
            catch { return; }
            foreach (var file in files)
            {
                DateTime written;
                try { written = File.GetLastWriteTimeUtc(file); }
                catch { continue; }
                if (written < cutoffUtc) continue;
                hits++;
                findings.Add(new TraceFinding
                {
                    Level = TraceLevel.Lead,
                    Text = L.Format("FindingCompiled", written.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), file)
                });
                if (hits >= 8) return;
            }

            IEnumerable<string> children;
            try { children = Directory.EnumerateDirectories(dir); }
            catch { return; }
            foreach (var child in children)
            {
                Walk(child, depth + 1, cutoffUtc, findings, ref hits);
                if (hits >= 8) return;
            }
        }

        private static bool ScanIisLogs(InspectionResult host, List<TraceFinding> findings, List<string> limits)
        {
            if (host.IisInstalled == false) return true;
            try
            {
                var folders = new List<string>();
                CollectLogFolders(folders);
                var hits = 0;
                foreach (var folder in folders)
                {
                    if (!Directory.Exists(folder)) continue;
                    foreach (var file in NewestLogs(folder, 2))
                    {
                        ScanLogTail(file, findings, ref hits);
                        if (hits >= 5) return true;
                    }
                }
                return true;
            }
            catch
            {
                limits.Add(L.Get("LimitIisLog"));
                return false;
            }
        }

        private static void CollectLogFolders(List<string> folders)
        {
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var config = Path.Combine(windows, @"System32\inetsrv\config\applicationHost.config");
            try
            {
                if (File.Exists(config))
                {
                    var doc = new XmlDocument();
                    doc.Load(config);
                    var nodes = doc.GetElementsByTagName("logFile");
                    foreach (XmlNode node in nodes)
                    {
                        var directory = node.Attributes == null ? null : node.Attributes["directory"];
                        if (directory == null || string.IsNullOrWhiteSpace(directory.Value)) continue;
                        var expanded = Environment.ExpandEnvironmentVariables(directory.Value);
                        if (!ContainsPath(folders, expanded)) folders.Add(expanded);
                    }
                }
            }
            catch
            {
                // Fall back to the default locations below.
            }

            var systemDrive = Environment.GetEnvironmentVariable("SystemDrive");
            if (string.IsNullOrEmpty(systemDrive)) systemDrive = "C:";
            AddFolder(folders, systemDrive + @"\inetpub\logs\LogFiles");
            AddFolder(folders, Path.Combine(windows, @"System32\LogFiles\HTTPERR"));
        }

        private static void ScanLogTail(string path, List<TraceFinding> findings, ref int hits)
        {
            string text;
            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var start = Math.Max(0, stream.Length - (2 * 1024 * 1024));
                    stream.Seek(start, SeekOrigin.Begin);
                    using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                    {
                        text = reader.ReadToEnd();
                    }
                }
            }
            catch
            {
                return;
            }

            var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var fields = new string[0];
            var started = text.Length >= (2 * 1024 * 1024);
            foreach (var raw in lines)
            {
                if (hits >= 5) return;
                var line = raw.Trim();
                if (line.Length == 0) continue;
                if (started)
                {
                    started = false;
                    continue;
                }
                if (line.StartsWith("#Fields:", StringComparison.OrdinalIgnoreCase))
                {
                    fields = line.Substring(8).Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    continue;
                }
                if (line.StartsWith("#")) continue;
                var stem = ExtractStem(line, fields);
                if (!IsSuspiciousPath(stem)) continue;
                hits++;
                findings.Add(new TraceFinding
                {
                    Level = TraceLevel.Lead,
                    Text = L.Format("FindingLog", Path.GetFileName(path), Shorten(stem, 140))
                });
            }
        }

        private static string ExtractStem(string line, string[] fields)
        {
            var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (fields != null && fields.Length > 0)
            {
                var index = IndexOfField(fields, "cs-uri-stem");
                if (index >= 0 && index < parts.Length) return parts[index];
            }
            foreach (var part in parts)
            {
                if (part.StartsWith("/", StringComparison.Ordinal)) return part;
            }
            return "";
        }

        private static int IndexOfField(string[] fields, string name)
        {
            for (var i = 0; i < fields.Length; i++)
            {
                if (string.Equals(fields[i], name, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }

        private static void ScanWebShellNames(List<TraceFinding> findings)
        {
            try
            {
                var systemDrive = Environment.GetEnvironmentVariable("SystemDrive");
                if (string.IsNullOrEmpty(systemDrive)) systemDrive = "C:";
                var root = systemDrive + @"\inetpub\wwwroot";
                if (!Directory.Exists(root)) return;
                var seen = 0;
                foreach (var file in Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories))
                {
                    seen++;
                    if (seen > 4000) return;
                    var name = Path.GetFileName(file);
                    if (!Contains(WebShellNames, name)) continue;
                    findings.Add(new TraceFinding
                    {
                        Level = TraceLevel.Suspicious,
                        Text = L.Format("FindingWebshell", file)
                    });
                }
            }
            catch
            {
                // The default site folder is optional.
            }
        }

        private static void AddFromEvent(List<TraceFinding> findings, EventRecord record, string source)
        {
            var data = ReadEventData(record.ToXml());
            var parent = First(data, "ParentProcessName", "ParentImage");
            var image = First(data, "NewProcessName", "Image");
            var command = First(data, "CommandLine");
            if (!IsIisWorker(parent)) return;
            var when = record.TimeCreated.HasValue ? record.TimeCreated.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : L.Get("Unknown");
            AddChildFinding(findings, image, command, when, L.Format("ChildHistory", source));
        }

        private static void AddChildFinding(List<TraceFinding> findings, string image, string commandLine, DateTime? started, string origin)
        {
            var when = started.HasValue ? started.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : L.Get("Unknown");
            AddChildFinding(findings, image, commandLine, when, origin);
        }

        private static void AddChildFinding(List<TraceFinding> findings, string image, string commandLine, string when, string origin)
        {
            var kind = ClassifyChild(image, commandLine);
            if (kind == ChildKind.Ignore) return;
            var name = FileName(image);
            if (name.Length == 0) name = Shorten(image, 80);
            string text;
            TraceLevel level;
            if (kind == ChildKind.Compiler)
            {
                level = TraceLevel.Lead;
                text = L.Format("FindingCompiler", name, when);
            }
            else if (kind == ChildKind.Suspicious)
            {
                level = TraceLevel.Suspicious;
                text = L.Format("FindingChild", name, when, origin);
            }
            else
            {
                level = TraceLevel.Lead;
                text = L.Format("FindingUnexpected", name, when);
            }
            findings.Add(new TraceFinding { Level = level, Text = text });
        }

        private static CompromiseResult Describe(TraceLevel level, bool iisInstalled, List<TraceFinding> findings, List<string> limits)
        {
            var result = new CompromiseResult { Level = level, Limits = limits };
            var lines = new List<string>();
            var count = 0;
            foreach (var finding in findings)
            {
                if (count >= 12) break;
                lines.Add(finding.Text);
                count++;
            }
            result.Findings = lines;
            if (level == TraceLevel.Suspicious)
            {
                result.Title = L.Get("CompromiseSuspiciousTitle");
                result.Summary = L.Get("CompromiseSuspiciousBody");
            }
            else if (level == TraceLevel.Lead)
            {
                result.Title = L.Get("CompromiseLeadTitle");
                result.Summary = L.Get("CompromiseLeadBody");
            }
            else if (level == TraceLevel.Unknown)
            {
                result.Title = L.Get("CompromiseUnknownTitle");
                result.Summary = L.Get("CompromiseUnknownBody");
            }
            else
            {
                result.Title = L.Get("CompromiseNoneTitle");
                result.Summary = iisInstalled ? L.Get("CompromiseNoneBody") : L.Get("CompromiseNoIis");
            }
            return result;
        }

        private static int ReadEvents(string logName, string xpath, int max, DateTime cutoffUtc, Action<EventRecord> onEvent)
        {
            var count = 0;
            var query = new EventLogQuery(logName, PathType.LogName, xpath) { ReverseDirection = true };
            using (var reader = new EventLogReader(query))
            {
                for (var i = 0; i < max; i++)
                {
                    using (var record = reader.ReadEvent())
                    {
                        if (record == null) break;
                        if (cutoffUtc != DateTime.MinValue && record.TimeCreated.HasValue && record.TimeCreated.Value.ToUniversalTime() < cutoffUtc)
                            break;
                        count++;
                        onEvent(record);
                    }
                }
            }
            return count;
        }

        private static Dictionary<string, string> ReadEventData(string xml)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(xml)) return map;
            using (var reader = XmlReader.Create(new StringReader(xml)))
            {
                while (reader.Read())
                {
                    if (reader.NodeType != XmlNodeType.Element || reader.LocalName != "Data") continue;
                    var name = reader.GetAttribute("Name");
                    if (string.IsNullOrEmpty(name) || map.ContainsKey(name)) continue;
                    var value = reader.ReadElementContentAsString();
                    map.Add(name, value ?? "");
                }
            }
            return map;
        }

        private static List<string> NewestLogs(string folder, int take)
        {
            var files = new List<FileInfo>();
            try
            {
                foreach (var path in Directory.EnumerateFiles(folder, "*.log", SearchOption.AllDirectories))
                    files.Add(new FileInfo(path));
            }
            catch
            {
                return new List<string>();
            }
            files.Sort(delegate(FileInfo left, FileInfo right) { return right.LastWriteTimeUtc.CompareTo(left.LastWriteTimeUtc); });
            var chosen = new List<string>();
            for (var i = 0; i < files.Count && i < take; i++) chosen.Add(files[i].FullName);
            return chosen;
        }

        private static bool CommandLooksLikeRecon(string commandLine)
        {
            if (string.IsNullOrEmpty(commandLine)) return false;
            var text = commandLine.ToLowerInvariant();
            return text.IndexOf("whoami", StringComparison.Ordinal) >= 0
                || text.IndexOf("ipconfig", StringComparison.Ordinal) >= 0
                || text.IndexOf("hostname", StringComparison.Ordinal) >= 0
                || text.IndexOf("tasklist", StringComparison.Ordinal) >= 0
                || text.IndexOf("netstat", StringComparison.Ordinal) >= 0
                || text.IndexOf("net user", StringComparison.Ordinal) >= 0
                || text.IndexOf("route print", StringComparison.Ordinal) >= 0;
        }

        private static bool IsIisWorker(string path)
        {
            var name = FileName(path);
            return name == "w3wp.exe" || name == "iisexpress.exe";
        }

        private static string FileName(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            var slash = Math.Max(path.LastIndexOf('\\'), path.LastIndexOf('/'));
            var name = slash >= 0 ? path.Substring(slash + 1) : path;
            return name.Trim().ToLowerInvariant();
        }

        private static bool Contains(string[] names, string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            foreach (var candidate in names)
            {
                if (string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static string First(Dictionary<string, string> data, params string[] names)
        {
            foreach (var name in names)
            {
                string value;
                if (data.TryGetValue(name, out value) && !string.IsNullOrEmpty(value)) return value;
            }
            return "";
        }

        private static int ToInt(object value)
        {
            if (value == null) return 0;
            try { return Convert.ToInt32(value); }
            catch { return 0; }
        }

        private static DateTime? ToDate(object value)
        {
            var text = value as string;
            if (string.IsNullOrEmpty(text)) return null;
            try { return ManagementDateTimeConverter.ToDateTime(text); }
            catch { return null; }
        }

        private static void AddFolder(List<string> folders, string path)
        {
            if (!ContainsPath(folders, path)) folders.Add(path);
        }

        private static bool ContainsPath(List<string> folders, string path)
        {
            foreach (var folder in folders)
            {
                if (string.Equals(folder, path, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private sealed class Proc
        {
            public int Id;
            public int ParentId;
            public string Name;
            public string CommandLine;
            public DateTime? Started;
        }
    }

    internal enum ChildKind
    {
        Ignore,
        Compiler,
        Suspicious,
        Unexpected
    }
}
