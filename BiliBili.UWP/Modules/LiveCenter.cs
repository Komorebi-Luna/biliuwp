using BiliBili.UWP.Helper;
using BiliBili.UWP.Models;
using BiliBili.UWP.Modules.LiveCenterModels;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Media;

namespace BiliBili.UWP.Modules
{
    public class LiveCenter : IModules
    {
        /// <summary>
        /// 读取个人信息
        /// </summary>
        /// <returns></returns>
        public async Task<ReturnModel<LiveUserInfoModel>> GetUserInfo()
        {
            try
            {
                string url = $"https://api.live.bilibili.com/mobile/getUser?access_key={ApiHelper.access_key}&actionKey=appkey&appkey={ApiHelper.AndroidKey.Appkey}&build={ApiHelper.build}&device=android&mobi_app=android&platform=android&ts={ApiHelper.GetTimeSpan}";
                url += "&sign=" + ApiHelper.GetSign(url);
                var results = await WebClientClass.GetResults(new Uri(url));
                var model = results.ToDynamicJObject();
                if (model.code == 0)
                {
                    if (Account.myInfo == null)
                    {
                        await new Account().GetMyInfo();
                    }
                    LiveUserInfoModel m = JsonConvert.DeserializeObject<LiveUserInfoModel>(model.json["data"].ToString());
                    m.uname = Account.myInfo.name;
                    m.face = Account.myInfo.face;
                    return new ReturnModel<LiveUserInfoModel>()
                    {
                        success = true,
                        data = m
                    };
                }
                else
                {
                    return new ReturnModel<LiveUserInfoModel>()
                    {
                        success = false,
                        message = model.message.ToString()
                    };
                }

            }
            catch (Exception ex)
            {

                return HandelError<LiveUserInfoModel>(ex);
            }
        }

        public async Task<ReturnModel<FollowPage>> GetFollowing(int page)
        {
            const int size = 20;
            var result = new ReturnModel<FollowPage>();
            if (!WebAuth.IsLogin()) { result.message = "请先登录后查看关注的主播"; return result; }
            try
            {
                var response = await WebAuth.GetJsonAsync($"https://api.live.bilibili.com/xlive/web-ucenter/user/following?page={page}&page_size={size}&ignoreRecord=1");
                if ((int?)response["code"] != 0 || !(response["data"] is JObject data))
                {
                    result.message = (int?)response["code"] == -101 ? "登录已失效，请重新登录" : "读取关注主播失败（" + (string)response["code"] + "）";
                    return result;
                }
                var rows = ClientData7.FollowRooms(data, page, size, out var more);
                var items = new FollowPage { More = more };
                foreach (var row in rows)
                {
                    if ((int)row["live_status"] == 1) items.Live.Add(row.ToObject<LivingModel>());
                    else items.Offline.Add(row.ToObject<NotLivingModel>());
                }
                result.data = items;
                result.success = true;
            }
            catch (Exception) { result.message = "无法读取关注主播，请重试"; }
            return result;
        }

        public class FollowPage
        {
            public bool More;
            public List<LivingModel> Live = new List<LivingModel>();
            public List<NotLivingModel> Offline = new List<NotLivingModel>();
        }
    }
    namespace LiveCenterModels
    {
        public class UserInfoMedalModel
        {
            /// <summary>
            /// 暴漫
            /// </summary>
            public string medal_name { get; set; }
            /// <summary>
            /// Level
            /// </summary>
            public int level { get; set; }
            /// <summary>
            /// Color
            /// </summary>
            public string color { get; set; }
            /// <summary>
            /// Medal_color
            /// </summary>
            public string medal_color { get; set; }

            public SolidColorBrush m_color { get { return new SolidColorBrush(Utils.ToColor(color)); } }
        }

        public class UserInfoWearTitleModel
        {
            /// <summary>
            /// title-147-1
            /// </summary>
            public string title { get; set; }

            public string title_img
            {
                get
                {
                    return Modules.LiveRoom.titleItems.FirstOrDefault(x => x.identification == title)?.web_pic_url;
                }
            }

            /// <summary>
            /// 英雄联盟LPL2018助威
            /// </summary>
            public string activity { get; set; }
        }

        public class LiveUserInfoModel
        {
            public string uname { get; set; }
            public string face { get; set; }
            /// <summary>
            /// Silver
            /// </summary>
            public int silver { get; set; }
            /// <summary>
            /// Gold
            /// </summary>
            public int gold { get; set; }
            /// <summary>
            /// Medal
            /// </summary>
            public UserInfoMedalModel medal { get; set; }
            /// <summary>
            /// Vip
            /// </summary>
            public int vip { get; set; }
            /// <summary>
            /// Svip
            /// </summary>
            public int svip { get; set; }

            public string svip_time { get; set; }
            public string vip_time { get; set; }
            /// <summary>
            /// WearTitle
            /// </summary>
            public UserInfoWearTitleModel wearTitle { get; set; }
            /// <summary>
            /// IsSign
            /// </summary>
            public int isSign { get; set; }
            /// <summary>
            /// User_level
            /// </summary>
            public int user_level { get; set; }
            /// <summary>
            /// User_level_color
            /// </summary>
            public string user_level_color { get; set; }
            /// <summary>
            /// User_level_color
            /// </summary>
            public SolidColorBrush level_color { get { return new SolidColorBrush(Utils.ToColor(user_level_color)); } }
            /// <summary>
            /// Room_id
            /// </summary>
            public int room_id { get; set; }
            /// <summary>
            /// Use_count
            /// </summary>
            public int use_count { get; set; }
            /// <summary>
            /// Vip_view_status
            /// </summary>
            public int vip_view_status { get; set; }


