using BiliBili.UWP.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;
using Newtonsoft.Json;
using BiliBili.UWP.Modules;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using BiliBili.UWP.Modules.LiveModels;
using BiliBili.UWP.Modules.LiveCenterModels;

// “空白页”项模板在 http://go.microsoft.com/fwlink/?LinkId=234238 上有介绍

namespace BiliBili.UWP.Pages
{
    /// <summary>
    /// 可用于自身或导航至 Frame 内部的空白页。
    /// </summary>
    public sealed partial class LiveFeedPage : Page
    {
        LiveCenter liveCenter;
        public LiveFeedPage()
        {
            this.InitializeComponent();
            this.NavigationCacheMode = NavigationCacheMode.Required;
            liveCenter = new LiveCenter();
        }

        private void btn_Back_Click(object sender, RoutedEventArgs e)
        {
            if (this.Frame.CanGoBack)
            {
                this.Frame.GoBack();
            }
        }
        int _page = 1;
        bool _loading = false;
        bool _loadend = false;

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            if (SettingHelper.Get_RefreshButton() && SettingHelper.IsPc())
            {
                b_btn_Refresh.Visibility = Visibility.Visible;
            }
            else
            {
                b_btn_Refresh.Visibility = Visibility.Collapsed;
            }

            LoadData();
        }

        private readonly ObservableCollection<LivingModel> live = new ObservableCollection<LivingModel>();
        private readonly ObservableCollection<NotLivingModel> offline = new ObservableCollection<NotLivingModel>();
        private readonly HashSet<int> seen = new HashSet<int>();
        private int version;
        private bool failed;

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            ++version;
            _loadend = true;
            base.OnNavigatedFrom(e);
        }

        private void LoadData()
        {
            ++version;
            _page = 1;
            _loading = _loadend = failed = false;
            live.Clear();
            offline.Clear();
            seen.Clear();
            liveStrip.ItemsSource = live;
            liveCount.Text = "我的关注";
            list_Live.ItemsSource = live;
            list_UnLive.ItemsSource = offline;
            LoadNext();
        }

        private async void LoadNext()
        {
            if (_loading || _loadend) return;
            int current = version;
            _loading = true;
            pr_Load.Visibility = Visibility.Visible;
            btn_LoadMore.IsEnabled = false;
            btn_LoadMore.Content = "正在加载…";
            try
            {
                var result = await liveCenter.GetFollowing(_page);
                if (current != version) return;
                failed = !result.success;
                if (failed)
                {
                    btn_LoadMore.Content = result.message + " · 重新加载";
                    return;
                }
                int oldCount = seen.Count;
                foreach (var m in result.data.Live)
                    if (seen.Add(m.roomid)) live.Add(m);
                foreach (var m in result.data.Offline)
                    if (seen.Add(m.roomid)) offline.Add(m);
                liveCount.Text = "我的关注  ·  " + live.Count + " 人正在直播";
                _ = Dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Low, async () => { await Task.Delay(50); UpdateStripArrows(); });
                _page++;
                _loadend = !result.data.More || oldCount == seen.Count;
                btn_LoadMore.Content = !_loadend ? "加载更多" : seen.Count == 0 ? "暂无关注的主播" : "已加载全部关注";
            }
            finally
            {
                if (current == version)
                {
                    pr_Load.Visibility = Visibility.Collapsed;
                    _loading = false;
                    btn_LoadMore.IsEnabled = !_loadend;
                }
            }
        }

        private void sv_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if (!failed && sv.ScrollableHeight > 0 && sv.VerticalOffset >= sv.ScrollableHeight - 1) LoadNext();
        }

        private void list_Feed_ItemClick(object sender, ItemClickEventArgs e)
        {
            var m = e.ClickedItem as NotLivingModel;

            MessageCenter.SendNavigateTo(NavigateMode.Play, typeof(LiveRoomPage), m.roomid);
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            int columns = Math.Max(1, (int)(e.NewSize.Width / 280));
            bor_Width.Width = Math.Max(1, Math.Floor((e.NewSize.Width - 18) / columns) - 14);
            bor_Width.Height = Math.Round(bor_Width.Width * 9 / 16);
        }

        private void btn_LoadMore_Click(object sender, RoutedEventArgs e)
        {
            if (!_loading && !_loadend)
            {
                LoadNext();
            }
        }

        private void b_btn_Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void StripRoom_Click(object sender, RoutedEventArgs e)
        {
            int roomid;
            if (int.TryParse((sender as FrameworkElement)?.Tag?.ToString(), out roomid) && roomid > 0)
            {
                MessageCenter.SendNavigateTo(NavigateMode.Play, typeof(LiveRoomPage), roomid);
            }
        }

        private void UpdateStripArrows()
        {
            btnStripLeft.Visibility = stripScroll.HorizontalOffset > 1 ? Visibility.Visible : Visibility.Collapsed;
            btnStripRight.Visibility = stripScroll.HorizontalOffset < stripScroll.ScrollableWidth - 1 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Strip_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            UpdateStripArrows();
        }

        private void Strip_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateStripArrows();
        }

        private void Strip_ManipulationDelta(object sender, ManipulationDeltaRoutedEventArgs e)
        {
            double next = stripScroll.HorizontalOffset - e.Delta.Translation.X;
            next = Math.Max(0, Math.Min(next, Math.Max(0, stripScroll.ScrollableWidth)));
            stripScroll.ChangeView(next, null, null, true);
            e.Handled = true;
        }

        private void StripLeft_Click(object sender, RoutedEventArgs e)
        {
            stripScroll.ChangeView(Math.Max(0, stripScroll.HorizontalOffset - 300), null, null, true);
        }

        private void StripRight_Click(object sender, RoutedEventArgs e)
        {
            stripScroll.ChangeView(Math.Min(stripScroll.ScrollableWidth, stripScroll.HorizontalOffset + 300), null, null, true);
        }

        private void list_Live_ItemClick(object sender, ItemClickEventArgs e)
        {
            var m= e.ClickedItem as LivingModel;
            MessageCenter.SendNavigateTo(NavigateMode.Play, typeof(LiveRoomPage), m.roomid);
        }
    }
}
