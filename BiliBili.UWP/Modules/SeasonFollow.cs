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
        int revision;
        public void Reset()
        {
            revision++;
            Page = Total = 0;
            HasNext = true;
            Loading = false;
            Hint = "";
            FollowList.Clear();
        }

        public async void LoadData()
        {
            if (Loading || !HasNext)
            {
                return;
            }
            int request = revision;
            Loading = true;
            Hint = "";
            try
            {
                if (!WebAuth.IsLogin() || WebAuth.Uid <= 0)
                {
                    Hint = "请重新登录后读取列表";
                    return;
                }
                int type = SeasonType == SeasonType.bangumi ? 1 : 2;
                int next = Page + 1;
                var url = $"https://api.bilibili.com/x/space/bangumi/follow/list?type={type}&follow_status={Status}&pn={next}&ps=20&vmid={WebAuth.Uid}";
                var obj = await WebAuth.GetJsonAsync(url);
                if (request != revision) return;
                if ((int?)obj["code"] != 0)
                {
                    Hint = DisplayData.FollowError(obj);
                    return;
                }
                var data = obj["data"] as JObject;
                var list = data?["list"] as JArray;
                if (list == null && (int?)data?["total"] != 0) { Hint = "服务器未返回追番列表，请重试"; return; }
                list = list ?? new JArray();
                var batch = new List<FollowSeasonInfo>();
                foreach (var row in list.OfType<JObject>())
                {
                    try
                    {
                        var info = DisplayData.Season(row).ToObject<FollowSeasonInfo>();
                        if (info == null || info.season_id <= 0) continue;
                        info._status = Status == 0 ? ((int?)row["follow_status"] ?? 0) : Status;
                        batch.Add(info);
                    }
                    catch (JsonException) { }
                }
                if (list.Count > 0 && batch.Count == 0) { Hint = "追番数据格式异常，请重试"; return; }
                foreach (var info in batch)
                    if (!FollowList.Any(x => x.season_id == info.season_id)) FollowList.Add(info);
                Page = next;
                Total = (int?)data?["total"] ?? FollowList.Count;
                HasNext = list.Count > 0 && (data?["total"] == null ? list.Count >= 20 : next * 20 < Total);
                if (FollowList.Count == 0) Hint = "此分类暂无内容";
                else if (batch.Count < list.Count) Hint = "部分条目无法解析";
            }
            catch (Exception) { if (request == revision) Hint = "读取失败，检查网络后点击下方重试"; }
            finally { if (request == revision) Loading = false; }
        }

        private string _hint = "";
        public string Hint
        {
            get { return _hint; }
            set { _hint = value; DoPropertyChanged("Hint"); DoPropertyChanged("ActionTitle"); }
        }
        public string ActionTitle => string.IsNullOrEmpty(Hint) ? "点击加载更多" : "重新加载";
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
            get { return !string.IsNullOrEmpty(badge); }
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
        public long id { get; set; }
        public int is_new { get; set; }
    }
    public class FollowSeasonProgress
    {
        public string index_show { get; set; }
        public long last_ep_id { get; set; }
        public int last_time { get; set; }
    }
    public class FollowSeasonAreas
    {
        public int id { get; set; }
        public string name { get; set; }
    }
}
