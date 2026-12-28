using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Windows.Data.Json;
using Windows.Storage;
using Windows.UI.Xaml.Controls;
using Windows.Web.Http;
using Windows.Web.Http.Filters;

namespace BiliBili.UWP.Helper
{
    /// <summary>
    /// Cookie based web login (QR / WebView) and signed public API client.
    /// Keeps the cookies persisted so the login survives app restarts.
    /// </summary>
    public static class WebAuth
    {
        public const string Agent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
        public const string Origin = "https://www.bilibili.com/";
        const string CookieKey = "WebAuth_Cookies";
        const string ProfileKey = "WebAuth_Profile";
        const string LoginTimeKey = "WebAuth_LoginTime";
        static readonly string[] AuthCookieNames = { "SESSDATA", "bili_jct", "DedeUserID", "DedeUserID__ckMd5", "sid" };
        static readonly string[] JarCookieNames = { "SESSDATA", "bili_jct", "DedeUserID", "DedeUserID__ckMd5", "sid", "buvid3", "buvid4", "b_nut" };

        static Dictionary<string, string> _cookies;
        static string _wbiKey;
        static DateTime _wbiTime = DateTime.MinValue;
        static readonly object Sync = new object();
        static Task _buvidTask;

        static ApplicationDataContainer Local
        {
            get { return ApplicationData.Current.LocalSettings; }
        }

        #region Cookie storage

