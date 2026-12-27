using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BiliBili.UWP.Helper
{
    internal static class ClientData8
    {
        internal static string CacheLabel(int qn, int mode, uint height = 0)
        {
            var value = qn > 0 ? Quality(qn, null, mode) : height > 0 ? height + "P" : "";
            return value + "（已缓存）";
        }
        internal static string Quality(int qn, string original, int mode)
        {
            switch (qn)
            {
                case 6: return "240P";
                case 16: return "360P";
                case 32: return "480P";
                case 64: return "720P";
                case 74: return "720P60";
                case 80: return "1080P";
                case 112:
                case 116: return mode == 1 ? "1080P+" : "1080P60";
                case 120: return "4K";
                case 125: return "HDR";
                case 126: return "杜比视界";
                case 127: return "8K";
                default: return original ?? "清晰度 " + qn;
            }
        }

        // Prefer current sender data. The platform may omit or mask the name.
        internal static string SenderName(JToken row, string fallback = null)
        {
            var obj = row as JObject;
            foreach (var path in new[] { "user.base.name", "uinfo.base.name", "user_info.uname", "nickname", "uname", "username" })
            {
                var field = obj?.SelectToken(path);
                if (field?.Type == JTokenType.String && !string.IsNullOrWhiteSpace((string)field))
                    return ((string)field).Trim() + "：";
            }
            return (string.IsNullOrWhiteSpace(fallback) ? "观众" : fallback.Trim()) + "：";
        }

        // Older season downloads often have is_dash=false even when both files are present.
        internal static string[] MediaNames(IEnumerable<string> found, string[] expected)
        {
            var names = new HashSet<string>(found, StringComparer.OrdinalIgnoreCase);
            if (expected != null && expected.Length > 0)
            {
                if (!expected.All(names.Contains)) return new string[0];
                names.IntersectWith(expected);
            }
            if (names.Contains("video.m4s") && names.Contains("audio.m4s"))
                return new[] { "video.m4s", "audio.m4s" };
            return names.Where(x => x.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) ||
                x.EndsWith(".flv", StringComparison.OrdinalIgnoreCase)).OrderBy(x => x).ToArray();
        }

        // Live packets contain either one picture or a dictionary of inline emotes.
        internal static Dictionary<string,string> Emotes(JToken meta, string text)
        {
            var result = new Dictionary<string,string>();
            if (string.IsNullOrEmpty(text) || meta == null) return result;
            Action<string,JToken> add = (key, item) =>
            {
                if (!(item is JObject obj) || string.IsNullOrEmpty(key) || !text.Contains(key) || result.Count >= 24) return;
                string url = ClientData7.ImageUrl((string)obj["url"] ?? (string)obj["emoticon_url"]);
                if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https" &&
                    (uri.Host.EndsWith(".hdslb.com", StringComparison.OrdinalIgnoreCase) ||
                     uri.Host.EndsWith(".biliimg.com", StringComparison.OrdinalIgnoreCase))) result[key] = url;
            };
            try
            {
                var fields = meta as JArray;
                if (fields != null && fields.Count > 13) add(text, fields[13]);
                var body = fields != null && fields.Count > 15 ? fields[15] as JObject : meta as JObject;
                if (body != null)
                {
                    add(text, body["emoticon"] ?? body["emoticon_info"]);
                    var extra = body["extra"];
                    var parsed = extra as JObject ?? body;
                    if (extra?.Type == JTokenType.String && extra.ToString().Length <= 65536)
                        parsed = JObject.Parse((string)extra);
                    if (parsed["emots"] is JObject emots)
                        foreach (var item in emots.Properties()) add(item.Name, item.Value);
                }
            }
            catch (Exception) { /* optional metadata, always retain text */ }
            return result;
        }
    }
}
