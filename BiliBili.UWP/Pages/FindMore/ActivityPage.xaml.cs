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

        bool IsLoading, finished;
        int page = 1;
        private async void GetTopic()
        {
            if (IsLoading || finished) return;
            try
            {
                IsLoading = true;
                btn_More_Video.Visibility = Visibility.Collapsed;
                pr_Load.Visibility = Visibility.Visible;
                var url = $"https://api.bilibili.com/x/activity/page/list?plat=1,3&mold=0&http=3&pn={page}&ps=20";
                var root = await WebAuth.GetJsonAsync(url, false);
                if ((int?)root["code"] != 0) throw new InvalidOperationException((string)root["message"] ?? "活动接口返回失败");
                var list = root["data"]?["list"] as JArray ?? new JArray();
                if (page == 1) grid_View.Items.Clear();
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                foreach (var row in list.OfType<JObject>())
                {
                    var link = ClientData7.ImageUrl((string)row["pc_url"]);
                    if (string.IsNullOrWhiteSpace(link)) link = ClientData7.ImageUrl((string)row["h5_url"]);
                    if (string.IsNullOrWhiteSpace(link)) continue;
                    grid_View.Items.Add(new ActivityModel
                    {
                        title = (string)row["name"] ?? (string)row["page_name"] ?? "活动",
                        cover = (string)row["pc_cover"] ?? (string)row["h5_cover"] ?? "",
                        link = link,
                        status = ClientData8.ActivityStatus(now, (long?)row["stime"] ?? 0, (long?)row["etime"] ?? 0)
                    });
                }
                finished = list.Count < 20 || page * 20 >= ((int?)root["data"]?["total"] ?? int.MaxValue);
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
                btn_More_Video.Visibility = finished ? Visibility.Collapsed : Visibility.Visible;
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

        private async void list_Topic_ItemClick(object sender, ItemClickEventArgs e)
        {
            var link = (e.ClickedItem as ActivityModel)?.link;
            if (!Uri.TryCreate(link, UriKind.Absolute, out var uri) || (uri.Scheme != "https" && uri.Scheme != "http")) return;
            try
            {
                if (await Windows.System.Launcher.LaunchUriAsync(uri)) return;
            }
            catch (Exception) { }
            Utils.ShowMessageToast("无法打开活动页面");
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            int i = Convert.ToInt32(this.ActualWidth / 400);
            bor_Width.Width = Math.Max(1, this.ActualWidth / Math.Max(1, i) - 12);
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
            if (IsLoading) return;
            finished = false;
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
        public string status { get; set; }
    }
}
