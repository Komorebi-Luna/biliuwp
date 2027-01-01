using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Media;

namespace BiliBili.UWP.Helper
{
    public class ModernDynamicPage
    {
        public List<ModernDynamicItem> Items { get; set; }
        public string Offset { get; set; }
        public bool HasMore { get; set; }
    }

    public class DynamicTextSegment
    {
        public string Text { get; set; }
        public string EmojiUrl { get; set; }
        public string JumpUrl { get; set; }
        public bool IsEmoji { get { return !string.IsNullOrEmpty(EmojiUrl); } }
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
        public List<DynamicTextSegment> DescriptionSegments { get; set; }
        public ObservableCollection<string> Pics { get; set; }
        public bool HasText { get { return !string.IsNullOrWhiteSpace(Description); } }
        public Visibility ShowText { get { return HasText ? Visibility.Visible : Visibility.Collapsed; } }
        public Visibility ShowImages { get { return Pics != null && Pics.Count > 0 ? Visibility.Visible : Visibility.Collapsed; } }
        public Visibility ShowVideo { get { return string.IsNullOrEmpty(VideoTitle) ? Visibility.Collapsed : Visibility.Visible; } }
        public Visibility ShowForward { get { return ForwardVisible ? Visibility.Visible : Visibility.Collapsed; } }
        public bool ForwardVisible { get; set; }
        public bool ForwardEmpty { get; set; }
        public bool HydrationBlocked { get; set; }
        public Visibility ShowForwardImage { get { return string.IsNullOrEmpty(ForwardImage) ? Visibility.Collapsed : Visibility.Visible; } }
        public Visibility ShowForwardImages { get { return ForwardImages != null && ForwardImages.Count > 0 ? Visibility.Visible : Visibility.Collapsed; } }
        public Visibility ShowForwardVideo { get { return string.IsNullOrEmpty(ForwardVideoTitle) ? Visibility.Collapsed : Visibility.Visible; } }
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
        public List<DynamicTextSegment> ForwardSegments { get; set; }
        public string ForwardImage { get; set; }
        public ObservableCollection<string> ForwardImages { get; set; }
        public string ForwardVideoCover { get; set; }
        public string ForwardVideoTitle { get; set; }
        public string ForwardVideoMeta { get; set; }
        public string ForwardTargetType { get; set; }
        public string ForwardTargetId { get; set; }
        public string ForwardTargetBvid { get; set; }
        public string ForwardMid { get; set; }
        public string ForwardAuthorName { get; set; }
        public string LikeText { get; set; }
        public string CommentText { get; set; }
        public string ForwardCountText { get; set; }
        public long LikeCount { get; set; }
        public long CommentCount { get; set; }
        public long ForwardCount { get; set; }
        public bool Liked { get; set; }
        public Visibility ShowLike { get { return Visibility.Visible; } }
        public Visibility ShowComment { get { return Visibility.Visible; } }
        public Visibility ShowForwardCount { get { return Visibility.Visible; } }
        public SolidColorBrush LikeBrush
        {
            get
            {
                return new SolidColorBrush(Liked ? Color.FromArgb(255, 251, 114, 153) : Color.FromArgb(255, 128, 128, 128));
            }
        }
        public Visibility ShowUnavailable { get { return Unavailable ? Visibility.Visible : Visibility.Collapsed; } }
        public bool Unavailable { get; set; }
        public string UnavailableText { get; set; }
        public string ShareUrl { get { return "https://t.bilibili.com/" + Id; } }

        public void SetLiked(bool liked)
        {
            Liked = liked;
            LikeText = ModernDynamic.CountText(LikeCount);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Liked"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("LikeText"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("LikeBrush"));
        }

