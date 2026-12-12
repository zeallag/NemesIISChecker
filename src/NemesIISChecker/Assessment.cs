using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NemesIISChecker
{
    internal static class RiskAssessment
    {
        public static Assessment Evaluate(InspectionResult host)
        {
            var assessment = new Assessment();
            var hasRuntime = host.Net35Installed || host.Net4Family != null;
            var requirements = host.Requirements ?? new RequirementSet();
            var lines = host.Lines ?? new List<LineResult>();
            var iis = host.IisInstalled;

            if (!host.OsRead || host.DotNetReadFailed)
            {
                assessment.Level = iis == false ? RiskLevel.Warning : RiskLevel.Critical;
                assessment.Applies = true;
                assessment.Summary = L.Get("SummaryIncomplete");
                return Finish(assessment);
            }

            if (!hasRuntime && !requirements.Ambiguous && !requirements.Uncovered)
            {
                assessment.Level = RiskLevel.Safe;
                assessment.Applies = false;
                assessment.FullyPatched = false;
                assessment.Summary = L.Get("SummaryNa");
                return Finish(assessment);
            }

            if (host.Profile == null)
            {
                assessment.Applies = true;
                assessment.Level = iis == true ? RiskLevel.Critical : RiskLevel.Warning;
                assessment.Summary = iis == true ? L.Get("SummaryOldExposed") : L.Get("SummaryOldNoIis");
                return Finish(assessment);
            }

            if (requirements.Ambiguous)
            {
                assessment.Applies = true;
                assessment.Offers = PatchCatalog.CollectOffers(requirements);
                AddDownloadKbs(assessment);
                assessment.Level = iis == true ? RiskLevel.Critical : RiskLevel.Warning;
                assessment.Summary = L.Get("SummaryAmbiguous");
                return Finish(assessment);
            }

            var failed = new List<string>();
            var allPassed = lines.Count > 0;
            foreach (var line in lines)
            {
                if (!line.Passed)
                {
                    allPassed = false;
                    if (!failed.Contains(line.Kb)) failed.Add(line.Kb);
                }
            }
            if (requirements.Uncovered) allPassed = false;

            if (allPassed)
            {
                assessment.Applies = true;
                assessment.FullyPatched = true;
                assessment.Level = RiskLevel.Safe;
                assessment.Summary = host.RebootPending ? L.Get("SummaryPatchedReboot") : L.Get("SummaryPatched");
                return Finish(assessment);
            }

            assessment.Applies = true;
            assessment.FullyPatched = false;
            assessment.Offers = PatchCatalog.CollectOffers(requirements);
            AddDownloadKbs(assessment);
            if (iis == true) assessment.Level = RiskLevel.Critical;
            else assessment.Level = RiskLevel.Warning;
            assessment.Summary = assessment.Level == RiskLevel.Critical ? L.Get("SummaryExposed") : L.Get("SummaryNoIis");
            if (failed.Count > 0) assessment.Summary += L.Format("SummaryMissingKb", string.Join(", ", failed.ToArray()));
            if (requirements.Uncovered) assessment.Summary += " " + L.Get("PatchUncovered");
            return Finish(assessment);
        }

        private static Assessment Finish(Assessment assessment)
        {
            if (assessment.Level == RiskLevel.Safe) assessment.Title = L.Get("RiskSafe");
            else if (assessment.Level == RiskLevel.Warning) assessment.Title = L.Get("RiskWarning");
            else assessment.Title = L.Get("RiskCritical");
            return assessment;
        }

        private static void AddDownloadKbs(Assessment assessment)
        {
            foreach (var offer in assessment.Offers)
            {
                if (offer.Role == PatchRole.ReplacedBy) continue;
                AddKb(assessment, offer.Kb);
            }
        }

        private static void AddKb(Assessment assessment, string kb)
        {
            if (string.IsNullOrEmpty(kb) || assessment.DownloadKbs.Contains(kb)) return;
            assessment.DownloadKbs.Add(kb);
        }
    }

    internal static class ReportText
    {
        public static string Build(InspectionResult host)
        {
            var assessment = host.Assessment ?? new Assessment();
            var compromise = host.Compromise ?? new CompromiseResult();
            var text = new StringBuilder();
            text.AppendLine(L.Get("ReportHeading"));
            text.AppendLine(L.Format("ReportTime", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.CurrentCulture)));
            text.AppendLine(L.Format("UiLanguage", CultureInfo.CurrentUICulture.Name + " -> " + L.Lang));
            text.AppendLine();
            text.AppendLine("[" + assessment.Title + "]");
            text.AppendLine(assessment.Summary);
            text.AppendLine();
            text.AppendLine("[" + L.Get("ReportOs") + "]");
            text.AppendLine(host.OsDisplayName ?? L.Get("Unknown"));
            text.AppendLine(L.Format("ReportProductRaw", string.IsNullOrEmpty(host.ProductName) ? L.Get("Unknown") : host.ProductName));
            text.AppendLine(L.Format("ReportBuild", "10.0." + host.Build + "." + host.Ubr));
            text.AppendLine(L.Format("ReportArch", host.Architecture) + " · " + (host.IsServer ? L.Get("OsServer") : L.Get("OsClient")));
            if (host.Profile != null) text.AppendLine(L.Format("ReportProfile", host.Profile.Name));
            else text.AppendLine(L.Get("ReportProfileNone"));
            text.AppendLine();
            text.AppendLine("[" + L.Get("ReportIis") + "]");
            text.AppendLine(IisText(host));
            text.AppendLine();
            text.AppendLine("[" + L.Get("ReportDotNet") + "]");
            text.AppendLine(L.Format("ReportFramework35", host.Net35Installed ? (string.IsNullOrEmpty(host.Net35Version) ? "3.5" : host.Net35Version) : L.Get("ReportNotInstalled")));
            if (host.Net4Installed)
                text.AppendLine(L.Format("ReportFramework4", host.Net4Product ?? L.Get("Unknown"), host.Net4Version ?? L.Get("Unknown"), host.Net4Release.HasValue ? host.Net4Release.Value.ToString() : L.Get("Unknown")));
            else
                text.AppendLine(".NET Framework 4.x: " + L.Get("ReportNotInstalled"));
            if (host.ModernDotNet.Count == 0) text.AppendLine(L.Get("DotNetModernNone"));
            else text.AppendLine(L.Format("DotNetModernSome", string.Join(", ", host.ModernDotNet.ToArray())));
            text.AppendLine();
            text.AppendLine("[" + L.Get("ReportPatch") + "]");
            if (host.Lines.Count == 0) text.AppendLine(L.Get("PatchNoneNeeded"));
            foreach (var line in host.Lines)
            {
                text.AppendLine(L.Format(
                    "ReportLine",
                    L.Family(line.Family),
                    line.Kb,
                    line.FixedVersion,
                    line.Lowest == null ? L.Get("NoFiles") : line.Lowest.ToString(),
                    line.FileCount,
                    line.KbFound ? L.Get("KbYes") : L.Get("KbNo"),
                    line.Passed ? L.Get("ResultPass") : L.Get("ResultFail")));
                if (assessment.FullyPatched)
                    text.AppendLine(L.Format("LinkCatalog", PatchCatalog.CatalogUrl(line.Kb)));
            }
            if (!assessment.FullyPatched)
            {
                foreach (var offer in assessment.Offers)
                {
                    text.AppendLine(offer.Kb + "  " + PatchCatalog.OfferText(offer));
                    text.AppendLine(L.Format("LinkCatalog", PatchCatalog.CatalogUrl(offer.Kb)));
                }
            }
            text.AppendLine();
            text.AppendLine("[" + L.Get("ReportFiles") + "]");
            if (host.WebFiles.Count == 0) text.AppendLine(L.Get("NoFiles"));
            var shown = 0;
            foreach (var file in host.WebFiles)
            {
                if (shown >= 12) break;
                text.AppendLine(file.Version + "  " + file.Path);
                shown++;
            }
            text.AppendLine();
            text.AppendLine("[" + L.Get("ReportReboot") + "]");
            text.AppendLine(host.RebootPending ? L.Get("RebootYes") : L.Get("RebootNo"));
            text.AppendLine();
            text.AppendLine("[" + L.Get("ReportCompromise") + "] " + compromise.Title);
            text.AppendLine(compromise.Summary);
            foreach (var finding in compromise.Findings) text.AppendLine("- " + finding);
            if (compromise.Limits.Count > 0)
            {
                text.AppendLine(L.Get("ReportLimits") + ":");
                foreach (var limit in compromise.Limits) text.AppendLine("- " + limit);
            }
            text.AppendLine();
            text.AppendLine("[" + L.Get("ReportNotes") + "]");
            text.AppendLine(L.Get("RuleText"));
            text.AppendLine(L.Get("ReportSources"));
            text.AppendLine(L.Get("ReportRotateKeys"));
            text.AppendLine(L.Get("FootNote"));
            text.AppendLine(L.Format("LinkGuide", "https://msrc.microsoft.com/update-guide/vulnerability/CVE-2026-142748"));
            text.AppendLine(L.Format("LinkGuide", "https://learn.microsoft.com/en-us/dotnet/framework/release-notes/2026/12-08-december-cumulative-update"));
            text.AppendLine(L.Format("LinkGuide", "https://www.microsoft.com/en-us/security/blog/2026/12/11/critical-asp-net-iis-vulnerabilities-exploitation-mitigation-microsoft-defender-guidance/"));
            return text.ToString();
        }

        private static string IisText(InspectionResult host)
        {
            string installed;
            if (host.IisInstalled == false) installed = L.Get("IisNone");
            else if (host.IisInstalled == true) installed = L.Format("IisYes", string.IsNullOrEmpty(host.IisVersion) ? "IIS" : host.IisVersion);
            else installed = L.Get("Unknown");

            string service;
            if (host.IisService == "running") service = L.Get("IisRunning");
            else if (host.IisService == "stopped") service = L.Get("IisStopped");
            else if (host.IisService == "missing") service = L.Get("IisServiceMissing");
            else service = L.Get("IisServiceUnknown");

            string asp;
            if (host.AspNetEnabled == true) asp = L.Get("AspNetYes");
            else if (host.AspNetEnabled == false) asp = L.Get("AspNetNo");
            else asp = L.Get("AspNetUnknown");
            return installed + " · " + service + " · " + asp;
        }
    }

    internal static class UpdateLauncher
    {
        public static void OpenWindowsUpdate(int build)
        {
            var command = PatchCatalog.UpdateCommand(build);
            if (command == "ms-settings:windowsupdate")
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:windowsupdate") { UseShellExecute = true });
                return;
            }
            if (command == "control")
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("control.exe", "/name Microsoft.WindowsUpdate") { UseShellExecute = true });
                return;
            }

            var system = Environment.GetFolderPath(Environment.SpecialFolder.System);
            var wuapp = System.IO.Path.Combine(system, "wuapp.exe");
            if (System.IO.File.Exists(wuapp))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(wuapp) { UseShellExecute = true });
                return;
            }
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("control.exe", "update") { UseShellExecute = true });
        }

        public static void OpenUrl(string url)
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
        }
    }
}
