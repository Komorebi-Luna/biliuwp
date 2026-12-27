using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using Windows.UI.Xaml;

namespace BiliBili.UWP.Helper
{
    public class ModernDynamicPage
    {
        public List<ModernDynamicItem> Items { get; set; }
        public string Offset { get; set; }
        public bool HasMore { get; set; }
    }

    public class ModernDynamicItem : INotifyPropertyChanged
    {
        public string Id { get; set; }
        public string Type { get; set; }
        public Uri ActivityUri { get; set; }
        public Visibility ShowActivity => ActivityUri == null ? Visibility.Collapsed : Visibility.Visible;
        public string AuthorMid { get; set; }
        public string AuthorName { get; set; }
        public string AuthorFace { get; set; }
        public string PubTimeText { get; set; }
        public string Description { get; set; }
        public ObservableCollection<string> Pics { get; set; }
        public bool HasText { get { return !string.IsNullOrWhiteSpace(Description); } }
        public Visibility ShowText { get { return HasText ? Visibility.Visible : Visibility.Collapsed; } }
        public Visibility ShowImages { get { return Pics != null && Pics.Count > 0 ? Visibility.Visible : Visibility.Collapsed; } }
        public Visibility ShowVideo { get { return string.IsNullOrEmpty(VideoTitle) ? Visibility.Collapsed : Visibility.Visible; } }
        public Visibility ShowForward { get { return string.IsNullOrEmpty(ForwardText) && string.IsNullOrEmpty(ForwardHeader) ? Visibility.Collapsed : Visibility.Visible; } }
        public Visibility ShowForwardImage { get { return string.IsNullOrEmpty(ForwardImage) ? Visibility.Collapsed : Visibility.Visible; } }
        public double CoverWidth { get; set; } = 140;
        public double CoverHeight => CoverWidth * 9 / 16;
        public double ForwardWidth { get; set; } = 356;
        public string VideoCover { get; set; }
        public string VideoTitle { get; set; }
        public string VideoMeta { get; set; }
        public string VideoBadge { get; set; }
        public string TargetType { get; set; }
        public string TargetId { get; set; }
        public string TargetBvid { get; set; }
        public Visibility ShowBadge { get { return string.IsNullOrEmpty(VideoBadge) ? Visibility.Collapsed : Visibility.Visible; } }
        public string ForwardHeader { get; set; }
        public string ForwardText { get; set; }
        public string ForwardImage { get; set; }
        public string ForwardMid { get; set; }
        public string LikeText { get; set; }
        public string CommentText { get; set; }
        public string ForwardCountText { get; set; }
        public Visibility ShowLike { get { return string.IsNullOrEmpty(LikeText) ? Visibility.Collapsed : Visibility.Visible; } }
        public Visibility ShowComment { get { return string.IsNullOrEmpty(CommentText) ? Visibility.Collapsed : Visibility.Visible; } }
        public Visibility ShowForwardCount { get { return string.IsNullOrEmpty(ForwardCountText) ? Visibility.Collapsed : Visibility.Visible; } }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public static class ModernDynamic
    {
        static string CountText(JToken count)
        {
            long n;
            if (count == null || !long.TryParse(count.ToString(), out n) || n <= 0) return "";
            if (n >= 100000000) return (n / 100000000.0).ToString("0.#") + "亿";
            if (n >= 10000) return (n / 10000.0).ToString("0.#") + "万";
            return n.ToString();
        }

        static string FixUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return "";
            if (url.StartsWith("//")) return "https:" + url;
            if (url.StartsWith("http://")) return "https://" + url.Substring(7);
            return url;
        }