        public void SetCounts(long like, long comment, long forward)
        {
            LikeCount = like;
            CommentCount = comment;
            ForwardCount = forward;
            LikeText = ModernDynamic.CountText(like);
            CommentText = ModernDynamic.CountText(comment, "评论");
            ForwardCountText = ModernDynamic.CountText(forward, "分享");
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("LikeText"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("CommentText"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("ForwardCountText"));
        }

        public void NotifyContentChanged()
        {
            string[] names = { "Description", "DescriptionSegments", "HasText", "ShowText", "Pics", "ShowImages",
                "VideoCover", "VideoTitle", "VideoMeta", "VideoBadge", "ShowVideo", "ShowBadge", "TargetType", "TargetId", "TargetBvid",
                "ForwardVisible", "ShowForward", "ForwardHeader", "ForwardText", "ForwardSegments", "ForwardImage", "ForwardImages",
                "ShowForwardImage", "ShowForwardImages", "ForwardVideoCover", "ForwardVideoTitle", "ForwardVideoMeta", "ShowForwardVideo",
                "ForwardTargetType", "ForwardTargetId", "ForwardTargetBvid", "ForwardMid", "ForwardAuthorName",
                "Unavailable", "UnavailableText", "ShowUnavailable", "ActivityUri", "ShowActivity" };
            foreach (var n in names) PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public static class ModernDynamic
    {
        internal static string CountText(JToken count, string zeroText = "赞")
        {
            long n;
            if (count == null || !long.TryParse(count.ToString(), out n) || n <= 0) return zeroText;
            return CountText(n, zeroText);
        }

        internal static string CountText(long n, string zeroText = "赞")
        {
            if (n <= 0) return zeroText;
            if (n >= 100000000) return (n / 100000000.0).ToString("0.#") + "亿";
            if (n >= 10000) return (n / 10000.0).ToString("0.#") + "万";
            return n.ToString();
        }

        internal static string FixUrl(string url)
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

        static List<DynamicTextSegment> ParseSegments(JObject desc, string fallbackText, out string plain)
        {
            var segments = new List<DynamicTextSegment>();
            plain = fallbackText ?? (string)desc?["text"] ?? "";
            var nodes = desc?["rich_text_nodes"] as JArray;
            if (nodes != null && nodes.Count > 0)
            {
                var sb = new System.Text.StringBuilder();
                foreach (var node in nodes.OfType<JObject>())
                {
                    string type = (string)node["type"] ?? "";
                    string text = (string)node["text"] ?? (string)node["orig_text"] ?? "";
                    if (type == "RICH_TEXT_NODE_TYPE_EMOJI")
                    {
                        var emoji = node["emoji"] as JObject;
                        string url = FixUrl((string)emoji?["icon_url"] ?? (string)node["icon_url"]);
                        if (string.IsNullOrEmpty(url)) url = FixUrl((string)emoji?["webp_url"] ?? (string)emoji?["gif_url"]);
                        if (!string.IsNullOrEmpty(url))
                        {
                            segments.Add(new DynamicTextSegment() { Text = text, EmojiUrl = url });
                            sb.Append(text);
                            continue;
                        }
                    }
                    if (string.IsNullOrEmpty(text)) continue;
                    string jump = (string)node["jump_url"];
                    if (!string.IsNullOrEmpty(jump) && jump.StartsWith("//")) jump = "https:" + jump;
                    segments.Add(new DynamicTextSegment() { Text = text, JumpUrl = jump });
                    sb.Append(text);
                }
                if (segments.Count > 0)
                {
                    plain = sb.ToString();
                    return segments;
                }
            }
            if (!string.IsNullOrEmpty(plain))
            {
                segments.Add(new DynamicTextSegment() { Text = plain });
            }
            return segments;
        }

        static string CleanTitle(string title)
        {
            if (string.IsNullOrEmpty(title)) return "";
            return title.Trim('\u200b', '\u200e', '\u200f', '\ufeff', '\u00a0', ' ', '\t', '\r', '\n');
        }

        static string DescribeUnavailable(JObject it)
        {
            var basic = it?["basic"] as JObject;
            if ((bool?)it?["visible"] == false) return "该动态已被删除或设为不可见（可在浏览器查看）";
            if ((bool?)basic?["in_audit"] == true) return "该动态正在审核中，暂时无法显示（可在浏览器查看）";
            if ((bool?)basic?["is_only_fans"] == true) return "该动态为仅粉丝可见内容（可在浏览器登录后查看）";
            var blocked = it?["modules"]?["module_dynamic"]?["major"]?["blocked"] as JObject;
            if (blocked != null) return "该动态受到平台内容限制，应用内无法展开（可在浏览器查看）";
            return "该动态内容暂未在应用内加载（可在浏览器查看）";
        }

        public static bool NeedsHydration(ModernDynamicItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.Id) || item.HydrationBlocked) return false;
            return !HasContent(item) || item.ForwardEmpty;
        }

        public static bool ApplyHydrated(ModernDynamicItem target, ModernDynamicItem fresh)
        {
            if (target == null || fresh == null || fresh.Unavailable || !HasContent(fresh)) return false;
            target.Description = fresh.Description;
            target.DescriptionSegments = fresh.DescriptionSegments;
            target.Pics = fresh.Pics;
            target.VideoCover = fresh.VideoCover;
            target.VideoTitle = fresh.VideoTitle;
            target.VideoMeta = fresh.VideoMeta;
            target.VideoBadge = fresh.VideoBadge;
            target.TargetType = fresh.TargetType;
            target.TargetId = fresh.TargetId;
            target.TargetBvid = fresh.TargetBvid;
            target.ForwardVisible = fresh.ForwardVisible;
            target.ForwardEmpty = fresh.ForwardEmpty;
            target.ForwardHeader = fresh.ForwardHeader;
            target.ForwardText = fresh.ForwardText;
            target.ForwardSegments = fresh.ForwardSegments;
            target.ForwardImage = fresh.ForwardImage;
            target.ForwardImages = fresh.ForwardImages;
            target.ForwardVideoCover = fresh.ForwardVideoCover;
            target.ForwardVideoTitle = fresh.ForwardVideoTitle;
            target.ForwardVideoMeta = fresh.ForwardVideoMeta;
            target.ForwardTargetType = fresh.ForwardTargetType;
            target.ForwardTargetId = fresh.ForwardTargetId;
            target.ForwardTargetBvid = fresh.ForwardTargetBvid;
            target.ForwardMid = fresh.ForwardMid;
            target.ForwardAuthorName = fresh.ForwardAuthorName;
            if (fresh.ActivityUri != null) target.ActivityUri = fresh.ActivityUri;
            target.Unavailable = false;
            target.UnavailableText = "";
            target.NotifyContentChanged();
            return true;
        }

        public static async Task<bool> HydrateItemAsync(ModernDynamicItem item)
        {
            if (!NeedsHydration(item)) return false;
            string url = "https://api.bilibili.com/x/polymer/web-dynamic/v1/detail?id=" + Uri.EscapeDataString(item.Id) + "&features=itemOpusStyle,itemProfileStyle";
            try
            {
                var obj = await WebAuth.GetJsonAsync(url, true);
                if ((int?)obj["code"] != 0) return false;
                var detail = obj["data"]?["item"] as JObject;
                if (detail == null) return false;
                string id = (string)detail["id_str"];
                if (!string.IsNullOrEmpty(id) && id != item.Id) return false;
                return ApplyHydrated(item, ParseItem(detail));
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("动态详情补全失败", LogType.ERROR, ex);
                return false;
            }
        }

        static void SetVideo(ModernDynamicItem item, string cover, string title, string meta, string targetType, string targetId, string bvid)
        {
            item.VideoCover = FixUrl(cover);
            item.VideoTitle = title ?? "";
            item.VideoMeta = meta ?? "";
            item.TargetType = targetType;
            item.TargetId = targetId ?? "";
            item.TargetBvid = bvid ?? "";
        }

        static void FillContent(ModernDynamicItem item, JObject moduleDynamic)
        {
            if (moduleDynamic == null) return;
            var desc = moduleDynamic["desc"] as JObject;
            string text;
            item.DescriptionSegments = ParseSegments(desc, (string)moduleDynamic["text"], out text);
            item.Description = text ?? "";
            var pics = new List<string>();
            var major = moduleDynamic["major"] as JObject;
            if (major != null)
            {
                string majorType = (string)major["type"] ?? "";
                var archive = major["archive"] as JObject;
                if (majorType == "MAJOR_TYPE_ARCHIVE" || archive != null)
                {
                    if (archive != null)
                    {
                        string play = CountText(archive["stat"]?["play"], "");
                        string dm = CountText(archive["stat"]?["danmaku"], "");
                        string meta = (string)archive["duration_text"] ?? "";
                        if (!string.IsNullOrEmpty(play)) meta += "  " + play + "播放";
                        if (!string.IsNullOrEmpty(dm)) meta += "  " + dm + "弹幕";
                        SetVideo(item, (string)archive["cover"], (string)archive["title"], meta, "video", (string)archive["aid"], (string)archive["bvid"]);
                    }
                }
                else if (majorType == "MAJOR_TYPE_PGC" || major["pgc"] is JObject)
                {
                    var pgc = major["pgc"] as JObject;
                    if (pgc != null)
                        SetVideo(item, (string)pgc["cover"], (string)pgc["title"], (string)pgc["index_show"], "pgc", (string)pgc["season_id"], "");
                }
                else if (majorType == "MAJOR_TYPE_DRAW" || major["draw"] is JObject)
                {
                    var items = major["draw"]?["items"] as JArray;
                    if (items != null)
                        foreach (var p in items.OfType<JObject>())
                        {
                            var u = FixUrl((string)p["src"]);
                            if (string.IsNullOrEmpty(u)) u = FixUrl((string)p["url"]);
                            if (string.IsNullOrEmpty(u)) u = FixUrl((string)p["live_src"]);
                            if (!string.IsNullOrEmpty(u)) pics.Add(u);
                        }
                }
                else if (majorType == "MAJOR_TYPE_OPUS" || major["opus"] is JObject)
                {
                    var opus = major["opus"] as JObject;
                    var opusPics = opus?["pics"] as JArray;
                    if (opusPics != null)
                        foreach (var p in opusPics.OfType<JObject>())
                        {
                            var u = FixUrl((string)p["url"]);
                            if (!string.IsNullOrEmpty(u)) pics.Add(u);
                        }
                    if (string.IsNullOrEmpty(item.Description) && opus?["summary"] is JObject)
                    {
                        var summary = opus["summary"] as JObject;
                        string plain;
                        item.DescriptionSegments = ParseSegments(summary, (string)summary["text"], out plain);
                        item.Description = plain ?? "";
                    }
                    var thumbToken = opus?["thumb"];
                    if (pics.Count == 0 && thumbToken != null && thumbToken.Type != JTokenType.Null)
                    {
                        var u = FixUrl((string)(thumbToken is JObject ? thumbToken["url"] : thumbToken));
                        if (!string.IsNullOrEmpty(u)) pics.Add(u);
                    }
                    string opusTitle = CleanTitle((string)opus?["title"]);
                    if (!string.IsNullOrEmpty(opusTitle) && !item.Description.Contains(opusTitle))
                    {
                        if (item.DescriptionSegments == null) item.DescriptionSegments = new List<DynamicTextSegment>();
                        if (string.IsNullOrEmpty(item.Description))
                        {
                            item.DescriptionSegments.Insert(0, new DynamicTextSegment() { Text = opusTitle });
                            item.Description = opusTitle;
                        }
                        else
                        {
                            item.DescriptionSegments.Insert(0, new DynamicTextSegment() { Text = opusTitle + "\n" });
                            item.Description = opusTitle + "\n" + item.Description;
                        }
                    }
                }
                else if (majorType == "MAJOR_TYPE_ARTICLE" || major["article"] is JObject)
                {
                    var article = major["article"] as JObject;
                    if (article != null)
                    {
                        foreach (var cover in (article["covers"] as JArray ?? new JArray()).Values<string>())
                        {
                            var u = FixUrl(cover);
                            if (!string.IsNullOrEmpty(u)) pics.Add(u);
                        }
                        SetVideo(item, pics.FirstOrDefault(), (string)article["title"], (string)article["desc"], "article", (string)article["id"], "");
                    }
                }
                else if (majorType == "MAJOR_TYPE_LIVE_RCMD" || major["live_rcmd"] is JObject)
                {
                    var lr = major["live_rcmd"] as JObject;
                    JObject info = null;
                    try
                    {
                        string content = (string)lr?["content"];
                        if (!string.IsNullOrEmpty(content)) info = JObject.Parse(content)?["live_play_info"] as JObject;
                    }
                    catch (Exception) { }
                    if (info == null) info = lr?["live_play_info"] as JObject ?? lr;
                    if (info != null)
                    {
                        string meta = (string)info["area_name"] ?? "";
                        string watched = (string)info["watched_show"]?["text_large"];
                        if (!string.IsNullOrEmpty(watched)) meta += "  " + watched;
                        SetVideo(item, (string)info["cover"] ?? (string)info["cover_src"], (string)info["title"], meta, "live", (string)info["room_id"] ?? (string)info["roomid"], "");
                    }
                }
                else if (majorType == "MAJOR_TYPE_LIVE" || major["live"] is JObject)
                {
                    var live = major["live"] as JObject;
                    if (live != null)
                    {
                        string meta = (string)live["area_name"] ?? "";
                        string watched = (string)live["watched_show"]?["text_large"];
                        if (!string.IsNullOrEmpty(watched)) meta += "  " + watched;
                        SetVideo(item, (string)live["cover"], (string)live["title"], meta, "live", (string)live["id"] ?? (string)live["roomid"], "");
                    }
                }
                else if (majorType == "MAJOR_TYPE_MEDIALIST" || major["medialist"] is JObject)
                {
                    var m = major["medialist"] as JObject;
                    if (m != null)
                        SetVideo(item, (string)m["cover"], (string)m["title"], (string)m["desc"], "browser", "https://www.bilibili.com/medialist/detail/ml" + ((string)m["id"] ?? ""), "");
                }
                else if (majorType == "MAJOR_TYPE_UGC_SEASON" || major["ugc_season"] is JObject)
                {
                    var s = major["ugc_season"] as JObject;
                    if (s != null)
                    {
                        string id = "";
                        var first = (s["items"] as JArray)?.OfType<JObject>().FirstOrDefault();
                        if (first != null) id = (string)first["aid"] ?? (string)first["id"] ?? "";
                        SetVideo(item, (string)s["cover"], (string)s["title"], (string)s["desc"] ?? "合集", "video", id, "");
                    }
                }
                else if (majorType == "MAJOR_TYPE_COURSES" || major["courses"] is JObject)
                {
                    var c = major["courses"] as JObject;
                    if (c != null)
                        SetVideo(item, (string)c["cover"], (string)c["title"], (string)c["desc"] ?? "课程", "browser", "https://www.bilibili.com/cheese/play/ss" + ((string)c["id"] ?? ""), "");
                }
                else if (majorType == "MAJOR_TYPE_MUSIC" || major["music"] is JObject)
                {
                    var m = major["music"] as JObject;
                    if (m != null)
                        SetVideo(item, (string)m["cover"], (string)m["title"], (string)m["desc"] ?? "音乐", "browser", "https://www.bilibili.com/audio/au" + ((string)m["id"] ?? ""), "");
                }
                else
                {
                    // 活动、装扮、投票、话题等通用卡片：尽量从公共字段提取可见内容，避免整卡空白
                    var common = major["common"] as JObject ?? major["subscription"] as JObject ?? major["subscription_new"] as JObject ?? major["upower_common"] as JObject;
                    if (common != null)
                    {
                        string cover = (string)(common["cover"] ?? common["cover_url"] ?? common["pic"]);
                        string title = (string)(common["title"] ?? common["name"] ?? common["head_text"]);
                        string sub = (string)(common["desc"] ?? common["sub_title"] ?? common["summary"]);
                        string jump = (string)(common["jump_url"] ?? common["url"] ?? (common["jump_url"] is JObject j ? j["url"] : null));
                        if (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(cover))
                        {
                            // 部分 common 卡片的结构在 additional 内
                            var add = moduleDynamic["additional"]?["common"] as JObject;
                            if (add != null)
                            {
                                cover = (string)(add["cover"] ?? add["pic"]);
                                title = (string)(add["title"] ?? add["head_text"]);
                                sub = (string)(add["desc"] ?? add["sub_title"]);
                                jump = (string)(add["jump_url"] ?? add["url"]);
                            }
                        }
                        if (!string.IsNullOrEmpty(title) || !string.IsNullOrEmpty(cover))
                            SetVideo(item, cover, title, sub, "browser", jump ?? ("https://t.bilibili.com/" + item.Id), "");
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

        static bool HasContent(ModernDynamicItem item)
        {
            return !string.IsNullOrWhiteSpace(item.Description)
                || (item.Pics != null && item.Pics.Count > 0)
                || !string.IsNullOrEmpty(item.VideoTitle)
                || item.ForwardVisible;
        }

        public static ModernDynamicItem ParseItem(JObject it)
        {
            if (it == null) return null;
            var modules = it["modules"] as JObject;
            var author = modules?["module_author"] as JObject;
            var moduleDynamic = modules?["module_dynamic"] as JObject;
            var stat = modules?["module_stat"] as JObject;
            long likeCount = (long?)stat?["like"]?["count"] ?? 0;
            long commentCount = (long?)stat?["comment"]?["count"] ?? 0;
            long forwardCount = (long?)stat?["forward"]?["count"] ?? 0;
            var item = new ModernDynamicItem()
            {
                Id = (string)it["id_str"] ?? "",
                Type = (string)it["type"] ?? "",
                AuthorMid = (string)author?["mid"] ?? "",
                AuthorName = (string)author?["name"] ?? "",
                AuthorFace = FixUrl((string)author?["face"]),
                PubTimeText = TimeText(author),
                Pics = new ObservableCollection<string>(),
                DescriptionSegments = new List<DynamicTextSegment>(),
                ForwardImages = new ObservableCollection<string>(),
                Liked = (bool?)stat?["like"]?["status"] ?? false,
                LikeCount = likeCount,
                CommentCount = commentCount,
                ForwardCount = forwardCount,
                LikeText = CountText(likeCount),
                CommentText = CountText(commentCount, "评论"),
                ForwardCountText = CountText(forwardCount, "分享")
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
                var origItem = new ModernDynamicItem() { Pics = new ObservableCollection<string>(), ForwardImages = new ObservableCollection<string>() };
                FillContent(origItem, origModules?["module_dynamic"] as JObject);
                item.ForwardVisible = true;
                string origName = (string)origAuthor?["name"] ?? "用户";
                item.ForwardAuthorName = origName;
                item.ForwardHeader = "转发 @" + origName;
                item.ForwardMid = (string)origAuthor?["mid"] ?? "";
                item.ForwardText = origItem.Description ?? "";
                item.ForwardSegments = origItem.DescriptionSegments ?? new List<DynamicTextSegment>();
                item.ForwardImages = new ObservableCollection<string>(origItem.Pics.Take(9));
                item.ForwardImage = item.ForwardImages.FirstOrDefault() ?? "";
                item.ForwardVideoCover = origItem.VideoCover ?? "";
                item.ForwardVideoTitle = origItem.VideoTitle ?? "";
                item.ForwardVideoMeta = origItem.VideoMeta ?? "";
                item.ForwardTargetType = origItem.TargetType;
                item.ForwardTargetId = origItem.TargetId;
                item.ForwardTargetBvid = origItem.TargetBvid;
                if (string.IsNullOrEmpty(item.TargetType) && !string.IsNullOrEmpty(origItem.TargetType))
                {
                    item.TargetType = origItem.TargetType;
                    item.TargetId = origItem.TargetId;
                    item.TargetBvid = origItem.TargetBvid;
                }
                if (string.IsNullOrEmpty(item.ForwardText) && string.IsNullOrEmpty(item.ForwardVideoTitle) && item.ForwardImages.Count == 0)
                {
                    item.ForwardText = "原动态内容暂不可见";
                    item.ForwardSegments = new List<DynamicTextSegment>() { new DynamicTextSegment() { Text = item.ForwardText } };
                    item.ForwardEmpty = true;
                }
            }
            var basic = it["basic"] as JObject;
            item.HydrationBlocked = (bool?)it["visible"] == false || (bool?)basic?["in_audit"] == true || (bool?)basic?["is_only_fans"] == true;
            if (!HasContent(item))
            {
                item.Unavailable = true;
                item.UnavailableText = DescribeUnavailable(it);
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
