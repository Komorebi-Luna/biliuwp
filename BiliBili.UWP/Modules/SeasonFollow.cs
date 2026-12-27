using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using BiliBili.UWP.Models;
using BiliBili.UWP.Helper;

namespace BiliBili.UWP.Modules
{
    public enum SeasonType
    {
        bangumi,
        cinema
    }
    public class SeasonFollow : IModules
    {
        /// <summary>
        /// status 1=想看,2=在看,3=看过
        /// </summary>
        public int Status { get; set; }

        private bool _HasNext = true;
        public bool HasNext
        {
            get { return _HasNext; }
            set { _HasNext = value; DoPropertyChanged("HasNext"); }
        }

        private bool _Loading = false;
        public bool Loading
        {
            get { return _Loading; }
            set { _Loading = value; DoPropertyChanged("Loading"); }
        }

        public int Page { get; set; } = 0;
        private int _total = 0;
        public int Total
        {
            get { return _total; }
            set { _total = value; DoPropertyChanged("Total"); }
        }
        public SeasonType SeasonType { get; set; }

        private ObservableCollection<FollowSeasonInfo> _FollowList = new ObservableCollection<FollowSeasonInfo>();
        public ObservableCollection<FollowSeasonInfo> FollowList
        {
            get { return _FollowList; }
            set { _FollowList = value; DoPropertyChanged("FollowList"); }
        }
        public SeasonFollow(SeasonType seasonType, int status)
        {
            SeasonType = seasonType;
            this.Status = status;
            //LoadData();
        }
        /// <summary>
        /// 加载数据
        /// </summary>
        public async void LoadData()
        {
            if (Loading || !HasNext)
            {
                return;
            }
            Page += 1;
            Loading = true;
            try
            {
                int type = SeasonType == SeasonType.bangumi ? 1 : 2;
                var url = "https://api.bilibili.com/x/space/bangumi/follow/list?type=" + type + "&follow_status=" + Status + "&pn=" + Page + "&ps=20&vmid=" + WebAuth.Uid;
                var obj = await WebAuth.GetJsonAsync(url, false);
                if ((int?)obj["code"] == 0)
                {
                    var data = obj["data"] as JObject;
                    int total = (int?)data?["total"] ?? 0;
                    int count = (data?["list"] as JArray)?.Count ?? 0;
                    Total = total;
                    HasNext = count >= 20 && FollowList.Count + count < total;
                    if (data?["list"] is JArray list)
                    {
                        foreach (var item in list.OfType<JObject>())
                        {
                            var info = item.ToObject<FollowSeasonInfo>();
                            if (info == null) continue;
                            info._status = Status;
                            FollowList.Add(info);
                        }
                    }
                }
                else
                {
                    if ((int?)obj["code"] == -101) Utils.ShowMessageToast("请先登录");
                    else Utils.ShowMessageToast((string)obj["message"] ?? "读取追番列表失败");
                }
            }
            catch (Exception ex)
            {
                Utils.ShowMessageToast(HandelError(ex).message);
            }
            finally
            {
                Loading = false;
            }
        }
        /// <summary>
        /// 取消收藏
        /// </summary>
        /// <param name="seasonId"></param>
        /// <param name="seasonType"></param>
        /// <returns></returns>
        public async Task<ReturnModel> CancelFollow(int seasonId,int seasonType)
        {
            try
            {
                if (!WebAuth.IsLogin()) return new ReturnModel() { success = false, message = "请先登录" };
                var obj = await WebAuth.PostFormAsync("https://api.bilibili.com/pgc/web/follow/del", new Dictionary<string, string>()
                {
                    { "season_id", seasonId.ToString() }
                });
                return new ReturnModel() { success = (int?)obj["code"] == 0, message = (int?)obj["code"] == 0 ? "" : ((string)obj["message"] ?? "操作失败") };
            }
            catch (Exception ex)
            {
                return HandelError(ex);
            }
        }

        /// <summary>
        /// 移动
        /// </summary>
        /// <param name="seasonId"></param>
        /// <param name="seasonType"></param>
        /// <returns></returns>
        public async Task<ReturnModel> MoveStatus(int seasonId, int status)
        {
            try
            {
                if (!WebAuth.IsLogin()) return new ReturnModel() { success = false, message = "请先登录" };
                var obj = await WebAuth.PostFormAsync("https://api.bilibili.com/pgc/web/follow/status/update", new Dictionary<string, string>()
                {
                    { "season_id", seasonId.ToString() }, { "status", status.ToString() }
                });
                return new ReturnModel() { success = (int?)obj["code"] == 0, message = (int?)obj["code"] == 0 ? "" : ((string)obj["message"] ?? "操作失败") };
            }
            catch (Exception ex)
            {
                return HandelError(ex);
            }
        }

    }
    public class FollowResult
    {
        public int has_next { get; set; }
        public int total { get; set; }
        public ObservableCollection<FollowSeasonInfo> follow_list { get; set; }
    }
    public class FollowSeasonInfo
    {
        public int _status { get; set; }
        public string badge { get; set; }

        public bool show_badge
        {
            get { return badge != ""; }
        }
        public int badge_type { get; set; }
        private string _cover;

        public string cover
        {
            get { return _cover + "@300w.jpg"; }
            set { _cover = value; }
        }

        public int is_finish { get; set; }
        public string title { get; set; }
        public int season_id { get; set; }
        public int season_type { get; set; }
        public string season_type_name { get; set; }
        public string url { get; set; }
        public FollowSeasonNewEp new_ep { get; set; }
        public FollowSeasonProgress progress { get; set; }
        public List<FollowSeasonAreas> areas { get; set; }
        public bool show_areas
        {
            get { return areas != null && areas.Count != 0; }
        }
        public string areas_str
        {
            get
            {
                var str = season_type_name;
                if (areas != null && areas.Count != 0)
                {
                    str += " | ";
                    foreach (var item in areas)
                    {
                        str += item.name + "、";
                    }
                    str = str.TrimEnd('、');
                }
                return str;
            }
        }

    }

    public class FollowSeasonNewEp
    {
        public string cover { get; set; }
        public string index_show { get; set; }

        public int duration { get; set; }
        public int id { get; set; }
        public int is_new { get; set; }
    }
    public class FollowSeasonProgress
    {
        public string index_show { get; set; }
        public int last_ep_id { get; set; }
        public int last_time { get; set; }
    }
    public class FollowSeasonAreas
    {
        public int id { get; set; }
        public string name { get; set; }
    }
}
