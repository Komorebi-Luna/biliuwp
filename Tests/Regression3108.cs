using BiliBili.UWP.Helper;
using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
class Regression3108 {
    static void Check(bool pass,string label) {
        if (!pass) throw new Exception(label);
        Console.WriteLine("PASS "+label);
    }
    static void Main() {
        foreach (int q in new[] {112,116}) {
            Check(ClientData8.Quality(q,"custom",0)=="1080P60","60 alias "+q);
            Check(ClientData8.Quality(q,"custom",1)=="1080P+","plus alias "+q);
        }
        Check(ClientData8.Quality(80,null,1)=="1080P","standard 1080p");
        Check(ClientData8.SenderName(JObject.Parse("{user:{base:{name:'小明'}}}"))=="小明：","history user");
        Check(ClientData8.SenderName(JObject.Parse("{nickname:'小红'}"))=="小红：","legacy nickname");
        Check(ClientData8.SenderName(JObject.Parse("{uinfo:{base:{name:'主播'}}}"))=="主播：","live sender");
        Check(ClientData8.SenderName(null,"甲")=="甲：" && ClientData8.SenderName(null)=="观众：","missing name");
        var dash = new[]{"video.m4s","audio.m4s"};
        Check(ClientData8.MediaNames(new[]{"VIDEO.M4S","audio.m4s"},null).Length==2,"legacy dash");
        Check(ClientData8.MediaNames(new[]{"video.m4s"},null).Length==0,"missing audio");
        Check(ClientData8.MediaNames(new[]{"audio.m4s","000.mp4"},dash).Length==0,"missing video with stale mp4");
        Check(ClientData8.MediaNames(new[]{"000.flv"},new[]{"000.flv","001.flv"}).Length==0,"missing segment");
        Check(ClientData8.MediaNames(new[]{"000.MP4","thumb.jpg"},null).Length==1,"MP4 and cover");
        var film=JObject.Parse("{order:'100万追剧'}");
        ClientData8.NormalizeOrder(film);
        Check((string)film["order"]["follow"]=="100万追剧","new index order");
        film=JObject.Parse("{order:{score:'9.6'}}");
        ClientData8.NormalizeOrder(film);
        Check((string)film["order"]["score"]=="9.6","legacy index order");
        Check(ClientData8.CacheLabel(116,1)=="1080P+（已缓存）" && ClientData8.CacheLabel(0,0,720)=="720P（已缓存）","cache quality");
        Check(ClientData8.RankFace(JObject.Parse("{face:'',userInfo:{base:{face:'//i0.hdslb.com/a'}}}"))=="https://i0.hdslb.com/a","nested rank avatar");
        Check(ClientData8.PaidMessage(JObject.Parse("{price:30,message:'加油'}"))=="【醒目留言 ¥30】加油","super chat");
        bool more;
        var follows=ClientData7.FollowRooms(JObject.Parse("{list:[{room_info:{room_id:23,cover_from_user:'',keyframe:'//img.test/frame',title:'Live'}}]}"),1,20,out more);
        Check((string)follows[0]["cover"]=="https://img.test/frame" && !more,"live cover fallback");
        var live=JObject.Parse("{g_qn_desc:[{qn:250,desc:'超清'}],stream:[{format:[{codec:[{current_qn:80,base_url:'/a',url_info:[{host:'https://low.test'}]},{current_qn:10000,accept_qn:[10000,250,80],base_url:'/b',url_info:[{host:'https://hi.test',extra:'?k=1'}]}]}]}]}");
        var lines=new List<string>();
        var offered=new Dictionary<int,string>();
        Check(ClientData8.LiveLines(live,10000,lines,offered)==10000 && lines.Count==1 && lines[0]=="https://hi.test/b?k=1" && offered[250]=="超清","live actual lines and offered quality");
        lines.Clear(); offered.Clear();
        Check(ClientData8.LiveLines(live,80,lines,offered)==80 && lines.Count==1 && lines[0]=="https://low.test/a","manual live quality");
        lines.Clear(); offered.Clear();
        Check(ClientData8.LiveLines(live,400,lines,offered)==10000 && !offered.ContainsKey(400),"no false quality");
        Check(ClientData8.ActivityStatus(20,10,30)=="进行中" && ClientData8.ActivityStatus(10,10,30)=="进行中","activity start");
        Check(ClientData8.ActivityStatus(30,10,30)=="已结束" && ClientData8.ActivityStatus(9,10,30)=="未开始","activity boundaries");
        Check(ClientData8.ActivityStatus(20,0,0)=="","missing dates");
        var article = ClientData8.ArticleBlocks("<script>window.__INITIAL_STATE__={detail:{basic:{title:'专栏'},modules:[{module_content:null},{module_content:{paragraphs:[{text:{nodes:[{word:{words:'文字'}},{rich:{text:'链接'}}]}},{pic:{pics:[{url:'http://i0.hdslb.com/a.png'},{url:'https://i0.hdslb.com.fake.org/a.png'}]}}]}}]}};other();</script>");
        Check(article.Count==3 && (string)article[1]["text"]=="文字链接","opus text order");
        Check((string)article[2]["image"]=="https://i0.hdslb.com/a.png","opus image safety");
        Check(ClientData8.ArticleBlocks("empty")==null && ClientData8.ArticleBlocks("window.__INITIAL_STATE__={detail:{modules:[]}}")==null,"unavailable article");
        var fields=new JArray();
        for(int i=0;i<16;i++)fields.Add(0);
        fields[15]=new JObject{["extra"]="{emots:{'[委屈]':{url:'//i0.hdslb.com/a.png'},'[坏]':{url:'https://i0.hdslb.com.fake.org/b'}}}"};
        var e=ClientData8.Emotes(fields,"[坏]x[委屈]");
        Check(e.Count==1 && e["[委屈]"]=="https://i0.hdslb.com/a.png","inline and host filter");
        fields[13]=JObject.Parse("{url:'https://i0.hdslb.com/x.png'}");
        fields[15]["extra"]="bad";
        Check(ClientData8.Emotes(fields,"pic").ContainsKey("pic"),"picture and malformed extra");
        var data=JObject.Parse("{dash:{video:[{id:32,codecid:7,baseUrl:'https://test.invalid/32'},{id:80,codecid:12,base_url:'//test.invalid/80',segment_base:{initialization:'0-11',index_range:'12-15'}}],audio:[{baseUrl:'https://test.invalid/audio',codecs:'mp4a.40.2'}]}}");
        var track=NativeVideo.Video(data,80,true);
        Check((int)track["id"]==80 && (string)track["SegmentBase"]["indexRange"]=="12-15","quality before codec");
        Check((int)NativeVideo.Video(data,80,false)["id"]==32 && NativeVideo.Audio(data)!=null,"avc and audio");
        ((JArray)data["dash"]["video"]).Add(JObject.Parse("{id:80,codecid:7,baseUrl:'https://test.invalid/avc'}"));
        Check((int)NativeVideo.Video(data,80,true)["codecid"]==7,"avc preference at parity");
    }
}
