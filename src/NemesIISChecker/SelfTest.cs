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
            Check(failures, ref passed, HasKb(server2016, "KB5137295") && HasKb(server2016, "KB5134786"), "server 2016 both kbs");
            var ambiguous = PatchCatalog.Required(OsKind.Server2022, true, null);
            Check(failures, ref passed, ambiguous.Ambiguous && ambiguous.CandidateKbs.Count == 2, "ambiguous 3.5");

            Check(failures, ref passed, PatchCatalog.UpdateCommand(26300) == "ms-settings:windowsupdate", "update win11");
            Check(failures, ref passed, PatchCatalog.UpdateCommand(9600) == "control", "update win8");
            Check(failures, ref passed, PatchCatalog.UpdateCommand(7601) == "wuapp", "update win7");
            Check(failures, ref passed, PatchCatalog.CatalogUrl("KB5137299").StartsWith("https://www.catalog.update.microsoft.com/Search.aspx?q=KB5137299"), "catalog url");

            var safe = Evaluate(true, true, true, true, true);
            Check(failures, ref passed, safe.Level == RiskLevel.Safe && safe.FullyPatched, "patched is safe");
            var warning = Evaluate(false, true, true, false, false);
            Check(failures, ref passed, warning.Level == RiskLevel.Warning, "no iis is warning");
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

        private static void Check(List<string> failures, ref int passed, bool condition, string message)
        {
            if (condition) passed++;
            else failures.Add(message);
        }
    }
}