        static Dictionary<string, string> Cookies
        {
            get
            {
                lock (Sync)
                {
                    if (_cookies != null) return _cookies;
                    var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    try
                    {
                        var raw = Local.Values[CookieKey] as string;
                        if (!string.IsNullOrEmpty(raw))
                        {
                            var obj = JObject.Parse(raw);
                            foreach (var p in obj.Properties())
                            {
                                map[p.Name] = (string)p.Value;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        LogHelper.WriteLog("读取登录Cookie失败", LogType.ERROR, ex);
                    }
                    _cookies = map;
                    return _cookies;
                }
            }
        }

        static void SaveCookies()
        {
            try
            {
                var obj = new JObject();
                foreach (var kv in Cookies)
                {
                    obj[kv.Key] = kv.Value;
                }
                Local.Values[CookieKey] = obj.ToString(Newtonsoft.Json.Formatting.None);
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("保存登录Cookie失败", LogType.ERROR, ex);
            }
        }

        static void MergeCookies(IDictionary<string, string> values)
        {
            if (values == null) return;
            foreach (var kv in values)
            {
                if (string.IsNullOrEmpty(kv.Key) || kv.Value == null) continue;
                if (kv.Value.Length == 0)
                {
                    Cookies.Remove(kv.Key);
                }
                else
                {
                    Cookies[kv.Key] = kv.Value;
                }
            }
            SaveCookies();
        }

        public static bool IsLogin()
        {
            return !string.IsNullOrEmpty(GetCookie("SESSDATA")) && !string.IsNullOrEmpty(GetCookie("DedeUserID"));
        }

        public static string GetCookie(string name)
        {
            string v;
            return Cookies.TryGetValue(name, out v) ? v : "";
        }

        public static string Csrf
        {
            get { return GetCookie("bili_jct"); }
        }

        /// <summary>Cookie header attached to api.bilibili.com requests.</summary>
        public static string GetCookieHeader()
        {
            if (Cookies.Count == 0) return "";
            return string.Join("; ", Cookies.Where(x => !string.IsNullOrEmpty(x.Value)).Select(x => x.Key + "=" + x.Value));
        }

        #endregion

        #region Profile / login state

        public static long Uid
        {
            get
            {
                try
                {
                    var mid = GetCookie("DedeUserID");
                    long id;
                    if (long.TryParse(mid, out id) && id > 0) return id;
                }
                catch (Exception) { }
                return SettingHelper.Get_UserID();
            }
        }

        public static string UserName
        {
            get { return (Local.Values["WebAuth_UName"] as string) ?? ""; }
        }

        public static string Face
        {
            get { return (Local.Values["WebAuth_Face"] as string) ?? ""; }
        }

        public static int Level
        {
            get
            {
                var v = Local.Values["WebAuth_Level"];
                return v == null ? 0 : Convert.ToInt32(v);
            }
        }

        public static bool IsVip
        {
            get { return SettingHelper.Get_UserIsVip(); }
        }

        static void SaveProfile(JObject navData)
        {
            try
            {
                if (navData == null) return;
                Local.Values["WebAuth_UName"] = (string)navData["uname"] ?? "";
                Local.Values["WebAuth_Face"] = (string)navData["face"] ?? "";
                Local.Values["WebAuth_Level"] = (int?)navData["level_info"]?["current_level"] ?? 0;
                int vipStatus = (int?)navData["vipStatus"] ?? ((int?)navData["vip"]?["vipStatus"] ?? 0);
                bool vip = vipStatus == 1;
                SettingHelper.Set_UserIsVip(vip);
                var mid = (long?)navData["mid"] ?? 0;
                if (mid > 0)
                {
                    SettingHelper.Set_UserID(mid);
                }
                Local.Values[ProfileKey] = navData.ToString(Newtonsoft.Json.Formatting.None);
                Local.Values[LoginTimeKey] = DateTime.Now.Ticks;
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("保存账户资料失败", LogType.ERROR, ex);
            }
        }

        /// <summary>Checks the current cookies against nav and refreshes local profile.</summary>
        public static async Task<bool> RefreshProfileAsync()
        {
            if (!IsLogin())
            {
                return false;
            }
            try
            {
                var obj = await GetJsonAsync("https://api.bilibili.com/x/web-interface/nav", false);
                if ((int?)obj["code"] == 0 && (bool?)obj["data"]?["isLogin"] == true)
                {
                    var data = (JObject)obj["data"];
                    SaveProfile(data);
                    // keep wbi keys fresh as a side effect
                    LoadWbiKeys(data["wbi_img"] as JObject);
                    return true;
                }
                if ((int?)obj["code"] == -101)
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("校验登录状态失败", LogType.ERROR, ex);
            }
            return IsLogin();
        }

        static void LoadWbiKeys(JObject wbi)
        {
            if (wbi == null) return;
            try
            {
                var img = (string)wbi["img_url"] ?? "";
                var sub = (string)wbi["sub_url"] ?? "";
                var a = img.Split('/').LastOrDefault() ?? "";
                var b = sub.Split('/').LastOrDefault() ?? "";
                a = a.Split('.')[0];
                b = b.Split('.')[0];
                if (a.Length > 0 && b.Length > 0)
                {
                    _wbiKey = (a + b);
                    _wbiTime = DateTime.Now;
                }
            }
            catch (Exception) { }
        }

        #endregion

        #region HTTP helpers

        static System.Net.Http.HttpClient CreateClient(string url, bool withCookie = true)
        {
            var handler = new HttpClientHandler();
            var client = new System.Net.Http.HttpClient(handler);
            client.Timeout = TimeSpan.FromSeconds(15);
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", Agent);
            string referer = Origin;
            if (url.IndexOf("live.bilibili.com", StringComparison.OrdinalIgnoreCase) >= 0) referer = "https://live.bilibili.com/";
            else if (url.IndexOf("passport.bilibili.com", StringComparison.OrdinalIgnoreCase) >= 0) referer = "https://passport.bilibili.com/";
            else if (url.IndexOf("space.bilibili.com", StringComparison.OrdinalIgnoreCase) >= 0) referer = "https://space.bilibili.com/";
            client.DefaultRequestHeaders.TryAddWithoutValidation("Referer", referer);
            client.DefaultRequestHeaders.TryAddWithoutValidation("Origin", "https://www.bilibili.com");
            if (withCookie)
            {
                var cookie = GetCookieHeader();
                if (!string.IsNullOrEmpty(cookie))
                {
                    client.DefaultRequestHeaders.TryAddWithoutValidation("Cookie", cookie);
                }
            }
            return client;
        }

        static string WithQuery(string url, IDictionary<string, string> query)
        {
            if (query == null || query.Count == 0) return url;
            var sb = new StringBuilder(url);
            bool has = url.IndexOf('?') >= 0;
            foreach (var kv in query)
            {
                if (kv.Value == null) continue;
                sb.Append(has ? '&' : '?');
                has = true;
                sb.Append(Uri.EscapeDataString(kv.Key)).Append('=').Append(Uri.EscapeDataString(kv.Value));
            }
            return sb.ToString();
        }

        static async Task<string> GetWbiKeyAsync()
        {
            if (!string.IsNullOrEmpty(_wbiKey) && (DateTime.Now - _wbiTime).TotalMinutes < 30)
            {
                return _wbiKey;
            }
            try
            {
                var obj = await GetJsonAsync("https://api.bilibili.com/x/web-interface/nav", false);
                LoadWbiKeys(obj["data"]?["wbi_img"] as JObject);
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("获取WBI密钥失败", LogType.ERROR, ex);
            }
            return _wbiKey ?? "";
        }

        static readonly int[] MixinKeyEncTab = new int[]
        {
            46, 47, 18, 2, 53, 8, 23, 32, 15, 50, 10, 31, 58, 3, 45, 35,
            27, 43, 5, 49, 33, 9, 42, 19, 29, 28, 14, 39, 12, 38, 41, 13,
            37, 48, 7, 16, 24, 55, 40, 61, 26, 17, 0, 1, 60, 51, 30, 4,
            22, 25, 54, 21, 56, 59, 6, 63, 57, 62, 11, 36, 20, 34, 44, 52
        };

        static string MixinKey(string raw)
        {
            var sb = new StringBuilder(32);
            foreach (var i in MixinKeyEncTab)
            {
                if (i < raw.Length && sb.Length < 32) sb.Append(raw[i]);
            }
            return sb.ToString();
        }

        /// <summary>Signs a URL (with query parameters) using WBI.</summary>
        public static async Task<string> SignWbiAsync(string url)
        {
            var key = await GetWbiKeyAsync();
            if (string.IsNullOrEmpty(key))
            {
                return url;
            }
            var baseUrl = url;
            var query = new Dictionary<string, string>();
            int q = url.IndexOf('?');
            if (q >= 0)
            {
                baseUrl = url.Substring(0, q);
                foreach (var part in url.Substring(q + 1).Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int eq = part.IndexOf('=');
                    if (eq <= 0) continue;
                    var k = Uri.UnescapeDataString(part.Substring(0, eq));
                    var v = Uri.UnescapeDataString(part.Substring(eq + 1));
                    query[k] = v;
                }
            }
            var filtered = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var kv in query)
            {
                filtered[kv.Key] = new string(kv.Value.Where(c => "!'()*".IndexOf(c) < 0).ToArray());
            }
            filtered["wts"] = Utils.GetTimestampS().ToString();
            var qs = string.Join("&", filtered.Select(kv => Uri.EscapeDataString(kv.Key) + "=" + Uri.EscapeDataString(kv.Value)));
            var wrid = Utils.ToMD5(qs + MixinKey(key)).ToLowerInvariant();
            return baseUrl + "?" + qs + "&w_rid=" + wrid;
        }

        public static async Task<JObject> GetJsonAsync(string url, bool wbi = false)
        {
            await EnsureBuvidAsync();
            string target = wbi ? await SignWbiAsync(url) : url;
            using (var client = CreateClient(target))
            {
                var text = await client.GetStringAsync(target).ConfigureAwait(false);
                return JObject.Parse(text);
            }
        }

        public static async Task<JObject> PostFormAsync(string url, IDictionary<string, string> form, bool wbi = false)
        {
            await EnsureBuvidAsync();
            string target = wbi ? await SignWbiAsync(url) : url;
            var body = new Dictionary<string, string>();
            if (form != null)
            {
                foreach (var kv in form) body[kv.Key] = kv.Value;
            }
            if (!string.IsNullOrEmpty(Csrf) && !body.ContainsKey("csrf"))
            {
                body["csrf"] = Csrf;
            }
            using (var client = CreateClient(target))
            {
                var content = new FormUrlEncodedContent(body.Select(kv => new KeyValuePair<string, string>(kv.Key, kv.Value ?? "")));
                var resp = await client.PostAsync(target, content);
                var text = await resp.Content.ReadAsStringAsync();
                return JObject.Parse(text);
            }
        }

        public static async Task<JObject> PostJsonAsync(string url, JObject body, bool wbi = false)
        {
            await EnsureBuvidAsync();
            string target = wbi ? await SignWbiAsync(url) : url;
            using (var client = CreateClient(target))
            {
                var content = new StringContent((body ?? new JObject()).ToString(Newtonsoft.Json.Formatting.None), System.Text.Encoding.UTF8, "application/json");
                var resp = await client.PostAsync(target, content);
                var text = await resp.Content.ReadAsStringAsync();
                return JObject.Parse(text);
            }
        }

        #endregion

        #region Buvid / Cookie jar

        /// <summary>Ensures the anonymous buvid3/buvid4 cookies exist, avoiding -352 risk control.</summary>
        public static Task EnsureBuvidAsync()
        {
            if (!string.IsNullOrEmpty(GetCookie("buvid3"))) return Task.FromResult(true);
            lock (Sync)
            {
                if (_buvidTask != null) return _buvidTask;
            }
            var task = EnsureBuvidCoreAsync();
            lock (Sync)
            {
                _buvidTask = task;
            }
            return task;
        }

        static async Task EnsureBuvidCoreAsync()
        {
            try
            {
                using (var client = CreateClient("https://api.bilibili.com/", false))
                {
                    var text = await client.GetStringAsync("https://api.bilibili.com/x/frontend/finger/spi");
                    var obj = JObject.Parse(text);
                    var data = obj["data"] as JObject;
                    if (data != null)
                    {
                        var b3 = (string)data["b_3"];
                        var b4 = (string)data["b_4"];
                        if (!string.IsNullOrEmpty(b3)) MergeCookies(new Dictionary<string, string> { { "buvid3", b3 }, { "buvid4", b4 ?? "" }, { "b_nut", Utils.GetTimestampS().ToString() } });
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("获取buvid失败", LogType.ERROR, ex);
            }
            finally
            {
                lock (Sync) { _buvidTask = null; }
            }
        }

        /// <summary>Copies persisted cookies into the Windows.Web.Http cookie jar so legacy callers are logged in too.</summary>
        public static void RestoreCookiesToJar()
        {
            try
            {
                var filter = new HttpBaseProtocolFilter();
                foreach (var kv in Cookies)
                {
                    if (string.IsNullOrEmpty(kv.Value)) continue;
                    var cookie = new HttpCookie(kv.Key, ".bilibili.com", "/")
                    {
                        Value = kv.Value,
                        Expires = DateTimeOffset.Now.AddDays(180)
                    };
                    try { filter.CookieManager.SetCookie(cookie); } catch (Exception) { }
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("恢复Cookie到请求容器失败", LogType.ERROR, ex);
            }
        }

        static Dictionary<string, string> ReadCookieJar(HttpBaseProtocolFilter filter)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var uris = new[]
            {
                new Uri("https://passport.bilibili.com/"),
                new Uri("https://api.bilibili.com/"),
                new Uri("https://www.bilibili.com/"),
                new Uri("https://live.bilibili.com/"),
                new Uri("https://space.bilibili.com/")
            };
            foreach (var uri in uris)
            {
                try
                {
                    foreach (var c in filter.CookieManager.GetCookies(uri))
                    {
                        if (!string.IsNullOrEmpty(c.Value)) result[c.Name] = c.Value;
                    }
                }
                catch (Exception) { }
            }
            return result;
        }

        #endregion

        #region QR login

        public class QrCodeInfo
        {
            public bool success { get; set; }
            public string message { get; set; }
            public string url { get; set; }
            public string qrcode_key { get; set; }
        }

        public class QrPollInfo
        {
            public bool success { get; set; }
            public int code { get; set; }
            public string message { get; set; }
        }

        public static async Task<QrCodeInfo> GenerateQrAsync()
        {
            try
            {
                using (var client = CreateClient("https://passport.bilibili.com/"))
                {
                    var text = await client.GetStringAsync("https://passport.bilibili.com/x/passport-login/web/qrcode/generate?source=main-fe-header");
                    var obj = JObject.Parse(text);
                    if ((int?)obj["code"] == 0 && obj["data"] != null)
                    {
                        return new QrCodeInfo
                        {
                            success = true,
                            url = (string)obj["data"]["url"],
                            qrcode_key = (string)obj["data"]["qrcode_key"]
                        };
                    }
                    return new QrCodeInfo { success = false, message = (string)obj["message"] ?? "获取二维码失败" };
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("获取登录二维码失败", LogType.ERROR, ex);
                return new QrCodeInfo { success = false, message = "获取二维码失败，请检查网络连接" };
            }
        }

        /// <summary>Polls QR state. On success the cookies are persisted and the profile refreshed.</summary>
        public static async Task<QrPollInfo> PollQrAsync(string qrcodeKey)
        {
            try
            {
                var filter = new HttpBaseProtocolFilter();
                using (var client = new Windows.Web.Http.HttpClient(filter))
                {
                    client.DefaultRequestHeaders.UserAgent.ParseAdd(Agent);
                    client.DefaultRequestHeaders.Referer = new Uri("https://passport.bilibili.com/");
                    var uri = new Uri("https://passport.bilibili.com/x/passport-login/web/qrcode/poll?qrcode_key=" + Uri.EscapeDataString(qrcodeKey) + "&source=main-fe-header");
                    var text = await client.GetStringAsync(uri);
                    var obj = JObject.Parse(text);
                    var data = obj["data"] as JObject;
                    int code = (int?)data?["code"] ?? -1;
                    if (code == 0)
                    {
                        var jarCookies = ReadCookieJar(filter);
                        // Some responses only deliver the cookies through the redirect url.
                        var jump = (string)data["url"];
                        if (string.IsNullOrEmpty(jarCookies.ContainsKey("SESSDATA") ? jarCookies["SESSDATA"] : null) && !string.IsNullOrEmpty(jump))
                        {
                            try { await client.GetStringAsync(new Uri(jump)); } catch (Exception) { }
                            jarCookies = ReadCookieJar(filter);
                        }
                        var authCookies = jarCookies.Where(x => AuthCookieNames.Contains(x.Key, StringComparer.OrdinalIgnoreCase))
                            .ToDictionary(x => x.Key, x => x.Value, StringComparer.OrdinalIgnoreCase);
                        if (!authCookies.ContainsKey("SESSDATA") || !authCookies.ContainsKey("DedeUserID"))
                        {
                            return new QrPollInfo { success = false, code = -1, message = "登录成功但未能读取到登录凭据，请重试" };
                        }
                        await CompleteLoginAsync(authCookies);
                        return new QrPollInfo { success = true, code = 0, message = "登录成功" };
                    }
                    string msg;
                    switch (code)
                    {
                        case 86101: msg = "二维码未扫描，请使用哔哩哔哩手机客户端扫码"; break;
                        case 86090: msg = "已扫码，请在手机上确认登录"; break;
                        case 86038: msg = "二维码已失效，请点击刷新二维码"; break;
                        case 86102: msg = "二维码已扫描，请确认"; break;
                        default: msg = (string)data?["message"] ?? (string)obj["message"] ?? "等待扫码"; break;
                    }
                    return new QrPollInfo { success = false, code = code, message = msg };
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("轮询二维码状态失败", LogType.ERROR, ex);
                return new QrPollInfo { success = false, code = -1, message = "网络异常，正在重试" };
            }
        }

        #endregion

        #region WebView login

        /// <summary>Reads cookies from a WebView after the user finished logging in.</summary>
        public static async Task<QrPollInfo> TryLoginFromWebViewAsync(WebView webView)
        {
            try
            {
                // UWP WebView 与 Windows.Web.Http 共用应用 Cookie 容器
                var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var filter = new HttpBaseProtocolFilter();
                foreach (var kv in ReadCookieJar(filter))
                {
                    map[kv.Key] = kv.Value;
                }
                if (!map.ContainsKey("SESSDATA") || !map.ContainsKey("DedeUserID"))
                {
                    return new QrPollInfo { success = false, code = 86101, message = "尚未检测到登录状态" };
                }
                var authCookies = map.Where(x => AuthCookieNames.Contains(x.Key, StringComparer.OrdinalIgnoreCase))
                    .ToDictionary(x => x.Key, x => x.Value, StringComparer.OrdinalIgnoreCase);
                await CompleteLoginAsync(authCookies);
                return new QrPollInfo { success = true, code = 0, message = "登录成功" };
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取网页登录Cookie失败", LogType.ERROR, ex);
                return new QrPollInfo { success = false, code = -1, message = "读取登录状态失败" };
            }
        }

        #endregion

        /// <summary>Saves cookies, refreshes nav profile and broadcasts login.</summary>
        public static async Task<bool> CompleteLoginAsync(IDictionary<string, string> authCookies)
        {
            await EnsureBuvidAsync();
            MergeCookies(authCookies);
            RestoreCookiesToJar();
            // old app access_key is not used by the cookie login; clear stale values
            SettingHelper.Set_Access_key("");
            ApiHelper.access_key = "";
            UserManage.access_key = "";
            bool ok = await RefreshProfileAsync();
            if (ok || IsLogin())
            {
                MessageCenter.SendLogined();
                return true;
            }
            return false;
        }

        public static void ClearLogin()
        {
            try
            {
                Cookies.Remove("SESSDATA");
                Cookies.Remove("bili_jct");
                Cookies.Remove("DedeUserID");
                Cookies.Remove("DedeUserID__ckMd5");
                Cookies.Remove("sid");
                SaveCookies();
                Local.Values.Remove("WebAuth_UName");
                Local.Values.Remove("WebAuth_Face");
                Local.Values.Remove("WebAuth_Level");
                Local.Values.Remove(ProfileKey);
                Local.Values.Remove(LoginTimeKey);
                var filter = new HttpBaseProtocolFilter();
                foreach (var name in AuthCookieNames)
                {
                    try { filter.CookieManager.DeleteCookie(new HttpCookie(name, ".bilibili.com", "/")); } catch (Exception) { }
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("清理登录状态失败", LogType.ERROR, ex);
            }
        }
    }
}
