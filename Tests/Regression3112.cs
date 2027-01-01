using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace BiliBili.UWP.Helper
{
    public static class Regression3112
    {
        static int pass = 0;
        static void Check(bool ok, string name)
        {
            if (!ok) throw new Exception("FAIL " + name);
            pass++;
            Console.WriteLine("PASS " + name);
        }

        public static int Main(string[] args)
        {
            Run(args[0]).GetAwaiter().GetResult();
            Console.WriteLine("TOTAL " + pass);
            return 0;
        }

        static async Task Run(string dir)
        {
            string cardsJson = System.IO.File.ReadAllText(System.IO.Path.Combine(dir, "dyn_stub_cards.json"));
            string detailJson = System.IO.File.ReadAllText(System.IO.Path.Combine(dir, "dyn_opus_detail.json"));
            var arr = JArray.Parse(cardsJson);
            var page = ModernDynamic.ParseResponse(new JObject { ["data"] = new JObject { ["items"] = arr, ["offset"] = "", ["has_more"] = false } });
            Check(page.Items.Count == arr.Count, "all sample cards parsed");

            ModernDynamicItem Find(string id) => page.Items.First(x => x.Id == id);

            var heima = Find("1288175799396990980");
            Check(heima.Unavailable && heima.ShowUnavailable == Windows.UI.Xaml.Visibility.Visible, "stub draw marked unavailable before hydration");
            Check(ModernDynamic.NeedsHydration(heima), "stub draw needs hydration");
            Check(heima.LikeCount == 116 && heima.CommentCount == 1 && heima.ForwardCount == 1, "stub counts read");

            int calls = 0;
            string lastUrl = "";
            WebAuth.Handler = (url, wbi) =>
            {
                calls++; lastUrl = url;
                return Task.FromResult(JObject.Parse(detailJson));
            };
            bool notified = false;
            heima.PropertyChanged += (s, e) => { if (e.PropertyName == "ShowUnavailable") notified = true; };
            bool ok = await ModernDynamic.HydrateItemAsync(heima);
            Check(ok && !heima.Unavailable && heima.ShowUnavailable == Windows.UI.Xaml.Visibility.Collapsed, "hydrated card becomes visible");
            Check(heima.Description.Contains("很庆幸") && heima.Description.Contains("旧岁收官") && !heima.Description.Contains("\u200b"), "hydrated opus text and title cleaned");
            Check(heima.Pics.Count == 1 && heima.ShowImages == Windows.UI.Xaml.Visibility.Visible, "hydrated opus picture rendered");
            Check(heima.LikeCount == 116 && heima.ForwardCount == 1, "hydration preserves local like counts");
            Check(calls == 1 && lastUrl.Contains("features=itemOpusStyle") && lastUrl.Contains("id=1288175799396990980"), "hydration requests detail with opus features");
            Check(notified, "hydration notifies UI");

            ok = await ModernDynamic.HydrateItemAsync(heima);
            Check(!ok && calls == 1, "already hydrated card not fetched again");

            var emptyA = Find("1278355229961617409");
            var emptyB = Find("1273148965055889433");
            Check(ModernDynamic.NeedsHydration(emptyA) && ModernDynamic.NeedsHydration(emptyB), "real empty draw items flagged for hydration");

            var drawSrc = Find("1287981784949063712");
            Check(!drawSrc.Unavailable && !ModernDynamic.NeedsHydration(drawSrc) && drawSrc.Pics.Count == 1, "normal draw card unaffected");

            var av = Find("1287916428436963378");
            Check(!av.Unavailable && !ModernDynamic.NeedsHydration(av) && av.ShowVideo == Windows.UI.Xaml.Visibility.Visible && av.VideoTitle.Contains("手机自动化测试"), "normal video card unaffected");

            var fwd = Find("1272660932270489619");
            Check(fwd.ForwardVisible && !fwd.Unavailable, "normal forward card unaffected");

            JObject MakeSpecial(bool fans, bool audit, bool vis)
            {
                return new JObject
                {
                    ["id_str"] = "999001", ["type"] = "DYNAMIC_TYPE_DRAW", ["visible"] = vis,
                    ["basic"] = new JObject { ["is_only_fans"] = fans, ["in_audit"] = audit },
                    ["modules"] = new JObject
                    {
                        ["module_author"] = new JObject { ["name"] = "测试", ["mid"] = "1", ["pub_ts"] = 1767200000 },
                        ["module_dynamic"] = new JObject { ["desc"] = null, ["major"] = new JObject { ["type"] = "MAJOR_TYPE_DRAW", ["draw"] = new JObject { ["items"] = new JArray() } } }
                    }
                };
            }
            calls = 0;
            var fans = ModernDynamic.ParseItem(MakeSpecial(true, false, true));
            Check(fans.Unavailable && fans.HydrationBlocked && !ModernDynamic.NeedsHydration(fans) && fans.UnavailableText.Contains("仅粉丝可见"), "only-fans text and skip hydration");
            Check(!(await ModernDynamic.HydrateItemAsync(fans)) && calls == 0, "only-fans does not call detail");

            var audit = ModernDynamic.ParseItem(MakeSpecial(false, true, true));
            Check(audit.UnavailableText.Contains("审核") && !ModernDynamic.NeedsHydration(audit), "audit status text");

            var del = ModernDynamic.ParseItem(MakeSpecial(false, false, false));
            Check(del.UnavailableText.Contains("删除") && !ModernDynamic.NeedsHydration(del), "deleted status text");

            var opusCard = ModernDynamic.ParseItem(new JObject
            {
                ["id_str"] = "999002", ["type"] = "DYNAMIC_TYPE_OPUS", ["visible"] = true,
                ["basic"] = new JObject { ["is_only_fans"] = false },
                ["modules"] = new JObject
                {
                    ["module_author"] = new JObject { ["name"] = "测试", ["mid"] = "1", ["pub_ts"] = 1767200000 },
                    ["module_dynamic"] = new JObject
                    {
                        ["desc"] = null,
                        ["major"] = new JObject
                        {
                            ["type"] = "MAJOR_TYPE_OPUS",
                            ["opus"] = new JObject
                            {
                                ["title"] = "\u200b图文标题\u200b",
                                ["summary"] = new JObject { ["text"] = "摘要内容" },
                                ["pics"] = new JArray(),
                                ["thumb"] = new JObject { ["url"] = "//i0.hdslb.com/thumb.jpg" }
                            }
                        }
                    }
                }
            });
            Check(!opusCard.Unavailable && opusCard.Description.Contains("图文标题") && opusCard.Description.Contains("摘要内容") && !opusCard.Description.Contains("\u200b"), "opus title and summary");
            Check(opusCard.Pics.Count == 1 && opusCard.Pics[0] == "https://i0.hdslb.com/thumb.jpg", "opus thumb fallback");

            WebAuth.Handler = null;
        }
    }
}
