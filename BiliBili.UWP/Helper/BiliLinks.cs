using System;
using System.Text.RegularExpressions;

namespace BiliBili.UWP
{
    // Shared by MessageCenter and the desktop search field.
    public static class BiliLinks
    {
        public const string Home = "https://www.bilibili.com/";
        public static bool IsSite(string text)
        {
            Uri u;
            if (!Uri.TryCreate(text, UriKind.Absolute, out u) || u.Scheme != "https" ||
                u.UserInfo.Length != 0 || !u.IsDefaultPort) return false;
            string h = u.IdnHost.ToLowerInvariant();
            return h == "bilibili.com" || h.EndsWith(".bilibili.com", StringComparison.Ordinal)
                || h == "b23.tv" || h == "bili2233.cn";
        }

        public static string Resolve(string text)
        {
            string s = (text ?? "").Trim();
            if (s.Length == 0 || s.Length > 4096) return null;
            if (Regex.IsMatch(s, @"^(?:[\w-]+\.)*(?:bilibili\.com|b23\.tv|bili2233\.cn)/", RegexOptions.IgnoreCase))
                s = "https://" + s;
            if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) s = "https://" + s.Substring(7);
            if (IsSite(s)) return new Uri(s).AbsoluteUri;
            Match link = Regex.Match(s, @"https?://[^\s，。】）]+", RegexOptions.IgnoreCase);
            if (link.Success && IsSite(link.Value)) return link.Value;
            if (Regex.IsMatch(s, @"^(?:bilibili://video/)?bv[a-z0-9]{10}$", RegexOptions.IgnoreCase))
                return Home + "video/BV" + s.Substring(s.Length - 10);
            Match m = Regex.Match(s, @"^(?:bilibili://)?(video/|\?av=|av|bangumi/season/|ss|ep|live/?|article/|cv|author/|uid|music/detail/|au|music/menu/detail/|am|pgc/review/|md|following/detail/|album/)(\d{1,20})/?(?:\?.*)?$", RegexOptions.IgnoreCase);
            if (!m.Success) return null;
            string id = m.Groups[2].Value;
            switch (m.Groups[1].Value.ToLowerInvariant())
            {
                case "av": case "video/": case "?av=": return Home + "video/av" + id;
                case "ss": case "bangumi/season/": return Home + "bangumi/play/ss" + id;
                case "ep": return Home + "bangumi/play/ep" + id;
                case "live/": case "live": return "https://live.bilibili.com/" + id;
                case "article/": case "cv": return Home + "read/cv" + id;
                case "following/detail/": case "album/": return "https://t.bilibili.com/" + id;
                case "author/": case "uid": return "https://space.bilibili.com/" + id;
                case "music/detail/": case "au": return Home + "audio/au" + id;
                case "music/menu/detail/": case "am": return Home + "audio/am" + id;
                case "pgc/review/": case "md": return Home + "bangumi/media/md" + id;
                default: return null;
            }
        }

        public static string Search(string input)
        {
            string s = (input ?? "").Trim();
            if (s.Length == 0 || s.Length > 4096) return null;
            string target = Resolve(s);
            if (target != null) return target;
            if (s.Contains("://")) return null;
            return "https://search.bilibili.com/all?keyword=" + Uri.EscapeDataString(s);
        }
    }
}
