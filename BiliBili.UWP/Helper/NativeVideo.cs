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
        internal const string Agent = "BiliUWP/3.10.4 (Windows NT 10.0)";
        internal const string Origin = "https://www.bilibili.com/";
        static readonly HttpClient Client = CreateClient();
        static HttpClient CreateClient()
        {
            var client = new HttpClient { BaseAddress = new Uri("https://api.bilibili.com/"), Timeout = TimeSpan.FromSeconds(15) };
            client.DefaultRequestHeaders.Referrer = new Uri(Origin);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(Agent);
            return client;
        }

        internal static async Task<JObject> GetAsync(string path)
        {
            var result = JObject.Parse(await Client.GetStringAsync(path).ConfigureAwait(false));
            if ((int?)result["code"] != 0 || !(result["data"] is JObject))
                throw new InvalidDataException("哔哩哔哩返回 " + result["code"] + "  " + result["message"]);
            return (JObject)result["data"];
        }

        internal static async Task<JObject> DetailAsync(string aid, string bvid)
        {
            var query = string.IsNullOrEmpty(bvid) ? "aid=" + Uri.EscapeDataString(aid) : "bvid=" + Uri.EscapeDataString(bvid);
            var data = await GetAsync("x/web-interface/view?" + query);
            if (data["aid"] == null || ((data["pages"] as JArray)?.Count ?? 0) == 0)
                throw new InvalidDataException("该视频没有可播放的分集");
            foreach(var page in data["pages"] ?? new JArray())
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
            if (!long.TryParse((string)count, out n)) return "-";
            if (n >= 100000000) return (n / 1e8).ToString("0.#") + "亿";
            return n >= 10000 ? (n / 1e4).ToString("0.#") + "万" : n.ToString();
        }

        internal static async Task<List<JObject>> FeedAsync(bool popular, int page)
        {
            JObject data;
            if (popular) data = await GetAsync("x/web-interface/popular?pn=" + page + "&ps=20");
            else
            {
                try { data = await GetAsync("x/web-interface/index/top/feed/rcmd?ps=20&fresh_idx=" + page); }
                catch (Exception) { return await FeedAsync(true, page); }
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
                var item = new JObject
                {
                    ["param"] = aid, ["idx"] = aid, ["card_goto"] = "av", ["uri"] = "bilibili://video/" + aid,
                    ["cover"] = Secure((string)card["pic"]), ["title"] = (string)card["title"],
                    ["cover_right_text"] = duration, ["cover_right_text_1"] = duration,
                    ["cover_left_icon_1"] = 1, ["cover_left_text_1"] = views,
                    ["cover_left_icon_2"] = 3, ["cover_left_text_2"] = danmaku,
                    ["right_desc_1"] = owner, ["right_desc_2"] = views + " 播放 · " + danmaku + " 弹幕",
                    ["desc_button"] = new JObject { ["text"] = owner },
                    ["args"] = new JObject { ["up_name"] = owner, ["up_id"] = (string)card["owner"]?["mid"], ["aid"] = number }
                };
                list.Add(item);
            }
            if (list.Count == 0 && !popular && page == 1) return await FeedAsync(true, page);
            return list;
        }

        internal static async Task<JObject> PlayAsync(string aid, string cid, int qn, bool dash)
        {
            string path = "x/player/playurl?avid=" + Uri.EscapeDataString(aid) + "&cid=" + Uri.EscapeDataString(cid)
                + "&qn=" + (qn <= 0 ? 64 : qn) + "&fnver=0&fnval=" + (dash ? 16 : 1);
            return await GetAsync(path);
        }

        internal static async Task<JArray> RelatedAsync(string aid)
        {
            var json = await Client.GetStringAsync("x/web-interface/archive/related?aid=" + Uri.EscapeDataString(aid));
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
            return Tracks(data,"video")
                .Where(t => (int?)t["codecid"] == 7 || (hevc && (int?)t["codecid"] == 12))
                .OrderBy(t => (int)t["id"] <= qn ? qn - (int)t["id"] : 1000 + (int)t["id"])
                .ThenByDescending(t => (int)t["codecid"]).FirstOrDefault();
        }
        internal static JObject Audio(JObject data)
        {
            return Tracks(data,"audio").Where(t => (string)t["mimeType"] == "audio/mp4"
                && ((string)t["codecs"] ?? "").StartsWith("mp4a",StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(t => (long?)t["bandwidth"] ?? 0).FirstOrDefault();
        }
    }
}
