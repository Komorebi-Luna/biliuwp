using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BiliBili.UWP.Helper
{
    internal static class ClientData8
    {
        internal static string ActivityStatus(long now, long start, long end)
        {
            if (start > now) return "未开始";
            if (end > 0 && end <= now) return "已结束";
            return start > 0 || end > 0 ? "进行中" : "";
        }

        internal static JArray ArticleBlocks(string html)
        {
            const string marker = "window.__INITIAL_STATE__=";
            int start = html.IndexOf(marker, StringComparison.Ordinal);
            if (start < 0) return null;
            var parts = new JArray();
            using (var reader = new Newtonsoft.Json.JsonTextReader(new System.IO.StringReader(html.Substring(start + marker.Length))))
            {
                var detail = JObject.Load(reader)["detail"] as JObject;
                if (detail == null) return null;
                var title = (string)detail.SelectToken("basic.title");
                if (!string.IsNullOrWhiteSpace(title)) parts.Add(new JObject { ["title"] = title });
                int headers = parts.Count;
                foreach (var module in (detail["modules"] as JArray ?? new JArray()).OfType<JObject>())
                {
                    var content = module["module_content"] as JObject;
                    if (!(content?["paragraphs"] is JArray paragraphs)) continue;
                    foreach (var para in paragraphs.OfType<JObject>())
                    {
                        var nodes = (para["text"] as JObject ?? para["heading"] as JObject)?["nodes"] as JArray;
                        if (nodes != null)
                        {
                            var text = string.Concat(nodes.OfType<JObject>().Select(n =>
                                (string)(n["word"] as JObject)?["words"] ?? (string)(n["rich"] as JObject)?["text"] ?? (string)n["text"]));
                            if (!string.IsNullOrWhiteSpace(text)) parts.Add(new JObject { ["text"] = text });
                        }
                        var pics = (para["pic"] as JObject)?["pics"] as JArray;
                        if (pics == null) continue;
                        foreach (var pic in pics.OfType<JObject>())
                        {
                            var url = ClientData7.ImageUrl((string)pic["url"]);
                            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https"
                                && uri.Host.EndsWith(".hdslb.com", StringComparison.OrdinalIgnoreCase))
                                parts.Add(new JObject { ["image"] = url });
                        }
                    }
                }
                return parts.Count > headers ? parts : null;
            }
        }

        internal static string RankFace(JObject row)
        {
            var user = row["userInfo"] as JObject ?? row["user_info"] as JObject;
            var face = new[] { (string)row["face"], (string)row["uface"], (string)(user?["base"] as JObject)?["face"], (string)user?["face"] }
                .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
            return face == null ? "ms-appx:///Assets/avatar/NoAvatar.png" : ClientData7.ImageUrl(face);
        }

        internal static string PaidMessage(JObject data)
        {
            var message = (string)data?["message"];
            if (string.IsNullOrWhiteSpace(message)) return null;
            var price = (string)data["price"];
            return "【醒目留言" + (string.IsNullOrWhiteSpace(price) ? "" : " ¥" + price) + "】" + message;
        }

        // Each codec has its own CDN suffix and actual quality. Never combine lines across codecs.
        internal static int LiveLines(JObject play, int requested, List<string> lines, Dictionary<int, string> offered)
        {
            if (play == null) return 0;
            var tracks = play.SelectTokens("stream[*].format[*].codec[*]").OfType<JObject>()
                .Select(c => new { codec = c, qn = (int?)c["current_qn"] ?? (int?)c["qn"] ?? 0 })
                .Where(t => t.qn > 0)
                .OrderByDescending(t => t.qn == requested).ThenByDescending(t => t.qn)
                .ThenByDescending(t => (string)t.codec["codec_name"] == "avc");
            foreach (var track in tracks)
            {
                var path = (string)track.codec["base_url"];
                if (string.IsNullOrWhiteSpace(path)) continue;
                var urls = track.codec["url_info"];
                foreach (var info in (urls as JArray ?? new JArray(urls ?? new JObject())).OfType<JObject>())
                {
                    var host = (string)info["host"];
                    var url = host + path + (string)info["extra"];
                    if (!string.IsNullOrWhiteSpace(host) && Uri.TryCreate(url, UriKind.Absolute, out var uri)
                        && (uri.Scheme == "https" || uri.Scheme == "http") && !lines.Contains(url)) lines.Add(url);
                }
                if (lines.Count == 0) continue;
                var allowed = (track.codec["accept_qn"] as JArray ?? new JArray()).Values<int>().Concat(new[] { track.qn });
                foreach (var qn in allowed.Where(x => x > 0).Distinct())
                {
                    var description = (play["g_qn_desc"] as JArray)?.OfType<JObject>().FirstOrDefault(d => (int?)d["qn"] == qn);
                    var label = (string)description?["desc"];
                    offered[qn] = !string.IsNullOrWhiteSpace(label) ? label :
                        qn == 10000 ? "原画" : qn == 400 ? "蓝光" : qn == 250 ? "超清" : qn == 150 ? "高清" : qn == 80 ? "流畅" : "清晰度 " + qn;
                }
                return track.qn;
            }
            return 0;
        }

        internal static void NormalizeOrder(JObject item)
        {
            if (item["order"] is JObject) return;
            var label = (string)item["order"] ?? (string)item["index_show"] ?? "";
            var score = (string)item["score"];
            item["order"] = new JObject {
                ["type"] = (string)item["order_type"] == "4" && !string.IsNullOrEmpty(score) ? "score" : "follow",
                ["follow"] = label, ["score"] = score
            };
        }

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
