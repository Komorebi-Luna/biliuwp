using BiliBili.UWP.Models;
using BiliBili.UWP.Helper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
    public sealed partial class LiveAllPage : Page
    {
        public LiveAllPage()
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
        protected override void OnNavigatingFrom(NavigatingCancelEventArgs e)
        {
            if (e.NavigationMode == NavigationMode.Back)
            {
                NavigationCacheMode = NavigationCacheMode.Disabled;
            }
            base.OnNavigatingFrom(e);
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
            if (e.NavigationMode == NavigationMode.New)
            {
                _TJPage = 1;
                _NewPage = 1;
                _TJLoading = false;
                _NewLoading = false;
                pivot.SelectedIndex = 0;
                await GetTJ();
            }
        }
        int _TJPage = 1;
        int _NewPage = 1;
        bool _TJLoading = false;
        bool _NewLoading = false;
        private Task GetTJ() => LoadRooms(false);
        private async void GetNew() => await LoadRooms(true);

        private async Task LoadRooms(bool recent)
        {
            if (recent ? _NewLoading : _TJLoading) return;
            if (recent) _NewLoading = true; else _TJLoading = true;
            var list = recent ? gv_New : gv_TJ;
            var page = recent ? _NewPage : _TJPage;
            var sort = recent ? "live_time" : "online";
            pr_Load.Visibility = Visibility.Visible;
            try
            {
                var json = await WebAuth.GetJsonAsync($"https://api.live.bilibili.com/room/v3/Area/getRoomList?area_id=0&parent_area_id=0&page={page}&page_size=30&sort_type={sort}");
                var rows = json["data"]?["list"] as Newtonsoft.Json.Linq.JArray;
                if ((int?)json["code"] != 0 || rows == null)
                {
                    Utils.ShowMessageToast("直播列表暂时无法加载，请刷新重试");
                    return;
                }
                var rooms = rows.ToObject<List<RoomListItem>>();
                if (page == 1) list.ItemsSource = new ObservableCollection<RoomListItem>();
                var items = list.ItemsSource as ObservableCollection<RoomListItem>;
                if (items == null) return;
                foreach (var room in rooms)
                    if (room.roomid > 0 && !items.Any(x => x.roomid == room.roomid)) items.Add(room);
                if (rooms.Count == 0) Utils.ShowMessageToast("没有更多直播了");
                else if (recent) _NewPage++; else _TJPage++;
            }
            catch (Exception) { Utils.ShowMessageToast("读取直播列表失败，请稍后重试"); }
            finally
            {
                if (recent) _NewLoading = false; else _TJLoading = false;
                pr_Load.Visibility = (_NewLoading || _TJLoading) ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private async void sv_TJ_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if (sv_TJ.VerticalOffset == sv_TJ.ScrollableHeight)
            {
                if (!_TJLoading)
                {
                    await GetTJ();
                }
            }
        }

        private void gv_TJ_ItemClick(object sender, ItemClickEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Play, typeof(Live.LiveRoomPC), (e.ClickedItem as RoomListItem).roomid);
        }

        private void btn_LoadMore_TJ_Click(object sender, RoutedEventArgs e)
        {
            if (!_TJLoading)
            {
                GetTJ();
            }
        }

        private void pivot_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (pivot.SelectedIndex==1)
            {
                if (gv_New.Items.Count == 0)
                {
                    _NewPage = 1;
                    GetNew();
                }
            }
           
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            //if (this.ActualWidth <= 500)
            //{
            //    bor_Width2.Width = ActualWidth / 2 - 20;
            //}
            //else
            //{
            //    int i = Convert.ToInt32(ActualWidth / 200);
            //    bor_Width2.Width = ActualWidth / i - 15;
            //}
        }
        protected override Size MeasureOverride(Size availableSize)
        {
            if (availableSize.Width<= 500)
            {
                bor_Width2.Width = availableSize.Width / 2 - 20;
            }
            else
            {
                int i = Convert.ToInt32(availableSize.Width / 200);
                bor_Width2.Width = availableSize.Width / i - 15;
            }
            return base.MeasureOverride(availableSize);
        }



        private void sv_New_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if (sv_New.VerticalOffset == sv_New.ScrollableHeight)
            {
                if (!_NewLoading)
                {
                    GetNew();
                }
            }
        }

        private void btn_LoadMore_New_Click(object sender, RoutedEventArgs e)
        {
            if (!_NewLoading)
            {
                GetNew();
            }
        }

    
        private void b_btn_Refresh_Click(object sender, RoutedEventArgs e)
        {
            switch (pivot.SelectedIndex)
            {
                case 0:
                    _TJPage = 1;
                    GetTJ();
                    break;
                case 1:
                    _NewPage = 1;
                    GetNew();
                    break;
                default:
                    break;
            }
        }
    }
}
