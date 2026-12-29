using BiliBili.UWP.Helper;
using BiliBili.UWP.Modules.Home.RecommendModels;
using Newtonsoft.Json.Linq;
using Windows.Storage;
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
            checkpoint.Tick += (s, e) => { checkpoint.Stop(); SavePosition(); };
            Unloaded += (s, e) =>
            {
                checkpoint.Stop();
                SettingHelper.RefreshHomeChanged -= SavePosition;
                if (viewer != null) viewer.ViewChanged -= FeedScrolled;
                viewer = null;
            };
            recommendVM.PropertyChanged += RecommendVM_PropertyChanged;
        }

        private ScrollViewer viewer;
        private bool restoring, starting;
        private int savedCount;
        private Task pendingWrite = Task.CompletedTask;
        private static string CacheName(long account) => "home11-" + account + ".json";

        private static ScrollViewer FindViewer(DependencyObject node)
        {
            if (node is ScrollViewer scroll) return scroll;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            {
                var result = FindViewer(VisualTreeHelper.GetChild(node, i));
                if (result != null) return result;
            }
            return null;
        }

        private void RecommendVM_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName != "Items" || recommendVM.Items == null) return;
            savedCount = 0;
            recommendVM.Items.CollectionChanged += (s, args) =>
            {
                if (s == recommendVM.Items && !restoring) QueueCheckpoint();
            };
            if (!restoring) QueueCheckpoint();
        }

        private readonly DispatcherTimer checkpoint = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        private void QueueCheckpoint()
        {
            if (!SettingHelper.RefreshHome && !restoring && !checkpoint.IsEnabled) checkpoint.Start();
        }

        private void SavePosition()
        {
            var items = recommendVM.Items;
            if (restoring || SettingHelper.RefreshHome || items == null || items.Count == 0 ||
                recommendVM.Account != WebAuth.Uid || viewer == null || ls_feed.ActualWidth <= 0) return;
            var panel = ls_feed.ItemsPanelRoot as ItemsWrapGrid;
            if (panel == null || panel.FirstVisibleIndex < 0) return;
            var name = CacheName(recommendVM.Account);
            var settings = ApplicationData.Current.LocalSettings.Values;
            settings[name] = new ApplicationDataCompositeValue {
                ["index"] = panel.FirstVisibleIndex, ["offset"] = viewer.VerticalOffset,
                ["width"] = ls_feed.ActualWidth, ["seed"] = recommendVM.Seed };
            if (items.Count != savedCount)
            {
                savedCount = items.Count;
                pendingWrite = WriteAsync(pendingWrite, name, recommendVM.Seed, items.ToList());
            }
        }

        private async Task WriteAsync(Task previous, string name, int seed, List<RecommendItemModel> cards)
        {
            try
            {
                await previous;
                var json = await Task.Run(() => new JObject { ["seed"] = seed, ["items"] = JArray.FromObject(cards) }
                    .ToString(Newtonsoft.Json.Formatting.None));
                var folder = ApplicationData.Current.LocalCacheFolder;
                var file = await folder.CreateFileAsync(name + ".tmp", CreationCollisionOption.ReplaceExisting);
                await FileIO.WriteTextAsync(file, json);
                await file.RenameAsync(name, NameCollisionOption.ReplaceExisting);
            }
            catch (Exception) { savedCount = 0; }
        }

        private async Task<bool> TryResumeAsync()
        {
            long account = WebAuth.Uid;
            string name = CacheName(account);
            restoring = true;
            try
            {
                var state = ApplicationData.Current.LocalSettings.Values[name] as ApplicationDataCompositeValue;
                if (state == null) return false;
                var file = await ApplicationData.Current.LocalCacheFolder.GetFileAsync(name);
                var data = JObject.Parse(await FileIO.ReadTextAsync(file));
                int seed = (int)state["seed"];
                if ((int?)data["seed"] != seed || !await recommendVM.ResumeAsync(account, seed,
                    data["items"].ToObject<List<RecommendItemModel>>())) return false;
                savedCount = recommendVM.Items.Count;
                await Dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Low, () =>
                {
                    ls_feed.UpdateLayout();
                    int index = Math.Max(0, Math.Min((int)state["index"], recommendVM.Items.Count - 1));
                    double offset = (double)state["offset"];
                    if (viewer != null && Math.Abs((double)state["width"] - ls_feed.ActualWidth) < 1 && viewer.ScrollableHeight >= offset)
                        viewer.ChangeView(null, offset, null, true);
                    else ls_feed.ScrollIntoView(recommendVM.Items[index], ScrollIntoViewAlignment.Leading);
                });
                return true;
            }
            catch (Exception) { return false; }
            finally { restoring = false; }
        }

        private void FeedScrolled(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if (!e.IsIntermediate) SavePosition();
        }

        private async void RecommendPage_Loaded(object sender, RoutedEventArgs e)
        {
            SettingHelper.RefreshHomeChanged -= SavePosition;
            SettingHelper.RefreshHomeChanged += SavePosition;
            ls_feed.ApplyTemplate();
            viewer = FindViewer(ls_feed);
            if (viewer != null) viewer.ViewChanged += FeedScrolled;
            if (starting || recommendVM.Loading) return;
            starting = true;
            try
            {
                if (recommendVM.Items == null || recommendVM.Account != WebAuth.Uid)
                {
                    if (SettingHelper.RefreshHome || !await TryResumeAsync()) await recommendVM.LoadRecommend();
                }
                QueueCheckpoint();
            }
            finally { starting = false; }
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
        }

        private async void ls_feed_ItemClick(object sender, ItemClickEventArgs e)
        {
            SavePosition();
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
