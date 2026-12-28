using BiliBili.UWP.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.UI.Popups;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;
using BiliBili.UWP.Helper;

// “空白页”项模板在 http://go.microsoft.com/fwlink/?LinkId=234238 上有介绍

namespace BiliBili.UWP.Pages
{
    /// <summary>
    /// 可用于自身或导航至 Frame 内部的空白页。
    /// </summary>
    public sealed partial class MyHistroryPage : Page
    {
        public MyHistroryPage()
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
        private int pageNum_His = 1;
        protected async override void OnNavigatedTo(NavigationEventArgs e)
        {
            await Task.Delay(200);
            if (e.NavigationMode == NavigationMode.New)
            {
                pageNum_His = 1;
                User_ListView_History.Items.Clear();
                LoadBackdropAsync();
                GetHistoryInfo();
            }
        }
        private void User_ListView_History_ItemClick(object sender, ItemClickEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), ((GetHistoryModel)e.ClickedItem).aid);
        }
        bool More = true;
        private void sv_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if ((sender as ScrollViewer).VerticalOffset == (sender as ScrollViewer).ScrollableHeight)
            {
                if (More)
                {
                    GetHistoryInfo();
                }
            }
        }

        private async void GetHistoryInfo()
        {
            try
            {
                More = false;
                pro_Load.Visibility = Visibility.Visible;


                List<GetHistoryModel> lsModel = await GetHistory(pageNum_His);
                if (lsModel != null)
                {
                    foreach (GetHistoryModel item in lsModel)
                    {
                        User_ListView_History.Items.Add(item);
                    }
                }
                else
                {
                    Utils.ShowMessageToast("加载完了...", 3000);
                }
                pageNum_His++;
            }
            catch (Exception ex)
            {
                await new MessageDialog(ex.Message).ShowAsync();
            }
            finally
            {
                pro_Load.Visibility = Visibility.Collapsed;
                More = true;
            }

        }
        private async void LoadBackdropAsync()
        {
            try
            {
                if (new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast) return;
                var photo = await SpaceInfo.GetTopPhotoAsync(WebAuth.Uid.ToString());
                if (!string.IsNullOrEmpty(photo))
                {
                    img_bg.Source = new Windows.UI.Xaml.Media.Imaging.BitmapImage(new Uri(photo));
                }
            }
            catch (Exception) { }
        }

        private static string FormatViewTime(long ts)
        {
            if (ts <= 0) return "";
            try
            {
                var dt = DateTimeOffset.FromUnixTimeSeconds(ts).ToLocalTime();
                var now = DateTimeOffset.Now;
                if (dt.Date == now.Date) return "今天 " + dt.ToString("HH:mm");
                if (dt.Date == now.Date.AddDays(-1)) return "昨天 " + dt.ToString("HH:mm");
                if (dt.Year == now.Year) return dt.ToString("MM-dd HH:mm");
                return dt.ToString("yyyy-MM-dd HH:mm");
            }
            catch (Exception) { return ""; }
        }

        private static string FormatProgress(int progress, int duration)
        {
            if (duration <= 0) return "";
            if (progress < 0) return "已看完";
            if (progress <= 0) return "";
            var ps = TimeSpan.FromSeconds(Math.Min(progress, duration));
            var ds = TimeSpan.FromSeconds(duration);
            string fmt = duration >= 3600 ? @"h\:mm\:ss" : @"mm\:ss";
            return "看到 " + ps.ToString(fmt) + " / " + ds.ToString(fmt);
        }

        long _viewAt = 0;
        long _max = 0;
        public async Task<List<GetHistoryModel>> GetHistory(int PageNum)
        {
            try
            {
                if (!WebAuth.IsLogin())
                {
                    Utils.ShowMessageToast("请先登录");
                    return null;
                }
                if (PageNum == 1)
                {
                    _viewAt = 0;
                    _max = 0;
                }
                var url = "https://api.bilibili.com/x/web-interface/history/cursor?max=" + _max + "&view_at=" + _viewAt + "&business=archive&ps=20";
                var obj = await WebAuth.GetJsonAsync(url, false);
                if ((int?)obj["code"] != 0)
                {
                    Utils.ShowMessageToast((string)obj["message"] ?? "读取历史记录失败");
                    return null;
                }
                var data = obj["data"] as JObject;
                var list = new List<GetHistoryModel>();
                foreach (var it in (data?["list"] as JArray ?? new JArray()).OfType<JObject>())
                {
                    string business = (string)it["history"]?["business"] ?? (string)it["business"];
                    if (!string.IsNullOrEmpty(business) && business != "archive") continue;
                    string oid = (string)it["history"]?["oid"] ?? (string)it["oid"] ?? "";
                    if (string.IsNullOrEmpty(oid)) continue;
                    long viewAt = (long?)it["view_at"] ?? 0;
                    int duration = (int?)it["duration"] ?? 0;
                    int progress = (int?)it["progress"] ?? -1;
                    list.Add(new GetHistoryModel()
                    {
                        aid = oid,
                        cover = (string)it["cover"] ?? "",
                        pic = (string)it["cover"] ?? "",
                        title = (string)it["title"] ?? "",
                        view_at = viewAt,
                        view_at_text = FormatViewTime(viewAt),
                        progress_text = FormatProgress(progress, duration),
                        owner = new GetHistoryModel() { name = (string)it["author_name"] ?? "" },
                        tname = (string)it["author_name"] ?? ""
                    });
                }
                var cursor = data?["cursor"] as JObject;
                _viewAt = (long?)cursor?["view_at"] ?? 0;
                _max = (long?)cursor?["max"] ?? 0;
                return list.Count == 0 ? null : list;
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取历史记录失败", LogType.ERROR, ex);
                return null;
            }
        }

        private async void btn_ClearHistory_Click(object sender, RoutedEventArgs e)
        {
            MessageDialog messageDialog = new MessageDialog("确定要清除全部历史记录吗？");
            messageDialog.Commands.Add(new UICommand("确认", async (value) =>
            {
                try
                {
                    var obj = await WebAuth.PostFormAsync("https://api.bilibili.com/x/v2/history/clear", new Dictionary<string, string>());
                    if ((int?)obj["code"] != 0)
                    {
                        Utils.ShowMessageToast((string)obj["message"] ?? "清除失败", 3000);
                        return;
                    }
                    User_ListView_History.Items.Clear();
                    pageNum_His = 1;
                    Utils.ShowMessageToast("清除完成", 3000);
                }
                catch (Exception)
                {
                    Utils.ShowMessageToast("清除失败", 3000);
                }
            }));
            messageDialog.Commands.Add(new UICommand("取消"));
            await messageDialog.ShowAsync();

            

        }

        private void btn_LoadMore_Click(object sender, RoutedEventArgs e)
        {
            if (More)
            {
                GetHistoryInfo();
            }
        }

        private void btn_Clear_Click(object sender, RoutedEventArgs e)
        {

        }
    }
}
