using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace NemesIISChecker
{
    internal static class PatchCatalog
    {
        // December 8, 2026 .NET Framework cumulative update:
        // https://learn.microsoft.com/en-us/dotnet/framework/release-notes/2026/12-08-december-cumulative-update
        // Windows 11 26H2's fixed 4.8.1 build is 4.8.10011.0 (KB5137299).
        // The build immediately before that update is 4.8.10009.0, so the
        // generic 4.8.9366.0 threshold would treat an unpatched 26H2 system as fixed.
        private static readonly Version Ver481_26H2 = new Version(4, 8, 10011, 0);
        private static readonly Version Ver481 = new Version(4, 8, 9366, 0);
        private static readonly Version Ver48 = new Version(4, 8, 4813, 0);
        private static readonly Version Ver462 = new Version(4, 7, 4152, 0);
        private static readonly Version Ver35New = new Version(2, 0, 50727, 9192);
        private static readonly Version Ver35_1809 = new Version(2, 0, 50727, 9077);
        private static readonly Version Ver35_1607 = new Version(2, 0, 50727, 8990);

        public static OsProfile Match(int build, string displayVersion, bool isServer)
        {
            if (isServer)
            {
                if (build == 26100) return Profile(OsKind.Server2025, "Windows Server 2025");
                if (build == 20348) return Profile(OsKind.Server2022, "Windows Server 2022");
                if (build == 17763) return Profile(OsKind.Server2019, "Windows Server 2019");
                if (build == 14393) return Profile(OsKind.Server2016, "Windows Server 2016");
                return null;
            }

            if (Same(displayVersion, "26H2") || build == 26300) return Profile(OsKind.Win11_26H2, "Windows 11 26H2");
            if (Same(displayVersion, "26H1") || build == 28000) return Profile(OsKind.Win11_26H1, "Windows 11 26H1");
            if (Same(displayVersion, "25H2") || build == 26200) return Profile(OsKind.Win11_25H2, "Windows 11 25H2");
            if (Same(displayVersion, "24H2") || build == 26100) return Profile(OsKind.Win11_24H2, "Windows 11 24H2");
            if (build == 19045 || (Same(displayVersion, "22H2") && build > 0 && build < 22000)) return Profile(OsKind.Win10_22H2, "Windows 10 22H2");
            if (build == 19044 || (Same(displayVersion, "21H2") && build >= 19000 && build < 22000)) return Profile(OsKind.Win10_21H2, "Windows 10 21H2");
            if (build == 17763) return Profile(OsKind.Win10_1809, "Windows 10 1809");
            if (build == 14393) return Profile(OsKind.Win10_1607, "Windows 10 1607");
            return null;
        }

        public static string UnknownOsName(int build, string displayVersion, bool isServer)
        {
            if (isServer)
            {
                if (build == 7600 || build == 7601) return "Windows Server 2008 R2";
                if (build == 9200) return "Windows Server 2012";
                if (build == 9600) return "Windows Server 2012 R2";
                if (!string.IsNullOrWhiteSpace(displayVersion)) return "Windows Server " + displayVersion.Trim();
                return "Windows Server";
            }

            if (build >= 22000)
            {
                if (build == 22631 || Same(displayVersion, "23H2")) return "Windows 11 23H2";
                if (build == 22621 || (Same(displayVersion, "22H2") && build >= 22000)) return "Windows 11 22H2";
                if (build == 22000) return "Windows 11 21H2";
                if (!string.IsNullOrWhiteSpace(displayVersion)) return "Windows 11 " + displayVersion.Trim();
                return "Windows 11";
            }

            if (build == 7600 || build == 7601) return "Windows 7";
            if (build == 9200) return "Windows 8";
            if (build == 9600) return "Windows 8.1";
            if (build >= 10240)
            {
                if (!string.IsNullOrWhiteSpace(displayVersion)) return "Windows 10 " + displayVersion.Trim();
                return "Windows 10";
            }

            return "Windows";
        }

        public static string BuildOsDisplayName(bool isServer, int build, string productName, string displayVersion, string editionId)
        {
            if (isServer)
            {
                var profile = Match(build, displayVersion, true);
                if (profile != null) return profile.Name;
                if (!string.IsNullOrWhiteSpace(productName)) return productName.Trim();
                return UnknownOsName(build, displayVersion, true);
            }

            if (build >= 22000)
            {
                var edition = L.Edition(editionId);
                var version = string.IsNullOrWhiteSpace(displayVersion) ? "" : " " + displayVersion.Trim();
                var editionText = string.IsNullOrEmpty(edition) ? "" : " " + edition;
                return ("Windows 11" + editionText + version).Trim();
            }

            if (!string.IsNullOrWhiteSpace(productName))
            {
                var name = productName.Trim();
                if (!string.IsNullOrWhiteSpace(displayVersion) && name.IndexOf(displayVersion.Trim(), StringComparison.OrdinalIgnoreCase) < 0)
                    name += " " + displayVersion.Trim();
                return name;
            }

            return UnknownOsName(build, displayVersion, false);
        }

        public static RequirementSet Required(OsKind kind, bool has35, FrameworkFamily? net4)
        {
            var set = new RequirementSet();
            switch (kind)
            {
                case OsKind.Win11_26H2:
                    Add481(set, has35, net4, "KB5137299", Ver481_26H2, Ver35New);
                    break;
                case OsKind.Win11_26H1:
                    Add481Only(set, net4, "KB5137297", Ver481);
                    if (has35) Add(set, FrameworkFamily.Net35, "KB5138063", Ver35New);
                    break;
                case OsKind.Win11_25H2:
                case OsKind.Win11_24H2:
                case OsKind.Server2025:
                    Add481(set, has35, net4, "KB5137282", Ver481, Ver35New);
                    break;
                case OsKind.Server2022:
                    AddDual48(set, has35, net4, "KB5137284", Ver481, "KB5137287", Ver48, Ver35New);
                    break;
                case OsKind.Win10_22H2:
                case OsKind.Win10_21H2:
                    AddDual48(set, has35, net4, "KB5137285", Ver481, "KB5137288", Ver48, Ver35New);
                    break;
                case OsKind.Win10_1809:
                case OsKind.Server2019:
                    Add2019(set, has35, net4);
                    break;
                case OsKind.Win10_1607:
                case OsKind.Server2016:
                    Add2016(set, has35, net4);
                    break;
            }
            return set;
        }

        public static void ClassifyRelease(int release, out string product, out FrameworkFamily? family)
        {
            if (release >= 533320) { product = "4.8.1"; family = FrameworkFamily.Net481; return; }
            if (release >= 528040) { product = "4.8"; family = FrameworkFamily.Net48; return; }
            if (release >= 461808) { product = "4.7.2"; family = FrameworkFamily.Net462; return; }
            if (release >= 461308) { product = "4.7.1"; family = FrameworkFamily.Net462; return; }
            if (release >= 460798) { product = "4.7"; family = FrameworkFamily.Net462; return; }
            if (release >= 394802) { product = "4.6.2"; family = FrameworkFamily.Net462; return; }
            if (release >= 394254) { product = "4.6.1"; family = null; return; }
            if (release >= 393295) { product = "4.6"; family = null; return; }
            if (release >= 379893) { product = "4.5.2"; family = null; return; }
            if (release >= 378675) { product = "4.5.1"; family = null; return; }
            if (release >= 378389) { product = "4.5"; family = null; return; }
            product = "4.x";
            family = null;
        }

        public static FrameworkFamily? FamilyOfWeb(Version version)
        {
            if (version == null) return null;
            if (version.Major == 2) return FrameworkFamily.Net35;
            if (version.Major == 4 && version.Minor == 8 && version.Build >= 9000) return FrameworkFamily.Net481;
            if (version.Major == 4 && version.Minor == 8) return FrameworkFamily.Net48;
            if (version.Major == 4 && version.Minor >= 6 && version.Minor < 8) return FrameworkFamily.Net462;
            return null;
        }

        public static Version Lowest(IEnumerable<Version> versions)
        {
            Version best = null;
            if (versions == null) return null;
            foreach (var version in versions)
            {
                if (version == null) continue;
                if (best == null || version.CompareTo(best) < 0) best = version;
            }
            return best;
        }

        public static bool IsLinePatched(Version fixedVersion, IList<Version> belonging, bool anyOtherV4, bool kbFound, bool isNet35)
        {
            return IsLinePatched(fixedVersion, belonging, anyOtherV4, kbFound, isNet35, false);
        }

        public static bool IsLinePatched(Version fixedVersion, IList<Version> belonging, bool anyOtherV4, bool kbFound, bool isNet35, bool filesDecide)
        {
            var lowest = Lowest(belonging);
            if (lowest != null) return lowest.CompareTo(fixedVersion) >= 0;
            if (filesDecide) return false;
            if (!isNet35 && anyOtherV4) return false;
            return kbFound;
        }

        public static List<PatchRef> CollectOffers(RequirementSet set)
        {
            var offers = new List<PatchRef>();
            var seen = new List<string>();
            if (set == null) return offers;
            foreach (var update in set.Updates)
            {
                foreach (var patch in update.Related)
                    AddOffer(offers, seen, patch);
            }
            foreach (var kb in set.CandidateKbs)
                AddOffer(offers, seen, new PatchRef { Kb = kb, Role = PatchRole.Maybe });
            return offers;
        }

        public static string OfferText(PatchRef offer)
        {
            if (offer == null) return "";
            if (offer.Role == PatchRole.Replaces) return L.Format("PatchReplaces", offer.OtherKb);
            if (offer.Role == PatchRole.ReplacedBy) return L.Format("PatchReplaced", offer.OtherKb);
            if (offer.Role == PatchRole.Maybe) return L.Get("PatchMaybe");
            return L.Family(offer.Family);
        }

        public static string CatalogUrl(string kb)
        {
            if (string.IsNullOrEmpty(kb) || !Regex.IsMatch(kb, "^KB[0-9]{6,8}$"))
                throw new InvalidOperationException("invalid kb");
            return "https://www.catalog.update.microsoft.com/Search.aspx?q=" + kb;
        }

        public static string SupportUrl(string kb)
        {
            if (string.IsNullOrEmpty(kb) || !Regex.IsMatch(kb, "^KB[0-9]{6,8}$"))
                throw new InvalidOperationException("invalid kb");
            return "https://support.microsoft.com/help/" + kb.Substring(2);
        }

        public static string UpdateCommand(int build)
        {
            if (build >= 10240) return "ms-settings:windowsupdate";
            if (build >= 9200) return "control";
            return "wuapp";
        }

        private static void Add481(RequirementSet set, bool has35, FrameworkFamily? net4, string kb, Version web481, Version web35)
        {
            Add481Only(set, net4, kb, web481);
            if (has35) Add(set, FrameworkFamily.Net35, kb, web35);
        }

        private static void Add481Only(RequirementSet set, FrameworkFamily? net4, string kb, Version web481)
        {
            if (net4 == FrameworkFamily.Net481) Add(set, FrameworkFamily.Net481, kb, web481);
            else if (net4 != null) set.Uncovered = true;
        }

        private static void AddDual48(RequirementSet set, bool has35, FrameworkFamily? net4, string kb481, Version web481, string kb48, Version web48, Version web35)
        {
            if (net4 == FrameworkFamily.Net481)
            {
                Add(set, FrameworkFamily.Net481, kb481, web481);
                if (has35) Add(set, FrameworkFamily.Net35, kb481, web35);
            }
            else if (net4 == FrameworkFamily.Net48)
            {
                Add(set, FrameworkFamily.Net48, kb48, web48);
                if (has35) Add(set, FrameworkFamily.Net35, kb48, web35);
            }
            else if (net4 == null && has35)
            {
                set.Ambiguous = true;
                AddCandidate(set, kb481);
                AddCandidate(set, kb48);
            }
            else if (net4 != null)
            {
                set.Uncovered = true;
            }
        }

        private static void Add2019(RequirementSet set, bool has35, FrameworkFamily? net4)
        {
            if (net4 == FrameworkFamily.Net48)
            {
                Add(set, FrameworkFamily.Net48, "KB5137289", Ver48);
                if (has35) Add(set, FrameworkFamily.Net35, "KB5137289", Ver35_1809);
            }
            else if (net4 == FrameworkFamily.Net462)
            {
                Add(set, FrameworkFamily.Net462, "KB5137290", Ver462);
                if (has35) Add(set, FrameworkFamily.Net35, "KB5137290", Ver35_1809);
            }
            else if (net4 == null && has35)
            {
                set.Ambiguous = true;
                AddCandidate(set, "KB5137289");
                AddCandidate(set, "KB5137290");
            }
            else if (net4 != null)
            {
                set.Uncovered = true;
            }
        }

        private static void Add2016(RequirementSet set, bool has35, FrameworkFamily? net4)
        {
            if (net4 == FrameworkFamily.Net48) Add(set, FrameworkFamily.Net48, "KB5137295", Ver48);
            else if (net4 == FrameworkFamily.Net462) AddSuperseded(set, FrameworkFamily.Net462, Ver462);
            else if (net4 != null) set.Uncovered = true;
            if (has35) AddSuperseded(set, FrameworkFamily.Net35, Ver35_1607);
        }

        private static void AddSuperseded(RequirementSet set, FrameworkFamily family, Version fixedVersion)
        {
            var update = Add(set, family, "KB5143581", fixedVersion);
            update.FilesDecide = true;
            update.EvidenceKbs.Clear();
            update.EvidenceKbs.Add("KB5143581");
            update.EvidenceKbs.Add("KB5134786");
            update.Related.Clear();
            update.Related.Add(new PatchRef { Kb = "KB5143581", Role = PatchRole.Replaces, OtherKb = "KB5134786", Family = family });
            update.Related.Add(new PatchRef { Kb = "KB5134786", Role = PatchRole.ReplacedBy, OtherKb = "KB5143581", Family = family });
        }

        private static RequiredUpdate Add(RequirementSet set, FrameworkFamily family, string kb, Version fixedVersion)
        {
            var update = new RequiredUpdate { Family = family, Kb = kb, FixedVersion = fixedVersion };
            update.EvidenceKbs.Add(kb);
            update.Related.Add(new PatchRef { Kb = kb, Role = PatchRole.Family, Family = family });
            set.Updates.Add(update);
            return update;
        }

        private static void AddOffer(List<PatchRef> offers, List<string> seen, PatchRef patch)
        {
            if (patch == null || string.IsNullOrEmpty(patch.Kb)) return;
            foreach (var kb in seen)
            {
                if (string.Equals(kb, patch.Kb, StringComparison.OrdinalIgnoreCase)) return;
            }
            seen.Add(patch.Kb);
            offers.Add(patch);
        }

        private static void AddCandidate(RequirementSet set, string kb)
        {
            if (!set.CandidateKbs.Contains(kb)) set.CandidateKbs.Add(kb);
        }

        private static OsProfile Profile(OsKind kind, string name)
        {
            return new OsProfile { Kind = kind, Name = name };
        }

        private static bool Same(string value, string expected)
        {
            return string.Equals(value == null ? "" : value.Trim(), expected, StringComparison.OrdinalIgnoreCase);
        }
    }
}
