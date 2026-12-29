using BiliBili.UWP.Helper;
using Newtonsoft.Json.Linq;
using System;
using System.Globalization;
using System.Linq;
using System.IO;

class PlayerTests
{
    const string Aid="117829475238986", Cid="44670714125";
    static void Check(bool value,string name)
    {
        if(!value)throw new Exception(name);
        Console.WriteLine("PASS "+name);
    }
    static void Main(string[] args)
    {
        double rate;
        Check(PlayerPreferences.Parse("3.5",out rate) && rate==3.5,"insert 3.5");
        Check(PlayerPreferences.All("3.5;3.5;2.5;4").SequenceEqual(new[]{4,3.5,3,2.5,2,1.5,1.25,1,.75,.5}),"merge, sort and deduplicate");
        Check(PlayerPreferences.Custom("0.1;4.01;NaN;Infinity;bad;1.25;1.37").SequenceEqual(new[]{1.37}),"discard damaged settings");
        var custom=PlayerPreferences.Custom("2.67;3.5;1.37");
        custom.Remove(3.5);
        var stored=PlayerPreferences.Serialize(custom);
        Check(stored=="2.67;1.37" && PlayerPreferences.Custom(stored).SequenceEqual(custom),"remove and persist");
        CultureInfo.CurrentCulture=new CultureInfo("fr-FR");
        Check(PlayerPreferences.Parse("1,36",out rate) && rate==1.36 && PlayerPreferences.Serialize(new[]{rate})=="1.36","locale invariant storage");
        Check(PlayerPreferences.Custom(string.Join(";",Enumerable.Range(101,80).Select(i=>(i/100.0).ToString(CultureInfo.InvariantCulture)))).Count==24,"preset limit");
        Check(!PlayerPreferences.Parse("1e2",out rate) && !PlayerPreferences.Parse("4.01",out rate),"reject unsupported speed");
        var sample=JObject.Parse(@"{'code':0,'data':{'aid':117829475238986,'cid':44670714125,'subtitle':{'subtitles':[
           {'lan':'ai-zh','lan_doc':'中文','subtitle_url':'//aisubtitle.hdslb.com/a'},
           {'lan':'zh-Hant','lan_doc':'繁體中文','subtitle_url':'https://i0.hdslb.com/b'},
           {'lan':'zh-CN','lan_doc':'中文','ai_type':1,'subtitle_url':'//i0.hdslb.com/c'},
           {'lan':'en','lan_doc':'English','subtitle_url':'//i0.hdslb.com/d'},
           {'lan':'zh-Hans','lan_doc':'简体中文','subtitle_url':'//i0.hdslb.com/e'},
           {'lan':'zh-Hans','subtitle_url':'//i0.hdslb.com/e'},
           {'lan':'zh-Hans','cid':44670714124,'subtitle_url':'//i0.hdslb.com/wrong'},
           {'lan':'zh-Hans','aid':11,'subtitle_url':'//i0.hdslb.com/wrong2'},
           {'lan':'zh-Hans','subtitle_url':''},null]}}}");
        var result=SubtitleTracks.Parse(sample,Aid,Cid);
        Check(result.Error==null && result.subtitles.Count==5,"large IDs, bad rows, duplicates and per-track IDs");
        Check(result.subtitles.First().subtitle_url=="https://i0.hdslb.com/e","prefer human simplified Chinese");
        Check(result.subtitles.Count(x=>x.IsAuto)==2,"identify generated tracks by language and metadata");
        Check(SubtitleTracks.Parse(sample,Aid,"44670714126").subtitles.Count==0,"wrong part");
        Check(SubtitleTracks.Parse(sample,"117829475238987",Cid).subtitles.Count==0,"wrong video");
        Check(SubtitleTracks.Parse(new JObject(),Aid,Cid).Error!=null,"unavailable API is not an empty track list");
        sample["data"]["subtitle"]["subtitles"]=new JArray();
        Check(SubtitleTracks.Parse(sample,Aid,Cid).Error==null,"valid empty subtitle list");
        sample["data"]["cid"]=null;
        Check(SubtitleTracks.Parse(sample,Aid,Cid).Error!=null,"missing part identity");
        Check(SubtitleTracks.Address("https://hdslb.com.example.invalid/track")==null &&
              SubtitleTracks.Address("file:///track")==null && SubtitleTracks.Address("//account@i0.hdslb.com/path")==null,"reject unrelated subtitle addresses");
        Check(SubtitleTracks.Address("http://i0.hdslb.com/a?q=1")=="https://i0.hdslb.com/a?q=1","HTTPS upgrade with query");
        var cues=SubtitleTracks.ParseBody(JObject.Parse(@"{'body':[
           {'from':4.7,'to':5,'content':'B'},null,{'from':6,'to':3,'content':'wrong'},
           {'from':'1.5','to':'2.25','content':' A '},{'from':{},'to':3,'content':'malformed'},
           {'from':2,'to':3,'content':' '},{'from':0,'to':'NaN','content':'malformed'}]}"));
        Check(cues.body.Count==2 && cues.body[0].content=="A" && cues.body[0].from==1.5 && cues.body[1].content=="B","sort valid cues, skip malformed rows");
        Check(SubtitleTracks.ParseBody(new JObject())==null,"missing body");
        foreach(var file in args)
        {
            var data=JObject.Parse(File.ReadAllText(file));
            var ids=Path.GetFileNameWithoutExtension(file).Split('-');
            Check(SubtitleTracks.Parse(data,ids[0],ids[1]).Error==null,"public API response "+ids[0]);
        }
    }
}
