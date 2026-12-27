using System;
using System.IO;
using System.Linq;
using System.Text;
using BiliBili.UWP;
using BiliBili.UWP.Helper;
using Newtonsoft.Json.Linq;
using ZXing;

class Regression3106
{
    static void Check(bool ok, string label)
    {
        if (!ok) throw new Exception(label);
        Console.WriteLine("PASS " + label);
    }

    static void Main(string[] args)
    {
        const string url = "https://www.bilibili.com/video/BV1EE411w75R";
        var writer = new BarcodeWriterPixelData
        {
            Format = BarcodeFormat.QR_CODE,
            Options = new ZXing.Common.EncodingOptions { Width = 320, Height = 320, Margin = 4 }
        };
        var frame = writer.Write(url);
        var result = QrFrame.Decode(frame.Pixels, frame.Width, frame.Height);
        Check(result == url && BiliLinks.Resolve(result) == url, "QR BGRA32 plus URL");
        var rotated = new byte[frame.Pixels.Length];
        for (int y = 0; y < 320; y++)
            for (int x = 0; x < 320; x++)
                Array.Copy(frame.Pixels, 4*(y*320 + x), rotated, 4*(x*320 + 319-y), 4);
        Check(QrFrame.Decode(rotated,320,320) == url, "rotated QR");
        Check(QrFrame.Decode(new byte[320*320*4],320,320) == null &&
              QrFrame.Decode(new byte[3],320,320) == null, "empty and incomplete frames");
        foreach (var value in new[] { "null", "''", "'看到第 2 话'", "{'last_ep_id':4800000000,'index_show':'看到第 2 话'}" })
        {
            var source = JObject.Parse("{'season_id':10,'new_ep':{'id':4800000000},'progress':"+value+"}");
            var item = DisplayData.Season(source);
            var detail = item.ToObject<FollowSeasonInfo>();
            var home = item.ToObject<FollowSeasonModel>();
            Check(detail.new_ep.id == 4800000000 && detail.progress.index_show == home.progress_text &&
                !string.IsNullOrEmpty(home.progress_text), "progress " + source["progress"].Type);
        }
        foreach (var file in args.Where(f=>f.EndsWith(".json")))
        {
            var obj = JObject.Parse(File.ReadAllText(file));
            var rows = (JArray)obj["data"]["list"];
            int count = 0;
            foreach (var row in rows.OfType<JObject>())
            {
                var item = DisplayData.Season(row);
                if (item.ToObject<FollowSeasonInfo>().season_id > 0 &&
                    item.ToObject<FollowSeasonModel>().season_id > 0) count++;
            }
            Check(count == rows.Count && count > 0, "public season rows " + count);
        }
        if(args.Length > 0)
        {
            var raw = File.ReadAllBytes(args[0]);
            var events = LivePackets.Decode(raw);
            Check(events.Count == 3 && (string)events[0]["cmd"] == "JOIN" &&
                (string)events[2]["cmd"] == "DANMU_MSG", "join plus compressed batch");
            Check(LivePackets.Decode(raw.Take(12).ToArray()).Count == 0, "truncated frame");
        }
    }
}
