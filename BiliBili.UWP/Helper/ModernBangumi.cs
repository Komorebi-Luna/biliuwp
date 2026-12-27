using BiliBili.UWP.Models;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace BiliBili.UWP.Helper
{
    /// <summary>Adapters from current PGC web APIs to the original bangumi view models.</summary>
    public static class ModernBangumi
    {
        static double ParseCount(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            var m = Regex.Match(text, @"([0-9]+(?:\.[0-9]+)?)\s*([万亿]?)");
            if (!m.Success) return 0;
            double n;
            double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out n);
            if (m.Groups[2].Value == "万") n *= 10000;
            else if (m.Groups[2].Value == "亿") n *= 100000000;
            return n;
        }

        static string CountText(double n)
        {
            if (n >= 100000000) return (n / 100000000.0).ToString("0.#") + "亿";
            if (n >= 10000) return (n / 10000.0).ToString("0.#") + "万";
            return ((long)n).ToString();
        }

        static string EpIndex(string indexShow)
        {
            if (string.IsNullOrEmpty(indexShow)) return "";
            var m = Regex.Match(indexShow, @"第?\s*([0-9]+(?:\.[0-9]+)?)\s*[话集期]");
            if (m.Success) return m.Groups[1].Value;
            if (indexShow.Contains("全")) return indexShow.Replace("全", "").Replace("话", "").Trim();
            return indexShow;
        }

        static JpHomeModel FromIndex(JObject it)
        {
            int seasonId = (int?)it["season_id"] ?? 0;
            double follow = ParseCount((string)it["order"]);
            string sub = (string)it["subTitle"] ?? "";
            string indexShow = (string)it["index_show"] ?? "";
            string cover = (string)it["cover"] ?? "";
            var item = new JpHomeModel()
            {
                season_id = seasonId.ToString(),
                title = (string)it["title"] ?? "",
                favourites = ((long)follow).ToString(),
                newest_ep_index = EpIndex(indexShow),
                watching_count = CountText(follow),
                link = "https://www.bilibili.com/bangumi/play/ss" + seasonId,
                img = cover,
                code = 0
            };
            if (!string.IsNullOrEmpty(cover)) item.cover = cover;
            return item;
        }

        static JpHomeModel FromRank(JObject it)
        {
            int seasonId = (int?)it["season_id"] ?? 0;
            double follow = (double?)it["stat"]?["follow"] ?? 0;
            string indexShow = (string)it["new_ep"]?["index_show"] ?? "";
            string cover = (string)it["cover"] ?? "";
            var item = new JpHomeModel()
            {
                season_id = seasonId.ToString(),
                title = (string)it["title"] ?? "",
                favourites = ((long)follow).ToString(),
                newest_ep_index = EpIndex(indexShow),
                watching_count = CountText(follow),
                link = "https://www.bilibili.com/bangumi/play/ss" + seasonId,
                img = cover,
                code = 0
            };
            if (!string.IsNullOrEmpty(cover)) item.cover = cover;
            return item;
        }

        public static async Task<List<JObject>> GetIndexAsync(int seasonType, int page, int ps, int order)
        {
            var url = "https://api.bilibili.com/pgc/season/index/result?season_type=" + seasonType + "&page=" + page + "&pagesize=" + ps + "&order=" + order + "&st=1&sort=0&type=1";
            var obj = await WebAuth.GetJsonAsync(url, false);
            if ((int?)obj["code"] != 0) return new List<JObject>();
            return (obj["data"]?["list"] as JArray ?? new JArray()).OfType<JObject>().ToList();
        }

        public static async Task<JObject> GetRankRawAsync()
        {
            var obj = await WebAuth.GetJsonAsync("https://api.bilibili.com/pgc/web/rank/list?day=3&season_type=1", false);
            return obj;
        }

        /// <summary>Builds the view model used by JpBangumiPage / CnBangumiPage.</summary>
        public static async Task<JpHomeModel> GetHomeAsync(int seasonType, bool jpLayout)
        {
            var root = new JpHomeModel() { code = 0, result = new JpHomeModel() { code = 0 } };
            var index = await GetIndexAsync(seasonType, 1, 12, 3);
            var serializing = index.Select(FromIndex).Where(x => x.season_id != "0").ToList();
            JObject rank = null;
            try { rank = await GetRankRawAsync(); } catch (Exception) { }
            var recs = new List<JpHomeModel>();
            if (seasonType == 1 && rank != null && rank["result"]?["list"] is JArray rlist)
            {
                recs = rlist.OfType<JObject>().Take(8).Select(FromRank).ToList();
            }
            if (recs.Count == 0)
            {
                recs = (await GetIndexAsync(seasonType, 2, 8, 2)).Select(FromIndex).Where(x => x.season_id != "0").ToList();
            }
            root.result.serializing = serializing;
            if (jpLayout) root.result.previous = new JpHomeModel() { list = recs };
            else root.result.end_recommend = recs;
            root.result.ad = new JpHomeModel()
            {
                head = serializing.Take(5).Select(x => new JpHomeModel()
                {
                    title = x.title,
                    img = x.img,
                    link = x.link,
                    season_id = x.season_id,
                    code = 0
                }).ToList()
            };
            return root;
        }

        /// <summary>Loads the "more recommendations" foot list.</summary>
        public static async Task<List<BanTJModel>> GetFootAsync(int seasonType)
        {
            var result = new List<BanTJModel>();
            var rank = await GetRankRawAsync();
            if (rank["result"]?["list"] is JArray rlist)
            {
                foreach (var it in rlist.OfType<JObject>())
                {
                    int seasonId = (int?)it["season_id"] ?? 0;
                    string cover = (string)it["cover"] ?? "";
                    var item = new BanTJModel()
                    {
                        id = seasonId,
                        title = (string)it["title"] ?? "",
                        desc = ((string)it["rating"] ?? "") + "  " + ((string)it["new_ep"]?["index_show"] ?? ""),
                        link = "https://www.bilibili.com/bangumi/play/ss" + seasonId,
                        cursor = ""
                    };
                    if (!string.IsNullOrEmpty(cover)) item.cover = cover;
                    result.Add(item);
                }
            }
            return result;
        }

        /// <summary>Returns timeline groups (each group has a date and episodes array).</summary>
        public static async Task<JArray> GetTimelineGroupsAsync(string types)
        {
            var url = "https://api.bilibili.com/pgc/web/timeline?types=" + types + "&before=6&after=6";
            var obj = await WebAuth.GetJsonAsync(url, false);
            if ((int?)obj["code"] != 0) throw new InvalidOperationException((string)obj["message"] ?? "读取放送表失败");
            return obj["result"] as JArray ?? new JArray();
        }
    }
}
