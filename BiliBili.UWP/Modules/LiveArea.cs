using BiliBili.UWP.Models;
using BiliBili.UWP.Helper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BiliBili.UWP.Modules
{
    public class LiveArea : IModules
    {
        public async Task<ReturnModel<List<AreaList>>> GetAreaList()
        {
            try
            {
                var jObj = await WebAuth.GetJsonAsync("https://api.live.bilibili.com/room/v1/Area/getList?show_pinyin=1", false);
                var model = jObj.ToString().ToDynamicJObject();
                if (model.code == 0)
                {
                    var m = JsonConvert.DeserializeObject<List<AreaList>>(model.json["data"].ToString());
                    var rec = await GetRecAreaList();
                    if (rec.success)
                    {
                        m.Insert(0, new AreaList()
                        {
                            id = 0,
                            name = "推荐",
                            list = rec.data
                        });
                    }
                    return new ReturnModel<List<AreaList>>()
                    {
                        success = true,
                        data = m
                    };
                }
                else
                {
                    return new ReturnModel<List<AreaList>>()
                    {
                        success = false,
                        message = model.message.ToString()
                    };
                }

            }
            catch (Exception ex)
            {

                return HandelError<List<AreaList>>(ex);
            }
        }
        public async Task<ReturnModel<List<AreaListItem>>> GetRecAreaList()
        {
            try
            {
                var jObj = await WebAuth.GetJsonAsync("https://api.live.bilibili.com/room/v1/Area/getRecList", false);
                if ((int?)jObj["code"] == 0)
                {
                    var m = JsonConvert.DeserializeObject<List<AreaListItem>>(jObj["data"].ToString());
                    return new ReturnModel<List<AreaListItem>>() { success = true, data = m };
                }
                return new ReturnModel<List<AreaListItem>>() { success = false, message = (string)jObj["message"] ?? "读取推荐分区失败" };
            }
            catch (Exception ex)
            {
                return HandelError<List<AreaListItem>>(ex);
            }
        }

        public async Task<ReturnModel<AreaRoomList>> GetRoomList(int area_id,int parent_area_id, int page,string sort_type= "online")
        {
            try
            {
                string url = $"https://api.live.bilibili.com/room/v3/Area/getRoomList?area_id={area_id}&parent_area_id={parent_area_id}&page={page}&page_size=30&sort_type={sort_type}";
                var jObj = await WebAuth.GetJsonAsync(url, false);
                var model = jObj.ToString().ToDynamicJObject();

                if (model.code == 0)
                {
                    var m = JsonConvert.DeserializeObject<AreaRoomList>(model.json["data"].ToString());
                    return new ReturnModel<AreaRoomList>()
                    {
                        success = true,
                        data = m
                    };
                }
                else
                {
                    return new ReturnModel<AreaRoomList>()
                    {
                        success = false,
                        message = model.message.ToString()
                    };
                }

            }
            catch (Exception ex)
            {

                return HandelError<AreaRoomList>(ex);
            }
        }


    }

    public class AreaList
    {
        public int id { get; set; }
        public string name { get; set; }
        public List<AreaListItem> list { get; set; }
    }
    public class AreaListItem
    {
        public int id { get; set; }
        public int parent_id { get; set; }
        public string parent_name { get; set; }
        public string name { get; set; }
        public string pic { get; set; }
        public int hot_status { get; set; }
        public int area_type { get; set; }
    }

    public class AreaRoomList
    {
        public int count { get; set; }
        public ObservableCollection<RoomListItem> list { get; set; }
        public List<AreaRoomListBannerItem> banner { get; set; }
        public List<new_tags> new_tags{ get; set; }
    }
    public class AreaRoomListBannerItem
    {
        public int id { get; set; }
        public string pic { get; set; }
        public string title { get; set; }
        public string link { get; set; }
    }
    public class new_tags
    {
        public int id { get; set; }
        public string name { get; set; }
        public string sort_type { get; set; }
        public string sort { get; set; }
    }

}
