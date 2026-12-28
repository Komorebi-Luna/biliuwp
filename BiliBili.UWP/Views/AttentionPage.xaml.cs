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
using Windows.UI.Xaml.Media.Imaging;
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
                LoadSideAsync();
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
                LoadSideAsync();
            }
        }

        private static string FixUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return "";
            if (url.StartsWith("//")) return "https:" + url;
            if (url.StartsWith("http://")) return "https://" + url.Substring(7);
            return url;
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyResponsive(e.NewSize.Width);
        }

        private void ApplyResponsive(double w)
        {
            if (w <= 0) w = 1200;
            bool showLeft = WebAuth.IsLogin() && w >= 900;
            bool showRight = w >= 1180;
            leftCol.Width = new GridLength(showLeft ? 230 : 0);
            leftPanel.Visibility = showLeft ? Visibility.Visible : Visibility.Collapsed;
            rightCol.Width = new GridLength(showRight ? 260 : 0);
            rightPanel.Visibility = showRight ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void LoadSideAsync()
        {
            ApplyResponsive(ActualWidth);
            try
            {
                bool login = WebAuth.IsLogin();
                btnLeftLogin.Visibility = login ? Visibility.Collapsed : Visibility.Visible;
                if (login)
                {
                    txtMyName.Text = WebAuth.UserName;
                    txtMyUid.Text = "UID: " + WebAuth.Uid;
                    var face = FixUrl(WebAuth.Face);
                    if (!string.IsNullOrEmpty(face))
                    {
                        try { imgMyFace.ImageSource = new BitmapImage(new Uri(face)); } catch (Exception) { }
                    }
                    try
                    {
                        var stat = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/relation/stat?vmid=" + WebAuth.Uid, false);
                        if ((int?)stat["code"] == 0)
                        {
                            txtFollowing.Text = ((long?)stat["data"]?["following"] ?? 0).ToString();
                            txtFans.Text = ((long?)stat["data"]?["follower"] ?? 0).ToString();
                        }
                    }
                    catch (Exception) { }
                    await LoadFollowingAsync();
                }
                else
                {
                    txtMyName.Text = "未登录";
                    txtMyUid.Text = "登录后查看关注动态";
                    txtFollowing.Text = "0";
                    txtFans.Text = "0";
                    followGrid.ItemsSource = null;
                    followEmpty.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex) { LogHelper.WriteLog("读取动态侧栏失败", LogType.ERROR, ex); }
            await LoadHotAsync();
        }

        private async Task LoadFollowingAsync()
        {
            try
            {
                JObject obj = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/relation/followings?vmid=" + WebAuth.Uid + "&pn=1&ps=18&order=desc", true);
                if ((int?)obj["code"] != 0)
                    obj = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/relation/followings?vmid=" + WebAuth.Uid + "&pn=1&ps=18&order=desc", false);
                var list = new List<FollowUserItem>();
                if ((int?)obj["code"] == 0)
                {
                    foreach (var it in (obj["data"]?["list"] as JArray ?? new JArray()).OfType<JObject>())
                    {
                        list.Add(new FollowUserItem()
                        {
                            mid = (string)it["mid"] ?? "",
                            uname = (string)it["uname"] ?? "",
                            face = FixUrl((string)it["face"])
                        });
                    }
                }
                followGrid.ItemsSource = list;
                followEmpty.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取关注列表失败", LogType.ERROR, ex);
                followEmpty.Visibility = Visibility.Visible;
            }
        }

        private async Task LoadHotAsync()
        {
            try
            {
                var obj = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/web-interface/popular?pn=1&ps=10", false);
                var list = new List<HotVideoItem>();
                if ((int?)obj["code"] == 0)
                {
                    foreach (var it in (obj["data"]?["list"] as JArray ?? new JArray()).OfType<JObject>())
                    {
                        list.Add(new HotVideoItem()
                        {
                            bvid = (string)it["bvid"] ?? (string)it["aid"] ?? "",
                            title = (string)it["title"] ?? "",
                            cover = FixUrl((string)it["pic"]),
                            owner = (string)it["owner"]?["name"] ?? ""
                        });
                    }
                }
                hotList.ItemsSource = list;
            }
            catch (Exception ex) { LogHelper.WriteLog("读取热门推荐失败", LogType.ERROR, ex); }
        }

        private void FollowUser_ItemClick(object sender, ItemClickEventArgs e)
        {
            var item = e.ClickedItem as FollowUserItem;
            if (item != null && !string.IsNullOrEmpty(item.mid))
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(BiliBili.UWP.Pages.User.UserCenterPage), item.mid);
        }

        private void HotList_ItemClick(object sender, ItemClickEventArgs e)
        {
            var item = e.ClickedItem as HotVideoItem;
            if (item != null && !string.IsNullOrEmpty(item.bvid))
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), item.bvid);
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

    public class FollowUserItem
    {
        public string mid { get; set; }
        public string uname { get; set; }
        public string face { get; set; }
    }

    public class HotVideoItem
    {
        public string bvid { get; set; }
        public string title { get; set; }
        public string cover { get; set; }
        public string owner { get; set; }
    }
}
