using BiliBili.UWP.Helper;
using BiliBili.UWP.Modules;
using BiliBili.UWP.Modules.LiveCenterModels;
using BiliBili.UWP.Pages;
using BiliBili.UWP.Pages.Live;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

namespace BiliBili.UWP.Views
{
    public class LiveHomeCategory
    {
        public string name { get; set; }
        public int area_id { get; set; }
        public int parent_id { get; set; }
        public bool isRecommend { get { return area_id == 0 && parent_id == 0; } }
    }

    public class LiveHomeRoom
    {
        public int roomid { get; set; }
        public string title { get; set; }
        public string uname { get; set; }
        public string face { get; set; }
        public string cover { get; set; }
        public string areaName { get; set; }
        public long online { get; set; }
        public string online_str { get; set; }
    }

    public sealed partial class LiveV2Page : Page
    {
        private readonly ObservableCollection<LiveHomeRoom> rooms = new ObservableCollection<LiveHomeRoom>();
        private readonly List<LiveHomeCategory> categories = new List<LiveHomeCategory>();
        private readonly HashSet<int> roomSeen = new HashSet<int>();
        private LiveHomeCategory currentCategory;
        private int page = 1;
        private bool loadingRooms;
        private bool loadedOnce;
        private bool loadingAll;
        private readonly List<Button> catButtons = new List<Button>();

        public LiveV2Page()
        {
            this.InitializeComponent();
            this.NavigationCacheMode = NavigationCacheMode.Required;
            roomsGrid.ItemsSource = rooms;
        }

        protected async override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            if (SettingHelper.Get_RefreshButton() && SettingHelper.IsPc())
            {
                b_btn_Refresh.Visibility = Visibility.Visible;
            }
            else
            {
                b_btn_Refresh.Visibility = Visibility.Collapsed;
            }
            if (!loadedOnce)
            {
                loadedOnce = true;
                await LoadAllAsync();
            }
        }

        private async Task LoadAllAsync()
        {
            if (loadingAll) return;
            loadingAll = true;
            try
            {
                pr_Load.Visibility = Visibility.Visible;
                await EnsureCategoriesAsync();
                if (currentCategory == null && categories.Count > 0)
                {
                    SelectCategoryVisual(categories[0], false);
                    currentCategory = categories[0];
                }
                var followTask = LoadFollowAsync();
                await ResetAndLoadRoomsAsync();
                await followTask;
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取直播首页失败", LogType.ERROR, ex);
                Utils.ShowMessageToast("读取直播失败，请检查网络连接");
            }
            finally
            {
                pr_Load.Visibility = Visibility.Collapsed;
                loadingAll = false;
            }
        }

