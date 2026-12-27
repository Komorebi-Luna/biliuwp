using BiliBili.UWP.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BiliBili.UWP.Api.User
{
    public class FollowAPI
    {
        /// <summary>
        /// 我的追番
        /// </summary>
        /// <param name="page">页数</param>
        /// <param name="status">0=全部，1=想看，2=在看，3=看过</param>
        /// <param name="pagesize">每页数量</param>
        /// <returns></returns>
        public ApiModel MyFollowBangumi(int page = 1, int status = 0, int pagesize = 20)
        {
            ApiModel api = new ApiModel()
            {
                method = HttpMethod.GET,
                baseUrl = "https://api.bilibili.com/pgc/app/follow/v2/bangumi",
                parameter = ApiUtils.MustParameter(ApiUtils.AndroidKey, true) + $"&pn={page}&ps={pagesize}&status={status}",
            };
            api.parameter += ApiUtils.GetSign(api.parameter, ApiUtils.AndroidKey);
            return api;
        }
        /// <summary>
        /// 我的追剧
        /// </summary>
        /// <param name="page">页数</param>
        /// <param name="status">0=全部，1=想看，2=在看，3=看过</param>
        /// <param name="pagesize">每页数量</param>
        /// <returns></returns>
        public ApiModel MyFollowCinema(int page = 1, int status = 0, int pagesize = 20)
        {
            ApiModel api = new ApiModel()
            {
                method = HttpMethod.GET,
                baseUrl = "https://api.bilibili.com/pgc/app/follow/v2/cinema",
                parameter = ApiUtils.MustParameter(ApiUtils.AndroidKey, true) + $"&pn={page}&ps={pagesize}&status={status}",
            };
            api.parameter += ApiUtils.GetSign(api.parameter, ApiUtils.AndroidKey);
            return api;
        }
        /// <summary>
        /// 收藏番剧
        /// </summary>
        /// <returns></returns>
        public ApiModel FollowSeason(string season_id)
        {
            ApiModel api = new ApiModel()
            {
                method = HttpMethod.POST,
                baseUrl = $"https://api.bilibili.com/pgc/app/follow/add",
                body = ApiUtils.MustParameter(ApiUtils.AndroidKey, true) + $"&season_id={season_id}"
            };
            api.body += ApiUtils.GetSign(api.body, ApiUtils.AndroidKey);
            return api;
        }
        /// <summary>
        /// 取消收藏番剧
        /// </summary>
        /// <returns></returns>
        public ApiModel CancelFollowSeason(string season_id)
        {
            ApiModel api = new ApiModel()
            {
                method = HttpMethod.POST,
                baseUrl = $"https://api.bilibili.com/pgc/app/follow/del",
                body = ApiUtils.MustParameter(ApiUtils.AndroidKey, true) + $"&season_id={season_id}"
            };
            api.body += ApiUtils.GetSign(api.body, ApiUtils.AndroidKey);
            return api;
        }

        /// <summary>
        /// 设置状态
        /// </summary>
        /// <returns></returns>
        public ApiModel SetSeasonStatus(string season_id, int status)
        {
            ApiModel api = new ApiModel()
            {
                method = HttpMethod.POST,
                baseUrl = "https://api.bilibili.com/pgc/app/follow/status/update",
                body = ApiUtils.MustParameter(ApiUtils.AndroidKey, true) + $"&season_id={season_id}&status={status}"
            };
            api.body += ApiUtils.GetSign(api.body, ApiUtils.AndroidKey);
            return api;
        }

        /// <summary>
        /// 我的收藏夹/收藏的收藏夹
        /// </summary>
        /// <returns></returns>
        public ApiModel MyFavorite()
        {
            ApiModel api = new ApiModel()
            {
                method = HttpMethod.GET,
                baseUrl = "https://api.bilibili.com/medialist/gateway/base/space",
                parameter = ApiUtils.MustParameter(ApiUtils.AndroidKey, true) + $"&up_mid={ApiHelper.GetUserId()}"
            };
            api.parameter += ApiUtils.GetSign(api.parameter, ApiUtils.AndroidKey);
            return api;
        }

        /// <summary>
        /// 我创建的收藏夹
        /// </summary>
        /// <returns></returns>
        public ApiModel MyCreatedFavorite(string aid)
        {
            ApiModel api = new ApiModel()
            {
                method = HttpMethod.GET,
                baseUrl = "https://api.bilibili.com/x/v3/fav/folder/created/list-all",
                parameter = $"up_mid={WebAuth.Uid}&rid={aid}&type=2&jsonp=jsonp"
            };
            return api;
        }

        /// <summary>
        /// 添加到收藏夹
        /// </summary>
        /// <returns></returns>
        public ApiModel AddFavorite(List<string> fav_ids, string avid)
        {
            var ids = fav_ids == null ? "" : string.Join(",", fav_ids);
            ApiModel api = new ApiModel()
            {
                method = HttpMethod.POST,
                baseUrl = "https://api.bilibili.com/x/v3/fav/resource/deal",
                body = $"rid={avid}&type=2&add_media_ids={Uri.EscapeDataString(ids)}&del_media_ids=&platform=web&csrf={Uri.EscapeDataString(WebAuth.Csrf)}"
            };
            return api;
        }

        /// <summary>
        /// 创建收藏夹
        /// </summary>
        /// <returns></returns>
        public ApiModel CreateFavorite(string title, bool privacy)
        {
            ApiModel api = new ApiModel()
            {
                method = HttpMethod.POST,
                baseUrl = "https://api.bilibili.com/medialist/gateway/base/add",
                body = ApiUtils.MustParameter(ApiUtils.AndroidKey, true) + $"privacy={(privacy ? 1 : 0)}&title={Uri.EscapeDataString(title)}"
            };
            api.body += ApiUtils.GetSign(api.body, ApiUtils.AndroidKey);
            return api;
        }


        /// <summary>
        /// 收藏夹信息，含视频
        /// </summary>
        /// <returns></returns>
        public ApiModel FavoriteInfo(string fid, string keyword, int page = 1)
        {
            ApiModel api = new ApiModel()
            {
                method = HttpMethod.GET,
                baseUrl = "https://api.bilibili.com/medialist/gateway/base/detail",
                parameter = ApiUtils.MustParameter(ApiUtils.AndroidKey, true) + $"&media_id={fid}&mid={ApiHelper.GetUserId()}&keyword={Uri.EscapeDataString(keyword)}&pn={page}&ps=20"
            };
            api.parameter += ApiUtils.GetSign(api.parameter, ApiUtils.AndroidKey);
            return api;
        }


        /// <summary>
        /// 收藏夹移除视频
        /// </summary>
        /// <returns></returns>
        public ApiModel RemoveFavorite(string fid, string avid)
        {
            ApiModel api = new ApiModel()
            {
                method = HttpMethod.POST,
                baseUrl = "https://api.bilibili.com/x/v2/fav/video/del",
                body = ApiUtils.MustParameter(ApiUtils.AndroidKey, true) + $"&fid={fid}&aid={avid}"
            };
            api.body += ApiUtils.GetSign(api.body, ApiUtils.AndroidKey);
            return api;
        }

    }
}
