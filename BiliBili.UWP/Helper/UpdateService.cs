using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using Windows.ApplicationModel;
using Windows.Security.Cryptography;
using Windows.Security.Cryptography.Core;
using Windows.Storage;
using Windows.Storage.Streams;
using Windows.System;

namespace BiliBili.UWP.Helper
{
    public class UpdateReleaseInfo
    {
        public string Version { get; set; }
        public string Date { get; set; }
        public List<string> Notes { get; set; }
        public string Tag { get; set; }
    }

    public class UpdateArchAsset
    {
        public List<string> MsixUrls { get; set; }
        public List<string> MirrorUrls { get; set; }
        public string Sha256 { get; set; }
        public long Size { get; set; }
    }

    public class UpdateManifest
    {
        public string LatestVersion { get; set; }
        public List<UpdateReleaseInfo> Releases { get; set; }
        public Dictionary<string, Dictionary<string, UpdateArchAsset>> Assets { get; set; }
        public List<string> ManifestMirrors { get; set; }
        public string Source { get; set; }
    }

    public class UpdateCheckResult
    {
        public bool Success { get; set; }
        public bool HasUpdate { get; set; }
        public string CurrentVersion { get; set; }
        public string LatestVersion { get; set; }
        public string Source { get; set; }
        public string Error { get; set; }
        public List<UpdateReleaseInfo> PendingReleases { get; set; }
        public UpdateManifest Manifest { get; set; }
    }

    public class UpdateDownloadProgress
    {
        public string Stage { get; set; }
        public string LinkLabel { get; set; }
        public long DownloadedBytes { get; set; }
        public long TotalBytes { get; set; }
        public double Percent
        {
            get { return TotalBytes > 0 ? (DownloadedBytes * 100.0 / TotalBytes) : 0; }
        }
    }

    public static class UpdateService
    {
        public const string RepoOwner = "Komorebi-Luna";
        public const string RepoName = "biliuwp";
        public const string PackageName = "BiliUWP.NativeRepair";
        public const string PackagePublisher = "CN=BiliUWP Native Repair";
        public const string SignerThumbprint = "15033EC71C0DFE43EEA266A92E43442DD6AD7DA7";
        public const string ReleasesPageUrl = "https://github.com/" + RepoOwner + "/" + RepoName + "/releases";

        // 仅放置国内官方平台地址（如 gitee.com / gitcode.com 的 raw 清单）。默认留空，绝不内置第三方反代。
        public static readonly string[] BuiltInDomesticManifestUrls = new string[0];

        private const string SettingKeyAutoEnabled = "Update_AutoCheckEnabled";
        private static readonly SemaphoreSlim dialogSemaphore = new SemaphoreSlim(1, 1);
        private static int autoCheckStarted;

        public static string CurrentVersion
        {
            get
            {
                var v = Package.Current.Id.Version;
                return v.Major + "." + v.Minor + "." + v.Build + "." + v.Revision;
            }
        }

        public static bool IsAutoCheckEnabled()
        {
            try
            {
                var obj = ApplicationData.Current.LocalSettings.Values[SettingKeyAutoEnabled];
                return obj == null || (bool)obj;
            }
            catch (Exception) { return true; }
        }

        public static void SetAutoCheckEnabled(bool value)
        {
            try { ApplicationData.Current.LocalSettings.Values[SettingKeyAutoEnabled] = value; }
            catch (Exception) { }
        }

        #region 纯逻辑（可单元测试）

        public static Version ParseVersion(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return new Version(0, 0, 0, 0);
            string s = text.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            s = Regex.Replace(s, @"[^0-9.].*$", "");
            var parts = s.Split('.');
            int[] nums = new int[4];
            for (int i = 0; i < 4 && i < parts.Length; i++)
            {
                int n;
                if (int.TryParse(parts[i], out n) && n >= 0) nums[i] = n;
            }
            return new Version(nums[0], nums[1], nums[2], nums[3]);
        }

        public static bool IsVersionGreater(string candidate, string current)
        {
            return ParseVersion(candidate) > ParseVersion(current);
        }

        public static bool IsFourPartTag(string tag)
        {
            return !string.IsNullOrWhiteSpace(tag) && Regex.IsMatch(tag.Trim(), @"^v\d+\.\d+\.\d+\.\d+$", RegexOptions.IgnoreCase);
        }

