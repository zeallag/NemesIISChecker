using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace NemesIISChecker
{
    internal static class SelfTest
    {
        public static int Run()
        {
            var failures = new List<string>();
            var passed = 0;
            Check(failures, ref passed, PatchCatalog.Match(26300, "26H2", false).Kind == OsKind.Win11_26H2, "26H2 client");
            Check(failures, ref passed, PatchCatalog.Match(26300, "26H2", false).Name == "Windows 11 26H2", "26H2 name");
            Check(failures, ref passed, PatchCatalog.Match(26100, "24H2", true).Kind == OsKind.Server2025, "server 2025");
            Check(failures, ref passed, PatchCatalog.Match(26100, "24H2", false).Kind == OsKind.Win11_24H2, "client 24H2");
            Check(failures, ref passed, PatchCatalog.Match(28000, "26H1", false).Kind == OsKind.Win11_26H1, "26H1");
            Check(failures, ref passed, PatchCatalog.Match(26200, "25H2", false).Kind == OsKind.Win11_25H2, "25H2");
            Check(failures, ref passed, PatchCatalog.Match(20348, "21H2", true).Kind == OsKind.Server2022, "server 2022");
            Check(failures, ref passed, PatchCatalog.Match(19045, "22H2", false).Kind == OsKind.Win10_22H2, "win10 22H2");
            Check(failures, ref passed, PatchCatalog.Match(19044, "21H2", false).Kind == OsKind.Win10_21H2, "win10 21H2");
            Check(failures, ref passed, PatchCatalog.Match(22000, "21H2", false) == null, "win11 21H2 unsupported");
            Check(failures, ref passed, PatchCatalog.Match(22631, "23H2", false) == null, "win11 23H2 unsupported");
            Check(failures, ref passed, PatchCatalog.Match(7601, "", false) == null, "win7 unsupported");
            Check(failures, ref passed, PatchCatalog.UnknownOsName(7601, "", false) == "Windows 7", "win7 name");
            Check(failures, ref passed, PatchCatalog.UnknownOsName(9600, "", true) == "Windows Server 2012 R2", "2012 r2 name");

            var display = PatchCatalog.BuildOsDisplayName(false, 26300, "Windows 10 Pro", "26H2", "Professional");
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("zh-CN");
            display = PatchCatalog.BuildOsDisplayName(false, 26300, "Windows 10 Pro", "26H2", "Professional");
            Check(failures, ref passed, display == "Windows 11 专业版 26H2", "display zh-CN was " + display);

            var required = PatchCatalog.Required(OsKind.Win11_26H2, true, FrameworkFamily.Net481);
            Check(failures, ref passed, required.Updates.Count == 2 && required.Updates[0].Kb == "KB5137299" && required.Updates[1].Kb == "KB5137299", "26H2 kb");
            Check(failures, ref passed, required.Updates[0].FixedVersion.ToString() == "4.8.10011.0", "26H2 file " + required.Updates[0].FixedVersion);
            Check(failures, ref passed, required.Updates[1].FixedVersion.ToString() == "2.0.50727.9192", "26H2 3.5 file");

            var old26 = new List<Version> { new Version(4, 8, 10009, 0) };
            Check(failures, ref passed, !PatchCatalog.IsLinePatched(new Version(4, 8, 10011, 0), old26, true, false, false), "10009 is not patched");
            var new26 = new List<Version> { new Version(4, 8, 10011, 0) };
            Check(failures, ref passed, PatchCatalog.IsLinePatched(new Version(4, 8, 10011, 0), new26, true, false, false), "10011 is patched");
            var old481 = new List<Version> { new Version(4, 8, 9364, 0) };
            Check(failures, ref passed, !PatchCatalog.IsLinePatched(new Version(4, 8, 9366, 0), old481, true, false, false), "9364 is not patched");
            var new481 = new List<Version> { new Version(4, 8, 9366, 0) };
            Check(failures, ref passed, PatchCatalog.IsLinePatched(new Version(4, 8, 9366, 0), new481, true, false, false), "9366 is patched");

            var server48 = PatchCatalog.Required(OsKind.Server2022, true, FrameworkFamily.Net48);
            Check(failures, ref passed, server48.Updates.Count == 2 && server48.Updates[0].Kb == "KB5137287", "server 2022 4.8 kb");
            var server481 = PatchCatalog.Required(OsKind.Server2022, true, FrameworkFamily.Net481);
            Check(failures, ref passed, server481.Updates[0].Kb == "KB5137284", "server 2022 4.8.1 kb");
            var server2016 = PatchCatalog.Required(OsKind.Server2016, true, FrameworkFamily.Net48);
            Check(failures, ref passed, HasKb(server2016, "KB5137295") && HasKb(server2016, "KB5143581") && HasRelated(server2016, "KB5134786"), "server 2016 packages");
            var offers2016 = PatchCatalog.CollectOffers(server2016);
            Check(failures, ref passed, offers2016.Count == 3 && HasOffer(offers2016, "KB5137295") && HasOffer(offers2016, "KB5143581") && HasOffer(offers2016, "KB5134786"), "server 2016 offers");
            var host2016 = new InspectionResult
            {
                OsRead = true,
                IisInstalled = true,
                Net35Installed = true,
                Net4Installed = true,
                Net4Family = FrameworkFamily.Net48,
                Profile = PatchCatalog.Match(14393, "", true),
                Requirements = server2016
            };
            host2016.Lines.Add(new LineResult { Kb = "KB5137295", Family = FrameworkFamily.Net48, Passed = false, FixedVersion = new Version(4, 8, 4813, 0) });
            host2016.Lines.Add(new LineResult { Kb = "KB5143581", Family = FrameworkFamily.Net35, Passed = false, FixedVersion = new Version(2, 0, 50727, 8990) });
            var risk2016 = RiskAssessment.Evaluate(host2016);
            Check(failures, ref passed, risk2016.Level == RiskLevel.Critical && risk2016.Offers.Count == 3 && risk2016.DownloadKbs.Count == 2 && !risk2016.DownloadKbs.Contains("KB5134786"), "2016 download skips replaced");
            var win1607 = PatchCatalog.Required(OsKind.Win10_1607, false, FrameworkFamily.Net462);
            Check(failures, ref passed, win1607.Updates.Count == 1 && win1607.Updates[0].FilesDecide && win1607.Updates[0].Kb == "KB5143581", "1607 files decide");
            var fixed462 = new List<Version> { new Version(4, 7, 4152, 0) };
            Check(failures, ref passed, PatchCatalog.IsLinePatched(new Version(4, 7, 4152, 0), fixed462, true, false, false, true), "files decide passes");
            var low462 = new List<Version> { new Version(4, 7, 4151, 0) };
            Check(failures, ref passed, !PatchCatalog.IsLinePatched(new Version(4, 7, 4152, 0), low462, true, true, false, true), "files decide low fails");
            Check(failures, ref passed, !PatchCatalog.IsLinePatched(new Version(4, 7, 4152, 0), new List<Version>(), false, true, false, true), "files decide missing file fails");
            Check(failures, ref passed, PatchCatalog.IsLinePatched(new Version(4, 8, 9366, 0), new List<Version>(), false, true, false), "kb passes when no file");
            var shared = PatchCatalog.CollectOffers(PatchCatalog.Required(OsKind.Win11_26H2, true, FrameworkFamily.Net481));
            Check(failures, ref passed, shared.Count == 1 && shared[0].Kb == "KB5137299", "shared kb once");
            var ambiguous = PatchCatalog.Required(OsKind.Server2022, true, null);
            Check(failures, ref passed, ambiguous.Ambiguous && ambiguous.CandidateKbs.Count == 2, "ambiguous 3.5");

            Check(failures, ref passed, PatchCatalog.UpdateCommand(26300) == "ms-settings:windowsupdate", "update win11");
            Check(failures, ref passed, PatchCatalog.UpdateCommand(9600) == "control", "update win8");
            Check(failures, ref passed, PatchCatalog.UpdateCommand(7601) == "wuapp", "update win7");
            Check(failures, ref passed, PatchCatalog.CatalogUrl("KB5137299").StartsWith("https://www.catalog.update.microsoft.com/Search.aspx?q=KB5137299"), "catalog url");

            var safe = Evaluate(true, true, true, true, true);
            Check(failures, ref passed, safe.Level == RiskLevel.Safe && safe.FullyPatched && safe.Offers.Count == 0, "patched is safe");
            var warning = Evaluate(false, true, true, false, false);
            Check(failures, ref passed, warning.Level == RiskLevel.Warning && warning.Offers.Count == 1 && warning.DownloadKbs.Count == 1, "no iis is warning");
            var critical = Evaluate(true, true, true, false, false);
            Check(failures, ref passed, critical.Level == RiskLevel.Critical, "iis and net is critical");
            var none = new InspectionResult { OsRead = true, IisInstalled = false, Profile = PatchCatalog.Match(26300, "26H2", false), Requirements = new RequirementSet() };
            var na = RiskAssessment.Evaluate(none);
            Check(failures, ref passed, na.Level == RiskLevel.Safe && !na.Applies, "no framework is safe");
            var old = new InspectionResult { OsRead = true, IisInstalled = true, Net4Installed = true, Net4Family = FrameworkFamily.Net481, Profile = null, Requirements = new RequirementSet() };
            var oldRisk = RiskAssessment.Evaluate(old);
            Check(failures, ref passed, oldRisk.Level == RiskLevel.Critical, "unsupported exposed is critical");

            Check(failures, ref passed, !CompromiseScanner.IsSuspiciousPath("/default.aspx"), "normal path");
            Check(failures, ref passed, CompromiseScanner.IsSuspiciousPath("/a%22b.aspx"), "encoded quote");
            Check(failures, ref passed, CompromiseScanner.IsSuspiciousPath("/a%e2%80%a8b"), "line separator");
            Check(failures, ref passed, !CompromiseScanner.IsSuspiciousPath("/search?q=%22hello%22"), "query quote ignored");
            Check(failures, ref passed, CompromiseScanner.ClassifyChild(@"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\vbc.exe", "") == ChildKind.Compiler, "vbc lead");
            Check(failures, ref passed, CompromiseScanner.ClassifyChild(@"C:\Windows\System32\cmd.exe", "cmd /c whoami") == ChildKind.Suspicious, "cmd suspicious");
            Check(failures, ref passed, CompromiseScanner.ClassifyChild(@"C:\Windows\System32\conhost.exe", "") == ChildKind.Ignore, "conhost ignored");
            Check(failures, ref passed, CompromiseScanner.DefenderFamily("Threat IISNemes:A") == "IISNemes", "defender family");
            Check(failures, ref passed, CompromiseScanner.Rollup(true, true, new List<TraceFinding>()) == TraceLevel.None, "clean rollup");
            Check(failures, ref passed, CompromiseScanner.Rollup(true, false, new List<TraceFinding>()) == TraceLevel.Unknown, "failed rollup");
            Check(failures, ref passed, CompromiseScanner.Rollup(false, false, new List<TraceFinding>()) == TraceLevel.None, "no iis rollup");
            var suspicious = new List<TraceFinding> { new TraceFinding { Level = TraceLevel.Lead }, new TraceFinding { Level = TraceLevel.Suspicious } };
            Check(failures, ref passed, CompromiseScanner.Rollup(true, true, suspicious) == TraceLevel.Suspicious, "suspicious wins");
            Check(failures, ref passed, CompromiseScanner.Shorten("abcdef", 3) == "abc…", "shorten");

            Check(failures, ref passed, ReleaseCheck.Current != null && ReleaseCheck.Current.Major > 0, "current version");
            Check(failures, ref passed, ReleaseCheck.ParseTag("v1.0").Equals(new Version(1, 0, 0, 0)), "tag v1.0");
            Check(failures, ref passed, ReleaseCheck.ParseTag("V1.2.3").Equals(new Version(1, 2, 3, 0)), "tag v1.2.3");
            Check(failures, ref passed, ReleaseCheck.ParseTag("v1.0-beta").Equals(new Version(1, 0, 0, 0)), "tag beta");
            Check(failures, ref passed, ReleaseCheck.ParseTag("") == null, "empty tag");
            Check(failures, ref passed, !ReleaseCheck.IsNewer(new Version(1, 0, 0, 0), new Version(1, 0, 0, 0)), "same version");
            Check(failures, ref passed, ReleaseCheck.IsNewer(new Version(1, 1, 0, 0), new Version(1, 0, 0, 0)), "newer version");
            Check(failures, ref passed, !ReleaseCheck.IsNewer(new Version(1, 0, 0, 0), new Version(1, 1, 0, 0)), "older version");
            var sample = "{\"tag_name\":\"v1.2.0\",\"html_url\":\"https://github.com/zeallag/NemesIISChecker/releases/tag/v1.2.0\",\"assets\":[{\"name\":\"notes.txt\",\"browser_download_url\":\"https://github.com/zeallag/NemesIISChecker/releases/download/v1.2.0/notes.txt\"},{\"name\":\"NemesIISChecker-v1.2.0.zip\",\"browser_download_url\":\"https://github.com/zeallag/NemesIISChecker/releases/download/v1.2.0/NemesIISChecker-v1.2.0.zip\"}]}";
            var parsed = ReleaseCheck.Parse(sample);
            Check(failures, ref passed, parsed.Tag == "v1.2.0" && parsed.FileName == "NemesIISChecker-v1.2.0.zip" && parsed.DownloadUrl.EndsWith(".zip"), "parse release zip");
            Check(failures, ref passed, ReleaseCheck.IsNewer(parsed.Version, new Version(1, 0, 0, 0)), "parsed is newer");
            var escaped = "{\"tag_name\":\"v2.0\",\"html_url\":\"https:\\/\\/github.com\\/zeallag\\/NemesIISChecker\\/releases\\/tag\\/v2.0\",\"assets\":[{\"browser_download_url\":\"https:\\/\\/github.com\\/zeallag\\/NemesIISChecker\\/releases\\/download\\/v2.0\\/app.zip\"}]}";
            var escapedInfo = ReleaseCheck.Parse(escaped);
            Check(failures, ref passed, escapedInfo.DownloadUrl == "https://github.com/zeallag/NemesIISChecker/releases/download/v2.0/app.zip", "escaped release url");

            foreach (var key in L.Keys)
            {
                Check(failures, ref passed, L.HasTranslation("zh-Hans", key), "hans " + key);
                Check(failures, ref passed, L.HasTranslation("zh-Hant", key), "hant " + key);
            }
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("zh-CN");
            Check(failures, ref passed, L.Get("RiskWarning") == "危险", "zh-CN warning");
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("zh-TW");
            Check(failures, ref passed, L.Get("RiskCritical") == "高危" && L.Get("RiskWarning") == "危險", "zh-TW warning");
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("en-US");
            Check(failures, ref passed, L.Get("RiskSafe") == "Safe", "en safe");
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("fr-FR");
            Check(failures, ref passed, L.Get("RiskSafe") == "Safe" && L.Resolve(CultureInfo.CurrentUICulture) == "en", "french falls back");

            var log = new StringBuilder();
            log.AppendLine("passed=" + passed);
            log.AppendLine("failed=" + failures.Count);
            foreach (var failure in failures) log.AppendLine("FAIL " + failure);
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "self-test.log");
            File.WriteAllText(path, log.ToString(), new UTF8Encoding(true));
            return failures.Count == 0 ? 0 : 1;
        }

        private static Assessment Evaluate(bool iis, bool net35, bool net481, bool pass35, bool pass481)
        {
            var host = new InspectionResult
            {
                OsRead = true,
                IisInstalled = iis,
                Net35Installed = net35,
                Net4Installed = net481,
                Net4Family = net481 ? (FrameworkFamily?)FrameworkFamily.Net481 : null,
                Profile = PatchCatalog.Match(26300, "26H2", false),
                Requirements = PatchCatalog.Required(OsKind.Win11_26H2, net35, net481 ? (FrameworkFamily?)FrameworkFamily.Net481 : null)
            };
            if (net35) host.Lines.Add(Line("KB5137299", FrameworkFamily.Net35, pass35));
            if (net481) host.Lines.Add(Line("KB5137299", FrameworkFamily.Net481, pass481));
            return RiskAssessment.Evaluate(host);
        }

        private static LineResult Line(string kb, FrameworkFamily family, bool passed)
        {
            return new LineResult { Kb = kb, Family = family, Passed = passed, FixedVersion = new Version(1, 0), KbFound = passed };
        }

        private static bool HasKb(RequirementSet set, string kb)
        {
            foreach (var update in set.Updates)
            {
                if (update.Kb == kb) return true;
            }
            return false;
        }

        private static bool HasRelated(RequirementSet set, string kb)
        {
            foreach (var update in set.Updates)
            {
                foreach (var patch in update.Related)
                {
                    if (patch.Kb == kb) return true;
                }
            }
            return false;
        }

        private static bool HasOffer(List<PatchRef> offers, string kb)
        {
            foreach (var offer in offers)
            {
                if (offer.Kb == kb) return true;
            }
            return false;
        }

        private static void Check(List<string> failures, ref int passed, bool condition, string message)
        {
            if (condition) passed++;
            else failures.Add(message);
        }
    }
}
