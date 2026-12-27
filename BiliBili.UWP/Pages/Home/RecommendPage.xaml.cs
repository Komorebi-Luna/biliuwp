using BiliBili.UWP.Modules;
using BiliBili.UWP.Modules.Home;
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

// https://go.microsoft.com/fwlink/?LinkId=234238 上介绍了“空白页”项模板

namespace BiliBili.UWP.Pages.Home
{
    /// <summary>
    /// 可用于自身或导航至 Frame 内部的空白页。
    /// </summary>
    public sealed partial class RecommendPage : Page
    {
        readonly RecommendVM recommendVM;
        readonly ToView toView;
        public RecommendPage()
        {
            this.InitializeComponent();
            this.Loaded += RecommendPage_Loaded;
            recommendVM = new RecommendVM();
            toView = new ToView();
            recommendVM.PropertyChanged += RecommendVM_PropertyChanged;
        }

        private async void RecommendVM_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Items" && recommendVM.Items != null && recommendVM.Items.Count > 0)
            {
                await Task.Delay(50);
                try
                {
                    ls_feed.ScrollIntoView(recommendVM.Items[0], ScrollIntoViewAlignment.Leading);
                }
                catch (Exception) { }
            }
        }

        private async void RecommendPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (!recommendVM.Loading&& recommendVM.Items==null)
            {
                await recommendVM.LoadRecommend();
            }
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
        }

        private async void ls_feed_ItemClick(object sender, ItemClickEventArgs e)
        {
            var data = e.ClickedItem as Modules.Home.RecommendModels.RecommendItemModel;
            if (data.uri == null)
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(FollowSeasonPage), Modules.SeasonType.bangumi);
                return;
            }
            if (await MessageCenter.HandelUrl(data.uri))
            {
                return;
            }
            if (Uri.TryCreate(data.uri, UriKind.Absolute, out var uri) && (uri.Scheme == "https" || uri.Scheme == "http"))
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(WebPage), data.uri);
            }
            else
            {
                await new ContentDialog()
                {
                    Title = "暂不支持跳转的类型",
                    Content = new TextBox()
                    {
                        Text = data.uri,
                        AcceptsReturn = true,
                        Height = 120
                    },
                    IsPrimaryButtonEnabled = true,
                    PrimaryButtonText = "知道了"
                }.ShowAsync();
            }

        }

        private async void btn_banner_Click(object sender, RoutedEventArgs e)
        {
            var data = (sender as HyperlinkButton).DataContext as Modules.Home.RecommendModels.RecommendBannerItemModel;
            if (await MessageCenter.HandelUrl(data.uri))
            {
                return;
            }
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(WebPage), data.uri);
        }

        private static string MenuAid(object sender)
        {
            var id = (sender as MenuFlyoutItem)?.Tag as string;
            return long.TryParse(id, out long n) && n > 0 ? id : null;
        }

        private void OpenVideo_Click(object sender, RoutedEventArgs e)
        {
            var id = MenuAid(sender);
            if (id != null) MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), id);
        }

        private async void Browser_Click(object sender, RoutedEventArgs e)
        {
            var id = MenuAid(sender);
            if (id == null) return;
            try
            {
                if (await Windows.System.Launcher.LaunchUriAsync(new Uri("https://www.bilibili.com/video/av" + id))) return;
            }
            catch (Exception) { }
            Utils.ShowMessageToast("无法打开浏览器，请使用复制视频链接");
        }

        private void CopyLink_Click(object sender, RoutedEventArgs e)
        {
            var id = MenuAid(sender);
            if (id == null) return;
            Utils.SetClipboard("https://www.bilibili.com/video/av" + id);
            Utils.ShowMessageToast("已复制视频链接");
        }

        private void HideVideo_Click(object sender, RoutedEventArgs e)
        {
            var id = MenuAid(sender);
            var item = recommendVM.Items?.FirstOrDefault(x => x.param == id);
            if (item != null) recommendVM.Items.Remove(item);
        }

        private async void WatchLater_Click(object sender, RoutedEventArgs e)
        {
            var id = MenuAid(sender);
            if (id == null || (!ApiHelper.IsLogin() && !await Utils.ShowLoginDialog())) return;
            var result = await toView.AddToView(id);
            Utils.ShowMessageToast(result.success ? "已加入稍后再看" : result.message);
        }
    }
}
