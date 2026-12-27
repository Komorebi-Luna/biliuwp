using BiliBili.UWP.Helper;
using System;
using Newtonsoft.Json.Linq;
class Regression3108 {
    static void Check(bool pass,string label) {
        if (!pass) throw new Exception(label);
        Console.WriteLine("PASS "+label);
    }
    static void Main() {
        Check(ClientData8.Quality(112,null,0)=="1080P+" && ClientData8.Quality(116,null,0)=="1080P60","compact");
        Check(ClientData8.Quality(112,null,1).Contains("高码率") && ClientData8.Quality(116,null,1).Contains("60"),"details");
        Check(ClientData8.Quality(112,"custom",2)=="custom","original");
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
