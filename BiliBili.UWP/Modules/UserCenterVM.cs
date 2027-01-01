using BiliBili.UWP.Api;
using BiliBili.UWP.Helper;
using BiliBili.UWP.Modules.BiliBili.UWP.Modules.UserCenterModels;
using BiliBili.UWP.Modules.BiliBili.UWP.Modules.UserSubmitVideoModels;
using Microsoft.Toolkit.Collections;
using Microsoft.Toolkit.Uwp;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.UI.Xaml.Media;

namespace BiliBili.UWP.Modules
{
    public class UserCenterVM : IModules
    {
        readonly Api.User.UserCenterAPI userCenterAPI;
        public string mid { get; set; }
        public bool is_self { get; set; } = false;
        public UserCenterVM(string mid)
        {
            userCenterAPI = new Api.User.UserCenterAPI();
            this.mid = mid;
            this.is_self = mid == ApiHelper.GetUserId();
        }
        
        private bool _loading = true;
        public bool Loading
        {
            get { return _loading; }
            set { _loading = value; DoPropertyChanged("Loading"); }
        }

        private string _top_image = "ms-appx:///Assets/Img/toutu.png";
        public string top_image
        {
            get { return _top_image; }
            set { _top_image = value; DoPropertyChanged("top_image"); }
        }

        private UserCenterDetailModel _UserCenterDetail;
        public UserCenterDetailModel UserCenterDetail
        {
            get { return _UserCenterDetail; }
            set { _UserCenterDetail = value; DoPropertyChanged("UserCenterDetail"); }
        }
        private IncrementalLoadingCollection<UserSubmitVideoSource, SubmitVideoItemModel> _submitVideos;

        public IncrementalLoadingCollection<UserSubmitVideoSource, SubmitVideoItemModel> SubmitVideos
        {
            get { return _submitVideos; }
            set { _submitVideos = value; DoPropertyChanged("SubmitVideos"); }
        }



        internal JObject FirstFeed { get; private set; }
        private int detailVersion;
        public async Task GetUserDetail()
        {
            var request = ++detailVersion;
            var owner = mid;
            FirstFeed = null;
            SubmitVideos = null;
            try
            {
                Loading = true;
                var obj = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/web-interface/card?mid=" + mid + "&photo=false", false);
                if (request != detailVersion) return;
                if ((int?)obj["code"] == 0 && obj["data"] != null)
                {
                    var data = obj["data"] as JObject;
                    var cardJ = data["card"] as JObject;
                    if (cardJ == null)
                    {
                        Utils.ShowMessageToast("读取用户信息失败");
                        return;
                    }
                    var card = cardJ.ToObject<UserCenterDetailCard>();
                    if (card == null) card = new UserCenterDetailCard();
                    card.mid = ((string)cardJ["mid"]) ?? mid;
                    var vip = cardJ["vip"] as JObject;
                    if (vip != null)
                    {
                        card.vip = new UserCenterDetailCardVip()
                        {
                            vipType = (int?)vip["type"] ?? 0,
                            vipStatus = (int?)vip["status"] ?? 0,
                            vipDueDate = (long?)vip["due_date"] ?? 0,
                            themeType = (int?)vip["theme_type"] ?? 0
                        };
                    }
                    if (card.official_verify == null) card.official_verify = new UserCenterDetailCardOfficialVerify() { type = -1, desc = "" };
                    var detail = new UserCenterDetailModel()
                    {
                        card = card,
                        relation = 0,
                        is_params = false
                    };
                    if (WebAuth.IsLogin() && !is_self)
                    {
                        try
                        {
                            var rel = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/relation?fid=" + mid, false);
                            int attr = (int?)rel["data"]?["attribute"] ?? 0;
                            detail.relation = (attr == 2 || attr == 6) ? 1 : (attr == 128 ? -999 : 0);
                        }
                        catch (Exception) { }
                    }
                    if (request != detailVersion) return;
                    UserCenterDetail = detail;
                    top_image = "ms-appx:///Assets/Img/toutu.png";
                    // 自定义空间头图在 x/space/acc/info 的 top_photo 中，card 接口不返回该字段
                    var topPhotoTask = SpaceInfo.GetTopPhotoAsync(owner);
                    // The grid can be measured before the collection is bound. Load page one explicitly.
                    var source = new UserSubmitVideoSource(owner);
                    var videos = new IncrementalLoadingCollection<UserSubmitVideoSource, SubmitVideoItemModel>(source, 30);
                    await videos.LoadMoreItemsAsync(30);
                    string topPhoto = "";
                    try { topPhoto = await topPhotoTask; } catch (Exception) { }
                    if (request == detailVersion)
                    {
                        if (!string.IsNullOrEmpty(topPhoto)) top_image = topPhoto;
                        FirstFeed = source.FirstFeed;
                        SubmitVideos = videos;
                    }
                }
                else
                {
                    Utils.ShowMessageToast((string)obj["message"] ?? "读取用户信息失败");
                }
            }
            catch (Exception ex)
            {
                var handel = HandelError(ex);
                Utils.ShowMessageToast(handel.message);
            }
            finally
            {
                if (request == detailVersion) Loading = false;
            }
        }

