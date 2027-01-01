using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using BiliBili.UWP.Helper;

public static class Regression3109
{
    static int pass = 0;
    static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception("FAIL " + name);
        pass++;
        Console.WriteLine("PASS " + name);
    }

    public static int Main()
    {
        string plain;

        var desc = JObject.Parse("{\"text\":\"hello[笑]\",\"rich_text_nodes\":[{\"type\":\"RICH_TEXT_NODE_TYPE_TEXT\",\"text\":\"hello\"},{\"type\":\"RICH_TEXT_NODE_TYPE_EMOJI\",\"text\":\"[笑]\",\"emoji\":{\"icon_url\":\"//i0.hdslb.com/bfs/emote/a.png\"}}]}");
        var segs = Harness.ParseSegments(desc, null, out plain);
        Check(segs.Count == 2 && !segs[0].IsEmoji && segs[0].Text == "hello", "text node");
        Check(segs[1].IsEmoji && segs[1].EmojiUrl == "https://i0.hdslb.com/bfs/emote/a.png" && segs[1].Text == "[笑]", "emoji node");
        Check(plain == "hello[笑]", "emoji plain text");

        desc = JObject.Parse("{\"rich_text_nodes\":[{\"type\":\"RICH_TEXT_NODE_TYPE_TEXT\",\"text\":\"@abc\",\"jump_url\":\"//space.bilibili.com/1\"}]}");
        segs = Harness.ParseSegments(desc, null, out plain);
        Check(segs.Count == 1 && segs[0].JumpUrl == "https://space.bilibili.com/1", "jump url protocol");

        desc = JObject.Parse("{\"rich_text_nodes\":[{\"type\":\"RICH_TEXT_NODE_TYPE_EMOJI\",\"text\":\"[赞]\",\"emoji\":{\"webp_url\":\"http://i0.hdslb.com/e.webp\"}}]}");
        segs = Harness.ParseSegments(desc, null, out plain);
        Check(segs.Count == 1 && segs[0].EmojiUrl == "https://i0.hdslb.com/e.webp", "emoji webp fallback");

        desc = JObject.Parse("{\"rich_text_nodes\":[{\"type\":\"RICH_TEXT_NODE_TYPE_EMOJI\",\"text\":\"[无图]\"}]}");
        segs = Harness.ParseSegments(desc, null, out plain);
        Check(segs.Count == 1 && !segs[0].IsEmoji && segs[0].Text == "[无图]" && plain == "[无图]", "emoji without icon keeps text");

        desc = JObject.Parse("{\"text\":\"plain body\"}");
        segs = Harness.ParseSegments(desc, null, out plain);
        Check(segs.Count == 1 && segs[0].Text == "plain body" && plain == "plain body", "legacy text fallback");

        segs = Harness.ParseSegments(desc, "fallback body", out plain);
        Check(segs.Count == 1 && segs[0].Text == "fallback body" && plain == "fallback body", "explicit fallback wins");

        segs = Harness.ParseSegments(new JObject(), null, out plain);
        Check(segs.Count == 0 && plain == "", "empty desc");

        Check(Harness.FormatViewTime(0) == "", "view time zero");
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        string today = Harness.FormatViewTime(now);
        Check(today.StartsWith("今天 ") && Regex.IsMatch(today, @"^今天 \d{2}:\d{2}$"), "view time today");
        string y = Harness.FormatViewTime(now - 86400);
        Check(y.StartsWith("昨天 ") && Regex.IsMatch(y, @"^昨天 \d{2}:\d{2}$"), "view time yesterday");
        string older = Harness.FormatViewTime(new DateTimeOffset(DateTimeOffset.Now.Year, 1, 15, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds());
        Check(Regex.IsMatch(older, @"^\d{2}-\d{2} \d{2}:\d{2}$"), "view time same year");
        string prev = Harness.FormatViewTime(now - 86400L * 400);
        Check(Regex.IsMatch(prev, @"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}$"), "view time previous year");

        Check(Harness.FormatProgress(0, 0) == "", "progress no duration");
        Check(Harness.FormatProgress(0, 100) == "", "progress zero");
        Check(Harness.FormatProgress(-1, 100) == "已看完", "progress finished");
        Check(Harness.FormatProgress(30, 125) == "看到 00:30 / 02:05", "progress short");
        Check(Harness.FormatProgress(4000, 4000) == "看到 1:06:40 / 1:06:40", "progress hour");
        Check(Harness.FormatProgress(500, 100) == "看到 01:40 / 01:40", "progress clamp");

        Console.WriteLine("TOTAL " + pass);
        return 0;
    }
}
