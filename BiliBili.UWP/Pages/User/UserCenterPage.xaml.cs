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
                    ls_dynamic.ClearData();
                    await userCenterVM.GetUserDetail();
                }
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

        private void ApplySpaceLayout()
        {
            spaceBackdrop.Visibility = SettingHelper.SpaceBackground && !new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast
                ? Visibility.Visible : Visibility.Collapsed;
            ls_dynamic.MaxWidth = SettingHelper.DynamicWide ? 1600 : 800;
            ls_dynamic.SetWide(SettingHelper.DynamicWide);
        }

        private void pivot_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (pivot.SelectedIndex == 1)
            {
                ApplySpaceLayout();
                if (ls_dynamic.Count() == 0)
                {
                    GetDynamic();
                }
            }
        }

        #region 动态

        bool _loadDynamic = false;
        private async void GetDynamic()
        {
            if (_loadDynamic) return;
            try
            {
                pr_Load.Visibility = Visibility.Visible;
                _loadDynamic = true;
                string offset = ls_dynamic.GetLastDynamicId();
                var url = "https://api.bilibili.com/x/polymer/web-dynamic/v1/feed/space?host_mid=" + mid + "&offset=" + Uri.EscapeDataString(offset ?? "");
                var obj = await WebAuth.GetJsonAsync(url, true);
                if ((int?)obj["code"] == 0)
                {
                    var page = BiliBili.UWP.Helper.ModernDynamic.ParseResponse(obj);
                    if (page.Items.Count == 0)
                    {
                        Utils.ShowMessageToast("没有更多动态了");
                        ls_dynamic.SetPage(page.Offset, false);
                        return;
                    }
                    ls_dynamic.LoadData(new ObservableCollection<BiliBili.UWP.Helper.ModernDynamicItem>(page.Items));
                    ls_dynamic.SetPage(page.Offset, page.HasMore);
                }
                else
                {
                    Utils.ShowMessageToast((string)obj["message"] ?? "读取用户动态失败");
                }
            }
            catch (Exception ex)
            {
                BiliBili.UWP.Helper.LogHelper.WriteLog("读取用户动态失败", LogType.ERROR, ex);
                Utils.ShowMessageToast("读取用户动态失败");
            }
            finally
            {
                _loadDynamic = false;
                pr_Load.Visibility = Visibility.Collapsed;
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
            GetDynamic();
        }

        #endregion
    }
}
