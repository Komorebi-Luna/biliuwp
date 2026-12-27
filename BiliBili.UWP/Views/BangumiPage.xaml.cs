using BiliBili.UWP.Helper;
using BiliBili.UWP.Models;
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
using Newtonsoft.Json;
using BiliBili.UWP.Pages;
using System.Text.RegularExpressions;
using BiliBili.UWP.Pages.Season;
using BiliBili.UWP.Api.User;
using BiliBili.UWP.Api;
using Newtonsoft.Json.Linq;

// “空白页”项模板在 http://go.microsoft.com/fwlink/?LinkId=234238 上有介绍

namespace BiliBili.UWP.Views
{
    /// <summary>
    /// 可用于自身或导航至 Frame 内部的空白页。
    /// </summary>
    public sealed partial class BangumiPage : Page
    {
        public BangumiPage()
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
            if (e.NavigationMode == NavigationMode.New )
            {
                await Task.Delay(200);
                
                if (ApiHelper.IsLogin())
                {
                    
                    myban.Visibility = Visibility.Visible;
                    LoadMy();
                }
                else
                {
                    myban.Visibility = Visibility.Collapsed;
                    b_btn_Refresh.Visibility = Visibility.Collapsed;
                }
                if (list_ban_jp.ItemsSource == null)
                {
                    LoadHome();
                }
                
            }
            // await Task.Delay(200);
          

        }
        private async void LoadMy()
        {
            try
            {
                pr_Load.Visibility = Visibility.Visible;
                if (!WebAuth.IsLogin())
                {
                    myban.Visibility = Visibility.Collapsed;
                    return;
                }
                var url = "https://api.bilibili.com/x/space/bangumi/follow/list?type=1&follow_status=0&pn=1&ps=12&vmid=" + WebAuth.Uid;
                var obj = await WebAuth.GetJsonAsync(url, false);
                if ((int?)obj["code"] == 0)
                {
                    var list = obj["data"]?["list"] as JArray ?? new JArray();
                    var items = new List<FollowSeasonModel>();
                    foreach (var it in list.OfType<JObject>())
                    {
                        FollowSeasonModel m;
                        try { m = DisplayData.Season(it).ToObject<FollowSeasonModel>(); }
                        catch (Newtonsoft.Json.JsonException) { continue; }
                        if (m != null)
                        {
                            m.status = (int?)it["follow_status"] ?? 1;
                            items.Add(m);
                        }
                    }
                    list_ban_mine.ItemsSource = items.Take(9).ToList();
                }
                else
                {
                    Utils.ShowMessageToast(DisplayData.FollowError(obj));
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取我的追番失败", LogType.ERROR, ex);
                Utils.ShowMessageToast("读取追番失败了", 3000);
            }
            finally
            {
                pr_Load.Visibility = Visibility.Collapsed;
            }
        }

        static BangumiHomeModel ToHomeItem(JObject it)
        {
            int seasonId = (int?)it["season_id"] ?? 0;
            string cover = (string)it["cover"] ?? "";
            string indexShow = (string)it["index_show"] ?? "";
            string order = (string)it["order"] ?? "";
            double fav = 0;
            var m = System.Text.RegularExpressions.Regex.Match(order, @"([0-9]+(?:\.[0-9]+)?)\s*([万亿]?)");
            if (m.Success)
            {
                double.TryParse(m.Groups[1].Value, out fav);
                if (m.Groups[2].Value == "万") fav *= 10000;
                else if (m.Groups[2].Value == "亿") fav *= 100000000;
            }
            return new BangumiHomeModel()
            {
                season_id = seasonId,
                title = (string)it["title"] ?? "",
                cover = cover,
                newest_ep_index = indexShow.Replace("更新至", "").Replace("话", ""),
                favourites = ((long)fav).ToString(),
                desc = (string)it["subTitle"] ?? indexShow,
                link = "https://www.bilibili.com/bangumi/play/ss" + seasonId
            };
        }

        private async void LoadHome()
        {
            try
            {
                pr_Load.Visibility = Visibility.Visible;
                var jp = await ModernBangumi.GetIndexAsync(1, 1, 9, 3);
                var cn = await ModernBangumi.GetIndexAsync(4, 1, 9, 3);
                var jpFoot = await ModernBangumi.GetIndexAsync(1, 2, 3, 2);
                var cnFoot = await ModernBangumi.GetIndexAsync(4, 2, 3, 2);
                var root = new BangumiHomeModel()
                {
                    code = 0,
                    result = new BangumiHomeModel()
                    {
                        recommend_jp = new BangumiHomeModel()
                        {
                            recommend = jp.Select(ToHomeItem).ToList(),
                            foot = jpFoot.Select(ToHomeItem).ToList()
                        },
                        recommend_cn = new BangumiHomeModel()
                        {
                            recommend = cn.Select(ToHomeItem).ToList(),
                            foot = cnFoot.Select(ToHomeItem).ToList()
                        }
                    }
                };
                this.DataContext = root;
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取番剧首页失败", LogType.ERROR, ex);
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
            }
        }
        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ViewBox2_num.Width = ActualWidth / 3 - 21;
        }

        private void btn_MyBan_Click(object sender, RoutedEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(FollowSeasonPage), Modules.SeasonType.bangumi);
        }

        private void list_ban_mine_ItemClick(object sender, ItemClickEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(BanInfoPage), (e.ClickedItem as FollowSeasonModel).season_id.ToString());
        }

        private void list_ban_jp_ItemClick(object sender, ItemClickEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(BanInfoPage), (e.ClickedItem as BangumiHomeModel).season_id.ToString());
        }

        private async void list_ban_cn_foot_ItemClick(object sender, ItemClickEventArgs e)
        {
            //妈蛋，B站就一定要返回个链接么,就不能返回个类型加参数吗
            var link = (e.ClickedItem as BangumiHomeModel).link;
            if(!await MessageCenter.HandelUrl(link))
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(WebPage), link);
            }
        }

        private void btn_Timeline_Click(object sender, RoutedEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(TimelinePage));
        }

        private void btn_tag_Click(object sender, RoutedEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(SeasonIndexPage),new Modules.Season.SeasonIndexParameter() { 
                type= Modules.Season.IndexSeasonType.Anime
            });
        }

        private void btn_jp_Click(object sender, RoutedEventArgs e)
        {
            this.Frame.Navigate(typeof(JpBangumiPage));
        }

        private void btn_cn_Click(object sender, RoutedEventArgs e)
        {
            this.Frame.Navigate(typeof(CnBangumiPage));
        }

        private void b_btn_Refresh_Click(object sender, RoutedEventArgs e)
        {
            if (ApiHelper.IsLogin())
            {
                myban.Visibility = Visibility.Visible;
                LoadMy();
            }
            else
            {
                myban.Visibility = Visibility.Collapsed;
            }
            LoadHome();
        }

        private void PullToRefreshBox_RefreshInvoked(DependencyObject sender, object args)
        {
            if (ApiHelper.IsLogin())
            {
                myban.Visibility = Visibility.Visible;
                LoadMy();
            }
            else
            {
                myban.Visibility = Visibility.Collapsed;
            }
            LoadHome();
        }
    }
}
