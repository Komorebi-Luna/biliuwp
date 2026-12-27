using BiliBili.UWP.Helper;
using BiliBili.UWP.Models;
using BiliBili.UWP.Pages;
using BiliBili.UWP.Controls;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace BiliBili.UWP.Views
{
    public sealed partial class AttentionPage : Page
    {
        public AttentionPage()
        {
            this.InitializeComponent();
            this.NavigationCacheMode = NavigationCacheMode.Enabled;
        }

        protected async override void OnNavigatedTo(NavigationEventArgs e)
        {
            if (SettingHelper.Get_RefreshButton() && SettingHelper.IsPc())
            {
                b_btn_Refresh.Visibility = Visibility.Visible;
            }
            else
            {
                b_btn_Refresh.Visibility = Visibility.Collapsed;
            }

            if (e.NavigationMode == NavigationMode.New)
            {
                await Task.Delay(100);
                MessageCenter.Logined -= MessageCenter_Logined;
                MessageCenter.Logined += MessageCenter_Logined;
                if (!WebAuth.IsLogin())
                {
                    DT_noLogin.Visibility = Visibility.Visible;
                    pivot.Visibility = Visibility.Collapsed;
                    b_btn_Refresh.Visibility = Visibility.Collapsed;
                }
                else
                {
                    pivot.Visibility = Visibility.Visible;
                    DT_noLogin.Visibility = Visibility.Collapsed;
                    if (ls_video.Count() == 0)
                    {
                        GetDynamicVideos();
                    }
                }
            }
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            MessageCenter.Logined -= MessageCenter_Logined;
            base.OnNavigatedFrom(e);
        }

        private void MessageCenter_Logined()
        {
            if (WebAuth.IsLogin())
            {
                DT_noLogin.Visibility = Visibility.Collapsed;
                pivot.Visibility = Visibility.Visible;
                ls_video.ClearData();
                ls_dynamic.ClearData();
                GetDynamicVideos();
            }
        }

        bool _Loading = false;
        private async void GetDynamicVideos()
        {
            if (_Loading) return;
            try
            {
                _Loading = true;
                pr_Load.Visibility = Visibility.Visible;
                string offset = ls_video.GetLastDynamicId();
                var url = "https://api.bilibili.com/x/polymer/web-dynamic/v1/feed/all?timezone_offset=-480&type=video&page=1&offset=" + Uri.EscapeDataString(offset ?? "");
                var obj = await WebAuth.GetJsonAsync(url, true);
                if ((int?)obj["code"] == 0)
                {
                    var page = ModernDynamic.ParseResponse(obj);
                    if (page.Items.Count == 0 && IsEmptyOffset(offset))
                    {
                        // 部分账号视频动态为空时退回综合动态里的视频卡片
                        var obj2 = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/polymer/web-dynamic/v1/feed/all?timezone_offset=-480&type=all&page=1&offset=", true);
                        page = ModernDynamic.ParseResponse(obj2);
                        page.Items = page.Items.Where(x => !string.IsNullOrEmpty(x.VideoTitle)).ToList();
                    }
                    if (page.Items.Count == 0)
                    {
                        Utils.ShowMessageToast("没有更多动态了");
                        ls_video.SetPage(page.Offset, false);
                        return;
                    }
                    ls_video.LoadData(new ObservableCollection<ModernDynamicItem>(page.Items));
                    ls_video.SetPage(page.Offset, page.HasMore);
                }
                else
                {
                    Utils.ShowMessageToast((string)obj["message"] ?? "读取视频动态失败");
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取视频动态失败", LogType.ERROR, ex);
                Utils.ShowMessageToast("读取视频动态失败，请检查网络连接", 3000);
            }
            finally
            {
                _Loading = false;
                pr_Load.Visibility = Visibility.Collapsed;
            }
        }

        static bool IsEmptyOffset(string offset)
        {
            return string.IsNullOrEmpty(offset) || offset == "0";
        }

        private async void User_Login_Click(object sender, RoutedEventArgs e)
        {
            LoginDialog loginDialog = new LoginDialog();
            await loginDialog.ShowAsync();
        }

        private void b_btn_Refresh_Click(object sender, RoutedEventArgs e)
        {
            if (pivot.SelectedIndex == 0)
            {
                ls_video.ClearData();
                GetDynamicVideos();
            }
            if (pivot.SelectedIndex == 1)
            {
                ls_dynamic.ClearData();
                GetDynamic();
            }
            if (pivot.SelectedIndex == 2)
            {
                ls_hot.ClearData();
                _pageHot = 1;
                GetHot();
            }
        }

        private void pivot_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (pivot.SelectedIndex == 1 && ls_dynamic.Count() == 0)
            {
                GetDynamic();
            }
            if (pivot.SelectedIndex == 2 && ls_hot.Count() == 0)
            {
                GetHot();
            }
        }

        bool _loadDynamic = false;
        private async void GetDynamic()
        {
            if (_loadDynamic) return;
            try
            {
                pr_Load.Visibility = Visibility.Visible;
                _loadDynamic = true;
                string offset = ls_dynamic.GetLastDynamicId();
                var url = "https://api.bilibili.com/x/polymer/web-dynamic/v1/feed/all?timezone_offset=-480&type=all&page=1&offset=" + Uri.EscapeDataString(offset ?? "");
                var obj = await WebAuth.GetJsonAsync(url, true);
                if ((int?)obj["code"] == 0)
                {
                    var page = ModernDynamic.ParseResponse(obj);
                    if (page.Items.Count == 0)
                    {
                        Utils.ShowMessageToast("没有更多动态了");
                        ls_dynamic.SetPage(page.Offset, false);
                        return;
                    }
                    ls_dynamic.LoadData(new ObservableCollection<ModernDynamicItem>(page.Items));
                    ls_dynamic.SetPage(page.Offset, page.HasMore);
                }
                else
                {
                    Utils.ShowMessageToast((string)obj["message"] ?? "读取综合动态失败");
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取综合动态失败", LogType.ERROR, ex);
                Utils.ShowMessageToast("读取综合动态失败，请检查网络连接");
            }
            finally
            {
                _loadDynamic = false;
                pr_Load.Visibility = Visibility.Collapsed;
            }
        }

        int _pageHot = 1;
        bool _loadHot = false;
        private async void GetHot()
        {
            try
            {
                pr_Load.Visibility = Visibility.Visible;
                _loadHot = true;
                var url = "https://api.vc.bilibili.com/dynamic_svr/v1/dynamic_svr/recommend?_device=android&appkey=4409e2ce8ffd12b8&build=5250000&mobi_app=android&page=" + _pageHot + "&platform=android&qn=32&src=bilih5&ts=" + ApiHelper.GetTimeSpan_2 + "&uid=" + WebAuth.Uid;
                var obj = await WebAuth.GetJsonAsync(url, false);
                if ((int?)obj["code"] == 0)
                {
                    var cards = new ObservableCollection<DynamicCardsModel>();
                    foreach (var item in (obj["data"]?["cards"] as JArray ?? new JArray()).OfType<JObject>())
                    {
                        var card = item.ToObject<DynamicCardsModel>();
                        if (card != null && card.desc != null && card.desc.type != 32) cards.Add(card);
                    }
                    ls_hot.LoadData(cards, _pageHot == 1);
                    _pageHot++;
                }
                else
                {
                    Utils.ShowMessageToast((string)obj["message"] ?? "读取热门动态失败");
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取热门动态失败", LogType.ERROR, ex);
                Utils.ShowMessageToast("读取热门动态失败");
            }
            finally
            {
                _loadHot = false;
                pr_Load.Visibility = Visibility.Collapsed;
            }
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
                ls_dynamic.ClearData();
                GetDynamic();
            }
        }

        private void DynamicControls_Refresh(object sender, EventArgs e)
        {
            ls_dynamic.ClearData();
            GetDynamic();
        }

        private void DynamicControls_LoadMore(object sender, string e)
        {
            GetDynamic();
        }

        private void ls_hot_Refresh(object sender, EventArgs e)
        {
            ls_hot.ClearData();
            _pageHot = 1;
            GetHot();
        }

        private void ls_hot_LoadMore(object sender, string e)
        {
            if (_loadHot) return;
            GetHot();
        }

        private void ls_video_Refresh(object sender, EventArgs e)
        {
            ls_video.ClearData();
            GetDynamicVideos();
        }

        private void ls_video_LoadMore(object sender, string e)
        {
            GetDynamicVideos();
        }
    }
}
