using BiliBili.UWP.Helper;
using BiliBili.UWP.Models;
using BiliBili.UWP.Pages;
using BiliBili.UWP.Controls;
using Windows.UI.Xaml.Input;
using BiliBili.UWP.Modules.LiveCenterModels;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Navigation;

namespace BiliBili.UWP.Views
{
    public sealed partial class AttentionPage : Page
    {
        const string Api = "https://api.bilibili.com/x/polymer/web-dynamic/v1/";
        readonly ObservableCollection<FollowUserItem> follows = new ObservableCollection<FollowUserItem>();
        readonly HashSet<string> seen = new HashSet<string>();
        int session, request, page, followPage, side;
        long account = -1;
        bool busy, gettingUsers, endUsers;
        string selected, filter = "all", cursor;
        Uri communityUrl = new Uri("https://www.bilibili.com/blackboard/blackroom.html");

        public AttentionPage()
        {
            InitializeComponent();
            NavigationCacheMode = NavigationCacheMode.Enabled;
            followGrid.ItemsSource = follows;
            followGrid.AddHandler(PointerPressedEvent, new PointerEventHandler(Press), true);
            followGrid.AddHandler(PointerMovedEvent, new PointerEventHandler(Drag), true);
            followGrid.AddHandler(PointerReleasedEvent, new PointerEventHandler(Release), true);
            followGrid.AddHandler(PointerCanceledEvent, new PointerEventHandler(Release), true);
            followGrid.AddHandler(PointerWheelChangedEvent, new PointerEventHandler(Wheel), true);
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            MessageCenter.Logined -= MessageCenter_Logined;
            MessageCenter.Logined += MessageCenter_Logined;
            side = 0;
            if (account != WebAuth.Uid || !WebAuth.IsLogin()) MessageCenter_Logined();
            else
            {
                Layout();
                LoadLive(session);
                LoadHot(session);
                if (!busy && ls_dynamic.Count() == 0) ResetFeed();
            }
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            MessageCenter.Logined -= MessageCenter_Logined;
            base.OnNavigatedFrom(e);
        }

        private void MessageCenter_Logined()
        {
            account = WebAuth.Uid;
            selected = null;
            filter = "all";
            draft.Text = "";
            draft.IsReadOnly = false;
            send.IsEnabled = true;
            txtFollowing.Text = txtFans.Text = "0";
            imgMyFace.ImageSource = null;
            liveList.ItemsSource = null;
            side = 0;
            Layout();
            ReloadSides();
            ResetFeed();
        }

        private static Visibility Show(bool value) => value ? Visibility.Visible : Visibility.Collapsed;
        private void Page_SizeChanged(object sender, SizeChangedEventArgs e) { side = 0; Layout(); }
        private void ShowSide(object sender, RoutedEventArgs e) { side = sender == showLeft ? 1 : 2; Layout(); }
        private void CloseSide(object sender, RoutedEventArgs e) { side = 0; Layout(); }

        private void Layout()
        {
            bool login = WebAuth.IsLogin();
            bool left = login && ActualWidth >= 820, right = ActualWidth >= 1080;
            leftCol.Width = new GridLength(side == 1 ? Math.Max(0, ActualWidth - 1) : side == 0 && left ? 242 : 0);
            rightCol.Width = new GridLength(side == 2 ? Math.Max(0, ActualWidth - 1) : side == 0 && right ? 278 : 0);
            leftPanel.Visibility = Show(side == 1 || (side == 0 && left));
            rightPanel.Visibility = Show(side == 2 || (side == 0 && right));
            center.Visibility = Show(side == 0);
            closeLeft.Visibility = closeRight.Visibility = Show(side != 0);
            showLeft.Visibility = Show(!left);
            showRight.Visibility = Show(!right);
            ls_dynamic.Visibility = Show(login);
            DT_noLogin.Visibility = Show(!login);
            b_btn_Refresh.Visibility = Show(login && SettingHelper.Get_RefreshButton() && SettingHelper.IsPc());
        }

        private static string FixUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return "";
            if (url.StartsWith("//")) return "https:" + url;
            if (url.StartsWith("http://")) return "https://" + url.Substring(7);
            return url;
        }

        private async void ReloadSides()
        {
            int id = ++session;
            LoadHot(id);
            follows.Clear();
            cursor = null;
            followPage = 0;
            gettingUsers = endUsers = false;
            strip.ChangeView(0, null, null, true);
            if (!WebAuth.IsLogin()) return;
            txtMyName.Text = WebAuth.UserName;
            txtMyUid.Text = "UID: " + account;
            LoadLive(id);
            LoadFollows();
            try
            {
                if (Uri.TryCreate(FixUrl(WebAuth.Face), UriKind.Absolute, out var uri)) imgMyFace.ImageSource = new BitmapImage(uri);
                var stat = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/relation/stat?vmid=" + account);
                if (session != id || (int?)stat["code"] != 0) return;
                txtFollowing.Text = (string)stat["data"]?["following"] ?? "0";
                txtFans.Text = (string)stat["data"]?["follower"] ?? "0";
            }
            catch (Exception) { }
        }

