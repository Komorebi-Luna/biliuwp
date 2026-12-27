using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BiliBili.UWP.Helper
{
    internal static class DisplayData
    {
        // The web endpoint sends progress as text, the original XAML expects an object.
        internal static JObject Season(JObject source)
        {
            var row = (JObject)source.DeepClone();
            var progress = row["progress"];
            if (!(progress is JObject))
            {
                var text = progress?.Type == JTokenType.String ? ((string)progress).Trim() : null;
                row["progress"] = new JObject { ["index_show"] = string.IsNullOrEmpty(text) ? "尚未观看" : text };
            }
            if (!(row["new_ep"] is JObject)) row["new_ep"] = new JObject();
            if (!(row["areas"] is JArray)) row.Remove("areas");
            if (string.IsNullOrEmpty((string)row["cover"])) row["cover"] = (string)row["square_cover"];
            var cover = (string)row["cover"] ?? "";
            if (cover.StartsWith("//")) row["cover"] = "https:" + cover;
            else if (cover.StartsWith("http://")) row["cover"] = "https://" + cover.Substring(7);
            return row;
        }

        internal static string FollowError(JObject response)
        {
            int? code = (int?)response?["code"];
            if (code == -101) return "登录已失效，请重新登录后重试";
            if (code == -403 || code == -400 && (string)response["message"] == "隐私设置") return "追番列表不可见，请检查账号隐私设置";
            return "读取追番失败（" + code + "）" + (string)response?["message"];
        }
    }
}
