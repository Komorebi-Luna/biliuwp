using Newtonsoft.Json.Linq;
using System;
using System.Threading.Tasks;

namespace BiliBili.UWP.Helper
{
    /// <summary>Fetches public space profile fields that are not included in x/web-interface/card.</summary>
    public static class SpaceInfo
    {
        public static string ImageUrl(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return "";
            if (path.StartsWith("//")) return "https:" + path;
            if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || path.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return path;
            return "https://i0.hdslb.com/" + path.TrimStart('/');
        }

        /// <summary>Returns the user's custom space header image (top_photo), or empty string.</summary>
        public static async Task<string> GetTopPhotoAsync(string mid)
        {
            if (string.IsNullOrWhiteSpace(mid)) return "";
            var urls = new[]
            {
                new { Url = "https://api.bilibili.com/x/space/wbi/acc/info?mid=" + Uri.EscapeDataString(mid) + "&platform=web&web_location=1550101", Wbi = true },
                new { Url = "https://api.bilibili.com/x/space/acc/info?mid=" + Uri.EscapeDataString(mid), Wbi = false }
            };
            foreach (var u in urls)
            {
                try
                {
                    var obj = await WebAuth.GetJsonAsync(u.Url, u.Wbi);
                    if ((int?)obj["code"] == 0)
                    {
                        var pic = ImageUrl((string)obj["data"]?["top_photo"]);
                        if (!string.IsNullOrEmpty(pic)) return pic;
                        return "";
                    }
                }
                catch (Exception ex)
                {
                    LogHelper.WriteLog("读取空间头图失败", LogType.ERROR, ex);
                }
            }
            return "";
        }
    }
}
