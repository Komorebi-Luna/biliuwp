using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using BiliBili.UWP.Helper;

class Regression3107
{
    static void Check(bool ok) { if (!ok) throw new Exception("Test failed"); }
    static void Main(string[] args)
    {
        var s = JObject.Parse(@"{'stat':{'views':2259460168,'danmakus':3000000000,'favorites':3000000001},
          'episodes':[{'id':4567891234,'cid':5000000000,'aid':117846587740567}],
          'styles':['推理',{'name':'动画'}],'user_status':{'progress':''},'evaluate':'原始简介'}");
        var model = ClientData7.Season(s).ToObject<BangumiDataModel>();
        Check(model.stat.views == 2259460168L && model.stat.PlayCount.EndsWith("亿") && model.episodes[0].danmaku == 5000000000L);
        Check(model.styles[1].name == "动画" && model.evaluate == "原始简介");
        foreach (var url in new [] { "https://i0.hdslb.com/test.jpg","http://i0.hdslb.com/test.jpg","//i0.hdslb.com/test.jpg" })
            Check(ClientData7.ImageUrl(url) == "https://i0.hdslb.com/test.jpg");
        var rooms = ClientData7.FollowRooms(JObject.Parse(@"{'total':3,'list':[{'roomid':6,'uid':8600000000,'live_status':1},
          {'room_info':{'room_id':8,'live_status':2},'user_info':{'uname':'测试'}}]}"),1,2,out var more);
        Check(more && (long)rooms[0]["uid"] == 8600000000L && (string)rooms[1]["uname"] == "测试" && (int)rooms[1]["live_status"] == 2);
        Check(ClientData7.FollowRooms(JObject.Parse("{'list':[]}"),2,2,out more).Count == 0 && !more);
        var bag = ClientData7.Bag(JObject.Parse("{'list':[{'bag_id':9000000000,'gift_id':2,'gift_num':3,'gift_info':{'name':'test'}}]}")).ToObject<List<LiveMyGiftsModel>>();
        Check(bag.Single().bag_id == 9000000000L && bag[0].name == "test");
        Check(ClientData7.Bag(JObject.Parse("{'list':null}")).Count == 0);
        var g = JObject.Parse(@"{'gift_config':{'base_config':{'list':[{'id':1,'name':'base','price':1}]},
           'room_config':[{'id':1,'name':'room','price':2}]},'gift_data':{'room_gift_list':{'gold_list':[{'id':1},{'id':1},{'id':999}]}}}");
        Check((string)ClientData7.Gifts(g).Single()["name"] == "room");
        Console.WriteLine("PASS overflow, metadata, covers, followed rooms, bag and gift merge");
        foreach (var file in args)
        {
            var response = JObject.Parse(File.ReadAllText(file));
            if (file.StartsWith("gift"))
            {
                var gifts = ClientData7.Gifts((JObject)response["data"]).ToObject<List<AllGiftsModel>>();
                Check(gifts.Count > 0 && gifts.All(x=>x.img_basic.StartsWith("https://") && x.name.Length>0));
                Console.WriteLine("PASS {0} count={1}",file,gifts.Count);
            }
            else
            {
                var season = ClientData7.Season((JObject)response["result"]).ToObject<BangumiDataModel>();
                Check(season.episodes.Count > 0 && season.episodes.All(x=>x.cid > 0 && x.aid > 0));
                Check(season.evaluate.Length > 0 && season.detail_media.area.Count > 0);
                if (file=="38260") Check(season.episodes.Count==13 && !string.IsNullOrWhiteSpace(season.detail_media.actor) && !string.IsNullOrWhiteSpace(season.detail_media.staff));
                Console.WriteLine("PASS ss{0} episodes={1}, seasons={2}, views={3}",file,season.episodes.Count,season.seasons.Count,season.stat.views);
            }
        }
    }
}