        /// <summary>过滤出比当前版本新（且不高于目标最新版）的全部版本，按版本从高到低排列，最新在最上方。</summary>
        public static List<UpdateReleaseInfo> SelectPendingReleases(IEnumerable<UpdateReleaseInfo> releases, string currentVersion, string latestVersion = null)
        {
            var result = new List<UpdateReleaseInfo>();
            if (releases == null) return result;
            Version current = ParseVersion(currentVersion);
            Version cap = string.IsNullOrEmpty(latestVersion) ? null : ParseVersion(latestVersion);
            var seen = new HashSet<string>();
            foreach (var group in releases.Where(r => r != null && !string.IsNullOrWhiteSpace(r.Version))
                         .GroupBy(r => ParseVersion(r.Version).ToString()))
            {
                var r = group.First();
                Version pv = ParseVersion(r.Version);
                if (pv <= current) continue;
                if (cap != null && pv > cap) continue;
                string key = pv.ToString();
                if (seen.Add(key))
                    result.Add(r);
            }
            return result.OrderByDescending(r => ParseVersion(r.Version)).ToList();
        }

        /// <summary>按国内镜像优先、官方直连在后的顺序拼接去重下载地址。</summary>
        public static List<string> BuildOrderedUrls(IEnumerable<string> mirrorUrls, IEnumerable<string> officialUrls)
        {
            var list = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Action<IEnumerable<string>> add = urls =>
            {
                if (urls == null) return;
                foreach (var u in urls)
                {
                    string url = (u ?? "").Trim();
                    if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) continue;
                    if (seen.Add(url)) list.Add(url);
                }
            };
            add(mirrorUrls);
            add(officialUrls);
            return list;
        }

