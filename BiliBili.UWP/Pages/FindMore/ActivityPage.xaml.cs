using BiliBili.UWP.Helper;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.RegularExpressions;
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
    public sealed partial class ActivityPage : Page
    {
        public ActivityPage()
        {
            this.InitializeComponent();
            this.NavigationCacheMode = NavigationCacheMode.Required;
        }

        private void btn_Back_Click(object sender, RoutedEventArgs e)
        {
            if (this.Frame.CanGoBack)
            {
                this.Frame.GoBack();
            }
        }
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
            if (e.NavigationMode == NavigationMode.New)
            {
                GetTopic();
            }
        }

        bool IsLoading = true;
        int page = 1;
        private async void GetTopic()
        {
            try
            {
                IsLoading = true;
                btn_More_Video.Visibility = Visibility.Collapsed;
                pr_Load.Visibility = Visibility.Visible;
                var url = $"https://api.bilibili.com/x/activity/page/list?plat=1,3&mold=0&http=3&pn={page}&ps=20";
                var root = await WebAuth.GetJsonAsync(url, false);
                if ((int?)root["code"] != 0) throw new InvalidOperationException((string)root["message"] ?? "活动接口返回失败");
                var list = root["data"]?["list"] as JArray ?? new JArray();
                foreach (var row in list.OfType<JObject>())
                {
                    var link = (string)row["pc_url"] ?? (string)row["h5_url"] ?? "";
                    if (string.IsNullOrWhiteSpace(link)) continue;
                    grid_View.Items.Add(new ActivityModel
                    {
                        title = (string)row["name"] ?? (string)row["page_name"] ?? "活动",
                        cover = (string)row["pc_cover"] ?? (string)row["h5_cover"] ?? "",
                        link = link,
                        state = (int?)row["state"] ?? 0
                    });
                }
                page++;
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取活动中心失败", LogType.ERROR, ex);
                Utils.ShowMessageToast("活动中心读取失败，请稍后重试", 2500);
            }
            finally
            {
                IsLoading = false;
                btn_More_Video.Visibility = Visibility.Visible;
                pr_Load.Visibility = Visibility.Collapsed;
            }
        }

        private void btn_More_Video_Click(object sender, RoutedEventArgs e)
        {
            if (!IsLoading)
            {
                GetTopic();
            }
        }

        private void list_Topic_ItemClick(object sender, ItemClickEventArgs e)
        {
            if (Regex.IsMatch(((ActivityModel)e.ClickedItem).link, "/video/av(.*)?[/|+](.*)?"))
            {
                string a = Regex.Match(((ActivityModel)e.ClickedItem).link, "/video/av(.*)?[/|+](.*)?").Groups[1].Value;
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), a);
            }
            else
            {
                if (Regex.IsMatch(((ActivityModel)e.ClickedItem).link, @"live.bilibili.com/(.*?)"))
                {
                    string a = Regex.Match(((ActivityModel)e.ClickedItem).link + "a", "live.bilibili.com/(.*?)a").Groups[1].Value;
                    // livePlayVideo(a);
                }
                else
                {
                    this.Frame.Navigate(typeof(WebPage), new object[] { ((ActivityModel)e.ClickedItem).link });
                }
            }
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            int i = Convert.ToInt32(this.ActualWidth / 400);
            bor_Width.Width = this.ActualWidth / i - 12;
        }

        private void sv_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if (sv.VerticalOffset == sv.ScrollableHeight)
            {
                if (!IsLoading)
                {
                    GetTopic();
                }
            }
        }

        private void b_btn_Refresh_Click(object sender, RoutedEventArgs e)
        {
            page = 1;
            GetTopic();
        }
    }
    public class ActivityModel
    {

        public int code { get; set; }
        public List<ActivityModel> list { get; set; }
        public string title { get; set; }
        public string cover { get; set; }
        public string link { get; set; }
        public int state { get; set; }
        public Visibility state_0
        {
            get
            {
                if (state == 0)
                {
                    return Visibility.Visible;
                }
                else
                {
                    return Visibility.Collapsed;
                }
            }
        }
        public Visibility state_1
        {
            get
            {
                if (state == 1)
                {
                    return Visibility.Visible;
                }
                else
                {
                    return Visibility.Collapsed;
                }
            }
        }
    }
}