            public string ExTime
            {
                get
                {
                    if (svip != 0)
                    {
                        return "年费老爷 到期时间" + svip_time;
                    }
                    if (vip != 0)
                    {
                        return "月费老爷 到期时间" + vip_time;
                    }
                    return "";
                }
            }
        }


        public class LivingModel
        {
            /// <summary>
            /// Roomid
            /// </summary>
            public int roomid { get; set; }
            /// <summary>
            /// Uid
            /// </summary>
            public long uid { get; set; }
            /// <summary>
            /// bilibili英雄联盟赛事
            /// </summary>
            public string uname { get; set; }
            /// <summary>
            /// https://i0.hdslb.com/bfs/face/f07c74fe2a020b33ab1035fea6d3338b6a6e6749.jpg
            /// </summary>
            private string _face;
            public string face { get { return _face; } set { _face = value; } }
            /// <summary>
            /// LPL夏季赛 SNG vs SS / IG vs OMG
            /// </summary>
            public string title { get; set; }
            /// <summary>
            /// 英雄联盟
            /// </summary>
            public string live_tag_name { get; set; }
            /// <summary>
            /// Online
            /// </summary>
            public long online { get; set; }
            /// <summary>
            /// 
            /// </summary>
            public string playurl { get; set; }
            /// <summary>
            /// Accept_quality
            /// </summary>
            public List<string> accept_quality { get; set; }
            /// <summary>
            /// Current_quality
            /// </summary>
            public int current_quality { get; set; }
            /// <summary>
            /// Pk_id
            /// </summary>
            public int pk_id { get; set; }
            /// <summary>
            /// Special_attention
            /// </summary>
            public int special_attention { get; set; }
            /// <summary>
            /// Area
            /// </summary>
            public int area { get; set; }
            /// <summary>
            /// 电子竞技
            /// </summary>
            public string area_name { get; set; }
            /// <summary>
            /// Area_v2_id
            /// </summary>
            public int area_v2_id { get; set; }
            /// <summary>
            /// 英雄联盟
            /// </summary>
            public string area_v2_name { get; set; }
            /// <summary>
            /// Broadcast_type
            /// </summary>
            public int broadcast_type { get; set; }
            /// <summary>
            /// 游戏
            /// </summary>
            public string area_v2_parent_name { get; set; }
            /// <summary>
            /// Official_verify
            /// </summary>
            public int official_verify { get; set; }
            /// <summary>
            /// Area_v2_parent_id
            /// </summary>
            public int area_v2_parent_id { get; set; }
            /// <summary>
            /// https://live.bilibili.com/7734200?broadcast_type=0
            /// </summary>
            public string link { get; set; }
            /// <summary>
            /// https://i0.hdslb.com/bfs/live/ca7b6f478308095faf26edaad72288dacb0e30cf.jpg
            /// </summary>
            public string cover { get; set; }

            public string CardTitle => string.IsNullOrWhiteSpace(title) ? uname + " 的直播间" : title;
            public string CardMeta => (string.IsNullOrWhiteSpace(area_v2_name) ? "直播中" : area_v2_name)
                + (online > 0 ? "  ·  人气 " + Online : "");

            public string Online
            {
                get { return online.ToW(); }
            }
        }
        public class NotLivingModel
        {
            /// <summary>
            /// 2小时前
            /// </summary>
            public string live_desc { get; set; }
            public string desc
            {
                get
                {
                    return string.IsNullOrWhiteSpace(live_desc) ? area_v2_name : live_desc;
                }
            }
            /// <summary>
            /// Roomid
            /// </summary>
            public int roomid { get; set; }
            /// <summary>
            /// Uid
            /// </summary>
            public long uid { get; set; }
            /// <summary>
            /// 宫本狗雨
            /// </summary>
            public string uname { get; set; }
            /// <summary>
            /// https://i0.hdslb.com/bfs/face/8c49a758216f9bd14b0046afe48a3514f44126f0.jpg
            /// </summary>
            private string _face;
            public string face { get { return _face; } set { _face = value; } }
          
            /// <summary>
            /// Special_attention
            /// </summary>
            public int special_attention { get; set; }
            /// <summary>
            /// Official_verify
            /// </summary>
            public int official_verify { get; set; }
            /// <summary>
            /// Live_status
            /// </summary>
            public int live_status { get; set; }
            /// <summary>
            /// Broadcast_type
            /// </summary>
            public int broadcast_type { get; set; }
            /// <summary>
            /// Pk_id
            /// </summary>
            public int pk_id { get; set; }
            /// <summary>
            /// Area
            /// </summary>
            public int area { get; set; }
            /// <summary>
            /// Attentions
            /// </summary>
            public long attentions { get; set; }
            /// <summary>
            /// 电子竞技
            /// </summary>
            public string area_name { get; set; }
            /// <summary>
            /// Area_v2_id
            /// </summary>
            public int area_v2_id { get; set; }
            /// <summary>
            /// 英雄联盟
            /// </summary>
            public string area_v2_name { get; set; }
            /// <summary>
            /// 游戏
            /// </summary>
            public string area_v2_parent_name { get; set; }
            /// <summary>
            /// Area_v2_parent_id
            /// </summary>
            public int area_v2_parent_id { get; set; }
            /// <summary>
            /// https://live.bilibili.com/5279?broadcast_type=0
            /// </summary>
            public string link { get; set; }
            public string FansNum
            {
                get { return attentions > 0 ? attentions.ToW() : "—"; }
            }

            public Visibility rounding
            {
                get
                {
                    if (live_status==2)
                    {
                        return Visibility.Visible;
                    }
                    else
                    {
                        return Visibility.Collapsed;
                    }
                }
            }
           
        }

    }
}