        static string TimeText(JObject author)
        {
            string pubTime = (string)author?["pub_time"];
            if (!string.IsNullOrEmpty(pubTime)) return pubTime;
            long ts = (long?)author?["pub_ts"] ?? 0;
            if (ts <= 0) return "";
            try
            {
                var dt = DateTimeOffset.FromUnixTimeSeconds(ts).ToLocalTime();
                var span = DateTimeOffset.Now - dt;
                if (span.TotalDays > 365) return dt.ToString("yyyy-MM-dd");
                if (span.TotalDays >= 1) return ((int)span.TotalDays) + "天前";
                if (span.TotalHours >= 1) return ((int)span.TotalHours) + "小时前";
                if (span.TotalMinutes >= 1) return ((int)span.TotalMinutes) + "分钟前";
                return "刚刚";
            }
            catch (Exception) { return ""; }
        }

        static void FillContent(ModernDynamicItem item, JObject moduleDynamic)
        {
            if (moduleDynamic == null) return;
            var desc = moduleDynamic["desc"] as JObject;
            string text = (string)desc?["text"];
            if (text == null) text = (string)moduleDynamic["text"];
            item.Description = text ?? "";
            var pics = new List<string>();
            var major = moduleDynamic["major"] as JObject;
            if (major != null)
            {
                string majorType = (string)major["type"];
                if (majorType == "MAJOR_TYPE_ARCHIVE" || major["archive"] != null)
                {
                    var archive = major["archive"] as JObject;
                    if (archive != null)
                    {
                        item.VideoCover = FixUrl((string)archive["cover"]);
                        item.VideoTitle = (string)archive["title"] ?? "";
                        string play = CountText(archive["stat"]?["play"]);
                        string dm = CountText(archive["stat"]?["danmaku"]);
                        item.VideoMeta = (string)archive["duration_text"] ?? "";
                        if (!string.IsNullOrEmpty(play)) item.VideoMeta += "  " + play + "播放";
                        if (!string.IsNullOrEmpty(dm)) item.VideoMeta += "  " + dm + "弹幕";
                        item.TargetType = "video";
                        item.TargetId = ((string)archive["aid"]) ?? "";
                        item.TargetBvid = (string)archive["bvid"] ?? "";
                    }
                }
                else if (majorType == "MAJOR_TYPE_PGC" || major["pgc"] != null)
                {
                    var pgc = major["pgc"] as JObject;
                    if (pgc != null)
                    {
                        item.VideoCover = FixUrl((string)pgc["cover"]);
                        item.VideoTitle = (string)pgc["title"] ?? "";
                        item.VideoMeta = (string)pgc["index_show"] ?? "";
                        item.TargetType = "pgc";
                        item.TargetId = ((string)pgc["season_id"]) ?? "";
                    }
                }
                else if (majorType == "MAJOR_TYPE_DRAW" || major["draw"] != null)
                {
                    var items = major["draw"]?["items"] as JArray;
                    if (items != null)
                        foreach (var p in items.OfType<JObject>())
                        {
                            var u = FixUrl((string)p["src"]);
                            if (!string.IsNullOrEmpty(u)) pics.Add(u);
                        }
                }
                else if (majorType == "MAJOR_TYPE_OPUS" || major["opus"] != null)
                {
                    var opus = major["opus"] as JObject;
                    var opusPics = opus?["pics"] as JArray;
                    if (opusPics != null)
                        foreach (var p in opusPics.OfType<JObject>())
                        {
                            var u = FixUrl((string)p["url"]);
                            if (!string.IsNullOrEmpty(u)) pics.Add(u);
                        }
                    if (string.IsNullOrEmpty(item.Description))
                    {
                        var summary = opus?["summary"] as JObject;
                        item.Description = (string)summary?["text"] ?? "";
                    }
                }
                else if (majorType == "MAJOR_TYPE_ARTICLE" || major["article"] != null)
                {
                    var article = major["article"] as JObject;
                    if (article != null)
                    {
                        foreach (var cover in (article["covers"] as JArray ?? new JArray()).Values<string>())
                        {
                            var u = FixUrl(cover);
                            if (!string.IsNullOrEmpty(u)) pics.Add(u);
                        }
                        item.VideoTitle = (string)article["title"] ?? "";
                        item.VideoMeta = (string)article["desc"] ?? "";
                        item.TargetType = "article";
                        item.TargetId = ((string)article["id"]) ?? "";
                    }
                }
            }
            if (pics.Count == 0 && desc?["pics"] is JArray dpics)
            {
                foreach (var p in dpics)
                {
                    var u = FixUrl((string)p);
                    if (!string.IsNullOrEmpty(u)) pics.Add(u);
                }
            }
            item.Pics = new ObservableCollection<string>(pics.Take(9));
        }