        private async void LoadLive(int id)
        {
            var service = new Modules.LiveCenter();
            var rooms = new List<LivingModel>();
            liveHint.Text = "正在读取…";
            for (int n = 1; ; n++)
            {
                var result = await service.GetFollowing(n);
                if (id != session) return;
                if (!result.success) { liveHint.Text = result.message; return; }
                var batch = result.data.Live.Where(x => x.roomid > 0 && !rooms.Any(r => r.roomid == x.roomid)).ToList();
                foreach (var room in batch) room.face = FixUrl(room.face);
                rooms.AddRange(batch);
                liveList.ItemsSource = rooms.ToList();
                liveHint.Text = rooms.Count == 0 ? "暂无正在直播的关注" : "";
                if (!result.data.More || batch.Count == 0 || result.data.Offline.Count > 0) break;
            }
        }

        private void OpenLive(object sender, RoutedEventArgs e)
        {
            if (((FrameworkElement)sender).DataContext is LivingModel room)
                MessageCenter.SendNavigateTo(NavigateMode.Play, typeof(LiveRoomPage), room.roomid);
        }
        private void AllLive(object sender, RoutedEventArgs e) => MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(LiveFeedPage));

        private async void LoadHot(int id)
        {
            try
            {
                using (var client = new System.Net.Http.HttpClient())
                {
                    client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", WebAuth.Agent);
                    var obj = JObject.Parse(await client.GetStringAsync("https://s.search.bilibili.com/main/hotword"));
                    if (session != id) return;
                    var words = (obj["list"] as JArray ?? new JArray()).OfType<JObject>()
                        .Select(x => (string)x["keyword"]).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().Take(10)
                        .Select((title, index) => new HotTopic { rank = index + 1, title = title }).ToList();
                    hotList.ItemsSource = words;
                    hotHint.Text = words.Count == 0 ? "暂无热搜" : "";
                }
            }
            catch (Exception) { if (session == id) hotHint.Text = "热搜暂不可用"; }
        }

        private async void Community(object sender, RoutedEventArgs e)
        {
            try { await Windows.System.Launcher.LaunchUriAsync(communityUrl); }
            catch (Exception) { Utils.ShowMessageToast("请检查默认浏览器"); }
        }

        private void HotClick(object sender, RoutedEventArgs e)
        {
            var word = ((FrameworkElement)sender).DataContext as HotTopic;
            if (word != null) MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(SearchV2Page), new object[] { word.title });
        }

        private async void LoadFollows()
        {
            if (gettingUsers || endUsers || !WebAuth.IsLogin()) return;
            int id = session;
            gettingUsers = true;
            followHint.Text = "正在读取关注…";
            try
            {
                JArray rows = null;
                bool more = false;
                string next = null;
                if (followPage == 0)
                {
                    try
                    {
                        var result = await WebAuth.GetJsonAsync(Api + (cursor == null ? "portal?up_list_more=1" :
                            "uplist?platform=web&offset=" + Uri.EscapeDataString(cursor)), true);
                        if (id != session) return;
                        var data = result["data"] as JObject;
                        var list = cursor == null ? data?["up_list"] : data;
                        rows = list as JArray ?? list?["items"] as JArray;
                        next = (string)(list as JObject)?["offset"];
                        more = (bool?)(list as JObject)?["has_more"] == true && !string.IsNullOrEmpty(next) && cursor != next;
                        if (cursor == null && data?["banner"] is JObject banner &&
                            Uri.TryCreate(FixUrl((string)banner["jump_url"]), UriKind.Absolute, out var link) &&
                            link.Scheme == "https" && link.Host.EndsWith(".bilibili.com", StringComparison.OrdinalIgnoreCase))
                            communityUrl = link;
                    }
                    catch (Exception) { rows = null; }
                }
                if (id != session) return;
                if (rows == null || (cursor == null && !more))
                {
                    var url = "https://api.bilibili.com/x/relation/followings?vmid=" + account +
                        "&pn=" + (followPage + 1) + "&ps=40&order=desc";
                    var result = await WebAuth.GetJsonAsync(url, true);
                    if ((int?)result["code"] != 0 && id == session) result = await WebAuth.GetJsonAsync(url);
                    if (id != session) return;
                    if ((int?)result["code"] == 0 && result["data"]?["list"] is JArray batch)
                    {
                        rows = batch;
                        followPage++;
                        more = batch.Count > 0 && followPage * 40 < ((int?)result["data"]["total"] ?? (batch.Count == 40 ? int.MaxValue : 0));
                    }
                    else if (rows == null) throw new InvalidOperationException();
                }
                int before = follows.Count;
                foreach (var row in rows.OfType<JObject>())
                {
                    string mid = (string)row["mid"];
                    if (!long.TryParse(mid, out var uid) || uid <= 0 || follows.Any(u => u.mid == mid)) continue;
                    follows.Add(new FollowUserItem { mid = mid, uname = (string)row["uname"], face = FixUrl((string)row["face"]) });
                }
                cursor = next;
                endUsers = !more || before == follows.Count;
                followHint.Text = follows.Count == 0 ? "暂无关注" : "";
            }
            catch (Exception) { if (session == id) followHint.Text = "关注加载失败，点右箭头重试"; }
            finally { if (session == id) gettingUsers = false; }
        }

        private void StripChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if (strip.HorizontalOffset > 0 && strip.ScrollableWidth - strip.HorizontalOffset < 180) LoadFollows();
        }
        private void Scroll(double x)
        {
            if (x > strip.ScrollableWidth - 180) LoadFollows();
            strip.ChangeView(Math.Max(0, Math.Min(strip.ScrollableWidth, x)), null, null, true);
        }
        private void Previous(object sender, RoutedEventArgs e) => Scroll(strip.HorizontalOffset - strip.ViewportWidth * .8);
        private void Next(object sender, RoutedEventArgs e) => Scroll(strip.HorizontalOffset + strip.ViewportWidth * .8);

        private uint? pointer;
        private double startX, origin;
        private bool dragged;
        private void Press(object sender, PointerRoutedEventArgs e)
        {
            dragged = false;
            if (e.Pointer.PointerDeviceType != Windows.Devices.Input.PointerDeviceType.Mouse ||
                !e.GetCurrentPoint(strip).Properties.IsLeftButtonPressed) return;
            pointer = e.Pointer.PointerId;
            origin = strip.HorizontalOffset;
            startX = e.GetCurrentPoint(strip).Position.X;
        }
        private void Drag(object sender, PointerRoutedEventArgs e)
        {
            if (pointer != e.Pointer.PointerId || !e.GetCurrentPoint(strip).Properties.IsLeftButtonPressed) return;
            var dx = startX - e.GetCurrentPoint(strip).Position.X;
            if (!dragged && Math.Abs(dx) < 5) return;
            if (!dragged) followGrid.CapturePointer(e.Pointer);
            dragged = e.Handled = true;
            Scroll(origin + dx);
        }
        private void Release(object sender, PointerRoutedEventArgs e)
        {
            if (pointer != e.Pointer.PointerId) return;
            pointer = null;
            followGrid.ReleasePointerCapture(e.Pointer);
            dragged = false;
        }
        private void Wheel(object sender, PointerRoutedEventArgs e)
        {
            var props = e.GetCurrentPoint(strip).Properties;
            Scroll(strip.HorizontalOffset + (props.IsHorizontalMouseWheel ? 1 : -1) * props.MouseWheelDelta);
            e.Handled = true;
        }

        private void SelectAuthor(object sender, RoutedEventArgs e)
        {
            if (dragged || !(((FrameworkElement)sender).DataContext is FollowUserItem item)) return;
            selected = item.mid;
            clearAuthor.Content = item.uname + " 的最近动态  ×";
            ResetFeed();
        }
        private void Tab(object sender, RoutedEventArgs e)
        {
            selected = null;
            filter = (string)((FrameworkElement)sender).Tag;
            ResetFeed();
        }

        private void ResetFeed()
        {
            request++;
            busy = false;
            page = 1;
            seen.Clear();
            ls_dynamic.ClearData();
            ls_dynamic.GoToTop();
            clearAuthor.Visibility = Show(selected != null);
            general.Opacity = selected == null && filter == "all" ? 1 : .65;
            videos.Opacity = selected == null && filter == "video" ? 1 : .65;
            popular.Opacity = selected == null && filter == "hot" ? 1 : .65;
            pr_Load.Visibility = Visibility.Collapsed;
            if (WebAuth.IsLogin()) GetFeed();
        }

        private async void GetFeed()
        {
            if (busy) return;
            busy = true;
            int id = request;
            pr_Load.Visibility = Visibility.Visible;
            try
            {
                string offset = ls_dynamic.GetLastDynamicId();
                bool hot = selected == null && filter == "hot";
                string path = selected != null ? "space?host_mid=" + selected :
                    hot ? "hot?page=" + page : "all?platform=web&timezone_offset=-480&type=" + filter + "&page=" + page;
                if (!string.IsNullOrEmpty(offset) && !hot) path += "&offset=" + Uri.EscapeDataString(offset);
                var obj = await WebAuth.GetJsonAsync(Api + "feed/" + path + "&features=itemOpusStyle,itemProfileStyle", true);
                if (request == id && filter == "video" && selected == null && page == 1 &&
                    (obj["data"]?["items"] as JArray)?.Count == 0)
                {
                    var fallback = await WebAuth.GetJsonAsync(Api + "feed/all?platform=web&type=all&page=1&features=itemOpusStyle,itemProfileStyle", true);
                    if (fallback["data"]?["items"] is JArray mixed)
                    {
                        foreach (var item in mixed.OfType<JObject>().ToList())
                            if ((string)item["type"] != "DYNAMIC_TYPE_AV") item.Remove();
                        obj = fallback;
                    }
                }
                if (request != id || account != WebAuth.Uid) return;
                if ((int?)obj["code"] != 0) { Utils.ShowMessageToast((string)obj["message"] ?? "读取动态失败"); return; }
                var result = ModernDynamic.ParseResponse(obj);
                var rows = result.Items.Where(x => !string.IsNullOrEmpty(x.Id) && seen.Add(x.Id)).ToList();
                if (rows.Count == 0) Utils.ShowMessageToast(page == 1 ? "暂无可见动态" : "没有更多动态了");
                ls_dynamic.LoadData(new ObservableCollection<ModernDynamicItem>(rows));
                ls_dynamic.SetPage(result.Offset, result.HasMore && rows.Count > 0 && (hot ||
                    (!string.IsNullOrEmpty(result.Offset) && result.Offset != offset)));
                page++;
            }
            catch (Exception) { if (id == request) Utils.ShowMessageToast("读取动态失败，请刷新重试"); }
            finally { if (id == request) { busy = false; pr_Load.Visibility = Visibility.Collapsed; } }
        }

        private void MoreFeed(object sender, string offset) => GetFeed();
        private void RefreshFeed(object sender, EventArgs e) => ResetFeed();
        private void b_btn_Refresh_Click(object sender, RoutedEventArgs e) { ReloadSides(); ResetFeed(); }

        private async void Publish(object sender, RoutedEventArgs e)
        {
            string value = draft.Text.Trim();
            if (value.Length == 0) { Utils.ShowMessageToast("请先输入动态内容"); return; }
            if (account != WebAuth.Uid || !WebAuth.IsLogin() || string.IsNullOrEmpty(WebAuth.Csrf))
            { Utils.ShowMessageToast("请重新登录"); return; }
            long uid = account;
            draft.IsReadOnly = true;
            send.IsEnabled = false;
            try
            {
                var body = JObject.FromObject(new { dyn_req = new { scene = 1, content = new {
                    contents = new[] { new { raw_text = value, type = 1, biz_id = "" } } } } });
                var obj = await WebAuth.PostJsonAsync("https://api.bilibili.com/x/dynamic/feed/create/dyn?platform=web&csrf=" +
                    Uri.EscapeDataString(WebAuth.Csrf), body);
                if (uid != account) return;
                if ((int?)obj["code"] != 0) { Utils.ShowMessageToast((string)obj["message"] ?? "未能发布，已保留正文"); return; }
                draft.Text = "";
                Utils.ShowMessageToast("已发布");
                selected = null;
                filter = "all";
                ResetFeed();
            }
            catch (Exception) { Utils.ShowMessageToast("未确认发布结果，请查看自己的动态后再重试"); }
            finally { draft.IsReadOnly = false; send.IsEnabled = true; }
        }

        private void NavCollect_Click(object sender, RoutedEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(MyCollectPage));
        }

        private void NavHistory_Click(object sender, RoutedEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(MyHistroryPage));
        }

        private void NavToView_Click(object sender, RoutedEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(BiliBili.UWP.Pages.User.ToViewPage));
        }

        private void NavSeason_Click(object sender, RoutedEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(FollowSeasonPage), BiliBili.UWP.Modules.SeasonType.bangumi);
        }

        private async void User_Login_Click(object sender, RoutedEventArgs e)
        {
            LoginDialog loginDialog = new LoginDialog();
            await loginDialog.ShowAsync();
        }

        private async void btn_sendDynamic_Click(object sender, RoutedEventArgs e)
        {
            if (!WebAuth.IsLogin())
            {
                Utils.ShowMessageToast("请先登录");
                return;
            }
            RepostDialog repostDialog = new RepostDialog();
            await repostDialog.ShowAsync();
            if (repostDialog.SendState)
            {
                selected = null;
                filter = "all";
                ResetFeed();
            }
        }

    }

    public class FollowUserItem
    {
        public string mid { get; set; }
        public string uname { get; set; }
        public string face { get; set; }
    }

    public class HotTopic
    {
        public int rank { get; set; }
        public string title { get; set; }
    }
}
