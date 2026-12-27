using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BiliBili.UWP.Helper
{
    internal static class ClientData8
    {
        internal static string Quality(int qn, string original, int mode)
        {
            if (mode == 2 && !string.IsNullOrWhiteSpace(original)) return original;
            bool detail = mode == 1;
            switch (qn)
            {
                case 6: return "240P";
                case 16: return "360P";
                case 32: return "480P";
                case 64: return "720P";
                case 74: return detail ? "720P · 60 帧" : "720P60";
                case 80: return "1080P";
                case 112: return detail ? "1080P · 高码率" : "1080P+";
                case 116: return detail ? "1080P · 60 帧" : "1080P60";
                case 120: return detail ? "4K · 2160P" : "4K";
                case 125: return "HDR";
                case 126: return "杜比视界";
                case 127: return detail ? "8K · 4320P" : "8K";
                default: return original ?? "清晰度 " + qn;
            }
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
