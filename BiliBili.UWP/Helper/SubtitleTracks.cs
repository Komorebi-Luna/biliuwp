using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace BiliBili.UWP.Helper
{
    internal static class SubtitleTracks
    {
        internal static string Language(string code)
        {
            var s = (code ?? "").Trim().ToLowerInvariant().Replace('_', '-');
            if (s.StartsWith("ai-")) s = s.Substring(3);
            s = s.Split('-')[0];
            switch (s)
            {
                case "cmn": case "yue": case "zho": case "chi": case "zh": return "zh";
                case "eng": return "en";
                case "jp": case "jpn": return "ja";
                case "kr": case "kor": return "ko";
                default: return (s.Length == 2 || s.Length == 3) && s.All(c => c >= 'a' && c <= 'z') ? s : "";
            }
        }

        internal static string[] Languages(string value) =>
            (value ?? "").Split(',', '，', ' ', ';', '；', '、').Select(Language)
                .Where(code => code.Length > 0).Distinct().ToArray();

        static bool Matches(JToken token, string requested) =>
            long.TryParse(requested, out var expected) && expected > 0 &&
            long.TryParse(token?.ToString(), out var actual) && expected == actual;

        internal static string Address(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            var url = raw.Trim();
            if (url.StartsWith("//")) url = "https:" + url;
            else if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) url = "https://" + url.Substring(7);
            else if (!url.Contains("://")) url = "https://" + url.TrimStart('/');
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "https" ||
                !uri.IsDefaultPort || uri.UserInfo.Length != 0 || uri.AbsolutePath.Length < 2) return null;
            var host = uri.Host.ToLowerInvariant();
            if (!new[] { "hdslb.com", "bilibili.com", "bilivideo.com", "bilivideo.cn", "biliimg.com" }
                    .Any(domain => host == domain || host.EndsWith("." + domain, StringComparison.Ordinal))) return null;
            return uri.AbsoluteUri;
        }

        internal static HasSubtitleModel Parse(JObject response, string aid, string cid)
        {
            var result = new HasSubtitleModel { subtitles = new List<HasSubtitleItemModel>() };
            var data = response?["data"] as JObject;
            if (data == null || (string)response["code"] != "0") return Error("字幕列表读取失败");
            if (!Matches(data["aid"], aid) || !Matches(data["cid"], cid))
                return Error("字幕与当前分集不符，已忽略");
            var sub = data["subtitle"] as JObject;
            var list = sub?["subtitles"] as JArray;
            if (list == null) return Error("未能获取字幕列表");
            var known = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in list.OfType<JObject>())
            {
                if (row["cid"] != null && !Matches(row["cid"], cid)) continue;
                if (row["aid"] != null && !Matches(row["aid"], aid)) continue;
                var url = Address(row["subtitle_url"]?.ToString());
                if (url == null || !known.Add(url)) continue;
                var lang = (row["lan"]?.ToString() ?? "").Trim().ToLowerInvariant();
                var label = (row["lan_doc"]?.ToString() ?? "").Trim();
                if (label.Length == 0) label = lang.Length > 0 ? lang : "未标明语言";
                bool ai = lang.StartsWith("ai-") || lang.StartsWith("ai_") ||
                    label.IndexOf("AI", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    label.Contains("自动生成") || label.Contains("机器翻译") || label.Contains("智能字幕") ||
                    (int.TryParse(row["ai_type"]?.ToString(), out var type) && type > 0);
                long.TryParse(row["id"]?.ToString(), out var id);
                result.subtitles.Add(new HasSubtitleItemModel { id = id, lan = lang, lan_doc = label,
                    subtitle_url = url, IsAuto = ai });
            }
            if (list.Count > 0 && result.subtitles.Count == 0) return Error("当前分集没有可用的字幕地址");
            result.subtitles = result.subtitles.OrderBy(t => t.IsAuto)
                .ThenBy(t => t.lan == "zh-hans" || t.lan == "zh-cn" ? 0 : IsChinese(t) ? 1 : 2).ToList();
            return result;
        }

        internal static bool IsChinese(HasSubtitleItemModel track) =>
            track.lan == "zh" || track.lan.StartsWith("zh-") || track.lan_doc.Contains("中文");

        internal static HasSubtitleModel Error(string message) =>
            new HasSubtitleModel { Error = message, subtitles = new List<HasSubtitleItemModel>() };

        internal static SubtitleModel ParseBody(JObject obj)
        {
            var entries = obj?["body"] as JArray;
            if (entries == null) return null;
            var body = new List<SubtitleItemModel>();
            foreach (var row in entries.OfType<JObject>())
            {
                var content = (row["content"]?.Type == JTokenType.String ? (string)row["content"] : null)?.Trim();
                if (string.IsNullOrEmpty(content) ||
                    !double.TryParse(row["from"]?.ToString(Formatting.None).Trim('"'), NumberStyles.Float, CultureInfo.InvariantCulture, out var from) ||
                    !double.TryParse(row["to"]?.ToString(Formatting.None).Trim('"'), NumberStyles.Float, CultureInfo.InvariantCulture, out var to) ||
                    !(from >= 0 && to > from) || double.IsInfinity(to)) continue;
                body.Add(new SubtitleItemModel { from = from, to = to, content = content });
            }
            return body.Count == 0 ? null : new SubtitleModel { body = body.OrderBy(x => x.from).ToList() };
        }
    }
}
