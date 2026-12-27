using BiliBili.UWP.Api;
using BiliBili.UWP.Helper;
using BiliBili.UWP.Modules.Home.HotModels;
using Microsoft.Toolkit.Collections;
using Microsoft.Toolkit.Uwp;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace BiliBili.UWP.Modules.Home
{
    public class HotVM:IModules
    {
        readonly Api.Home.HotAPI hotAPI;
        public HotVM()
        {
            hotAPI = new Api.Home.HotAPI();
            RefreshCommand = new RelayCommand(Refresh);
            LoadMoreCommand = new RelayCommand(LoadMore);
        }
        public ICommand RefreshCommand { get; private set; }
        public ICommand LoadMoreCommand { get; private set; }

        private bool _loading = false;
        public bool Loading
        {
            get { return _loading; }
            set { _loading = value; DoPropertyChanged("Loading"); }
        }

        private List<HotTopItemModel> _topItems;

        public List<HotTopItemModel> TopItems
        {
            get { return _topItems; }
            set { _topItems = value; DoPropertyChanged("TopItems"); }

        }
        private IncrementalLoadingCollection<HotItemSource, HotDataItemModel> _items;
        public IncrementalLoadingCollection<HotItemSource, HotDataItemModel> Items
        {
            get { return _items; }
            set { _items = value; DoPropertyChanged("Items"); }
        }

        public async Task GetPopular()
        {
            try
            {
                Loading = true;
                var cards = await NativeVideo.FeedAsync(true, 1);
                var items = cards.Select(c => c.ToObject<HotDataItemModel>()).ToList();
                Items = new IncrementalLoadingCollection<HotItemSource, HotDataItemModel>(new HotItemSource(items));
            }
            catch (Exception ex)
            {

                var handel = HandelError(ex);
                Utils.ShowMessageToast(handel.message);
            }
            finally
            {
                Loading = false;
            }
        }

        public async void Refresh()
        {
            if (Loading)
            {
                return;
            }
            TopItems = null;
            await GetPopular();
        }
        public async void LoadMore()
        {
            if (Loading)
            {
                return;
            }
            if (Items != null) await Items.LoadMoreItemsAsync(20);
        }
    }

    public class HotItemSource : IIncrementalSource<HotDataItemModel>
    {
        readonly List<HotDataItemModel> hot_items;
        public HotItemSource(List<HotDataItemModel> items) { hot_items = items; }
        public async Task<IEnumerable<HotDataItemModel>> GetPagedItemsAsync(int pageIndex, int pageSize, CancellationToken cancellationToken = default)
        {
            if (pageIndex == 0)
            {
                return hot_items;
            }
            try
            {
                var cards = await NativeVideo.FeedAsync(true, pageIndex + 1);
                return cards.Select(c => c.ToObject<HotDataItemModel>()).ToList();
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("热门加载失败", LogType.ERROR, ex);
                return new List<HotDataItemModel>();
            }
        }
    }



    namespace HotModels
    {
        public class HotTopItemModel
        {
            public int entrance_id { get; set; }
            public string icon { get; set; }
            public string module_id { get; set; }
            public string uri { get; set; }
            public string title { get; set; }
        }
        public class HotDataItemModel
        {
            public string card_type { get; set; }
            public string card_goto { get; set; }
            public string param { get; set; }
            public string cover { get; set; }
            public string title { get; set; }
            public string idx { get; set; }
            public string uri { get; set; }
            public string cover_right_text_1 { get; set; }
            public string right_desc_1 { get; set; }
            public string right_desc_2 { get; set; }
            public RecommendModels.RecommendRcmdReasonStyleModel rcmd_reason_style { get; set; }
        }
    }
}