        private async Task EnsureCategoriesAsync()
        {
            if (categories.Count > 0) return;
            categories.Add(new LiveHomeCategory() { name = "推荐", area_id = 0, parent_id = 0 });
            try
            {
                var obj = await WebAuth.GetJsonAsync("https://api.live.bilibili.com/room/v1/Area/getList?show_pinyin=1", false);
                if ((int?)obj["code"] == 0 && obj["data"] is JArray parents)
                {
                    var parentMap = new Dictionary<string, LiveHomeCategory>();
                    var childMap = new Dictionary<string, LiveHomeCategory>();
                    var allParents = new List<LiveHomeCategory>();
                    foreach (var p in parents.OfType<JObject>())
                    {
                        int pid = (int?)p["id"] ?? 0;
                        string pname = (string)p["name"] ?? "";
                        var pc = new LiveHomeCategory() { name = pname, area_id = 0, parent_id = pid };
                        allParents.Add(pc);
                        parentMap[pname] = pc;
                        foreach (var c in (p["list"] as JArray ?? new JArray()).OfType<JObject>())
                        {
                            int cid = (int?)c["id"] ?? 0;
                            string cname = (string)c["name"] ?? "";
                            if (cid > 0 && !string.IsNullOrEmpty(cname))
                                childMap[cname] = new LiveHomeCategory() { name = cname, area_id = cid, parent_id = pid };
                        }
                    }
                    string[] preferred = { "聊天室", "颜值", "虚拟主播", "娱乐", "英雄联盟", "王者荣耀", "电台", "CS2", "互动玩法", "单机游戏", "主机游戏", "唱见", "生活", "知识", "团播", "无畏契约", "三角洲行动", "和平精英", "影之刃零", "我的世界", "第五人格", "明日方舟：终末地", "崩坏：因缘精灵" };
                    var added = new HashSet<string>();
                    foreach (var name in preferred)
                    {
                        LiveHomeCategory c;
                        if (parentMap.TryGetValue(name, out c) || childMap.TryGetValue(name, out c))
                        {
                            if (added.Add(c.name)) categories.Add(c);
                        }
                    }
                    foreach (var pc in allParents)
                    {
                        if (added.Add(pc.name)) categories.Add(pc);
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取直播分区失败", LogType.ERROR, ex);
            }
            BuildCategoryButtons();
        }

        private void BuildCategoryButtons()
        {
            catsPanel.Children.Clear();
            catButtons.Clear();
            foreach (var cat in categories)
            {
                var text = new TextBlock() { Text = cat.name, FontSize = 14, Margin = new Thickness(12, 6, 12, 6), VerticalAlignment = VerticalAlignment.Center };
                var border = new Border() { CornerRadius = new CornerRadius(14), Child = text, Margin = new Thickness(0, 0, 6, 0), Tag = cat };
                var btn = new Button() { Content = border, Padding = new Thickness(0), Background = new SolidColorBrush(Windows.UI.Colors.Transparent), BorderThickness = new Thickness(0), Tag = cat };
                btn.Click += CatButton_Click;
                catButtons.Add(btn);
                catsPanel.Children.Add(btn);
            }
            if (currentCategory != null) SelectCategoryVisual(currentCategory, true);
        }

        private void SelectCategoryVisual(LiveHomeCategory cat, bool animate)
        {
            Brush accent = null;
            try { accent = Application.Current.Resources["Bili-ForeColor"] as Brush; } catch (Exception) { }
            if (accent == null) accent = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 251, 114, 153));
            foreach (var btn in catButtons)
            {
                var c = btn.Tag as LiveHomeCategory;
                var border = btn.Content as Border;
                var text = border?.Child as TextBlock;
                if (border == null || text == null || c == null) continue;
                bool selected = c.name == cat.name;
                border.Background = selected ? accent : new SolidColorBrush(Windows.UI.Colors.Transparent);
                if (selected) text.Foreground = new SolidColorBrush(Windows.UI.Colors.White);
                else text.ClearValue(TextBlock.ForegroundProperty);
            }
        }

        private async void CatButton_Click(object sender, RoutedEventArgs e)
        {
            var cat = (sender as Button)?.Tag as LiveHomeCategory;
            if (cat == null || currentCategory == cat) return;
            currentCategory = cat;
            SelectCategoryVisual(cat, true);
            await ResetAndLoadRoomsAsync();
        }

        private async Task ResetAndLoadRoomsAsync()
        {
            page = 1;
            roomSeen.Clear();
            rooms.Clear();
            txtEmpty.Visibility = Visibility.Collapsed;
            btn_LoadMore.Visibility = Visibility.Collapsed;
            await LoadRoomsAsync();
        }

