using BiliBili.UWP.Helper;
using BiliBili.UWP.Pages;
using BiliBili.UWP.Pages.FindMore;
using BiliBili.UWP.Pages.User;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace BiliBili.UWP.Controls
{
    public sealed partial class ModernDynamicControl : UserControl
    {
        public event EventHandler<string> LoadMore;
        public event EventHandler Refresh;
        ObservableCollection<ModernDynamicItem> _items = new ObservableCollection<ModernDynamicItem>();
        public string Offset { get; set; }
        public bool HasMore { get; set; }

        public ModernDynamicControl()
        {
            this.InitializeComponent();
            list_dynamic.ItemsSource = _items;
        }

        public void ClearData()
        {
            _items = new ObservableCollection<ModernDynamicItem>();
            list_dynamic.ItemsSource = _items;
            Offset = "";
            HasMore = false;
            btn_LoadMore.Visibility = Visibility.Collapsed;
        }

        public int Count()
        {
            return _items.Count;
        }

        public string GetLastDynamicId()
        {
            return Offset ?? "";
        }

        public void LoadData(ObservableCollection<ModernDynamicItem> items, bool needClear = false)
        {
            if (needClear || list_dynamic.ItemsSource == null)
            {
                _items = new ObservableCollection<ModernDynamicItem>();
                list_dynamic.ItemsSource = _items;
            }
            if (items != null)
            {
                foreach (var item in items) _items.Add(item);
            }
            btn_LoadMore.Visibility = HasMore && _items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        public void SetPage(string offset, bool hasMore)
        {
            Offset = offset ?? "";
            HasMore = hasMore;
            btn_LoadMore.Visibility = HasMore && _items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        public void DoRefresh()
        {
            Refresh?.Invoke(this, EventArgs.Empty);
        }

        private void btn_LoadMore_Click(object sender, RoutedEventArgs e)
        {
            if (HasMore)
            {
                LoadMore?.Invoke(this, Offset);
            }
        }

        private void Author_Click(object sender, RoutedEventArgs e)
        {
            var mid = (sender as FrameworkElement)?.Tag as string;
            if (!string.IsNullOrEmpty(mid))
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(UserCenterPage), mid);
            }
        }

        private void VideoCard_Click(object sender, RoutedEventArgs e)
        {
            var item = (sender as FrameworkElement)?.DataContext as ModernDynamicItem;
            if (item == null) return;
            if (item.TargetType == "pgc")
            {
                if (!string.IsNullOrEmpty(item.TargetId))
                    MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(BanInfoPage), item.TargetId);
                return;
            }
            if (item.TargetType == "article")
            {
                if (!string.IsNullOrEmpty(item.TargetId))
                    MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(ArticleContentPage), "https://www.bilibili.com/read/app/" + item.TargetId);
                return;
            }
            string id = !string.IsNullOrEmpty(item.TargetBvid) ? item.TargetBvid : item.TargetId;
            if (!string.IsNullOrEmpty(id))
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), id);
            }
        }
    }
}
