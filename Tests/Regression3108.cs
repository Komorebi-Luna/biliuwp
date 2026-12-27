using BiliBili.UWP.Helper;
using System;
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
