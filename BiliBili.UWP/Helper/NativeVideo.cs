using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace BiliBili.UWP.Helper
{
    // Convert current public video responses to the original XAML view-model shapes.
    internal static class NativeVideo
    {
        internal const string Agent = WebAuth.Agent;
        internal const string Origin = WebAuth.Origin;

        static HttpClient CreateClient(string url, bool withCookie = true)
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            client.DefaultRequestHeaders.Referrer = new Uri(Origin);
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", Agent);
            client.DefaultRequestHeaders.TryAddWithoutValidation("Origin", "https://www.bilibili.com");
            if (withCookie)
            {
                var cookie = WebAuth.GetCookieHeader();
                if (!string.IsNullOrEmpty(cookie))
                {
                    client.DefaultRequestHeaders.TryAddWithoutValidation("Cookie", cookie);
                }
            }
            return client;
        }

        static async Task<string> GetStringAsync(string path)
        {
            await WebAuth.EnsureBuvidAsync();
            string url = path.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? path : "https://api.bilibili.com/" + path.TrimStart('/');
            using (var client = CreateClient(url))
            {
                return await client.GetStringAsync(url).ConfigureAwait(false);
            }
        }

        internal static async Task<JObject> GetAsync(string path)
        {
            var result = JObject.Parse(await GetStringAsync(path).ConfigureAwait(false));
            if ((int?)result["code"] != 0 || !(result["data"] is JObject))
                throw new InvalidDataException("哔哩哔哩返回 " + result["code"] + "  " + (result["message"] ?? result["msg"]));
            return (JObject)result["data"];
        }

        internal static async Task<JObject> DetailAsync(string aid, string bvid)
        {
            var query = string.IsNullOrEmpty(bvid) ? "aid=" + Uri.EscapeDataString(aid) : "bvid=" + Uri.EscapeDataString(bvid);
            var data = await GetAsync("x/web-interface/view?" + query);
            if (data["aid"] == null || ((data["pages"] as JArray)?.Count ?? 0) == 0)
                throw new InvalidDataException("该视频没有可播放的分集");
            foreach (var page in data["pages"] ?? new JArray())
            {
                if (string.IsNullOrWhiteSpace((string)page["part"])) page["part"] = (string)data["title"];
            }
            return data;
        }

        internal static string Secure(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            if (value.StartsWith("//")) value = "https:" + value;
            if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) value = "https://" + value.Substring(7);
            Uri uri;
            return Uri.TryCreate(value, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps ? value : null;
        }

        static string Count(JToken count)
        {
            long n;
            if (count == null || !long.TryParse(count.ToString(), out n)) return "-";
            if (n >= 100000000) return (n / 1e8).ToString("0.#") + "亿";
            return n >= 10000 ? (n / 1e4).ToString("0.#") + "万" : n.ToString();
        }

        internal static async Task<List<JObject>> FeedAsync(bool popular, int page)
        {
            JObject data;
            if (popular)
            {
                data = await GetAsync("x/web-interface/popular?pn=" + page + "&ps=20");
            }
            else
            {
                try
                {
                    // fresh_idx 决定推荐批次，刷新时传入新的 seed 即可拿到全新内容
                    data = await GetAsync("x/web-interface/index/top/feed/rcmd?ps=20&fresh_idx=" + page + "&fresh_type=4&feed_version=V8&fresh_idx_1h=" + page + "&fetch_row=1&homepage_ver=1&y_num=5&brush=" + page);
                }
                catch (Exception)
                {
                    return await FeedAsync(true, page);
                }
            }
            var list = new List<JObject>();
            var ids = new HashSet<string>();
            foreach (var card in data[popular ? "list" : "item"] ?? new JArray())
            {
                if (!popular && (string)card["goto"] != "av") continue;
                string aid = (string)(card["aid"] ?? card["id"]);
                long number;
                if (!long.TryParse(aid, out number) || number <= 0 || !ids.Add(aid)) continue;
                string owner = (string)card["owner"]?["name"] ?? "";
                string views = Count(card["stat"]?["view"]);
                string danmaku = Count(card["stat"]?["danmaku"]);
                int seconds = (int?)card["duration"] ?? 0;
                string duration = seconds >= 3600 ? TimeSpan.FromSeconds(seconds).ToString(@"h\:mm\:ss") : TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss");
                string cover = Secure((string)(card["pic"] ?? (string)card["cover"]));
                string title = (string)(card["title"] ?? "");
                var item = new JObject
                {
                    ["param"] = aid, ["idx"] = aid, ["card_goto"] = "av", ["uri"] = "bilibili://video/" + aid,
                    ["cover"] = cover, ["title"] = title,
                    ["cover_right_text"] = duration, ["cover_right_text_1"] = duration,
                    ["cover_left_icon_1"] = 1, ["cover_left_text_1"] = views,
                    ["cover_left_icon_2"] = 3, ["cover_left_text_2"] = danmaku,
                    ["right_desc_1"] = owner, ["right_desc_2"] = views + " 播放 · " + danmaku + " 弹幕",
                    ["desc_button"] = new JObject { ["text"] = owner },
                    ["args"] = new JObject { ["up_name"] = owner, ["up_id"] = (string)card["owner"]?["mid"], ["aid"] = number }
                };
                if ((string)card["bvid"] != null) item["bvid"] = (string)card["bvid"];
                list.Add(item);
            }
            if (list.Count == 0 && !popular && page < 10000) return await FeedAsync(true, page);
            return list;
        }

        /// <summary>Normal video playurl. Always asks for all qualities (fnval=4048) and sends login cookies.</summary>
        internal static async Task<JObject> PlayAsync(string aid, string cid, int qn, bool dash)
        {
            int requestQn = qn <= 0 ? 127 : qn;
            string path = "x/player/playurl?avid=" + Uri.EscapeDataString(aid) + "&cid=" + Uri.EscapeDataString(cid)
                + "&qn=" + requestQn + "&fnver=0&fnval=" + (dash ? 4048 : 1) + "&fourk=1&otype=json";
            return await GetAsync(path);
        }

        /// <summary>Bangumi / movie playurl (PGC). Returns the "result" object.</summary>
        internal static async Task<JObject> PlayAnimeAsync(string epId, string aid, string cid, int qn, int seasonType, bool dash)
        {
            int requestQn = qn <= 0 ? 127 : qn;
            var query = new List<string>();
            if (!string.IsNullOrEmpty(aid)) query.Add("avid=" + Uri.EscapeDataString(aid));
            if (!string.IsNullOrEmpty(epId)) query.Add("ep_id=" + Uri.EscapeDataString(epId));
            query.Add("cid=" + Uri.EscapeDataString(cid));
            query.Add("qn=" + requestQn);
            query.Add("fnver=0");
            query.Add("fnval=" + (dash ? 4048 : 1));
            query.Add("fourk=1");
            query.Add("otype=json");
            query.Add("module=bangumi");
            if (seasonType > 0) query.Add("season_type=" + seasonType);
            string args = string.Join("&", query);
            JObject result = null;
            if (dash && !string.IsNullOrEmpty(epId))
            {
                try
                {
                    result = JObject.Parse(await GetStringAsync("pgc/player/web/v2/playurl?" + args).ConfigureAwait(false));
                    if ((int?)result["code"] == 0 && result["result"]?["video_info"] is JObject info)
                        return info;
                }
                catch (HttpRequestException) { /* Older official API below. */ }
            }
            if (result == null || (int?)result["code"] == 0 || (int?)result["code"] == -404)
                result = JObject.Parse(await GetStringAsync("pgc/player/web/playurl?" + args).ConfigureAwait(false));
            if ((int?)result["code"] != 0)
                throw new InvalidDataException("哔哩哔哩返回 " + result["code"] + "  " + (result["message"] ?? result["msg"]));
            var data = result["result"] as JObject ?? result["data"] as JObject;
            if (data == null) throw new InvalidDataException("未获取到番剧播放地址");
            return data;
        }

        internal static async Task<JArray> TagsAsync(string bvid, string aid)
        {
            try
            {
                string q = !string.IsNullOrEmpty(bvid) ? "bvid=" + Uri.EscapeDataString(bvid) : "aid=" + Uri.EscapeDataString(aid ?? "");
                var obj = JObject.Parse(await GetStringAsync("x/tag/archive/tags?" + q).ConfigureAwait(false));
                if ((int?)obj["code"] == 0 && obj["data"] is JArray tags)
                {
                    var list = new JArray();
                    foreach (var t in tags.OfType<JObject>())
                    {
                        string name = (string)t["tag_name"];
                        if (string.IsNullOrEmpty(name)) continue;
                        list.Add(new JObject { ["tag_id"] = ((string)t["tag_id"]) ?? "", ["tag_name"] = name });
                    }
                    if (list.Count > 0) return list;
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取视频标签失败", LogType.ERROR, ex);
            }
            return new JArray();
        }

        internal static async Task<JArray> RelatedAsync(string aid)
        {
            var json = await GetStringAsync("x/web-interface/archive/related?aid=" + Uri.EscapeDataString(aid));
            return JObject.Parse(json)["data"] as JArray ?? new JArray();
        }

        // Keep each signed URL intact. Some networks stall on peer CDN connections.
        internal static List<string> Sources(JToken item)
        {
            var urls = new List<string> { (string)(item["baseUrl"] ?? item["base_url"] ?? item["url"]) };
            var backups = (item["backupUrl"] ?? item["backup_url"]) as JArray;
            if (backups != null) urls.AddRange(backups.Values<string>());
            return urls.Select(Secure).Where(u => u != null).Distinct()
                .OrderBy(u => new Uri(u).Host.EndsWith(".mcdn.bilivideo.cn", StringComparison.OrdinalIgnoreCase))
                .ThenBy(u => !new Uri(u).IsDefaultPort).ToList();
        }

        static IEnumerable<JObject> Tracks(JObject data, string type)
        {
            foreach (var track in (data["dash"]?[type] as JArray ?? new JArray()).OfType<JObject>())
            {
                string url = Sources(track).FirstOrDefault();
                if (url == null) continue;
                track["sources"] = new JArray(Sources(track));
                track["baseUrl"] = url;
                track["mimeType"] = (string)(track["mimeType"] ?? track["mime_type"]) ?? type + "/mp4";
                var ranges = (track["SegmentBase"] ?? track["segment_base"]) as JObject;
                if (ranges != null)
                    track["SegmentBase"] = new JObject {
                        ["Initialization"] = (string)(ranges["Initialization"] ?? ranges["initialization"]),
                        ["indexRange"] = (string)(ranges["indexRange"] ?? ranges["index_range"])
                    };
                yield return track;
            }
        }

        internal static JObject Video(JObject data, int qn, bool hevc)
        {
            var all = Tracks(data, "video")
                .Where(t => (int?)t["codecid"] == 7 || (hevc && (int?)t["codecid"] == 12))
                .ToList();
            if (all.Count == 0 && hevc)
            {
                all = Tracks(data, "video").Where(t => (int?)t["codecid"] == 7).ToList();
            }
            if (all.Count == 0) return null;
            int want = qn <= 0 ? 127 : qn;
            // Compare quality first. Prefer AVC for equivalent tracks on older machines.
            var best = all.Where(t => (int)t["id"] <= want)
                .OrderByDescending(t => (int)t["id"]).ThenBy(t => (int)t["codecid"]).FirstOrDefault();
            if (best == null) best = all.OrderBy(t => (int)t["id"]).ThenBy(t => (int)t["codecid"]).First();
            return best;
        }

        internal static JObject Audio(JObject data)
        {
            return Tracks(data, "audio").Where(t => (string)t["mimeType"] == "audio/mp4"
                && ((string)t["codecs"] ?? "").StartsWith("mp4a", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(t => (long?)t["bandwidth"] ?? 0).FirstOrDefault();
        }
    }
}