        /// <summary>生成系统 App Installer 差量安装描述文件（几 KB 的 XML）。MSIX 本身由 Windows 强制验签。</summary>
        public static string BuildAppInstallerXml(string version, string arch, string msixUrl, string appInstallerStableUri)
        {
            XNamespace ns = "http://schemas.microsoft.com/appx/appinstaller/2017/2";
            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement(ns + "AppInstaller",
                    new XAttribute("Version", ParseVersion(version).ToString()),
                    new XAttribute("Uri", appInstallerStableUri),
                    new XElement(ns + "MainPackage",
                        new XAttribute("Name", PackageName),
                        new XAttribute("Publisher", PackagePublisher),
                        new XAttribute("Version", ParseVersion(version).ToString()),
                        new XAttribute("ProcessorArchitecture", arch),
                        new XAttribute("Uri", msixUrl))));
            return doc.ToString(SaveOptions.DisableFormatting);
        }

        public static string OfficialAssetUrl(string tag, string fileName)
        {
            return "https://github.com/" + RepoOwner + "/" + RepoName + "/releases/download/" + tag + "/" + fileName;
        }

        public static UpdateManifest ParseManifest(JObject obj, string sourceName)
        {
            if (obj == null) return null;
            string latest = (string)obj["latest"] ?? (string)obj["latestVersion"];
            if (string.IsNullOrWhiteSpace(latest)) return null;
            var m = new UpdateManifest()
            {
                LatestVersion = ParseVersion(latest).ToString(),
                Releases = new List<UpdateReleaseInfo>(),
                Assets = new Dictionary<string, Dictionary<string, UpdateArchAsset>>(StringComparer.OrdinalIgnoreCase),
                ManifestMirrors = new List<string>(),
                Source = sourceName
            };
            if (obj["manifestMirrors"] is JArray mirrors)
                foreach (var x in mirrors.Values<string>()) m.ManifestMirrors.Add(x);

            if (obj["releases"] is JArray rels)
            {
                foreach (var r in rels.OfType<JObject>())
                {
                    string v = (string)r["version"];
                    if (string.IsNullOrWhiteSpace(v)) continue;
                    var info = new UpdateReleaseInfo()
                    {
                        Version = ParseVersion(v).ToString(),
                        Date = (string)r["date"] ?? "",
                        Tag = (string)r["tag"] ?? ("v" + ParseVersion(v)),
                        Notes = new List<string>()
                    };
                    if (r["notes"] is JArray notes)
                    {
                        foreach (var n in notes.Values<string>())
                        {
                            string line = (n ?? "").TrimEnd();
                            if (!string.IsNullOrWhiteSpace(line)) info.Notes.Add(line);
                        }
                    }
                    if (info.Notes.Count == 0 && !string.IsNullOrWhiteSpace((string)r["summary"]))
                        info.Notes.Add(((string)r["summary"]).Trim());
                    m.Releases.Add(info);
                }
            }

            if (obj["assets"] is JObject assets)
            {
                foreach (var prop in assets.Properties())
                {
                    string ver = ParseVersion(prop.Name).ToString();
                    var archMap = new Dictionary<string, UpdateArchAsset>(StringComparer.OrdinalIgnoreCase);
                    if (prop.Value is JObject vo)
                    {
                        foreach (var archProp in vo.Properties())
                        {
                            if (archProp.Value is JObject ao)
                            {
                                var a = new UpdateArchAsset()
                                {
                                    MsixUrls = new List<string>(),
                                    MirrorUrls = new List<string>(),
                                    Sha256 = ((string)ao["sha256"] ?? "").ToLowerInvariant(),
                                    Size = (long?)ao["size"] ?? 0
                                };
                                string msix = (string)ao["msix"];
                                if (!string.IsNullOrWhiteSpace(msix)) a.MsixUrls.Add(msix);
                                if (ao["msixUrls"] is JArray mu) foreach (var u in mu.Values<string>()) a.MsixUrls.Add(u);
                                if (ao["mirrors"] is JArray mi) foreach (var u in mi.Values<string>()) a.MirrorUrls.Add(u);
                                archMap[archProp.Name] = a;
                            }
                        }
                    }
                    m.Assets[ver] = archMap;
                }
            }
            return m;
        }

        /// <summary>把 GitHub Releases API 返回转为兜底清单（正文摘要作为说明，完整逐条日志以 manifest.json 为主）。</summary>
        public static UpdateManifest ParseReleasesApi(JArray array)
        {
            if (array == null) return null;
            var m = new UpdateManifest()
            {
                Releases = new List<UpdateReleaseInfo>(),
                Assets = new Dictionary<string, Dictionary<string, UpdateArchAsset>>(StringComparer.OrdinalIgnoreCase),
                ManifestMirrors = new List<string>(),
                Source = "GitHub Releases API（摘要回退）"
            };
            var list = new List<UpdateReleaseInfo>();
            foreach (var it in array.OfType<JObject>())
            {
                if ((bool?)it["draft"] == true || (bool?)it["prerelease"] == true) continue;
                string tag = (string)it["tag_name"] ?? "";
                if (!IsFourPartTag(tag)) continue;
                string ver = ParseVersion(tag).ToString();
                string body = (string)it["body"] ?? "";
                var notes = ExtractSummaryNotes(body);
                string date = "";
                string pub = (string)it["published_at"];
                if (!string.IsNullOrEmpty(pub) && pub.Length >= 10) date = pub.Substring(0, 10);
                var info = new UpdateReleaseInfo() { Version = ver, Date = date, Tag = tag, Notes = notes };
                list.Add(info);
                var assets = new Dictionary<string, UpdateArchAsset>(StringComparer.OrdinalIgnoreCase);
                if (it["assets"] is JArray arr)
                {
                    foreach (var a in arr.OfType<JObject>())
                    {
                        string name = (string)a["name"] ?? "";
                        string url = (string)a["browser_download_url"] ?? "";
                        if (string.IsNullOrEmpty(url)) continue;
                        if (name == "BiliUWP-x64.msix" || name == "BiliUWP-x86.msix")
                        {
                            string arch = name.Contains("x86") ? "x86" : "x64";
                            assets[arch] = new UpdateArchAsset()
                            {
                                MsixUrls = new List<string>() { url },
                                MirrorUrls = new List<string>(),
                                Size = (long?)a["size"] ?? 0
                            };
                        }
                    }
                }
                m.Assets[ver] = assets;
            }
            foreach (var g in list.GroupBy(x => ParseVersion(x.Version).ToString()))
            {
                if (m.LatestVersion == null || ParseVersion(g.Key) > ParseVersion(m.LatestVersion))
                {
                    m.LatestVersion = ParseVersion(g.Key).ToString();
                    m.Releases = g.ToList();
                }
            }
            m.Releases = list;
            return m.LatestVersion != null ? m : null;
        }

        static List<string> ExtractSummaryNotes(string body)
        {
            var notes = new List<string>();
            if (string.IsNullOrWhiteSpace(body)) return notes;
            string head = body;
            int idx = body.IndexOf("### ", StringComparison.Ordinal);
            if (idx >= 0) head = body.Substring(0, idx);
            var lines = head.Replace("\r", "").Split('\n');
            foreach (var raw in lines)
            {
                string line = raw.Trim();
                if (string.IsNullOrWhiteSpace(line)) continue;
                if (line.StartsWith("**非官方社区 fork**")) continue;
                notes.Add(line);
            }
            return notes;
        }

        #endregion

        #region 网络与多链路

        static HttpClient CreateHttpClient(bool useSystemProxy = false)
        {
            var handler = new HttpClientHandler() { AllowAutoRedirect = true, UseProxy = useSystemProxy };
            var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(12) };
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "BiliUWP-Native-UpdateCheck/3.10.9.13");
            client.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/vnd.github+json, application/json");
            return client;
        }

        static async Task<string> GetStringWinRtAsync(string url)
        {
            using (var filter = new Windows.Web.Http.Filters.HttpBaseProtocolFilter())
            {
                filter.UseProxy = false;
                filter.MaxConnectionsPerServer = 4;
                using (var client = new Windows.Web.Http.HttpClient(filter))
                using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(9)))
                {
                    client.DefaultRequestHeaders.TryAppendWithoutValidation("User-Agent", "BiliUWP-Native-UpdateCheck/3.10.9.13");
                    var req = new Windows.Web.Http.HttpRequestMessage(Windows.Web.Http.HttpMethod.Get, new Uri(url));
                    using (var resp = await client.SendRequestAsync(req).AsTask(cts.Token).ConfigureAwait(false))
                    {
                        if (!resp.IsSuccessStatusCode) throw new Exception("HTTP " + (int)resp.StatusCode);
                        return await resp.Content.ReadAsStringAsync().AsTask(cts.Token).ConfigureAwait(false);
                    }
                }
            }
        }

        private class TextFetchResult
        {
            public string Text;
            public string Source;
        }

        static string ExtractManifestText(string text, string url)
        {
            string trimmed = (text ?? "").TrimStart();
            if (url.Contains("api.github.com/repos/") && url.Contains("/contents/"))
            {
                var obj = JObject.Parse(text);
                string b64 = ((string)obj["content"] ?? "").Replace("\n", "").Replace("\r", "");
                if (!string.IsNullOrWhiteSpace(b64))
                {
                    string decoded = Encoding.UTF8.GetString(Convert.FromBase64String(b64));
                    if (!string.IsNullOrWhiteSpace(decoded)) return decoded;
                }
            }
            if (trimmed.StartsWith("{")) return text;
            throw new Exception("清单格式不匹配");
        }

        static async Task<TextFetchResult> FetchViaSystemHttpAsync(string url, string label, bool useProxy)
        {
            using (var client = CreateHttpClient(useProxy))
            using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(useProxy ? 7 : 8)))
            {
                var resp = await client.GetAsync(url, HttpCompletionOption.ResponseContentRead, cts.Token).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode) throw new Exception("HTTP " + (int)resp.StatusCode);
                string text = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                return new TextFetchResult() { Text = ExtractManifestText(text, url), Source = label };
            }
        }

        static async Task<TextFetchResult> FetchViaWinRtAsync(string url, string label)
        {
            string text = await GetStringWinRtAsync(url).ConfigureAwait(false);
            return new TextFetchResult() { Text = ExtractManifestText(text, url), Source = label };
        }

        static Task<TextFetchResult> FetchManifestFromUrlAsync(string url, string label)
        {
            return FetchViaWinRtAsync(url, label + " · WinRT");
        }

        static async Task<TextFetchResult> RaceAsync(List<Task<TextFetchResult>> tasks, int secondsTimeout)
        {
            var pending = new List<Task<TextFetchResult>>(tasks);
            DateTime deadline = DateTime.UtcNow.AddSeconds(secondsTimeout);
            while (pending.Count > 0)
            {
                TimeSpan left = deadline - DateTime.UtcNow;
                if (left <= TimeSpan.Zero) break;
                var timeout = Task.Delay(left);
                var all = new List<Task>();
                foreach (var t in pending) all.Add(t);
                all.Add(timeout);
                var finished = await Task.WhenAny(all).ConfigureAwait(false);
                if (ReferenceEquals(finished, timeout)) break;
                foreach (var t in pending.ToList())
                {
                    if (!t.IsCompleted) continue;
                    pending.Remove(t);
                    try
                    {
                        var res = await t.ConfigureAwait(false);
                        if (res != null && !string.IsNullOrWhiteSpace(res.Text)) return res;
                    }
                    catch (Exception) { }
                }
            }
            throw new Exception("所有清单链路均超时或不可用");
        }

        static async Task<string> FetchPlainTextAsync(string url, bool viaWinRt, int seconds)
        {
            if (viaWinRt) return await GetStringWinRtAsync(url).ConfigureAwait(false);
            using (var c = CreateHttpClient(false))
            using (var cts = new CancellationTokenSource(seconds * 1000))
            using (var r = await c.GetAsync(url, cts.Token).ConfigureAwait(false))
            {
                if (!r.IsSuccessStatusCode) throw new Exception("HTTP " + (int)r.StatusCode);
                return await r.Content.ReadAsStringAsync().ConfigureAwait(false);
            }
        }

        static async Task<string> FetchReleasesTextRaceAsync(List<Task<TextFetchResult>> unused, int seconds)
        {
            string relsApi = "https://api.github.com/repos/" + RepoOwner + "/" + RepoName + "/releases?per_page=20";
            var runners = new List<Task<string>>()
            {
                FetchPlainTextAsync(relsApi, false, seconds),
                FetchPlainTextAsync(relsApi, true, seconds)
            };
            DateTime end = DateTime.UtcNow.AddSeconds(seconds);
            while (runners.Count > 0)
            {
                TimeSpan left = end - DateTime.UtcNow;
                if (left <= TimeSpan.Zero) break;
                var timeout = Task.Delay(left);
                var all = new List<Task>();
                foreach (var t in runners) all.Add(t);
                all.Add(timeout);
                var finished = await Task.WhenAny(all).ConfigureAwait(false);
                if (ReferenceEquals(finished, timeout)) break;
                foreach (var t in runners.ToList())
                {
                    if (!t.IsCompleted) continue;
                    runners.Remove(t);
                    try { var txt = await t.ConfigureAwait(false); if (!string.IsNullOrWhiteSpace(txt)) return txt; } catch (Exception) { }
                }
            }
            throw new Exception("Releases API 回退链路超时");
        }

        public static async Task<UpdateManifest> FetchManifestAsync()
        {
            List<string> errors = new List<string>();
            var domesticTasks = new List<Task<TextFetchResult>>();
            foreach (var d in BuiltInDomesticManifestUrls)
                if (!string.IsNullOrWhiteSpace(d))
                    domesticTasks.Add(FetchManifestFromUrlAsync(d, "国内镜像清单"));
            if (domesticTasks.Count > 0)
            {
                try
                {
                    var r = await RaceAsync(domesticTasks, 4);
                    var m = ParseManifest(JObject.Parse(r.Text), r.Source);
                    if (m != null) return m;
                }
                catch (Exception ex) { errors.Add(DescribeNetworkError(ex)); }
            }

            // 多后端 + 多传输栈并发竞速：Release 稳定附件、Raw、Contents API、github.com raw
            string rawUrl = "https://raw.githubusercontent.com/" + RepoOwner + "/" + RepoName + "/master/docs/update/manifest.json";
            string latestAssetManifest = "https://github.com/" + RepoOwner + "/" + RepoName + "/releases/latest/download/update-manifest.json";
            string apiContentUrl = "https://api.github.com/repos/" + RepoOwner + "/" + RepoName + "/contents/docs/update/manifest.json?ref=master";
            string githubRawRedirect = "https://github.com/" + RepoOwner + "/" + RepoName + "/raw/master/docs/update/manifest.json";
            var urls = new List<KeyValuePair<string, string>>()
            {
                new KeyValuePair<string, string>(latestAssetManifest, "Release 稳定清单链路"),
                new KeyValuePair<string, string>(rawUrl, "GitHub Raw 清单"),
                new KeyValuePair<string, string>(apiContentUrl, "GitHub API 清单"),
                new KeyValuePair<string, string>(githubRawRedirect, "GitHub 网页源清单")
            };
            var officialManifestTasks = new List<Task<TextFetchResult>>();
            foreach (var kv in urls)
            {
                officialManifestTasks.Add(FetchViaWinRtAsync(kv.Key, kv.Value + "（WinRT）"));
                officialManifestTasks.Add(FetchViaSystemHttpAsync(kv.Key, kv.Value + "（直连）", false));
            }
            try
            {
                var r = await RaceAsync(officialManifestTasks, 12);
                var m = ParseManifest(JObject.Parse(r.Text), r.Source);
                if (m != null) return m;
            }
            catch (Exception ex) { errors.Add(DescribeNetworkError(ex)); }

            // 第二梯队：允许使用系统代理的通道（照顾本身配置了可用代理的用户）
            var proxyTasks = new List<Task<TextFetchResult>>();
            foreach (var kv in urls.Take(2))
                proxyTasks.Add(FetchViaSystemHttpAsync(kv.Key, kv.Value + "（系统代理）", true));
            try
            {
                var r = await RaceAsync(proxyTasks, 6);
                var m = ParseManifest(JObject.Parse(r.Text), r.Source);
                if (m != null) return m;
            }
            catch (Exception ex) { errors.Add(DescribeNetworkError(ex)); }

            // 回退：Releases 列表 API（WinRT 与 SystemHttp 并发）
            string relsApi = "https://api.github.com/repos/" + RepoOwner + "/" + RepoName + "/releases?per_page=20";
            try
            {
                var fastText = await FetchReleasesTextRaceAsync(null, 10);
                var m = ParseReleasesApi(JArray.Parse(fastText));
                if (m != null) return m;
            }
            catch (Exception ex) { errors.Add(DescribeNetworkError(ex)); }
            var err = new Exception("更新清单获取失败（" + (errors.Count > 0 ? errors[0] : "网络超时") + "）。请稍后重试或从浏览器打开下载页。");
            throw err;
        }

        static string DescribeNetworkError(Exception ex)
        {
            if (ex == null) return "未知错误";
            var parts = new List<string>();
            Exception cur = ex;
            int depth = 0;
            while (cur != null && depth < 4)
            {
                string m = cur.Message;
                if (!string.IsNullOrWhiteSpace(m) && !parts.Contains(m)) parts.Add(m);
                if (cur.HResult != 0)
                {
                    string hx = "0x" + cur.HResult.ToString("X8");
                    if (!parts.Contains(hx)) parts.Add(hx);
                }
                cur = cur.InnerException;
                depth++;
            }
            string full = string.Join(" / ", parts);
            return full.Length > 260 ? full.Substring(0, 260) : full;
        }

        public static async Task<UpdateCheckResult> CheckAsync(bool manual)
        {
            string cur = CurrentVersion;
            try
            {
                var manifest = await FetchManifestAsync().ConfigureAwait(false);
                var pending = SelectPendingReleases(manifest.Releases, cur, manifest.LatestVersion);
                // 若 manifest 最新版本低于当前版本，按无更新处理，绝不降级
                bool hasUpdate = IsVersionGreater(manifest.LatestVersion, cur) && pending.Count > 0;
                return new UpdateCheckResult()
                {
                    Success = true,
                    CurrentVersion = cur,
                    LatestVersion = manifest.LatestVersion,
                    HasUpdate = hasUpdate,
                    PendingReleases = pending,
                    Source = manifest.Source,
                    Manifest = manifest
                };
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("更新检查失败 manual=" + manual, LogType.ERROR, ex);
                return new UpdateCheckResult() { Success = false, CurrentVersion = cur, Error = DescribeNetworkError(ex) };
            }
        }

        #endregion

        #region 下载与安装

        public static string GetPackageArch()
        {
            try
            {
                var arch = Package.Current.Id.Architecture.ToString();
                if (string.Equals(arch, "X64", StringComparison.OrdinalIgnoreCase)) return "x64";
                if (string.Equals(arch, "X86", StringComparison.OrdinalIgnoreCase)) return "x86";
                if (string.Equals(arch, "Arm64", StringComparison.OrdinalIgnoreCase)) return "x86";
            }
            catch (Exception) { }
            return Environment.Is64BitOperatingSystem ? "x64" : "x86";
        }

        public static List<string> GetMsixCandidates(UpdateManifest manifest, string version, string arch)
        {
            string v = ParseVersion(version).ToString();
            List<string> mirrors = new List<string>();
            List<string> official = new List<string>();
            if (manifest != null && manifest.Assets != null && manifest.Assets.ContainsKey(v))
            {
                var map = manifest.Assets[v];
                if (map.ContainsKey(arch))
                {
                    var a = map[arch];
                    if (a.MirrorUrls != null) mirrors.AddRange(a.MirrorUrls);
                    if (a.MsixUrls != null) official.AddRange(a.MsixUrls);
                }
            }
            official.Add(OfficialAssetUrl("v" + v, "BiliUWP-" + arch + ".msix"));
            return BuildOrderedUrls(mirrors, official);
        }

        public static string GetExpectedSha256(UpdateManifest manifest, string version, string arch)
        {
            string v = ParseVersion(version).ToString();
            if (manifest != null && manifest.Assets != null && manifest.Assets.ContainsKey(v) && manifest.Assets[v].ContainsKey(arch))
                return manifest.Assets[v][arch].Sha256 ?? "";
            return "";
        }

        public static async Task<string> MeasureBestLinkAsync(List<string> urls)
        {
            if (urls == null || urls.Count == 0) throw new Exception("没有可用的下载地址");
            var best = new List<Task<KeyValuePair<string, double>>>();
            foreach (var u in urls.Take(4)) best.Add(ProbeLinkAsync(u));
            var pending = new List<Task<KeyValuePair<string, double>>>(best);
            var results = new List<KeyValuePair<string, double>>();
            DateTime deadline = DateTime.UtcNow.AddSeconds(7);
            while (pending.Count > 0)
            {
                TimeSpan left = deadline - DateTime.UtcNow;
                if (left <= TimeSpan.Zero) break;
                var timeout = Task.Delay(left);
                var all = new List<Task>();
                foreach (var t in pending) all.Add(t);
                all.Add(timeout);
                var finished = await Task.WhenAny(all).ConfigureAwait(false);
                if (ReferenceEquals(finished, timeout)) break;
                foreach (var t in pending.ToList())
                {
                    if (!t.IsCompleted) continue;
                    pending.Remove(t);
                    try { results.Add(await t.ConfigureAwait(false)); } catch (Exception) { }
                }
                if (results.Count > 0 && results.Count >= Math.Min(2, best.Count)) break;
            }
            if (results.Count == 0) return urls[0];
            return results.OrderBy(x => x.Value).First().Key;
        }

        static async Task<KeyValuePair<string, double>> ProbeLinkAsync(string url)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            using (var client = CreateHttpClient())
            using (var req = new HttpRequestMessage(HttpMethod.Get, url))
            {
                req.Headers.TryAddWithoutValidation("Range", "bytes=0-65535");
                using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(6)))
                {
                    using (var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false))
                    {
                        if (!resp.IsSuccessStatusCode) throw new Exception("probe failed");
                        var buf = new byte[16384];
                        var probedBytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                        int read = probedBytes.Length;
                        sw.Stop();
                        if (read == 0) throw new Exception("empty probe");
                        return new KeyValuePair<string, double>(url, sw.ElapsedMilliseconds + (url.StartsWith("https://github.com/") ? 0 : -1500));
                    }
                }
            }
        }

        static async Task<string> ComputeSha256Async(StorageFile file)
        {
            using (var stream = await file.OpenAsync(FileAccessMode.Read))
            using (var reader = new DataReader(stream.GetInputStreamAt(0)))
            {
                reader.InputStreamOptions = InputStreamOptions.Partial;
                ulong size = stream.Size;
                ulong offset = 0;
                var provider = HashAlgorithmProvider.OpenAlgorithm(HashAlgorithmNames.Sha256);
                var hasher = provider.CreateHash();
                while (offset < size)
                {
                    uint chunk = (uint)Math.Min(size - offset, 1048576);
                    await reader.LoadAsync(chunk).AsTask().ConfigureAwait(false);
                    var buf = new byte[chunk];
                    reader.ReadBytes(buf);
                    hasher.Append(CryptographicBuffer.CreateFromByteArray(buf));
                    offset += chunk;
                }
                return CryptographicBuffer.EncodeToHexString(hasher.GetValueAndReset()).ToLowerInvariant();
            }
        }

        /// <summary>多链路断点续传下载完整包到 .part，完成后改名并核对 SHA-256。</summary>
        public static async Task<StorageFile> DownloadWithMirrorsAsync(List<string> urls, string expectedSha256, string fileName,
            IProgress<UpdateDownloadProgress> progress, CancellationToken cancelToken)
        {
            var folder = await ApplicationData.Current.LocalFolder.CreateFolderAsync("Updates", CreationCollisionOption.OpenIfExists);
            string partName = fileName + ".part";
            string finalName = fileName;
            var order = urls.ToList();
            Exception lastError = null;
            int rounds = Math.Max(3, order.Count * 2);
            for (int attempt = 0; attempt < rounds; attempt++)
            {
                var partFile = await folder.CreateFileAsync(partName, CreationCollisionOption.OpenIfExists);
                string url = order[attempt % order.Count];
                string label = url.Contains("github.com") ? ("官方链路 " + (order.IndexOf(url) + 1)) : "国内镜像链路";
                try
                {
                    cancelToken.ThrowIfCancellationRequested();
                    long offset = new FileInfo(partFile.Path).Length;
                    using (var client = CreateHttpClient())
                    {
                        client.Timeout = TimeSpan.FromSeconds(90);
                        using (var req = new HttpRequestMessage(HttpMethod.Get, url))
                        {
                            if (offset > 0) req.Headers.TryAddWithoutValidation("Range", "bytes=" + offset + "-");
                            using (var resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cancelToken).ConfigureAwait(false))
                            {
                                bool append = offset > 0 && (int)resp.StatusCode == 206;
                                if (!resp.IsSuccessStatusCode) throw new Exception("HTTP " + (int)resp.StatusCode);
                                if (!append) offset = 0;
                                long total = offset + (resp.Content.Headers.ContentLength ?? 0);
                                using (var stream = await partFile.OpenAsync(FileAccessMode.ReadWrite))
                                {
                                    if (append) stream.Seek((ulong)offset); else { stream.Size = 0; stream.Seek(0); }
                                    using (var netStream = await resp.Content.ReadAsStreamAsync())
                                    using (var winStream = WindowsRuntimeStreamExtensions.AsStreamForWrite(stream))
                                    {
                                        byte[] buf = new byte[65536];
                                        int n;
                                        var sw = System.Diagnostics.Stopwatch.StartNew();
                                        long lastTime = 0;
                                        while ((n = await netStream.ReadAsync(buf, 0, buf.Length, cancelToken).ConfigureAwait(false)) > 0)
                                        {
                                            await winStream.WriteAsync(buf, 0, n);
                                            offset += n;
                                            if (sw.ElapsedMilliseconds - lastTime > 400 || total <= 0)
                                            {
                                                lastTime = sw.ElapsedMilliseconds;
                                                progress?.Report(new UpdateDownloadProgress()
                                                {
                                                    Stage = "下载更新包",
                                                    LinkLabel = label,
                                                    DownloadedBytes = offset,
                                                    TotalBytes = total
                                                });
                                            }
                                        }
                                        winStream.Flush();
                                    }
                                }
                            }
                        }
                    }
                    // 文件下载结束，重命名并校验哈希
                    await partFile.RenameAsync(finalName, NameCollisionOption.ReplaceExisting);
                    StorageFile done = await folder.GetFileAsync(finalName);
                    if (!string.IsNullOrEmpty(expectedSha256))
                    {
                        progress?.Report(new UpdateDownloadProgress() { Stage = "校验文件 SHA-256", LinkLabel = label, DownloadedBytes = 1, TotalBytes = 1 });
                        string hash = await ComputeSha256Async(done).ConfigureAwait(false);
                        if (!hash.Equals(expectedSha256, StringComparison.OrdinalIgnoreCase))
                        {
                            await done.DeleteAsync();
                            throw new Exception("SHA-256 校验不一致，已删除文件并切换线路重试");
                        }
                    }
                    return done;
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    lastError = ex;
                    await Task.Delay(1200);
                }
            }
            throw new Exception("所有下载链路均失败：" + (lastError != null ? lastError.Message : "未知错误"));
        }

        public static async Task<StorageFile> WriteLocalAppInstallerAsync(string version, string msixUrl)
        {
            string arch = GetPackageArch();
            string xml = BuildAppInstallerXml(version, arch, msixUrl,
                "https://github.com/" + RepoOwner + "/" + RepoName + "/releases/latest/download/BiliUWP-" + arch + ".appinstaller");
            var folder = await ApplicationData.Current.LocalFolder.CreateFolderAsync("Updates", CreationCollisionOption.OpenIfExists);
            var file = await folder.CreateFileAsync("BiliUWP-" + ParseVersion(version) + "-" + arch + ".appinstaller", CreationCollisionOption.ReplaceExisting);
            await FileIO.WriteTextAsync(file, xml, Windows.Storage.Streams.UnicodeEncoding.Utf8);
            return file;
        }

        public static async Task<bool> HasAppInstallerHandlerAsync()
        {
            try
            {
                var handlers = await Launcher.FindFileHandlersAsync(".appinstaller");
                return handlers != null && handlers.Count > 0;
            }
            catch (Exception) { return false; }
        }

        public static async Task<bool> LaunchPackageFileAsync(StorageFile file)
        {
            try
            {
                var opt = new LauncherOptions() { DisplayApplicationPicker = false };
                return await Launcher.LaunchFileAsync(file, opt);
            }
            catch (Exception) { return false; }
        }

        public static async Task<bool> OpenReleasesInBrowserAsync(string version)
        {
            try
            {
                string url = string.IsNullOrEmpty(version) ? ReleasesPageUrl : ("https://github.com/" + RepoOwner + "/" + RepoName + "/releases/tag/v" + ParseVersion(version));
                return await Launcher.LaunchUriAsync(new Uri(url));
            }
            catch (Exception) { return false; }
        }

        /// <summary>单线程排队显示更新弹窗，避免与首启更新日志或其他弹窗并发冲突。</summary>
        public static async Task<T> RunDialogExclusiveAsync<T>(Func<Task<T>> action)
        {
            await dialogSemaphore.WaitAsync();
            try { return await action(); }
            finally { dialogSemaphore.Release(); }
        }

        #endregion
    }
}
