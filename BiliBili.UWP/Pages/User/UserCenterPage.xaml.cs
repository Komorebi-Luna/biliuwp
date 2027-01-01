using BiliBili.UWP.Views;
using BiliBili.UWP.Helper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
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

namespace BiliBili.UWP.Pages.User
{
    /// <summary>
    /// 可用于自身或导航至 Frame 内部的空白页。
    /// </summary>
    public sealed partial class UserCenterPage : Page
    {
        private Modules.UserCenterVM userCenterVM;
        readonly Modules.Account account;
        string mid = "";
        public UserCenterPage()
        {
            this.InitializeComponent();
            NavigationCacheMode = NavigationCacheMode.Enabled;
            account = new Modules.Account();
        }
        protected async override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            ApplySpaceLayout();
            if (e.NavigationMode == NavigationMode.New|| e.NavigationMode == NavigationMode.Back)
            {
                if (e.Parameter == null)
                {
                    mid = ApiHelper.GetUserId();
                }
                else if (e.Parameter is object[])
                {
                    mid = (e.Parameter as object[])[0].ToString();
                }
                else
                {
                    mid = e.Parameter.ToString();
                }
                if (userCenterVM == null)
                {
                    userCenterVM = new Modules.UserCenterVM(mid);
                    await userCenterVM.GetUserDetail();
                }
                else if (userCenterVM.mid != mid)
                {
                    userCenterVM.mid = mid;
                    userCenterVM.is_self = mid == ApiHelper.GetUserId();
                    userCenterVM.UserCenterDetail = null;
                    ++feedVersion;
                    _loadDynamic = false;
                    feedRetry.Visibility = Visibility.Collapsed;
                    pr_Load.Visibility = Visibility.Collapsed;
                    ls_dynamic.ClearData();
                    await userCenterVM.GetUserDetail();
                }
                if (pivot.SelectedIndex == 1 && ls_dynamic.Count() == 0) GetDynamic();
            }
        }
        protected override void OnNavigatingFrom(NavigatingCancelEventArgs e)
        {
            if (e.NavigationMode == NavigationMode.Back)
            {
                NavigationCacheMode = NavigationCacheMode.Disabled;
            }
            base.OnNavigatingFrom(e);
        }
        private void btnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Frame.GoBack();
        }

        private void btn_verify_Click(object sender, RoutedEventArgs e)
        {
            Utils.ShowMessageToast(userCenterVM.UserCenterDetail.card.official_verify.desc);
        }

        private async void btnAddFollow_Click(object sender, RoutedEventArgs e)
        {
            var result = await account.Follow(mid);
            if (result.success)
            {
                userCenterVM.UserCenterDetail.relation = 1;
            }
            else
            {
                Utils.ShowMessageToast(result.message);
            }
        }

        private async void btnCancelFollow_Click(object sender, RoutedEventArgs e)
        {
            var result = await account.UnFollow(mid);
            if (result.success)
            {
                userCenterVM.UserCenterDetail.relation = -999;
            }
            else
            {
                Utils.ShowMessageToast(result.message);
            }

        }

        private void btnEditProfile_Click(object sender, RoutedEventArgs e)
        {
            this.Frame.Navigate(typeof(EditProfilePage));
        }

        private void SubmitVideo_ItemClick(object sender, ItemClickEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), (e.ClickedItem as Modules.BiliBili.UWP.Modules.UserSubmitVideoModels.SubmitVideoItemModel).aid);
        }

        private void btnOpenLiveRoom_Click(object sender, RoutedEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Play, typeof(Live.LiveRoomPC), userCenterVM.UserCenterDetail.live.roomid);
        }

        private async void btnRefreshSubmitVideos_Click(object sender, RoutedEventArgs e)
        {
            if (userCenterVM == null || userCenterVM.Loading) return;
            if (userCenterVM.SubmitVideos == null) await userCenterVM.GetUserDetail();
            else await userCenterVM.SubmitVideos.RefreshAsync();
        }

        private async void OpenSpaceWeb(object sender, RoutedEventArgs e)
        {
            if (!long.TryParse(mid, out var id) || id <= 0) return;
            try { await Windows.System.Launcher.LaunchUriAsync(new Uri("https://space.bilibili.com/" + id)); }
            catch (Exception) { Utils.ShowMessageToast("无法打开个人空间网页"); }
        }

        private void SubmissionMenu(object sender, RightTappedRoutedEventArgs e)
        {
            var el = sender as FrameworkElement;
            Controls.ModernDynamicControl.ShowVideoMenu(el, el?.Tag?.ToString(), e);
        }

        private bool loadingSpaceArt;
        private void SpaceArt_Opening(object sender, object args)
        {
            loadingSpaceArt = true;
            spaceArtToggle.IsOn = SettingHelper.SpaceBackground;
            artSlider.IsEnabled = spaceArtToggle.IsOn;
            artSlider.Value = 100 - SettingHelper.SpaceOpacity;
            artLabel.Text = $"背景透明度  {artSlider.Value:0}%";
            loadingSpaceArt = false;
        }

        private void SpaceArt_Toggled(object sender, RoutedEventArgs e)
        {
            if (loadingSpaceArt || artSlider == null) return;
            SettingHelper.SpaceBackground = spaceArtToggle.IsOn;
            artSlider.IsEnabled = spaceArtToggle.IsOn;
            ApplySpaceLayout();
        }

        private void SpaceArt_Changed(object sender, RangeBaseValueChangedEventArgs e)
        {
            if (loadingSpaceArt || spaceArtLayer == null) return;
            SettingHelper.SpaceOpacity = 100 - e.NewValue;
            spaceArtLayer.Opacity = SettingHelper.SpaceOpacity / 100;
            artLabel.Text = $"背景透明度  {e.NewValue:0}%";
        }

        private void ApplyFeedWidth()
        {
            ls_dynamic.MaxWidth = SettingHelper.DynamicWide ? 1520 : 800;
            ls_dynamic.SetWide(SettingHelper.DynamicWide);
        }

        private int backdropVersion;
        private async void ApplySpaceLayout()
        {
            int request = ++backdropVersion;
            ApplyFeedWidth();
            spaceArtLayer.Opacity = SettingHelper.SpaceOpacity / 100;
            var show = SettingHelper.SpaceBackground && !new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast;
            spaceBackdrop.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            customSpace.Visibility = Visibility.Collapsed;
            if (!show || !SettingHelper.UseLocalSpaceArt || string.IsNullOrWhiteSpace(SettingHelper.Get_BGPath())) return;
            try
            {
                var file = await Windows.Storage.StorageFile.GetFileFromPathAsync(SettingHelper.Get_BGPath());
                var bitmap = new Windows.UI.Xaml.Media.Imaging.BitmapImage { DecodePixelWidth = 1600 };
                using (var stream = await file.OpenReadAsync()) await bitmap.SetSourceAsync(stream);
                if (request != backdropVersion) return;
                customSpace.Source = bitmap;
                customSpace.Visibility = Visibility.Visible;
                spaceBackdrop.Visibility = Visibility.Collapsed;
            }
            catch (Exception) { /* Retain the space header when the chosen file is unavailable. */ }
        }

        private void pivot_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (pivot.SelectedIndex == 1)
            {
                ApplyFeedWidth();
                if (ls_dynamic.Count() == 0)
                {
                    GetDynamic();
                }
            }
        }

        #region 动态

        bool _loadDynamic = false;
        private int feedVersion;
        private void FeedRetry_Click(object sender, RoutedEventArgs e) => GetDynamic(true);

        private void ShowFeedError(string message)
        {
            if (ls_dynamic.Count() > 0) { Utils.ShowMessageToast(message); return; }
            feedRetry.Content = message + " · 点击重试";
            feedRetry.Visibility = Visibility.Visible;
        }

        private async void GetDynamic(bool retry = false)
        {
            if (_loadDynamic || string.IsNullOrEmpty(mid)) return;
            var version = ++feedVersion;
            _loadDynamic = true;
            try
            {
                feedRetry.Visibility = Visibility.Collapsed;
                pr_Load.Visibility = Visibility.Visible;
                var offset = ls_dynamic.GetLastDynamicId();
                var url = "https://api.bilibili.com/x/polymer/web-dynamic/v1/feed/space?host_mid=" + Uri.EscapeDataString(mid) + "&features=itemOpusStyle,itemProfileStyle";
                if (!string.IsNullOrEmpty(offset)) url += "&offset=" + Uri.EscapeDataString(offset);
                var cached = !retry && string.IsNullOrEmpty(offset) ? userCenterVM?.FirstFeed : null;
                var obj = cached ?? await WebAuth.GetJsonAsync(url, true);
                if (version != feedVersion) return;
                if ((int?)obj["code"] != 0)
                {
                    ShowFeedError("动态请求失败 (" + obj["code"] + ")");
                    return;
                }
                var page = ModernDynamic.ParseResponse(obj);
                if (page.Items.Count == 0)
                {
                    ShowFeedError(ls_dynamic.Count() == 0 ? "暂无可见动态" : "没有更多动态了");
                    ls_dynamic.SetPage(page.Offset, false);
                    return;
                }
                ls_dynamic.LoadData(new ObservableCollection<ModernDynamicItem>(page.Items));
                ls_dynamic.SetPage(page.Offset, page.HasMore && !string.IsNullOrEmpty(page.Offset) && offset != page.Offset);
            }
            catch (Exception ex)
            {
                if (version != feedVersion) return;
                LogHelper.WriteLog("读取用户动态失败", LogType.ERROR, ex);
                ShowFeedError("读取用户动态失败");
            }
            finally
            {
                if (version == feedVersion)
                {
                    _loadDynamic = false;
                    pr_Load.Visibility = Visibility.Collapsed;
                }
            }
        }

        private void ls_dynamic_LoadMore(object sender, string e)
        {
            if (_loadDynamic)
            {
                return;
            }
            GetDynamic();
        }

        private void ls_dynamic_Refresh(object sender, EventArgs e)
        {
            ls_dynamic.ClearData();
            GetDynamic(true);
        }

        #endregion
    }
}
