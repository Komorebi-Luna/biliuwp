using BiliBili.UWP.Helper;
using BiliBili.UWP.Pages;
using BiliBili.UWP.Pages.FindMore;
using BiliBili.UWP.Pages.User;
using BiliBili.UWP.Pages.Live;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Newtonsoft.Json.Linq;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace BiliBili.UWP.Controls
{
    public sealed class FeedColumns : Panel
    {
        protected override Size MeasureOverride(Size availableSize)
        {
            double width = double.IsInfinity(availableSize.Width) ? 1000 : availableSize.Width;
            var heights = new double[2];
            foreach (UIElement child in Children)
            {
                child.Measure(new Size(width / 2, double.PositiveInfinity));
                heights[heights[0] <= heights[1] ? 0 : 1] += child.DesiredSize.Height;
            }
            return new Size(width, Math.Max(heights[0], heights[1]));
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var heights = new double[2];
            double width = finalSize.Width / 2;
            foreach (UIElement child in Children)
            {
                int column = heights[0] <= heights[1] ? 0 : 1;
                child.Arrange(new Rect(column * width, heights[column], width, child.DesiredSize.Height));
                heights[column] += child.DesiredSize.Height;
            }
            return finalSize;
        }
    }

    public sealed partial class ModernDynamicControl : UserControl
    {
        public event EventHandler<string> LoadMore;
        public event EventHandler Refresh;
        ObservableCollection<ModernDynamicItem> _items = new ObservableCollection<ModernDynamicItem>();
        private int hydrateVersion;
        private readonly HashSet<string> hydrateTried = new HashSet<string>();
        public string Offset { get; set; }
        public bool HasMore { get; set; }

        private readonly ObservableCollection<ModernDynamicItem> rows = new ObservableCollection<ModernDynamicItem>();
        private bool wide, paired;
        private double coverWidth = 140;

        public void SetWide(bool value)
        {
            wide = value;
            UpdateColumns();
        }

        private void UpdateColumns()
        {
            bool next = wide && ActualWidth >= 840;
            double width = next && SettingHelper.LargeFeedCards ? Math.Min(356, Math.Floor((ActualWidth / 2 - 180) / 32) * 32) : 140;
            if (next == paired && width == coverWidth) return;
            coverWidth = width;
            paired = next;
            list_dynamic.Visibility = paired ? Visibility.Collapsed : Visibility.Visible;
            wideFeed.Visibility = paired ? Visibility.Visible : Visibility.Collapsed;
            rows.Clear();
            list_dynamic.ItemsSource = paired ? null : rows;
            wideCards.ItemsSource = paired ? rows : null;
            AppendRows(0);
        }

        private void AppendRows(int start)
        {
            for (int i = start; i < _items.Count; i++)
            {
                _items[i].CoverWidth = coverWidth;
                _items[i].ForwardWidth = coverWidth > 140 ? coverWidth : 356;
                rows.Add(_items[i]);
            }
        }

        public ModernDynamicControl()
        {
            this.InitializeComponent();
            list_dynamic.ItemsSource = rows;
            SizeChanged += (sender, args) => UpdateColumns();
        }

        public FrameworkElement FeedHeader
        {
            get => list_dynamic.Header as FrameworkElement;
            set => list_dynamic.Header = value;
        }

        public void GoToTop()
        {
            if (FeedHeader != null) FeedHeader.StartBringIntoView();
        }

        public void ClearData()
        {
            hydrateVersion++;
            hydrateTried.Clear();
            _items = new ObservableCollection<ModernDynamicItem>();
            rows.Clear();
            Offset = "";
            HasMore = false;
            btn_LoadMore.Visibility = Visibility.Collapsed;
        }

        public int Count()
        {
            return _items.Count;
        }

        public string GetLastDynamicId()
        {
            return Offset ?? "";
        }

        public void LoadData(ObservableCollection<ModernDynamicItem> items, bool needClear = false)
        {
            if (needClear)
            {
                _items = new ObservableCollection<ModernDynamicItem>();
                rows.Clear();
            }
            if (items != null)
            {
                int start = _items.Count;
                foreach (var item in items) _items.Add(item);
                if (_items.Count > start) AppendRows(start);
            }
            btn_LoadMore.Visibility = HasMore && _items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            HydrateMissingAsync(items, hydrateVersion);
        }

        private async void HydrateMissingAsync(IEnumerable<ModernDynamicItem> batch, int version)
        {
            try
            {
                if (batch == null) return;
                var targets = new List<ModernDynamicItem>();
                foreach (var it in batch)
                    if (ModernDynamic.NeedsHydration(it) && hydrateTried.Add(it.Id)) targets.Add(it);
                foreach (var it in targets.Take(12))
                {
                    if (version != hydrateVersion) return;
                    await ModernDynamic.HydrateItemAsync(it);
                    await Task.Delay(180);
                }
            }
            catch (Exception) { }
        }

        public void SetPage(string offset, bool hasMore)
        {
            Offset = offset ?? "";
            HasMore = hasMore;
            btn_LoadMore.Visibility = HasMore && _items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        public void DoRefresh()
        {
            Refresh?.Invoke(this, EventArgs.Empty);
        }

        private void btn_LoadMore_Click(object sender, RoutedEventArgs e)
        {
            if (HasMore)
            {
                LoadMore?.Invoke(this, Offset);
            }
        }

        private void Author_Click(object sender, RoutedEventArgs e)
        {
            var mid = (sender as FrameworkElement)?.Tag as string;
            if (!string.IsNullOrEmpty(mid))
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(UserCenterPage), mid);
            }
        }

        private void VideoMenu(object sender, Windows.UI.Xaml.Input.RightTappedRoutedEventArgs e)
        {
            var element = sender as FrameworkElement;
            if (element?.DataContext is ModernDynamicItem card && card.TargetType == "video")
                ShowVideoMenu(element, string.IsNullOrEmpty(card.TargetBvid) ? card.TargetId : card.TargetBvid, e);
        }

        internal static void ShowVideoMenu(FrameworkElement element, string id, Windows.UI.Xaml.Input.RightTappedRoutedEventArgs e)
        {
            if (element == null || string.IsNullOrEmpty(id) || !System.Text.RegularExpressions.Regex.IsMatch(id, "^(BV[a-zA-Z0-9]+|[0-9]+)$")) return;
            var url = "https://www.bilibili.com/video/" + (id.StartsWith("BV") ? id : "av" + id);
            var menu = new MenuFlyout();
            var open = new MenuFlyoutItem { Text = "打开视频" };
            open.Click += (s,a) => MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), id);
            var browser = new MenuFlyoutItem { Text = "在浏览器打开" };
            browser.Click += async (s,a) => {
                try { await Windows.System.Launcher.LaunchUriAsync(new Uri(url)); }
                catch (Exception) { Utils.ShowMessageToast("无法打开浏览器"); }
            };
            var copy = new MenuFlyoutItem { Text = "复制视频链接" };
            copy.Click += (s,a) => { try { Utils.SetClipboard(url); } catch (Exception) { Utils.ShowMessageToast("复制失败"); } };
            menu.Items.Add(open); menu.Items.Add(browser); menu.Items.Add(copy);
            e.Handled = true;
            menu.ShowAt(element, e.GetPosition(element));
        }

        private async void Like_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as FrameworkElement)?.DataContext as ModernDynamicItem;
            if (item == null || string.IsNullOrEmpty(item.Id)) return;
            if (!WebAuth.IsLogin())
            {
                if (await Utils.ShowLoginDialog())
                {
                    Utils.ShowMessageToast("请先登录");
                }
                return;
            }
            try
            {
                int up = item.Liked ? 2 : 1;
                var obj = await WebAuth.PostJsonAsync("https://api.bilibili.com/x/dynamic/feed/dyn/thumb?csrf=" + Uri.EscapeDataString(WebAuth.Csrf), new JObject()
                {
                    ["dyn_id_str"] = item.Id,
                    ["up"] = up,
                    ["spmid"] = "333.1369.0.0",
                    ["from_spmid"] = "333.999.0.0"
                });
                if ((int?)obj["code"] == 0)
                {
                    bool liked = !item.Liked;
                    item.SetCounts(Math.Max(0, item.LikeCount + (liked ? 1 : -1)), item.CommentCount, item.ForwardCount);
                    item.SetLiked(liked);
                }
                else
                {
                    Utils.ShowMessageToast((string)obj["message"] ?? "点赞失败");
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("动态点赞失败", LogType.ERROR, ex);
                Utils.ShowMessageToast("点赞失败，请检查网络连接");
            }
        }

        private void Share_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as FrameworkElement)?.DataContext as ModernDynamicItem;
            if (item == null || string.IsNullOrEmpty(item.Id)) return;
            try
            {
                Utils.SetClipboard(item.ShareUrl);
                Utils.ShowMessageToast("已复制动态链接，可在浏览器打开");
            }
            catch (Exception)
            {
                Utils.ShowMessageToast("复制失败");
            }
        }

        private async void Comment_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as FrameworkElement)?.DataContext as ModernDynamicItem;
            if (item == null || string.IsNullOrEmpty(item.Id)) return;
            try
            {
                await Windows.System.Launcher.LaunchUriAsync(new Uri(item.ShareUrl));
            }
            catch (Exception)
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(WebPage), item.ShareUrl);
            }
        }

        private void ForwardVideo_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as FrameworkElement)?.DataContext as ModernDynamicItem;
            if (item == null) return;
            OpenTarget(item.ForwardTargetType, item.ForwardTargetBvid, item.ForwardTargetId, item.ShareUrl);
        }

        private async void OpenTarget(string type, string bvid, string id, string fallbackUrl)
        {
            if (type == "pgc")
            {
                if (!string.IsNullOrEmpty(id)) MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(BanInfoPage), id);
                return;
            }
            if (type == "article")
            {
                if (!string.IsNullOrEmpty(id)) MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(ArticleContentPage), "https://www.bilibili.com/read/app/" + id);
                return;
            }
            if (type == "live")
            {
                if (!string.IsNullOrEmpty(id)) MessageCenter.SendNavigateTo(NavigateMode.Play, typeof(LiveRoomPage), id);
                return;
            }
            if (type == "browser")
            {
                string url = string.IsNullOrEmpty(id) ? fallbackUrl : id;
                if (!string.IsNullOrEmpty(url))
                {
                    try { await Windows.System.Launcher.LaunchUriAsync(new Uri(url)); }
                    catch (Exception) { MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(WebPage), url); }
                }
                return;
            }
            string videoId = !string.IsNullOrEmpty(bvid) ? bvid : id;
            if (!string.IsNullOrEmpty(videoId))
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), videoId);
            }
        }

        private void VideoCard_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as FrameworkElement)?.DataContext as ModernDynamicItem;
            if (item == null) return;
            OpenTarget(item.TargetType, item.TargetBvid, item.TargetId, item.ShareUrl);
        }
    }
}
