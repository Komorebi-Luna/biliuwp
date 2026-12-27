using BiliBili.UWP.Helper;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace BiliBili.UWP.Api
{
    public enum HttpMethod
    {
        GET,
        POST
    }
    public static class ApiRequest
    {
        static string Upgrade(string url)
        {
            if (string.IsNullOrEmpty(url)) return url;
            Uri uri;
            if (Uri.TryCreate(url, UriKind.Absolute, out uri))
            {
                if (uri.Scheme == Uri.UriSchemeHttp && (uri.Host.EndsWith("bilibili.com") || uri.Host.EndsWith("bilivideo.com") || uri.Host.EndsWith("hdslb.com")))
                {
                    return "https://" + url.Substring(7);
                }
            }
            return url;
        }

        static HttpClient CreateClient(string url, IDictionary<string, string> headers)
        {
            var client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(20);
            bool bili = url.IndexOf("bilibili.com", StringComparison.OrdinalIgnoreCase) >= 0;
            if (bili)
            {
                client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", WebAuth.Agent);
                client.DefaultRequestHeaders.TryAddWithoutValidation("Referer", "https://www.bilibili.com/");
            }
            bool hasCookie = false;
            if (headers != null)
            {
                foreach (var item in headers)
                {
                    if (string.Equals(item.Key, "Cookie", StringComparison.OrdinalIgnoreCase)) hasCookie = !string.IsNullOrEmpty(item.Value);
                    try { client.DefaultRequestHeaders.TryAddWithoutValidation(item.Key, item.Value); } catch (Exception) { }
                }
            }
            if (bili && !hasCookie)
            {
                var cookie = WebAuth.GetCookieHeader();
                if (!string.IsNullOrEmpty(cookie))
                {
                    client.DefaultRequestHeaders.TryAddWithoutValidation("Cookie", cookie);
                }
            }
            return client;
        }

        static string StatusCodeToMessage(int code)
        {
            switch (code)
            {
                case 0:
                case 200:
                    return "请求成功";
                case 504:
                    return "请求超时了";
                default:
                    return "网络请求失败，代码:" + code;
            }
        }

        /// <summary>发送一个GET请求</summary>
        public async static Task<HttpResults> Get(string url, IDictionary<string, string> headers = null)
        {
            url = Upgrade(url);
            try
            {
                await WebAuth.EnsureBuvidAsync();
                using (var client = CreateClient(url, headers))
                {
                    var response = await client.GetAsync(url);
                    int code = (int)response.StatusCode;
                    if (!response.IsSuccessStatusCode)
                    {
                        return new HttpResults() { code = code, status = false, message = StatusCodeToMessage(code) };
                    }
                    return new HttpResults()
                    {
                        code = code,
                        status = true,
                        results = await response.Content.ReadAsStringAsync(),
                        message = StatusCodeToMessage(code)
                    };
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("GET请求失败" + url.Split('?')[0], LogType.ERROR, ex);
                return new HttpResults() { code = ex.HResult, status = false, message = "网络请求出现错误(GET)" };
            }
        }

        public async static Task<Stream> GetStream(string url, IDictionary<string, string> headers = null)
        {
            url = Upgrade(url);
            try
            {
                await WebAuth.EnsureBuvidAsync();
                var client = CreateClient(url, headers);
                var response = await client.GetAsync(url);
                response.EnsureSuccessStatusCode();
                return new MemoryStream(await response.Content.ReadAsByteArrayAsync());
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("GET请求Stream失败" + url.Split('?')[0], LogType.ERROR, ex);
                return null;
            }
        }

        public async static Task<String> GetString(string url, IDictionary<string, string> headers = null, IDictionary<string, string> cookie = null)
        {
            url = Upgrade(url);
            try
            {
                await WebAuth.EnsureBuvidAsync();
                using (var client = CreateClient(url, headers))
                {
                    var response = await client.GetAsync(url);
                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsStringAsync();
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("GET请求String失败" + url.Split('?')[0], LogType.ERROR, ex);
                return null;
            }
        }

        /// <summary>发送一个POST请求</summary>
        public async static Task<HttpResults> Post(string url, string body, IDictionary<string, string> headers = null, string contentType = "application/x-www-form-urlencoded")
        {
            url = Upgrade(url);
            try
            {
                await WebAuth.EnsureBuvidAsync();
                using (var client = CreateClient(url, headers))
                {
                    var content = new StringContent(body ?? "", Encoding.UTF8, string.IsNullOrEmpty(contentType) ? "application/x-www-form-urlencoded" : contentType);
                    var response = await client.PostAsync(url, content);
                    int code = (int)response.StatusCode;
                    if (!response.IsSuccessStatusCode)
                    {
                        return new HttpResults() { code = code, status = false, message = StatusCodeToMessage(code) };
                    }
                    return new HttpResults()
                    {
                        code = code,
                        status = true,
                        results = await response.Content.ReadAsStringAsync(),
                        message = StatusCodeToMessage(code)
                    };
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("POST请求失败" + url.Split('?')[0], LogType.ERROR, ex);
                return new HttpResults() { code = ex.HResult, status = false, message = "网络请求出现错误(POST)" };
            }
        }
    }

    public class HttpResults
    {
        public int code { get; set; }
        public string message { get; set; }
        public string results { get; set; }
        public bool status { get; set; }
        public async Task<T> GetJson<T>()
        {
            return await Task.Run<T>(() =>
            {
                return JsonConvert.DeserializeObject<T>(results??"");
            });

        }
        public JObject GetJObject()
        {
            try
            {
                var obj = JObject.Parse(results);
                return obj;
            }
            catch (Exception)
            {
                return null;
            }

        }

        public async Task<ApiDataModel<T>> GetData<T>()
        {
            try
            {
                return await GetJson<ApiDataModel<T>>();
            }
            catch (Exception)
            {
                return null;
            }

        }
        public async Task<ApiResultModel<T>> GetResult<T>()
        {
            try
            {
                return await GetJson<ApiResultModel<T>>();
            }
            catch (Exception)
            {
                return null;
            }

        }
    }

    public class ApiDataModel<T>
    {
        public int code { get; set; }
        private string _message;
        public string message
        {
            get
            {
                if (string.IsNullOrEmpty(_message))
                {
                    return msg;
                }
                else
                {
                    return _message;
                }
            }
            set { _message = value; }
        }
        public string msg { get; set; } = "";

        public bool success
        {
            get
            {
                return code == 0;
            }
        }
        public T data { get; set; }
    }
    public class ApiResultModel<T>
    {
        public int code { get; set; }
        private string _message;
        public string message
        {
            get
            {
                if (string.IsNullOrEmpty(_message))
                {
                    return msg;
                }
                else
                {
                    return _message;
                }
            }
            set { _message = value; }
        }
        public bool success
        {
            get
            {
                return code == 0;
            }
        }
        public string msg { get; set; } = "";
        public T result { get; set; }
    }
}
