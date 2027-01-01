using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Newtonsoft.Json.Linq;

namespace BiliBili.UWP.Helper
{
    public static class Regression3113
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
            Check(ParseEq(UpdateService.ParseVersion("v3.10.10.0"), "3.10.10.0"), "parse v prefix");
            Check(UpdateService.IsVersionGreater("3.10.10.0", "3.10.9.99"), "numeric not string compare");
            Check(!UpdateService.IsVersionGreater("3.10.9.12", "3.10.9.13"), "never downgrade older");
            Check(!UpdateService.IsVersionGreater("3.10.9.13", "3.10.9.13"), "equal is not update");
            Check(UpdateService.IsFourPartTag("v3.10.9.13") && !UpdateService.IsFourPartTag("V3.9.52-53") && !UpdateService.IsFourPartTag("3.10.9"), "tag format check");

            var rels = new List<UpdateReleaseInfo>
            {
                new UpdateReleaseInfo() { Version = "3.10.9.11", Notes = new List<string>() { "n11" } },
                new UpdateReleaseInfo() { Version = "3.10.9.14", Notes = new List<string>() { "n14" } },
                new UpdateReleaseInfo() { Version = "3.10.9.12", Notes = new List<string>() { "n12" } },
                new UpdateReleaseInfo() { Version = "3.10.9.13", Notes = new List<string>() { "n13" } },
                new UpdateReleaseInfo() { Version = "v3.10.9.12", Notes = new List<string>() { "n12dup" } },
                new UpdateReleaseInfo() { Version = "3.10.9.10", Notes = new List<string>() { "n10" } }
            };
            var pending = UpdateService.SelectPendingReleases(rels, "3.10.9.11", "3.10.9.13");
            Check(pending.Count == 2 && pending[0].Version == "3.10.9.13" && pending[1].Version == "3.10.9.12", "multi pending newest first, excludes current & above cap");
            Check(pending[0].Notes.Count == 1 && pending[0].Notes[0] == "n13", "full notes preserved");
            var pendingAll = UpdateService.SelectPendingReleases(rels, "3.10.9.10");
            Check(pendingAll.Count == 4 && pendingAll[0].Version == "3.10.9.14", "uncapped selects all above current, newest first");

            var urls = UpdateService.BuildOrderedUrls(
                new[] { "https://gitee.com/org/repo/releases/download/v1/a.msix", "https://gitee.com/org/repo/releases/download/v1/a.msix", "ftp://bad" },
                new[] { "https://github.com/Komorebi-Luna/biliuwp/releases/download/v1/a.msix" });
            Check(urls.Count == 2 && urls[0].StartsWith("https://gitee.com/") && urls[1].StartsWith("https://github.com/"), "domestic mirror first, dedup, https/http only");

            string xml = UpdateService.BuildAppInstallerXml("3.10.9.13", "x64", "https://gitee.com/a/b.msix?x=1&y=2", "https://github.com/Komorebi-Luna/biliuwp/releases/latest/download/BiliUWP-x64.appinstaller");
            Check(xml.Contains("&amp;"), "xml ampersand escaped");
            var doc = XDocument.Parse(xml);
            XNamespace ns = "http://schemas.microsoft.com/appx/appinstaller/2017/2";
            var root = doc.Root;
            var mp = root.Element(ns + "MainPackage");
            Check(root.Attribute("Version").Value == "3.10.9.13" && (string)root.Attribute("Uri") == "https://github.com/Komorebi-Luna/biliuwp/releases/latest/download/BiliUWP-x64.appinstaller", "appinstaller root attrs");
            Check((string)mp.Attribute("Name") == "BiliUWP.NativeRepair" && (string)mp.Attribute("Publisher") == "CN=BiliUWP Native Repair", "appinstaller package identity matches installed package");
            Check((string)mp.Attribute("ProcessorArchitecture") == "x64" && (string)mp.Attribute("Uri") == "https://gitee.com/a/b.msix?x=1&y=2", "appinstaller arch and uri roundtrip");
            Check(root.Element(ns + "UpdateSettings") == null, "no background auto-update hooks in delta descriptor");

            string sampleManifest = @"{
                ""latest"": ""3.10.9.13"",
                ""manifestMirrors"": [""https://gitee.com/org/repo/raw/master/docs/update/manifest.json""],
                ""releases"": [
                    { ""version"": ""3.10.9.13"", ""date"": ""2027-01-01"", ""notes"": [""01、第一行"", ""02、第二行完整内容""] },
                    { ""version"": ""3.10.9.12"", ""date"": ""2027-01-01"", ""notes"": [""12-01"", ""12-02""] }
                ],
                ""assets"": {
                    ""3.10.9.13"": {
                        ""x64"": { ""msix"": ""https://github.com/o/r/releases/download/v3.10.9.13/BiliUWP-x64.msix"", ""mirrors"": [""https://gitee.com/m/x64.msix""], ""sha256"": ""ABCD"", ""size"": 54321 }
                    }
                }
            }";
            var m = UpdateService.ParseManifest(JObject.Parse(sampleManifest), "test");
            Check(m != null && m.LatestVersion == "3.10.9.13" && m.Releases.Count == 2 && m.Releases[0].Notes.Count == 2, "manifest releases full notes parsed");
            Check(m.ManifestMirrors.Count == 1, "manifest mirrors parsed");
            var gotUrls = UpdateService.GetMsixCandidates(m, "3.10.9.13", "x64");
            Check(gotUrls.Count >= 2 && gotUrls[0] == "https://gitee.com/m/x64.msix" && gotUrls.Skip(1).All(x => x.Contains("github.com")), "manifest mirror urls take priority in download candidates");
            Check(UpdateService.GetExpectedSha256(m, "3.10.9.13", "x64") == "abcd", "sha256 lowercased");

            string apiReleases = @"[
                { ""tag_name"": ""v3.10.9.14"", ""draft"": true, ""prerelease"": false, ""body"": ""draft"" },
                { ""tag_name"": ""v3.10.9.99"", ""draft"": false, ""prerelease"": true, ""body"": ""pre"" },
                { ""tag_name"": ""v3.9.52-53"", ""draft"": false, ""prerelease"": false, ""body"": ""old format"" },
                { ""tag_name"": ""v3.10.9.13"", ""draft"": false, ""prerelease"": false, ""published_at"": ""2027-01-01T00:00:00Z"", ""body"": ""**非官方社区 fork** text\n\n完整版本摘要说明。\n\n### Windows 10\n安装说明""
                },
                { ""tag_name"": ""v3.10.9.12"", ""draft"": false, ""prerelease"": false, ""published_at"": ""2027-01-01T00:00:00Z"", ""body"": ""v12摘要\n### Windows"" }
            ]";
            var fallback = UpdateService.ParseReleasesApi(JArray.Parse(apiReleases));
            Check(fallback != null && fallback.LatestVersion == "3.10.9.13", "releases API fallback ignores drafts/prerelease/old format and finds newest");
            Check(UpdateService.SelectPendingReleases(fallback.Releases, "3.10.9.12", fallback.LatestVersion).Count == 1, "fallback pending filtering works");

            Console.WriteLine("TOTAL " + pass);
            return 0;
        }

        static bool ParseEq(Version v, string expected)
        {
            var parts = expected.Split('.').Select(int.Parse).ToArray();
            return v.Major == parts[0] && v.Minor == parts[1] && v.Build == parts[2] && v.Revision == parts[3];
        }
    }
}
