using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.ServiceProcess;
using Microsoft.Win32;

namespace NemesIISChecker
{
    internal static class SystemInspector
    {
        public static InspectionResult Inspect()
        {
            var result = new InspectionResult();
            try
            {
                ReadOperatingSystem(result);
                ReadIis(result);
                ReadDotNet(result);
                ReadWebFiles(result);
                ReadReboot(result);
                BuildLines(result);
                result.Assessment = RiskAssessment.Evaluate(result);
            }
            catch (Exception ex)
            {
                result.Warnings.Add(ex.Message);
                result.DotNetReadFailed = true;
                if (result.Assessment == null)
                    result.Assessment = RiskAssessment.Evaluate(result);
            }

            try
            {
                result.Compromise = CompromiseScanner.Scan(result);
            }
            catch (Exception ex)
            {
                result.Compromise = new CompromiseResult
                {
                    Level = TraceLevel.Unknown,
                    Title = L.Get("CompromiseUnknownTitle"),
                    Summary = ex.Message
                };
            }

            result.ReportText = ReportText.Build(result);
            return result;
        }

        private static void ReadOperatingSystem(InspectionResult result)
        {
            using (var hive = OpenHive())
            using (var key = hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
            {
                if (key == null) return;
                result.ProductName = ReadString(key, "ProductName");
                result.DisplayVersion = ReadString(key, "DisplayVersion");
                result.EditionId = ReadString(key, "EditionID");
                var buildText = ReadString(key, "CurrentBuild");
                if (string.IsNullOrEmpty(buildText)) buildText = ReadString(key, "CurrentBuildNumber");
                int build;
                result.Build = int.TryParse(buildText, out build) ? build : 0;
                var ubr = ReadInt(key, "UBR");
                result.Ubr = ubr.HasValue ? ubr.Value : 0;
                var installType = ReadString(key, "InstallationType") ?? "";
                result.IsServer = installType.StartsWith("Server", StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrEmpty(result.ProductName) && result.ProductName.IndexOf("Server", StringComparison.OrdinalIgnoreCase) >= 0);
                result.OsRead = result.Build > 0;
            }

            result.Architecture = ReadArchitecture();
            result.Profile = PatchCatalog.Match(result.Build, result.DisplayVersion, result.IsServer);
            result.OsDisplayName = PatchCatalog.BuildOsDisplayName(result.IsServer, result.Build, result.ProductName, result.DisplayVersion, result.EditionId);
        }

        private static void ReadIis(InspectionResult result)
        {
            result.IisService = "unknown";
            try
            {
                using (var hive = OpenHive())
                using (var key = hive.OpenSubKey(@"SOFTWARE\Microsoft\InetStp"))
                {
                    if (key == null)
                    {
                        result.IisInstalled = false;
                    }
                    else
                    {
                        var version = ReadString(key, "VersionString");
                        var major = ReadInt(key, "MajorVersion");
                        result.IisInstalled = !string.IsNullOrEmpty(version) || (major.HasValue && major.Value > 0);
                        if (!string.IsNullOrEmpty(version) && version.StartsWith("Version ", StringComparison.OrdinalIgnoreCase))
                            result.IisVersion = "IIS " + version.Substring(8).Trim();
                        else
                            result.IisVersion = string.IsNullOrEmpty(version) ? "IIS" : version;
                        using (var components = key.OpenSubKey("Components"))
                        {
                            if (components == null)
                            {
                                result.AspNetEnabled = null;
                            }
                            else
                            {
                                var asp = ReadInt(components, "ASPNET");
                                var asp45 = ReadInt(components, "ASPNET45");
                                result.AspNetEnabled = (asp.HasValue && asp.Value == 1) || (asp45.HasValue && asp45.Value == 1);
                            }
                        }
                    }
                }
            }
            catch
            {
                result.IisInstalled = null;
            }

            try
            {
                var services = ServiceController.GetServices();
                try
                {
                    ServiceController match = null;
                    foreach (var service in services)
                    {
                        if (string.Equals(service.ServiceName, "W3SVC", StringComparison.OrdinalIgnoreCase))
                            match = service;
                    }
                    if (match == null) result.IisService = "missing";
                    else if (match.Status == ServiceControllerStatus.Running) result.IisService = "running";
                    else if (match.Status == ServiceControllerStatus.Stopped) result.IisService = "stopped";
                    else result.IisService = "other";
                }
                finally
                {
                    foreach (var service in services) service.Dispose();
                }
            }
            catch
            {
                result.IisService = "unknown";
            }
        }

        private static void ReadDotNet(InspectionResult result)
        {
            try
            {
                using (var hive = OpenHive())
                {
                    using (var v35 = hive.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v3.5"))
                    {
                        var install = ReadInt(v35, "Install");
                        result.Net35Installed = install.HasValue && install.Value == 1;
                        result.Net35Version = ReadString(v35, "Version");
                    }
                    using (var v4 = hive.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full"))
                    {
                        var install = ReadInt(v4, "Install");
                        result.Net4Installed = install.HasValue && install.Value == 1;
                        result.Net4Version = ReadString(v4, "Version");
                        result.Net4Release = ReadInt(v4, "Release");
                        if (result.Net4Installed && result.Net4Release.HasValue)
                        {
                            string product;
                            FrameworkFamily? family;
                            PatchCatalog.ClassifyRelease(result.Net4Release.Value, out product, out family);
                            result.Net4Product = product;
                            result.Net4Family = family;
                        }
                    }
                }
            }
            catch
            {
                result.DotNetReadFailed = true;
            }

            try
            {
                result.ModernDotNet = ReadModernDotNet();
            }
            catch
            {
                result.Warnings.Add("dotnet");
            }
        }

        private static List<string> ReadModernDotNet()
        {
            var versions = new SortedSet<string>(StringComparer.Ordinal);
            var roots = new List<string>();
            AddDotNetRoot(roots, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
            AddDotNetRoot(roots, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));
            foreach (var root in roots)
            {
                if (!Directory.Exists(root)) continue;
                foreach (var dir in Directory.GetDirectories(root))
                    versions.Add(Path.GetFileName(dir));
            }
            return new List<string>(versions);
        }

        private static void AddDotNetRoot(List<string> roots, string programFiles)
        {
            if (string.IsNullOrEmpty(programFiles)) return;
            roots.Add(Path.Combine(programFiles, @"dotnet\shared\Microsoft.NETCore.App"));
        }

        private static void ReadWebFiles(InspectionResult result)
        {
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var runtimes = new[] { "Framework", "Framework64", "FrameworkArm64" };
            var versions = new[] { "v2.0.50727", "v4.0.30319" };
            foreach (var runtime in runtimes)
            {
                foreach (var version in versions)
                {
                    var path = Path.Combine(windows, "Microsoft.NET", runtime, version, "System.Web.dll");
                    AddWebFile(result, path);
                }
            }

            var gacRoots = new[]
            {
                Path.Combine(windows, @"Microsoft.NET\assembly\GAC_32\System.Web"),
                Path.Combine(windows, @"Microsoft.NET\assembly\GAC_64\System.Web"),
                Path.Combine(windows, @"Microsoft.NET\assembly\GAC_MSIL\System.Web"),
                Path.Combine(windows, @"assembly\GAC_32\System.Web"),
                Path.Combine(windows, @"assembly\GAC_64\System.Web"),
                Path.Combine(windows, @"assembly\GAC_MSIL\System.Web")
            };
            foreach (var root in gacRoots)
            {
                if (!Directory.Exists(root)) continue;
                try
                {
                    foreach (var file in Directory.EnumerateFiles(root, "System.Web.dll", SearchOption.AllDirectories))
                        AddWebFile(result, file);
                }
                catch
                {
                    result.Warnings.Add(root);
                }
            }

            ApplyWebFamily(result);
        }

        private static void ApplyWebFamily(InspectionResult result)
        {
            FrameworkFamily? family = null;
            foreach (var file in result.WebFiles)
            {
                var current = PatchCatalog.FamilyOfWeb(file.Version);
                if (current == FrameworkFamily.Net481) family = FrameworkFamily.Net481;
                else if (current == FrameworkFamily.Net48 && family != FrameworkFamily.Net481) family = FrameworkFamily.Net48;
                else if (current == FrameworkFamily.Net462 && family == null) family = FrameworkFamily.Net462;
            }
            if (family == null) return;
            result.Net4Installed = true;
            result.Net4Family = family;
            if (family == FrameworkFamily.Net481) result.Net4Product = "4.8.1";
            else if (family == FrameworkFamily.Net48) result.Net4Product = "4.8";
            else if (string.IsNullOrEmpty(result.Net4Product)) result.Net4Product = "4.6.2";
        }

        private static void AddWebFile(InspectionResult result, string path)
        {
            if (!File.Exists(path)) return;
            try
            {
                var info = FileVersionInfo.GetVersionInfo(path);
                if (info.FileMajorPart <= 0) return;
                var version = new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart, info.FilePrivatePart);
                result.WebFiles.Add(new WebFileHit { Path = path, Version = version });
            }
            catch
            {
                result.Warnings.Add(path);
            }
        }

        private static void ReadReboot(InspectionResult result)
        {
            try
            {
                using (var hive = OpenHive())
                {
                    result.RebootPending = KeyExists(hive, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending")
                        || KeyExists(hive, @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired");
                }
            }
            catch
            {
                result.RebootPending = false;
            }
        }

        private static void BuildLines(InspectionResult result)
        {
            if (result.Profile == null)
            {
                result.Requirements = new RequirementSet();
                return;
            }

            var requirements = PatchCatalog.Required(result.Profile.Kind, result.Net35Installed, result.Net4Family);
            result.Requirements = requirements;
            var kbCache = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (var update in requirements.Updates)
            {
                var found = false;
                var evidence = update.EvidenceKbs.Count == 0 ? new List<string> { update.Kb } : update.EvidenceKbs;
                foreach (var kb in evidence)
                {
                    bool installed;
                    if (!kbCache.TryGetValue(kb, out installed))
                    {
                        installed = IsKbInstalled(kb);
                        kbCache[kb] = installed;
                    }
                    if (installed) found = true;
                }

                var belonging = new List<Version>();
                var anyOtherV4 = false;
                foreach (var file in result.WebFiles)
                {
                    if (file.Version != null && file.Version.Major == 4) anyOtherV4 = true;
                    if (PatchCatalog.FamilyOfWeb(file.Version) == update.Family) belonging.Add(file.Version);
                }

                result.Lines.Add(new LineResult
                {
                    Family = update.Family,
                    Kb = update.Kb,
                    FixedVersion = update.FixedVersion,
                    Lowest = PatchCatalog.Lowest(belonging),
                    FileCount = belonging.Count,
                    KbFound = found,
                    Passed = PatchCatalog.IsLinePatched(update.FixedVersion, belonging, anyOtherV4, found, update.Family == FrameworkFamily.Net35, update.FilesDecide)
                });
            }
        }

        private static bool IsKbInstalled(string kb)
        {
            if (QuickFixHas(kb)) return true;
            if (UninstallHas(kb)) return true;
            return CbsHas(kb);
        }

        private static bool QuickFixHas(string kb)
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT HotFixID FROM Win32_QuickFixEngineering WHERE HotFixID='" + kb + "'"))
                {
                    searcher.Options.Timeout = TimeSpan.FromSeconds(12);
                    foreach (ManagementObject item in searcher.Get())
                    {
                        using (item)
                        {
                            var id = item["HotFixID"] as string;
                            if (string.Equals(id, kb, StringComparison.OrdinalIgnoreCase)) return true;
                        }
                    }
                }
            }
            catch
            {
                return false;
            }
            return false;
        }

        private static bool UninstallHas(string kb)
        {
            var paths = new[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };
            try
            {
                using (var hive = OpenHive())
                {
                    foreach (var path in paths)
                    {
                        using (var key = hive.OpenSubKey(path))
                        {
                            if (key == null) continue;
                            foreach (var name in key.GetSubKeyNames())
                            {
                                using (var sub = key.OpenSubKey(name))
                                {
                                    var display = ReadString(sub, "DisplayName");
                                    if (!string.IsNullOrEmpty(display) && display.IndexOf(kb, StringComparison.OrdinalIgnoreCase) >= 0)
                                        return true;
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                return false;
            }
            return false;
        }

        private static bool CbsHas(string kb)
        {
            try
            {
                using (var hive = OpenHive())
                using (var packages = hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\Packages"))
                {
                    if (packages == null) return false;
                    foreach (var name in packages.GetSubKeyNames())
                    {
                        if (name.IndexOf(kb, StringComparison.OrdinalIgnoreCase) < 0) continue;
                        using (var package = packages.OpenSubKey(name))
                        {
                            var state = ReadInt(package, "CurrentState");
                            if (!state.HasValue) continue;
                            if (state.Value == 112 || state.Value == 128 || state.Value == 80 || state.Value == 7)
                                return true;
                        }
                    }
                }
            }
            catch
            {
                return false;
            }
            return false;
        }

        internal static string ReadArchitecture()
        {
            var arch = Environment.GetEnvironmentVariable("PROCESSOR_ARCHITEW6432");
            if (string.IsNullOrEmpty(arch)) arch = Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE");
            if (string.Equals(arch, "ARM64", StringComparison.OrdinalIgnoreCase)) return "arm64";
            if (string.Equals(arch, "AMD64", StringComparison.OrdinalIgnoreCase)) return "x64";
            if (Environment.Is64BitOperatingSystem) return "x64";
            return "x86";
        }

        private static RegistryKey OpenHive()
        {
            try
            {
                return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            }
            catch (PlatformNotSupportedException)
            {
                return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default);
            }
        }

        private static bool KeyExists(RegistryKey hive, string path)
        {
            using (var key = hive.OpenSubKey(path))
                return key != null;
        }

        private static string ReadString(RegistryKey key, string name)
        {
            if (key == null) return null;
            var value = key.GetValue(name) as string;
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static int? ReadInt(RegistryKey key, string name)
        {
            if (key == null) return null;
            var value = key.GetValue(name);
            if (value == null) return null;
            try { return Convert.ToInt32(value); }
            catch { return null; }
        }
    }
}