        private async Task LoadRoomsAsync()
        {
            if (loadingRooms) return;
            loadingRooms = true;
            bool firstPage = page == 1;
            try
            {
                if (!firstPage) btn_LoadMore.Content = "正在加载…";
                var cat = currentCategory ?? new LiveHomeCategory() { name = "推荐", area_id = 0, parent_id = 0 };
                JObject obj;
                bool hasMore = false;
                JArray list;
                if (cat.isRecommend)
                {
                    obj = await WebAuth.GetJsonAsync("https://api.live.bilibili.com/room/v1/room/get_user_recommend?page=" + page + "&page_size=30", false);
                    list = (int?)obj["code"] == 0 ? (obj["data"] as JArray ?? new JArray()) : new JArray();
                    hasMore = list.Count >= 20 && page < 6;
                }
                else
                {
                    obj = await WebAuth.GetJsonAsync("https://api.live.bilibili.com/room/v3/Area/getRoomList?area_id=" + cat.area_id + "&parent_area_id=" + cat.parent_id + "&page=" + page + "&page_size=30&sort_type=online", false);
                    var data = obj["data"] as JObject;
                    list = (int?)obj["code"] == 0 ? (data?["list"] as JArray ?? new JArray()) : new JArray();
                    int count = (int?)data?["count"] ?? 0;
                    hasMore = list.Count >= 20 && (count == 0 || page * 30 < count);
                }
                if ((int?)obj["code"] != 0)
                {
                    if (firstPage) Utils.ShowMessageToast((string)obj["message"] ?? "读取直播列表失败");
                    hasMore = false;
                }
                foreach (var it in list.OfType<JObject>())
                {
                    var room = MapRoom(it);
                    if (room != null && roomSeen.Add(room.roomid)) rooms.Add(room);
                }
                if (firstPage && rooms.Count == 0)
                {
                    txtEmpty.Visibility = Visibility.Visible;
                }
                page++;
                btn_LoadMore.Visibility = hasMore && rooms.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
                btn_LoadMore.Content = "加载更多";
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取直播房间列表失败", LogType.ERROR, ex);
                if (firstPage) Utils.ShowMessageToast("读取直播列表失败，请检查网络连接");
                btn_LoadMore.Content = "加载失败，点击重试";
                btn_LoadMore.Visibility = rooms.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            finally
            {
                loadingRooms = false;
            }
        }

        private static string FormatOnline(long online)
        {
            if (online >= 10000) return (online / 10000.0).ToString("0.#") + "万";
            return online.ToString();
        }

        private static LiveHomeRoom MapRoom(JObject it)
        {
            int roomid = (int?)it["roomid"] ?? (int?)it["room_id"] ?? 0;
            if (roomid <= 0) return null;
            string cover = new[] { (string)it["show_cover"], (string)it["user_cover"], (string)it["cover"], (string)it["system_cover"], (string)it["room_cover"] }.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? "";
            long online = (long?)it["online"] ?? 0;
            string watched = (string)it["watched_show"]?["text_large"];
            string area = (string)it["area_v2_name"] ?? (string)it["areaName"] ?? (string)it["area_name"] ?? (string)it["parent_name"] ?? "";
            return new LiveHomeRoom()
            {
                roomid = roomid,
                title = (string)it["title"] ?? (string)it["room_title"] ?? "",
                uname = (string)it["uname"] ?? (string)it["name"] ?? "",
                face = (string)it["face"] ?? (string)it["cover_from_user"] ?? "",
                cover = cover,
                areaName = area,
                online = online,
                online_str = string.IsNullOrEmpty(watched) ? FormatOnline(online) : watched
            };
        }

        private async Task LoadFollowAsync()
        {
            try
            {
                if (!WebAuth.IsLogin())
                {
                    followPanel.Visibility = Visibility.Collapsed;
                    return;
                }
                var result = await new LiveCenter().GetFollowing(1);
                if (result.success && result.data != null && result.data.Live.Count > 0)
                {
                    followList.ItemsSource = result.data.Live;
                    followCount.Text = "· " + result.data.Live.Count + " 人正在直播";
                    followPanel.Visibility = Visibility.Visible;
                    await Task.Delay(50);
                    UpdateFollowArrows();
                    UpdateArrows(catScroll, btnCatLeft, btnCatRight);
                }
                else
                {
                    followPanel.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取直播关注失败", LogType.ERROR, ex);
                followPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void UpdateFollowArrows()
        {
            UpdateArrows(followScroll, btnFollowLeft, btnFollowRight);
        }

        private static void UpdateArrows(ScrollViewer sv, Button left, Button right)
        {
            if (sv == null) return;
            if (left != null) left.Visibility = sv.HorizontalOffset > 1 ? Visibility.Visible : Visibility.Collapsed;
            if (right != null) right.Visibility = sv.HorizontalOffset < sv.ScrollableWidth - 1 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void FollowScroll_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            UpdateFollowArrows();
        }

        private void FollowScroll_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateFollowArrows();
        }

        private void CatScroll_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            UpdateArrows(catScroll, btnCatLeft, btnCatRight);
        }

        private void CatScroll_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateArrows(catScroll, btnCatLeft, btnCatRight);
            UpdateRoomCardSize(e.NewSize.Width);
        }

        private void Scroll_ManipulationDelta(object sender, ManipulationDeltaRoutedEventArgs e)
        {
            var sv = sender as ScrollViewer;
            if (sv == null) return;
            double next = sv.HorizontalOffset - e.Delta.Translation.X;
            next = Math.Max(0, Math.Min(next, Math.Max(0, sv.ScrollableWidth)));
            sv.ChangeView(next, null, null, true);
            e.Handled = true;
        }

        private void FollowLeft_Click(object sender, RoutedEventArgs e)
        {
            followScroll.ChangeView(Math.Max(0, followScroll.HorizontalOffset - 320), null, null, true);
        }

        private void FollowRight_Click(object sender, RoutedEventArgs e)
        {
            followScroll.ChangeView(Math.Min(followScroll.ScrollableWidth, followScroll.HorizontalOffset + 320), null, null, true);
        }

        private void CatLeft_Click(object sender, RoutedEventArgs e)
        {
            catScroll.ChangeView(Math.Max(0, catScroll.HorizontalOffset - 220), null, null, true);
        }

        private void CatRight_Click(object sender, RoutedEventArgs e)
        {
            catScroll.ChangeView(Math.Min(catScroll.ScrollableWidth, catScroll.HorizontalOffset + 220), null, null, true);
        }

        private void UpdateRoomCardSize(double width)
        {
            if (width <= 0) return;
            int columns = Math.Max(1, Math.Min(6, (int)(width / 270)));
            double w = Math.Max(150, Math.Floor((width - 8) / columns) - 6);
            borWidth.Width = w;
            borWidth.Height = Math.Round(w * 9 / 16);
        }

        private void RoomsGrid_ItemClick(object sender, ItemClickEventArgs e)
        {
            var room = e.ClickedItem as LiveHomeRoom;
            if (room != null)
            {
                MessageCenter.SendNavigateTo(NavigateMode.Play, typeof(LiveRoomPage), room.roomid);
            }
        }

        private void FollowRoom_Click(object sender, RoutedEventArgs e)
        {
            var tag = (sender as FrameworkElement)?.Tag;
            int roomid;
            if (tag != null && int.TryParse(tag.ToString(), out roomid) && roomid > 0)
            {
                MessageCenter.SendNavigateTo(NavigateMode.Play, typeof(LiveRoomPage), roomid);
            }
        }

        private void BtnTopbar_MyFeed_Click(object sender, RoutedEventArgs e)
        {
            var tag = (sender as FrameworkElement)?.Tag?.ToString();
            var type = string.IsNullOrEmpty(tag) ? null : Type.GetType(tag);
            if (type != null) MessageCenter.SendNavigateTo(NavigateMode.Info, type);
        }

        private void BtnAllParts_Click(object sender, RoutedEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(LivePartPage));
        }

        private void BtnAllFollow_Click(object sender, RoutedEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(LiveFeedPage));
        }

        private async void btn_LoadMore_Click(object sender, RoutedEventArgs e)
        {
            if (loadingRooms) return;
            if (page == 1 && rooms.Count == 0) page = 1;
            await LoadRoomsAsync();
        }

        private async void b_btn_Refresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadAllAsync();
        }
    }
}
