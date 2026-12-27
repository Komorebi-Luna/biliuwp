using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using BiliBili.UWP.Helper;

class NativeApiSmoke
{
    static void Check(bool ok, string step)
    {
        if (!ok) throw new Exception(step);
        Console.WriteLine("PASS " + step);
    }
    static async Task Probe(string url, string label)
    {
        using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) })
        {
            client.DefaultRequestHeaders.Referrer = new Uri(NativeVideo.Origin);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(NativeVideo.Agent);
            client.DefaultRequestHeaders.Range = new RangeHeaderValue(0, 63);
            using (var r = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
            {
                r.EnsureSuccessStatusCode();
                var input = await r.Content.ReadAsStreamAsync();
                var buf = new byte[64];
                int n = await input.ReadAsync(buf, 0, buf.Length);
                Check(n > 8 && System.Text.Encoding.ASCII.GetString(buf,4,4) == "ftyp", label + " ISO-BMFF header " + (int)r.StatusCode);
            }
        }
    }
    static async Task Run()
    {
        foreach (bool hot in new[] {false,true})
        {
            var list = await NativeVideo.FeedAsync(hot,1);
            Check(list.Count > 0 && list.All(c => ((string)c["uri"]).StartsWith("bilibili://video/")), (hot?"popular ":"home ") + list.Count);
        }
        var search = await NativeVideo.GetAsync("x/web-interface/search/type?search_type=video&keyword=" + Uri.EscapeDataString("科普"));
        Check(search["result"].Count() > 0, "search " + search["result"].Count());
        var detail = await NativeVideo.DetailAsync(null, "BV1EE411w75R");
        string aid = (string)detail["aid"], cid = (string)detail["pages"][0]["cid"];
        Check(aid == "98198658" && cid == "167618284", "BV/aid/cid");
        Console.WriteLine("download flag " + detail["rights"]?["download"]);
        var data = await NativeVideo.PlayAsync(aid,cid,64,true);
        var video = NativeVideo.Video(data,64,false);
        var audio = NativeVideo.Audio(data);
        Check((int)video["codecid"] == 7 && audio["SegmentBase"]["Initialization"]!=null && video["SegmentBase"]["indexRange"]!=null, "DASH AVC and AAC");
        var mp4 = await NativeVideo.PlayAsync(aid,cid,64,false);
        Check(mp4["durl"].Count() > 0, "MP4 fallback");
        await Task.WhenAll(Probe((string)video["baseUrl"],"video"), Probe((string)audio["baseUrl"],"audio"),
            Probe(NativeVideo.Secure((string)mp4["durl"][0]["url"]),"mp4"));
    }
    static int Main()
    {
        try { Run().GetAwaiter().GetResult(); return 0; }
        catch (Exception ex) { Console.WriteLine(ex.Message); return 1; }
    }
}
