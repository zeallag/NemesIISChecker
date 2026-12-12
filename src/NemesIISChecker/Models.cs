using System;
using System.Collections.Generic;

namespace NemesIISChecker
{
    internal enum FrameworkFamily
    {
        Net35,
        Net462,
        Net48,
        Net481
    }

    internal enum OsKind
    {
        Win11_26H2,
        Win11_26H1,
        Win11_25H2,
        Win11_24H2,
        Server2025,
        Server2022,
        Win10_22H2,
        Win10_21H2,
        Win10_1809,
        Server2019,
        Win10_1607,
        Server2016
    }

    internal enum RiskLevel
    {
        Safe,
        Warning,
        Critical
    }

    internal enum TraceLevel
    {
        None,
        Unknown,
        Lead,
        Suspicious
    }

    internal sealed class OsProfile
    {
        public OsKind Kind { get; set; }
        public string Name { get; set; }
    }

    internal enum PatchRole
    {
        Family,
        Replaces,
        ReplacedBy,
        Maybe
    }

    internal sealed class PatchRef
    {
        public string Kb { get; set; }
        public PatchRole Role { get; set; }
        public string OtherKb { get; set; }
        public FrameworkFamily Family { get; set; }
    }

    internal sealed class RequiredUpdate
    {
        public FrameworkFamily Family { get; set; }
        public string Kb { get; set; }
        public Version FixedVersion { get; set; }
        public bool FilesDecide { get; set; }
        public List<string> EvidenceKbs { get; private set; }
        public List<PatchRef> Related { get; private set; }

        public RequiredUpdate()
        {
            EvidenceKbs = new List<string>();
            Related = new List<PatchRef>();
        }
    }

    internal sealed class RequirementSet
    {
        public List<RequiredUpdate> Updates { get; private set; }
        public List<string> CandidateKbs { get; private set; }
        public bool Ambiguous { get; set; }
        public bool Uncovered { get; set; }

        public RequirementSet()
        {
            Updates = new List<RequiredUpdate>();
            CandidateKbs = new List<string>();
        }
    }

    internal sealed class WebFileHit
    {
        public string Path { get; set; }
        public Version Version { get; set; }
    }

    internal sealed class LineResult
    {
        public FrameworkFamily Family { get; set; }
        public string Kb { get; set; }
        public Version FixedVersion { get; set; }
        public Version Lowest { get; set; }
        public int FileCount { get; set; }
        public bool KbFound { get; set; }
        public bool Passed { get; set; }
    }

    internal sealed class Assessment
    {
        public RiskLevel Level { get; set; }
        public string Title { get; set; }
        public string Summary { get; set; }
        public bool Applies { get; set; }
        public bool FullyPatched { get; set; }
        public List<string> DownloadKbs { get; set; }
        public List<PatchRef> Offers { get; set; }

        public Assessment()
        {
            DownloadKbs = new List<string>();
            Offers = new List<PatchRef>();
        }
    }

    internal sealed class TraceFinding
    {
        public TraceLevel Level { get; set; }
        public string Text { get; set; }
    }

    internal sealed class CompromiseResult
    {
        public TraceLevel Level { get; set; }
        public string Title { get; set; }
        public string Summary { get; set; }
        public List<string> Findings { get; set; }
        public List<string> Limits { get; set; }

        public CompromiseResult()
        {
            Findings = new List<string>();
            Limits = new List<string>();
        }
    }

    internal sealed class InspectionResult
    {
        public bool OsRead { get; set; }
        public string ProductName { get; set; }
        public string DisplayVersion { get; set; }
        public string EditionId { get; set; }
        public int Build { get; set; }
        public int Ubr { get; set; }
        public bool IsServer { get; set; }
        public string Architecture { get; set; }
        public string OsDisplayName { get; set; }
        public OsProfile Profile { get; set; }

        public bool? IisInstalled { get; set; }
        public string IisVersion { get; set; }
        public string IisService { get; set; }
        public bool? AspNetEnabled { get; set; }

        public bool Net35Installed { get; set; }
        public string Net35Version { get; set; }
        public bool Net4Installed { get; set; }
        public string Net4Product { get; set; }
        public string Net4Version { get; set; }
        public int? Net4Release { get; set; }
        public FrameworkFamily? Net4Family { get; set; }
        public bool DotNetReadFailed { get; set; }
        public List<string> ModernDotNet { get; set; }
        public List<WebFileHit> WebFiles { get; set; }
        public bool RebootPending { get; set; }
        public List<string> Warnings { get; set; }
        public List<LineResult> Lines { get; set; }
        public RequirementSet Requirements { get; set; }
        public Assessment Assessment { get; set; }
        public CompromiseResult Compromise { get; set; }
        public string ReportText { get; set; }

        public InspectionResult()
        {
            ModernDotNet = new List<string>();
            WebFiles = new List<WebFileHit>();
            Warnings = new List<string>();
            Lines = new List<LineResult>();
            Architecture = "x86";
        }
    }
}
