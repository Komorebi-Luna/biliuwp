using BiliBili.UWP.Api;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BiliBili.UWP.Modules
{
    public class RankVM : IModules
    {
        readonly Api.RankAPI rankAPI;
        public RankVM()
        {
            rankAPI = new Api.RankAPI();
            TypeFilter = new List<RankFilterItem>()
            {
                new RankFilterItem()
                {
                    id=1,
                    name="全站"
                },
                new RankFilterItem()
                {
                    id=2,
                    name="原创"
                }
            };
            SelectTypeFilter = TypeFilter[0];

            List<RankRegionModel> regions = new List<RankRegionModel>() { 
                new RankRegionModel()
                {
                    name="全站",
                    rid=0,
                },
                new RankRegionModel()
                {
                    name="国创相关",
                    rid=168,
                }
            };
            foreach (var item in ApiHelper.regions.Where(x => x.children != null && x.children.Count != 0&&x.tid!=13&& x.tid != 167 && x.name != "广告"))
            {
                regions.Add(new RankRegionModel() { 
                    name=item.name,
                    rid=item.tid
                });
            }
            RegionItems = regions;
        }
        private bool _loading = true;
        public bool Loading
        {
            get { return _loading; }
            set { _loading = value; DoPropertyChanged("Loading"); }
        }
        private RankRegionModel _current;

        public RankRegionModel Current
        {
            get { return _current; }
            set { _current = value; DoPropertyChanged("Current"); }
        }
        private List<RankRegionModel> _RegionItems;
        public List<RankRegionModel> RegionItems
        {
            get { return _RegionItems; }
            set { _RegionItems = value; DoPropertyChanged("RegionItems"); }
        }

        private RankFilterItem _SelectTypeFilter;
        public RankFilterItem SelectTypeFilter
        {
            get { return _SelectTypeFilter; }
            set { _SelectTypeFilter = value; }
        }
        public List<RankFilterItem> TypeFilter { get; set; }


        public async Task LoadRankDetail(RankRegionModel region)
        {
            try
            {
                Loading = true;
                var filter = SelectTypeFilter;
                var results = await rankAPI.Rank(region.rid, filter.id).Request();
                if (results.status)
                {
                    var data = await results.GetJson<ApiDataModel<JObject>>();
                    if (data.success)
                    {
                        if (filter != SelectTypeFilter) return;
                        var result = data.data["list"].OfType<JObject>().Select(row => {
                            int seconds = (int?)row["duration"] ?? 0;
                            return new RankItemModel {
                                aid = (string)row["aid"], title = (string)row["title"],
                                pic = Helper.ClientData7.ImageUrl((string)row["pic"]),
                                author = (string)row["owner"]?["name"], mid = (string)row["owner"]?["mid"],
                                duration = seconds >= 3600 ? $"{seconds/3600}:{seconds/60%60:00}:{seconds%60:00}" : $"{seconds/60:00}:{seconds%60:00}",
                                play = (long?)row["stat"]?["view"] ?? 0, video_review = (long?)row["stat"]?["danmaku"] ?? 0,
                                pts = (int?)row["stat"]?["like"] ?? 0
                            };
                        }).ToList();
                        int i = 1;
                        foreach (var item in result)
                        {
                            item.rank = i;
                            i++;
                        }
                        region.Items = result;
                    }
                    else
                    {
                        Utils.ShowMessageToast(data.message);
                    }
                }
                else
                {
                    Utils.ShowMessageToast(results.message);

                }
            }
            catch (Exception ex)
            {
                var handel = HandelError<ApiDataModel<List<RankRegionModel>>>(ex);
                Utils.ShowMessageToast(handel.message);
            }
            finally
            {
                Loading = false;
            }
        }
    }
    public class RankRegionModel : IModules
    {
        public string name { get; set; }
        public int rid { get; set; }

        private List<RankItemModel> _Items;
        public List<RankItemModel> Items
        {
            get { return _Items; }
            set { _Items = value; DoPropertyChanged("Items"); }
        }
    }
    public class RankFilterItem
    {
        public string name { get; set; }
        public int id { get; set; }
    }


    public class RankItemModel
    {
        public int rank { get; set; }
        public string aid { get; set; }
        public string author { get; set; }
        public string mid { get; set; }
        public int coins { get; set; }
        public int pts { get; set; }
        public string duration { get; set; }
        public string pic { get; set; }
        public string title { get; set; }
        public long video_review { get; set; }
        public long play { get; set; }
    }
}
