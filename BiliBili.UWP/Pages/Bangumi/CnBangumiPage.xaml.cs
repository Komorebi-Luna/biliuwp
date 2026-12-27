using BiliBili.UWP.Models;
using BiliBili.UWP.Helper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

// “空白页”项模板在 http://go.microsoft.com/fwlink/?LinkId=234238 上有介绍

namespace BiliBili.UWP.Pages
{
    /// <summary>
    /// 可用于自身或导航至 Frame 内部的空白页。
    /// </summary>
    public sealed partial class CnBangumiPage : Page
    {
        public CnBangumiPage()
        {
            this.InitializeComponent();
            this.NavigationCacheMode = NavigationCacheMode.Required;
        }
        DispatcherTimer time;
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
            if (e.NavigationMode == NavigationMode.New && this.DataContext == null)
            {
                _footLoaded = false;
                LoadHome();
            }
            if (time == null)
            {
                time = new DispatcherTimer();
                time.Interval = new TimeSpan(0, 0, 3);
                time.Tick += Time_Tick;
                time.Start();
            }
        }
        private void Time_Tick(object sender, object e)
        {
            if (home_flipView.SelectedIndex == -1)
            {
                return;
            }
            int i = home_flipView.SelectedIndex;
            i++;
            if (i >= home_flipView.Items.Count)
            {
                i = 0;
            }
            home_flipView.SelectedIndex = i;
        }

        private async void LoadHome()
        {
            try
            {
                pr_Load.Visibility = Visibility.Visible;
                var m = await ModernBangumi.GetHomeAsync(4, false);
                if (m != null && m.result != null)
                {
                    sp_Home.DataContext = m.result;
                    this.DataContext = m.result;
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取番剧推荐失败", LogType.ERROR, ex);
                if (ex.HResult == -2147012867 || ex.HResult == -2147012889)
                {
                    Utils.ShowMessageToast("无法连接服务器，请检查你的网络连接", 3000);
                }
                else
                {
                    Utils.ShowMessageToast("读取推荐信息", 3000);
                }
            }
            finally
            {
                pr_Load.Visibility = Visibility.Collapsed;
                await LoadTjAsync();
            }
        }
        bool _footLoaded = false;
        private async Task LoadTjAsync()
        {
            if (_footLoaded)
            {
                return;
            }
            try
            {
                pr_Load.Visibility = Visibility.Visible;
                _loading = true;
                var list = await ModernBangumi.GetFootAsync(4);
                _footLoaded = true;
                list_ban_jp_foot.Items.Clear();
                foreach (var item in list)
                {
                    list_ban_jp_foot.Items.Add(item);
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取番剧推荐列表失败", LogType.ERROR, ex);
            }
            finally
            {
                _loading = false;
                pr_Load.Visibility = Visibility.Collapsed;
            }
        }
        private async void LoadTj()
        {
            await LoadTjAsync();
        }

        private void list_ban_jp_ItemClick(object sender, ItemClickEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(BanInfoPage), (e.ClickedItem as JpHomeModel).season_id.ToString());
        }

        private void list_ban_new_ItemClick(object sender, ItemClickEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(BanInfoPage), (e.ClickedItem as JpHomeModel).season_id.ToString());
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ViewBox2_num.Width = ActualWidth / 3 - 21;
        }

        private void btn_Banner_Click(object sender, RoutedEventArgs e)
        {
            string ban = Regex.Match(((sender as HyperlinkButton).DataContext as JpHomeModel).link, @"^http://bangumi.bilibili.com/anime/(.*?)$").Groups[1].Value;
            if (ban.Length != 0)
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(BanInfoPage), ban);
                return;
            }
            //
            string aid = Regex.Match(((sender as HyperlinkButton).DataContext as JpHomeModel).link, @"^http://www.bilibili.com/video/av(.*?)/$").Groups[1].Value;
            if (aid.Length != 0)
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), aid);
                return;
            }

            string aid2 = Regex.Match(((sender as HyperlinkButton).DataContext as JpHomeModel).link, @"^bilibili://video/(.*?)$").Groups[1].Value;
            if (aid2.Length != 0)
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), aid2);
                return;
            }

            string game = Regex.Match(((sender as HyperlinkButton).DataContext as JpHomeModel).link, @"^bilibili://game/(.*?)$").Groups[1].Value;
            if (game.Length != 0)
            {

                Utils.ShowMessageToast("不支持游戏链接跳转", 3000);
                return;
            }

            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(WebPage), ((sender as HyperlinkButton).DataContext as JpHomeModel).link);
        }

        private void btn_NewBan_Click(object sender, RoutedEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(TimelinePage),3);
        }

        private void btn_10Ban_Click(object sender, RoutedEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(Season.SeasonIndexPage), new Modules.Season.SeasonIndexParameter()
            {
                type = Modules.Season.IndexSeasonType.Guochuang
            });
            //MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(BanTagPage));
        }

        private void list_ban_jp_foot_ItemClick(object sender, ItemClickEventArgs e)
        {
            string ban = Regex.Match((e.ClickedItem as BanTJModel).link, @"^http://bangumi.bilibili.com/anime/(.*?)$").Groups[1].Value;
            if (ban.Length != 0)
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(BanInfoPage), ban);
                return;
            }
            //
            string aid = Regex.Match((e.ClickedItem as BanTJModel).link, @"^http://www.bilibili.com/video/av(.*?)/$").Groups[1].Value;
            if (aid.Length != 0)
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), aid);
                return;
            }

            string aid2 = Regex.Match((e.ClickedItem as BanTJModel).link, @"^bilibili://video/(.*?)$").Groups[1].Value;
            if (aid2.Length != 0)
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), aid2);
                return;
            }

            string game = Regex.Match((e.ClickedItem as BanTJModel).link, @"^bilibili://game/(.*?)$").Groups[1].Value;
            if (game.Length != 0)
            {

                Utils.ShowMessageToast("不支持游戏链接跳转", 3000);
                return;
            }

            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(WebPage), (e.ClickedItem as BanTJModel).link);
        }
        bool _loading = false;
        private void sv_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if (sv.VerticalOffset == sv.ScrollableHeight)
            {
                if (!_loading)
                {
                    LoadTj();
                }
            }
        }

        private void b_btn_Refresh_Click(object sender, RoutedEventArgs e)
        {
            _footLoaded = false;
            LoadHome();
        }

        private void PullToRefreshBox_RefreshInvoked(DependencyObject sender, object args)
        {
            _footLoaded = false;
            LoadHome();
        }
    }
}
