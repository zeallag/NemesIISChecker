using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;

namespace NemesIISChecker
{
    internal sealed class ReleaseInfo
    {
        public string Tag { get; set; }
        public Version Version { get; set; }
        public string PageUrl { get; set; }
        public string DownloadUrl { get; set; }
        public string FileName { get; set; }
    }

    internal static class ReleaseCheck
    {
        internal const string LatestApi = "https://api.github.com/repos/zeallag/NemesIISChecker/releases/latest";

        internal static Version Current
        {
            get { return Normalize(Assembly.GetExecutingAssembly().GetName().Version); }
        }

        internal static Version Normalize(Version version)
        {
            if (version == null) return null;
            return new Version(
                version.Major < 0 ? 0 : version.Major,
                version.Minor < 0 ? 0 : version.Minor,
                version.Build < 0 ? 0 : version.Build,
                version.Revision < 0 ? 0 : version.Revision);
        }

        internal static Version ParseTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag)) return null;
            var text = tag.Trim();
            if (text[0] == 'v' || text[0] == 'V') text = text.Substring(1);
            var cut = text.IndexOfAny(new[] { '-', '+' });
            if (cut == 0) return null;
            if (cut > 0) text = text.Substring(0, cut);
            Version parsed;
            if (!Version.TryParse(text, out parsed)) return null;
            return Normalize(parsed);
        }

        internal static bool IsNewer(Version latest, Version current)
        {
            if (latest == null || current == null) return false;
            return latest.CompareTo(current) > 0;
        }

        internal static ReleaseInfo Parse(string json)
        {
            var info = new ReleaseInfo();
            if (string.IsNullOrEmpty(json)) return info;
            info.Tag = FirstString(json, "tag_name");
            info.Version = ParseTag(info.Tag);
            info.PageUrl = FirstString(json, "html_url");
            info.DownloadUrl = PreferZip(AllStrings(json, "browser_download_url"));
            info.FileName = FileNameOf(info.DownloadUrl);
            return info;
        }

        internal static ReleaseInfo Fetch()
        {
            EnsureTls();
            var request = (HttpWebRequest)WebRequest.Create(LatestApi);
            request.UserAgent = "NemesIISChecker";
            request.Accept = "application/vnd.github+json";
            request.Timeout = 15000;
            request.ReadWriteTimeout = 15000;
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var stream = response.GetResponseStream())
            using (var reader = new StreamReader(stream))
                return Parse(reader.ReadToEnd());
        }

        internal static void Download(string url, string path)
        {
            EnsureTls();
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "NemesIISChecker";
            request.AllowAutoRedirect = true;
            request.Timeout = 60000;
            request.ReadWriteTimeout = 60000;
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var input = response.GetResponseStream())
            using (var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                if (input == null) throw new WebException("empty response");
                input.CopyTo(output);
            }
        }

        internal static string FileNameOf(string url)
        {
            if (string.IsNullOrEmpty(url)) return "NemesIISChecker.zip";
            var path = url;
            var query = path.IndexOf('?');
            if (query >= 0) path = path.Substring(0, query);
            var slash = path.LastIndexOf('/');
            var name = slash >= 0 && slash < path.Length - 1 ? path.Substring(slash + 1) : "";
            if (string.IsNullOrEmpty(name)) return "NemesIISChecker.zip";
            try { name = Uri.UnescapeDataString(name); }
            catch (UriFormatException) { }
            foreach (var bad in Path.GetInvalidFileNameChars())
                name = name.Replace(bad.ToString(), "_");
            return string.IsNullOrEmpty(name) ? "NemesIISChecker.zip" : name;
        }

        private static bool IsZip(string url)
        {
            var path = url;
            var query = path.IndexOf('?');
            if (query >= 0) path = path.Substring(0, query);
            return path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
        }

        private static string PreferZip(List<string> urls)
        {
            string first = null;
            foreach (var url in urls)
            {
                if (string.IsNullOrEmpty(url)) continue;
                if (first == null) first = url;
                if (IsZip(url)) return url;
            }
            return first;
        }

        private static string FirstString(string json, string name)
        {
            var all = AllStrings(json, name);
            return all.Count == 0 ? null : all[0];
        }

        private static List<string> AllStrings(string json, string name)
        {
            var list = new List<string>();
            var pattern = "\"" + Regex.Escape(name) + "\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"";
            foreach (Match match in Regex.Matches(json, pattern))
                list.Add(Unescape(match.Groups[1].Value));
            return list;
        }

        private static string Unescape(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return value.Replace("\\/", "/").Replace("\\\"", "\"").Replace("\\\\", "\\");
        }

        private static void EnsureTls()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch (NotSupportedException)
            {
            }
        }
    }
}
