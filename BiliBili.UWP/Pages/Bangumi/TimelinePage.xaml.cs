using BiliBili.UWP.Models;
using BiliBili.UWP.Helper;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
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
    public sealed partial class TimelinePage : Page
    {
        public TimelinePage()
        {
            this.InitializeComponent();
            this.NavigationCacheMode = NavigationCacheMode.Required;
        }
        protected async override void OnNavigatedTo(NavigationEventArgs e)
        {
            if (this.Frame.Name == "bg_Frame")
            {
                g.Background = null;
            }
            if (SettingHelper.Get_RefreshButton() && SettingHelper.IsPc())
            {
                b_btn_Refresh.Visibility = Visibility.Visible;
            }
            else
            {
                b_btn_Refresh.Visibility = Visibility.Collapsed;
            }
            if (e.NavigationMode== NavigationMode.New)
            {
                await Task.Delay(200);
                if (e.Parameter!=null)
                {
                    if ((e.Parameter as object[]).Length!=0)
                    {
                        cb_OrderBy.SelectedIndex = (int)(e.Parameter as object[])[0];
                    }
                    else
                    {
                        cb_OrderBy.SelectedIndex = 0;
                    }
                }
                else
                {
                    cb_OrderBy.SelectedIndex = 0;
                }
                if (this.DataContext!=null)
                {
                    GeneralTransform generalTransform = st.TransformToVisual(gv_today);
                    Point point = generalTransform.TransformPoint(new Point(0, 0));

                    sv.ChangeView(null, Math.Abs(point.Y), null);
                }
            }
        }
        
        private async void LaodTimeline()
        {
            try
            {
                pr_Load.Visibility = Visibility.Visible;
                string types = "1-6";
                HashSet<int> mine = null;
                switch (cb_OrderBy.SelectedIndex)
                {
                    case 0: types = "1-6"; break;
                    case 1:
                        types = "1-6";
                        if (WebAuth.IsLogin())
                        {
                            try
                            {
                                var fobj = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/space/bangumi/follow/list?type=1&follow_status=0&pn=1&ps=100&vmid=" + WebAuth.Uid, false);
                                mine = new HashSet<int>(((fobj["data"]?["list"] as JArray ?? new JArray()).OfType<JObject>()).Select(x => (int?)x["season_id"] ?? 0));
                            }
                            catch (Exception) { mine = null; }
                        }
                        break;
                    case 2: types = "1"; break;
                    case 3: types = "4"; break;
                }
                var groups = await ModernBangumi.GetTimelineGroupsAsync(types);
                var model = new AllTimeLineModel();
                var dayMap = new Dictionary<DateTime, AllTimeLineModel>();
                for (int d = -6; d <= 6; d++)
                {
                    var dt = DateTime.Now.Date.AddDays(d);
                    var w = GetWeek(dt);
                    var day = new AllTimeLineModel() { Week = w[0], WeekStr = w[1], Date = w[2], ls = new List<TimeLineModel>() };
                    dayMap[dt] = day;
                    if (d == 0) model.today = day;
                    else if (d == 1) model.next1 = day;
                    else if (d == 2) model.next2 = day;
                    else if (d == 3) model.next3 = day;
                    else if (d == 4) model.next4 = day;
                    else if (d == 5) model.next5 = day;
                    else if (d == 6) model.next6 = day;
                    else if (d == -6) model.per1 = day;
                    else if (d == -5) model.per2 = day;
                    else if (d == -4) model.per3 = day;
                    else if (d == -3) model.per4 = day;
                    else if (d == -2) model.per5 = day;
                    else if (d == -1) model.per6 = day;
                }
                foreach (var group in groups.OfType<JObject>())
                {
                    foreach (var ep in (group["episodes"] as JArray ?? new JArray()).OfType<JObject>())
                    {
                        int sid = (int?)ep["season_id"] ?? 0;
                        if (mine != null && !mine.Contains(sid)) continue;
                        long pubTs = (long?)ep["pub_ts"] ?? 0;
                        if (pubTs <= 0) continue;
                        DateTime pubDate = DateTimeOffset.FromUnixTimeSeconds(pubTs).ToLocalTime().Date;
                        AllTimeLineModel day;
                        if (!dayMap.TryGetValue(pubDate, out day)) continue;
                        string cover = (string)ep["cover"] ?? "";
                        var item = new TimeLineModel()
                        {
                            title = (string)ep["title"] ?? "",
                            season_id = sid,
                            ep_index = (string)ep["pub_index"] ?? "",
                            pub_date = pubDate.ToString("yyyy-MM-dd"),
                            date = pubTs,
                            badge = (string)ep["badge"] ?? "",
                            ontime = (string)ep["pub_time"] ?? "",
                            season_status = (int?)ep["season_status"] ?? 0,
                            code = 0
                        };
                        if (!string.IsNullOrEmpty(cover)) item.cover = cover;
                        day.ls.Add(item);
                    }
                }
                this.DataContext = model;
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取放送表失败", LogType.ERROR, ex);
                if (ex.HResult == -2147012867 || ex.HResult == -2147012889)
                {
                    Utils.ShowMessageToast("无法连接服务器，请检查你的网络连接", 3000);
                }
                else
                {
                    Utils.ShowMessageToast("读取放送表失败了", 3000);
                }
            }
            finally
            {
                pr_Load.Visibility = Visibility.Collapsed;
                await Task.Delay(300);
                try
                {
                    GeneralTransform generalTransform = st.TransformToVisual(gv_today);
                    Point point = generalTransform.TransformPoint(new Point(0, 0));
                    sv.ChangeView(null, Math.Abs(point.Y), null);
                }
                catch (Exception) { }
            }
        }
        private string[] GetWeek(DateTime dt)
        {
            string[] str = new string[3];
            switch (dt.DayOfWeek)
            {
                case DayOfWeek.Monday:
                    str[0] = "周一";
                    str[1] = "月";
                    break;
                case DayOfWeek.Tuesday:
                    str[0] = "周二";
                    str[1] = "火";
                    
                    break;
                case DayOfWeek.Wednesday:
                    str[0] = "周三";
                    str[1] = "水";
                    break;
                case DayOfWeek.Thursday:
                    str[0] = "周四";
                    str[1] = "木";
                    break;
                case DayOfWeek.Friday:
                    str[0] = "周五";
                    str[1] = "金";
                    break;
                case DayOfWeek.Saturday:
                    str[0] = "周六";
                    str[1] = "土";
                    break;
                case DayOfWeek.Sunday:
                    str[0] = "周日";
                    str[1] = "日";
                    break;
                default:
                    break;
            }
            str[2] = dt.Month + "月" + dt.Day + "日";
            if (dt.Date==DateTime.Now.Date)
            {
                str[2] = "今天";
            }
            if (dt.Date == DateTime.Now.AddDays(-1).Date)
            {
                str[2] = "昨天";
            }
            if (dt.Date == DateTime.Now.AddDays(1).Date)
            {
                str[2] = "明天";
            }
            return str;
        }


        private void btn_Back_Click(object sender, RoutedEventArgs e)
        {
            if (this.Frame.CanGoBack)
            {
                this.Frame.GoBack();
            }
        }

        private void cb_OrderBy_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cb_OrderBy.SelectedIndex!=-1)
            {
                LaodTimeline();
            }
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {

            int w = Convert.ToInt32(this.ActualWidth/ 120);

            if (this.ActualWidth <= 500)
            {
               
                ViewBox2_num.Width = ActualWidth / 3 - 15;
            }
            else
            {

                ViewBox2_num.Width = ActualWidth / w - 13;
            }



        }

        private void gv1_ItemClick(object sender, ItemClickEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(BanInfoPage), (e.ClickedItem as TimeLineModel).season_id);
            
        }

        private void b_btn_Refresh_Click(object sender, RoutedEventArgs e)
        {
            cb_OrderBy.SelectedIndex = -1;
            cb_OrderBy.SelectedIndex = 0;
        }
    }
}