        public static ModernDynamicItem ParseItem(JObject it)
        {
            if (it == null) return null;
            var modules = it["modules"] as JObject;
            var author = modules?["module_author"] as JObject;
            var moduleDynamic = modules?["module_dynamic"] as JObject;
            var stat = modules?["module_stat"] as JObject;
            var item = new ModernDynamicItem()
            {
                Id = (string)it["id_str"] ?? "",
                Type = (string)it["type"] ?? "",
                AuthorMid = (string)author?["mid"] ?? "",
                AuthorName = (string)author?["name"] ?? "",
                AuthorFace = FixUrl((string)author?["face"]),
                PubTimeText = TimeText(author),
                Pics = new ObservableCollection<string>(),
                LikeText = CountText(stat?["like"]?["count"]),
                CommentText = CountText(stat?["comment"]?["count"]),
                ForwardCountText = CountText(stat?["forward"]?["count"])
            };
            FillContent(item, moduleDynamic);
            var major = moduleDynamic?["major"] as JObject;
            var extra = moduleDynamic?["additional"] as JObject;
            if (ulong.TryParse(item.Id, out var dynamicId) && dynamicId > 0 &&
                (major?["common"] is JObject || major?["activity"] is JObject ||
                 extra?["common"] is JObject || extra?["upower_lottery"] is JObject ||
                 item.Description?.Contains("[UPOWER_") == true))
                item.ActivityUri = new Uri("https://t.bilibili.com/" + dynamicId);
            var orig = it["orig"] as JObject;
            if (orig != null)
            {
                var origModules = orig["modules"] as JObject;
                var origAuthor = origModules?["module_author"] as JObject;
                var origItem = new ModernDynamicItem() { Pics = new ObservableCollection<string>() };
                FillContent(origItem, origModules?["module_dynamic"] as JObject);
                item.ForwardHeader = "转发 @" + ((string)origAuthor?["name"] ?? "用户");
                item.ForwardMid = (string)origAuthor?["mid"] ?? "";
                string ftext = origItem.Description ?? "";
                if (!string.IsNullOrEmpty(origItem.VideoTitle))
                {
                    ftext = (ftext + "\n【" + origItem.VideoTitle + "】").Trim();
                }
                item.ForwardText = ftext;
                item.ForwardImage = origItem.Pics.FirstOrDefault() ?? origItem.VideoCover ?? "";
                if (string.IsNullOrEmpty(item.TargetType) && !string.IsNullOrEmpty(origItem.TargetType))
                {
                    item.TargetType = origItem.TargetType;
                    item.TargetId = origItem.TargetId;
                    item.TargetBvid = origItem.TargetBvid;
                }
            }
            return item;
        }

        /// <summary>Parses a feed/all or feed/space response.</summary>
        public static ModernDynamicPage ParseResponse(JObject obj)
        {
            var page = new ModernDynamicPage() { Items = new List<ModernDynamicItem>(), HasMore = false };
            var data = obj?["data"] as JObject;
            if (data == null) return page;
            var items = data["items"] as JArray;
            if (items != null)
            {
                foreach (var it in items.OfType<JObject>())
                {
                    var m = ParseItem(it);
                    if (m != null) page.Items.Add(m);
                }
            }
            page.Offset = (string)data["offset"] ?? "";
            page.HasMore = (bool?)data["has_more"] ?? false;
            return page;
        }
    }
}
