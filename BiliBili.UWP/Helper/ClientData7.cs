using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BiliBili.UWP.Helper
{
    // Keep the wire format separate from the original XAML models.
    internal static class ClientData7
    {
        internal static string ImageUrl(string value)
        {
            var url = (value ?? "").Trim();
            if (url.StartsWith("//")) return "https:" + url;
            if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) return "https://" + url.Substring(7);
            return url;
        }

        internal static JObject Season(JObject result)
        {
            var styles = result["styles"] as JArray;
            if (styles != null)
                for (int i = 0; i < styles.Count; i++)
                    if (styles[i].Type == JTokenType.String)
                        styles[i] = new JObject { ["name"] = (string)styles[i] };

            if (result["user_status"] is JObject status && !(status["progress"] is JObject))
                status.Remove("progress");
            if (result["payment"] is JObject payment && payment["dialog"] == null &&
                !string.IsNullOrWhiteSpace((string)payment["tip"]))
                payment["dialog"] = new JObject { ["title"] = (string)payment["tip"] };

            var details = result["detail_media"] as JObject ?? new JObject();
            details["actor"] = (string)result["actors"] ?? (string)details["actor"] ?? (string)result["actor"];
            details["staff"] = (string)result["staff"] ?? (string)details["staff"];
            details["area"] = result["areas"] as JArray ?? details["area"] as JArray ?? new JArray();
            if (string.IsNullOrWhiteSpace((string)result["evaluate"]))
                result["evaluate"] = (string)details["evaluate"] ?? (string)result["subtitle"] ?? "暂无简介";
            result["detail_media"] = details;
            result["cover"] = ImageUrl((string)result["cover"]);
            result["season_type"] = (int?)result["season_type"] ?? (int?)result["type"] ?? 1;
            if (!(result["episodes"] is JArray)) result["episodes"] = new JArray();
            foreach (var section in (result["section"] as JArray ?? new JArray()).OfType<JObject>())
            {
                int i = 0;
                foreach (var ep in (section["episodes"] as JArray ?? new JArray()).OfType<JObject>())
                {
                    ep["orderindex"] = i++;
                    ep["season_type"] = result["season_type"];
                    ep["episode_id"] = (string)ep["ep_id"] ?? (string)ep["id"];
                }
            }
            return result;
        }

        static IEnumerable<JObject> Rows(JToken data)
        {
            return (data as JArray ?? new JArray()).OfType<JObject>();
        }

        internal static long Number(JToken value)
        {
            long n;
            return long.TryParse(value?.ToString(), out n) ? n : 0;
        }

        internal static JArray Gifts(JObject data)
        {
            var config = data["gift_config"] as JObject;
            var room = (data["gift_data"] as JObject)?["room_gift_list"] as JObject;
            if (config == null || room == null || !(room["gold_list"] is JArray || room["silver_list"] is JArray))
                throw new FormatException("礼物面板格式不匹配");
            var byId = new Dictionary<long,JObject>();
            foreach (var token in new[] { config["base_config"], config["room_config"] })
            {
                foreach (var item in Rows(token is JObject obj ? obj["list"] : token))
                {
                    long key = Number(item["id"]);
                    if (key > 0 && !string.IsNullOrEmpty((string)item["name"])) byId[key] = item;
                }
            }
            var found = new HashSet<long>();
            var result = new JArray();
            bool hasEntries = false;
            foreach (var entry in Rows(room["gold_list"]).Concat(Rows(room["silver_list"])))
            {
                hasEntries = true;
                long id = Number(entry["gift_id"] ?? entry["id"]);
                if (!byId.TryGetValue(id, out var gift) || !found.Add(id)) continue;
                var price = Number(gift["price"]);
                if (id > int.MaxValue || price < 0 || price > int.MaxValue || gift["price"] == null) continue;
                result.Add(new JObject {
                    ["id"] = id, ["name"] = (string)gift["name"], ["price"] = price,
                    ["img_basic"] = ImageUrl((string)gift["img_basic"] ?? (string)gift["img_static"]),
                    ["coin_type"] = (string)gift["coin_type"], ["corner_mark"] = (string)gift["corner_mark"]
                });
            }
            if (hasEntries && result.Count == 0) throw new FormatException("礼物配置缺失");
            return result;
        }

        internal static JArray Bag(JObject data)
        {
            var list = data["list"] ?? data["bag_list"];
            if (list == null || !(list is JArray || list.Type == JTokenType.Null)) throw new FormatException();
            var result = new JArray();
            foreach (var row in Rows(list))
            {
                var info = row["gift_info"] as JObject;
                long id = Number(row["gift_id"]), num = Number(row["gift_num"]);
                if (id <= 0 || id > int.MaxValue || num <= 0 || num > int.MaxValue) continue;
                result.Add(new JObject {
                    ["bag_id"] = Number(row["bag_id"]), ["gift_id"] = id, ["gift_num"] = num,
                    ["gift_name"] = (string)row["gift_name"] ?? (string)info?["name"] ?? "礼物 " + id,
                    ["img"] = ImageUrl((string)row["gift_img"] ?? (string)row["img_basic"] ?? (string)info?["img_basic"]),
                    ["corner_mark"] = (string)row["corner_mark"], ["expire_at"] = Number(row["expire_at"])
                });
            }
            return result;
        }

        internal static JArray FollowRooms(JObject data, int page, int size, out bool more)
        {
            var rows = data["list"] as JArray ?? data["rooms"] as JArray;
            if (rows == null) throw new FormatException("未返回关注房间");
            long total = Number(data["total"] ?? data["count"]);
            var hasMore = data["has_more"] ?? data["hasMore"];
            more = rows.Count > 0 && (hasMore != null ? hasMore.ToString() == "1" || hasMore.ToString() == "True"
                : total > 0 ? (long)page * size < total : rows.Count >= size);
            var result = new JArray();
            foreach (var row in Rows(rows))
            {
                var room = row["room_info"] as JObject ?? row;
                var user = row["user_info"] as JObject ?? row;
                long id = Number(room["roomid"] ?? room["room_id"] ?? row["roomid"]);
                if (id < 1 || id > int.MaxValue) continue;
                result.Add(new JObject {
                    ["roomid"] = id, ["uid"] = Number(user["uid"] ?? user["mid"]),
                    ["uname"] = (string)user["uname"] ?? (string)user["name"] ?? (string)room["title"],
                    ["face"] = ImageUrl((string)user["face"] ?? (string)room["cover_from_user"]),
                    ["cover"] = ImageUrl(new[] { (string)room["cover_from_user"], (string)room["keyframe"],
                        (string)room["cover"], (string)row["room_cover"], (string)user["face"] }.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))),
                    ["title"] = (string)room["title"] ?? (string)row["room_title"],
                    ["live_status"] = Number(room["live_status"] ?? row["live_status"] ?? room["is_live"]),
                    ["area_v2_name"] = (string)room["area_v2_name"] ?? (string)room["area_name"] ?? (string)room["areaName"] ?? "",
                    ["online"] = Number(room["online"]), ["attentions"] = Number(row["attentions"] ?? user["fans"]),
                    ["live_desc"] = (string)room["live_desc"] ?? (string)room["title"] ?? ""
                });
            }
            if (rows.Count > 0 && result.Count == 0) throw new FormatException("缺少房间编号");
            return result;
        }
    }
}
