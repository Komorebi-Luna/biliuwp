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
    public sealed partial class TopicPage : Page
    {
        public TopicPage()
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

        bool IsLoading, hasMore = true;
        int offset;
        readonly HashSet<long> shown = new HashSet<long>();
        private async void GetTopic()
        {
            if (IsLoading || !hasMore) return;
            IsLoading = true;
            pr_Load.Visibility = Visibility.Visible;
            btn_More_Video.IsEnabled = false;
            btn_More_Video.Content = "正在读取…";
            try
            {
                var response = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/topic/pub/search?keywords=&page_size=20&page_num=" +
                    (offset / 20 + 1) + "&offset=" + offset);
                if ((int?)response["code"] != 0 || !(response["data"] is JObject data) || !(data["topic_items"] is JArray rows))
                {
                    btn_More_Video.Content = "读取话题失败，点击重试";
                    return;
                }
                int before = shown.Count;
                foreach (var row in rows.OfType<JObject>())
                {
                    long id = ClientData7.Number(row["id"]);
                    string title = (string)row["name"];
                    if (id <= 0 || string.IsNullOrWhiteSpace(title) || !shown.Add(id)) continue;
                    grid_View.Items.Add(new TopicModel {
                        title = "#" + title + "#", description = (string)row["description"],
                        stats = (string)row["stat_desc"], link = "https://www.bilibili.com/v/topic/detail/?topic_id=" + id
                    });
                }
                int next = (int?)data["page_info"]?["offset"] ?? offset + rows.Count;
                hasMore = next > offset && shown.Count > before && ((bool?)data["page_info"]?["has_more"] ?? rows.Count >= 20);
                offset = next;
                btn_More_Video.Content = hasMore ? "加载更多" : shown.Count == 0 ? "暂无话题，点击刷新" : "已加载全部话题";
            }
            catch (Exception) { btn_More_Video.Content = "网络异常，点击重试"; }
            finally
            {
                IsLoading = false;
                btn_More_Video.IsEnabled = hasMore || shown.Count == 0;
                pr_Load.Visibility = Visibility.Collapsed;
            }
        }

        private void btn_More_Video_Click(object sender, RoutedEventArgs e)
        {
            if (shown.Count == 0) hasMore = true;
            GetTopic();
        }

        private async void list_Topic_ItemClick(object sender, ItemClickEventArgs e)
        {
            if (!(e.ClickedItem is TopicModel item)) return;
            try { if (await Windows.System.Launcher.LaunchUriAsync(new Uri(item.link))) return; }
            catch (Exception) { }
            Utils.ShowMessageToast("无法打开话题详情，请检查默认浏览器");
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            int i = Math.Max(1, (int)(ActualWidth / 360));
            bor_Width.Width = Math.Max(1, ActualWidth / i - 18);
        }

        private void sv_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if (!e.IsIntermediate && sv.ScrollableHeight > 0 && sv.VerticalOffset >= sv.ScrollableHeight - 1) GetTopic();
        }

        private void b_btn_Refresh_Click(object sender, RoutedEventArgs e)
        {
            if (IsLoading) return;
            grid_View.Items.Clear();
            shown.Clear();
            offset = 0;
            hasMore = true;
            GetTopic();
        }
    }

    public class TopicModel
    {
        public string title { get; set; }
        public string description { get; set; }
        public string stats { get; set; }
        public string link { get; set; }
    }
}