        private async Task GetTopImage()
        {
            try
            {
                var obj = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/space/top/arc?vmid=" + mid, false);
                // 仅当存在置顶视频封面时作为头图，失败保持默认头图
                var data = obj["data"] as JObject;
                var pic = (string)data?["pic"];
                if (!string.IsNullOrEmpty(pic)) top_image = pic;
            }
            catch (Exception) { }
        }

    }

    public class UserSubmitVideoSource : IModules,IIncrementalSource<SubmitVideoItemModel>
    {
        readonly Api.User.UserCenterAPI userCenterAPI;
        readonly string mid;
        internal JObject FirstFeed { get; private set; }
       
        public UserSubmitVideoSource(string mid)
        {
            userCenterAPI = new Api.User.UserCenterAPI();
            this.mid = mid;

        }
        private async Task<List<SubmitVideoItemModel>> GetVideos(int page,int pageSize)
        {
            var list = new List<SubmitVideoItemModel>();
            try
            {
                // 1. 优先使用投搞列表接口
                try
                {
                    var url = "https://api.bilibili.com/x/space/wbi/arc/search?mid=" + mid + "&ps=" + pageSize + "&pn=" + page + "&order=pubdate&platform=web&web_location=1550101";
                    var data = await WebAuth.GetJsonAsync(url, true);
                    if ((int?)data["code"] == 0)
                    {
                        foreach (var v in (data["data"]?["list"]?["vlist"] as JArray ?? new JArray()).OfType<JObject>())
                        {
                            list.Add(new SubmitVideoItemModel()
                            {
                                aid = ((string)v["aid"]) ?? "",
                                title = (string)v["title"] ?? "",
                                pic = (string)v["pic"] ?? (string)v["cover"] ?? "",
                                author = (string)v["author"] ?? "",
                                description = (string)v["description"] ?? "",
                                length = (string)v["length"] ?? "",
                                play = ((string)v["play"]) ?? (((long?)v["stat"]?["view"] ?? 0).ToString()),
                                video_review = (string)v["video_review"] ?? (string)v["stat"]?["danmaku"] ?? "0",
                                created = (long?)v["created"] ?? (long?)v["pubdate"] ?? 0,
                                comment = (int?)v["comment"] ?? 0
                            });
                        }
                        return list;
                    }
                }
                catch (Exception ex)
                {
                    LogHelper.WriteLog("投稿列表接口失败，尝试动态接口", LogType.ERROR, ex);
                }
                // 2. 回退：从空间动态中的投稿视频提取
                if (page == 1)
                {
                    try
                    {
                        var dyn = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/polymer/web-dynamic/v1/feed/space?host_mid=" + mid + "&features=itemOpusStyle,itemProfileStyle", true);
                        if ((int?)dyn["code"] == 0)
                        {
                            FirstFeed = dyn;
                            var items = dyn["data"]?["items"] as JArray ?? new JArray();
                            foreach (var it in items.OfType<JObject>())
                            {
                                if ((string)it["type"] != "DYNAMIC_TYPE_AV") continue;
                                var major = it["modules"]?["module_dynamic"]?["major"];
                                var archive = major?["archive"] as JObject;
                                if (archive == null) continue;
                                list.Add(new SubmitVideoItemModel()
                                {
                                    aid = (string)archive["aid"] ?? "",
                                    title = (string)archive["title"] ?? "",
                                    pic = (string)archive["cover"] ?? "",
                                    author = (string)it["modules"]?["module_author"]?["name"] ?? "",
                                    description = (string)archive["desc"] ?? "",
                                    length = (string)archive["duration_text"] ?? "",
                                    play = (string)archive["stat"]?["play"] ?? "0",
                                    video_review = (string)archive["stat"]?["danmaku"] ?? "0",
                                    created = (long?)it["modules"]?["module_author"]?["pub_ts"] ?? 0
                                });
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        LogHelper.WriteLog("读取用户投稿视频失败", LogType.ERROR, ex);
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取用户投稿视频失败", LogType.ERROR, ex);
            }
            return list;
        }

        public async Task<IEnumerable<SubmitVideoItemModel>> GetPagedItemsAsync(int pageIndex, int pageSize, CancellationToken cancellationToken = default)
        {
            return await GetVideos(pageIndex+1, pageSize);
        }
    }

    namespace BiliBili.UWP.Modules.UserCenterModels
    {
        public class UserCenterDetailModel:IModules
        {
            private int _relation;
            public int relation
            {
                get { return _relation; }
                set { _relation = value; DoPropertyChanged("relation"); DoPropertyChanged("is_follow"); }
            }

            public bool is_follow
            {
                get
                {
                    return relation == 1;
                }
            }
            public int guest_relation { get; set; }
            public int medal { get; set; }
            public string default_tab { get; set; }
            public bool is_params { get; set; }

            public UserCenterDetailCard card { get; set; }
            public UserCenterDetailImages images { get; set; }
            public UserCenterDetailLive live { get; set; }
            public bool living
            {
                get
                {
                    return live!=null&& live.liveStatus == 1;
                }
            }
        }
        public class UserCenterDetailCard
        {
            public string mid { get; set; }
            public string name { get; set; }
            public bool approve { get; set; }
            public string sex { get; set; }
            public string rank { get; set; }
            public string face { get; set; }
            public string DisplayRank { get; set; }
            public int regtime { get; set; }
            public int spacesta { get; set; }
            public string birthday { get; set; }
            public string place { get; set; }
            public string description { get; set; }
            public int article { get; set; }
            public object attentions { get; set; }
            public int fans { get; set; }
            public int friend { get; set; }
            public int attention { get; set; }
            public string sign { get; set; }
            public UserCenterDetailCardLevelInfo level_info { get; set; }
            public UserCenterDetailCardPendant pendant { get; set; }
            public UserCenterDetailCardNameplate nameplate { get; set; }
            public UserCenterDetailCardOfficialVerify official_verify { get; set; }
            public UserCenterDetailCardVip vip { get; set; }
            public UserCenterDetailPrInfo pr_info { get; set; }
            public bool showPrInfo
            {
                get
                {
                    return pr_info != null && !string.IsNullOrEmpty( pr_info.content) ;
                }
            }

            public bool isVip
            {
                get
                {
                    return vip != null && vip.vipType != 0;
                }
            }

            public int fans_group { get; set; }
            public int silence { get; set; }
            public int end_time { get; set; }
            public string silence_url { get; set; }

            public string pendant_url { get; set; }
            public string pendant_title { get; set; }

            public UserCenterDetailCardRelation relation { get; set; }
        }

        public class UserCenterDetailPrInfo
        {
            public string content { get; set; }
        }
        public class UserCenterDetailCardLevelInfo
        {
            public int current_level { get; set; }
            public int current_min { get; set; }
            public int current_exp { get; set; }
            public string next_exp { get; set; }
            public SolidColorBrush level_color
            {
                get
                {
                    if (current_level <= 3)
                    {
                        return new SolidColorBrush(new Windows.UI.Color() { R = 48, G = 161, B = 255, A = 200 });
                    }
                    else
                    {
                        if (current_level <= 6)
                        {
                            return new SolidColorBrush(new Windows.UI.Color() { R = 255, G = 48, B = 48, A = 200 });
                        }
                        else
                        {
                            return new SolidColorBrush(new Windows.UI.Color() { R = 255, G = 199, B = 45, A = 200 });
                        }
                    }
                }
            }
        }

        public class UserCenterDetailCardPendant
        {
            public int pid { get; set; }
            public string name { get; set; }
            public string image { get; set; }
            public int expire { get; set; }
            public string image_enhance { get; set; }
        }

        public class UserCenterDetailCardNameplate
        {
            public int nid { get; set; }
            public string name { get; set; }
            public string image { get; set; }
            public string image_small { get; set; }
            public string level { get; set; }
            public string condition { get; set; }
        }

        public class UserCenterDetailCardOfficialVerify
        {
            public int type { get; set; }
            public string desc { get; set; }
            public int role { get; set; }
            public string title { get; set; }
            public string icon
            {
                get
                {
                    switch (type)
                    {
                        case 0:
                            return "ms-appx:///Assets/MiniIcon/ic_authentication_personal.png";
                        case 1:
                            return "ms-appx:///Assets/MiniIcon/ic_authentication_organization.png";
                        default:
                            return "ms-appx:///Assets/MiniIcon/transparent.png";
                    }
                }
            }
        }


        public class UserCenterDetailCardVip
        {
            public int vipType { get; set; }
            public long vipDueDate { get; set; }
            public string dueRemark { get; set; }
            public int accessStatus { get; set; }
            public int vipStatus { get; set; }
            public string vipStatusWarn { get; set; }
            public int themeType { get; set; }
            public string vipText
            {
                get
                {
                    switch (vipType)
                    {
                        case 2:
                            return "年度大会员";
                        case 1:
                            return "大会员";
                        default:
                            return "";
                    }
                   
                }
            }
        }


        public class UserCenterDetailCardRelation
        {
            public int status { get; set; }
        }



        public class UserCenterDetailImages
        {
            public string imgUrl { get; set; }
        }

        public class UserCenterDetailLive
        {
            public int roomStatus { get; set; }
            public int roundStatus { get; set; }
            public int liveStatus { get; set; }
            public string url { get; set; }
            public string title { get; set; }
            public string cover { get; set; }
            public int online { get; set; }
            public int roomid { get; set; }
            public int broadcast_type { get; set; }
            public int online_hidden { get; set; }
        }

    }
    namespace BiliBili.UWP.Modules.UserSubmitVideoModels
    {
        public class SubmitVideoItemModel
        {
            public int comment { get; set; }
            public string play { get; set; }

            private string _pic;

            public string pic
            {
                get { return global::BiliBili.UWP.Helper.ClientData7.ImageUrl(_pic); }
                set { _pic = value; }
            }
            public string description { get; set; }
            public string title { get; set; }
            public string author { get; set; }
            public string length { get; set; }
            public string aid { get; set; }
            public long created { get; set; }
            public string video_review { get; set; }
        }
    }
}
