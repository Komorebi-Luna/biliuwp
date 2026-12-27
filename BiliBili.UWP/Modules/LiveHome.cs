using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using System.ComponentModel;
using Newtonsoft.Json;
using System.Windows.Input;
using BiliBili.UWP.Pages;
using BiliBili.UWP.Helper;
using Newtonsoft.Json.Linq;
using Windows.UI.Xaml;

namespace BiliBili.UWP.Modules
{
    public class LiveHome : LiveCommand, INotifyPropertyChanged
    {
 
        public LiveHome()
        {
           
        }
        public event PropertyChangedEventHandler PropertyChanged;
        private bool _Loading = true;

        public bool Loading
        {   
            get { return _Loading; }
            set { _Loading = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Loading")); }
        }


        private live_area_entrance_v2 _areas;
        /// <summary>
        /// 分区信息
        /// </summary>
        public live_area_entrance_v2 Areas
        {
            get { return _areas; }
            set { _areas = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Areas")); }
        }

        private live_banner _banner;
        /// <summary>
        /// Banner
        /// </summary>
        public live_banner Banner
        {
            get { return _banner; }
            set { _banner = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Banner")); }
        }

        private live_hour_rank _hour_rank;
        /// <summary>
        /// Banner
        /// </summary>
        public live_hour_rank HourRank
        {
            get { return _hour_rank; }
            set { _hour_rank = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("HourRank")); }
        }

        private List<room_list> _room_list;
        /// <summary>
        /// Banner
        /// </summary>
        public List<room_list> RoomList
        {
            get { return _room_list; }
            set { _room_list = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("RoomList")); }
        }


        public Visibility ShowBanner
        {
            get { return Banner != null && Banner.list != null && Banner.list.Count > 0 ? Visibility.Visible : Visibility.Collapsed; }
        }
        public Visibility ShowRank
        {
            get { return HourRank != null && HourRank.list != null && HourRank.list.Count >= 3 ? Visibility.Visible : Visibility.Collapsed; }
        }

        public async Task LoadHome()
        {
            try
            {
                Loading = true;
                // 1. 推荐直播间（当前可用的公开接口）
                var recObj = await WebAuth.GetJsonAsync("https://api.live.bilibili.com/room/v1/room/get_user_recommend?page=1&page_size=24", false);
                var rooms = new ObservableCollection<room_list_item>();
                if ((int?)recObj["code"] == 0 && recObj["data"] is JArray roomArr)
                {
                    foreach (var it in roomArr.OfType<JObject>())
                    {
                        rooms.Add(new room_list_item()
                        {
                            roomid = (int?)it["roomid"] ?? 0,
                            title = (string)it["title"] ?? "",
                            uname = (string)it["uname"] ?? "",
                            online = (long?)it["online"] ?? 0,
                            cover = (string)(it["user_cover"] ?? it["system_cover"] ?? it["cover"]) ?? "",
                            area_v2_name = ((string)(it["areaName"] ?? it["area_v2_name"])) ?? ""
                        });
                    }
                }
                else
                {
                    Utils.ShowMessageToast((string)recObj["message"] ?? "读取直播推荐失败");
                }
                RoomList = new List<room_list>()
                {
                    new room_list()
                    {
                        module_info = new live_module_info() { title = "为你推荐", link = "https://live.bilibili.com/all" },
                        list = rooms
                    }
                };

                // 2. 直播分区
                var areaObj = await WebAuth.GetJsonAsync("https://api.live.bilibili.com/room/v1/Area/getList?show_pinyin=1", false);
                var areaItems = new ObservableCollection<live_area_entrance_v2_item>();
                if ((int?)areaObj["code"] == 0 && areaObj["data"] is JArray parents)
                {
                    foreach (var parent in parents.OfType<JObject>().Take(5))
                    {
                        int pid = (int?)parent["id"] ?? 0;
                        string pname = (string)parent["name"] ?? "";
                        foreach (var child in (parent["list"] as JArray ?? new JArray()).OfType<JObject>().Take(2))
                        {
                            int cid = (int?)child["id"] ?? 0;
                            string cname = (string)child["name"] ?? "";
                            areaItems.Add(new live_area_entrance_v2_item()
                            {
                                id = cid,
                                title = cname,
                                pic = (string)child["pic"] ?? "",
                                area_v2_id = cid,
                                area_v2_parent_id = pid,
                                link = "https://live.bilibili.com/app/area?parent_area_id=" + pid + "&parent_area_name=" + Uri.EscapeDataString(pname) + "&area_id=" + cid + "&area_name=" + Uri.EscapeDataString(cname)
                            });
                        }
                    }
                }
                Areas = new live_area_entrance_v2()
                {
                    module_info = new live_module_info() { title = "直播分区" },
                    list = areaItems
                };
                Banner = new live_banner() { list = new ObservableCollection<live_banner_item>() };
                HourRank = null;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("ShowBanner"));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("ShowRank"));
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取直播首页失败", LogType.ERROR, ex);
                Utils.ShowMessageToast("读取直播失败，请检查网络连接");
            }
            finally
            {
                Loading = false;
            }
        }

    }
    public class live_home
    {
        public List<live_banner> banner { get; set; }
        public List<live_area_entrance_v2> area_entrance_v2 { get; set; }
        public List<live_area_entrance_v2> area_entrance { get; set; }
        public List<live_hour_rank> hour_rank { get; set; }
        public List<room_list> room_list { get; set; }
    }
    public class live_module_info
    {
        public int id { get; set; }
        public int type { get; set; }
        public int sort { get; set; }
        public string title { get; set; }
        public string link { get; set; }
        public string pic { get; set; }
        public int count { get; set; }
    }
    public class live_extra_info
    {
        public string sub_title { get; set; }
    }

    public class live_area_entrance_v2
    {
        public live_module_info module_info { get; set; }
        public ObservableCollection<live_area_entrance_v2_item> list { get; set; }
    }
    public class live_area_entrance_v2_item
    {
        public int id { get; set; }
        public string title { get; set; }
        public string link { get; set; }
        public string pic { get; set; }
        public int area_v2_id { get; set; }
        public int area_v2_parent_id { get; set; }
        public int tag_type { get; set; }
    }

    public class live_banner
    {
        
        public live_module_info module_info { get; set; }
        public ObservableCollection<live_banner_item> list { get; set; }
    }
    public class live_banner_item : LiveCommand
    {
        public int id { get; set; }
        public string title { get; set; }
        public string link { get; set; }
        public string pic { get; set; }
        public string content { get; set; }
    }
    public class live_hour_rank
    {
        public live_module_info module_info { get; set; }
        public live_extra_info extra_info { get; set; }
        public ObservableCollection<live_hour_rank_item> list { get; set; }
    }
    public class live_hour_rank_item:LiveCommand
    {
        public int uid { get; set; }
        public int roomid { get; set; }
        public string uname { get; set; }
        public string face { get; set; }
        public int area_v2_parent_id { get; set; }
        public int area_v2_id { get; set; }
        public string area_v2_name { get; set; }
        public string area_v2_parent_name { get; set; }
    }

    public class room_list:LiveCommand
    {
        public live_module_info module_info { get; set; }
        public ObservableCollection<room_list_item> list { get; set; }
    }
    public class room_list_item
    {
        public int area_v2_parent_id { get; set; }
        public int area_v2_id { get; set; }
        public string area_v2_name { get; set; }
        public string area_v2_parent_name { get; set; }
        public string cover { get; set; }
        public string title { get; set; }
        public int roomid { get; set; }
        public string uname { get; set; }
        public long online { get; set; }
        public string online_str {
            get
            {
                if (online >= 10000)
                {
                    return (online / (double)10000).ToString("0.00") + "万";
                }
                else {
                    return online.ToString();
                }
            }
        }
    }
}
