using BiliBili.UWP.Helper;
using BiliBili.UWP.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BiliBili.UWP.Modules
{
    public class Download : IModules
    {
        public Task<ReturnModel<List<DownloadUrlInfo>>> GetSeasonDownloadUrl(string aid, string cid, string episodeId, int seasonType, QualityModel quality)
        {
            return ResolveDownload(aid, cid, quality, episodeId, seasonType);
        }

        public Task<ReturnModel<List<DownloadUrlInfo>>> GetVideoDownloadUrl(string aid, string cid, QualityModel quality, string access_key = "", string mid = "")
        {
            return ResolveDownload(aid, cid, quality, null, 0);
        }

        private async Task<ReturnModel<List<DownloadUrlInfo>>> ResolveDownload(string aid, string cid, QualityModel quality, string episodeId, int seasonType)
        {
            bool season = seasonType > 0 || !string.IsNullOrEmpty(episodeId);
            if (quality == null) return new ReturnModel<List<DownloadUrlInfo>> { message = "请选择画质" };
            try
            {
                var headers = new Dictionary<string, string>
                {
                    { "Referer", NativeVideo.Origin }, { "User-Agent", NativeVideo.Agent }
                };
                var urls = new List<DownloadUrlInfo>();
                if (!SettingHelper.Get_DownFLV())
                {
                    var data = season ? await NativeVideo.PlayAnimeAsync(episodeId, aid, cid, quality.qn, seasonType, true)
                        : await NativeVideo.PlayAsync(aid, cid, quality.qn, true);
                    var video = NativeVideo.Video(data, quality.qn, SettingHelper.Get_DASHUseHEVC());
                    if (video != null && (int?)video["id"] != quality.qn)
                        return new ReturnModel<List<DownloadUrlInfo>> { message = "当前分集未返回所选画质，请重新选择或检查账号权限" };
                    var audio = NativeVideo.Audio(data);
                    if (video != null && audio != null)
                    {
                        foreach (var track in new[] { video, audio })
                            urls.Add(new DownloadUrlInfo
                            {
                                Aid = aid, Cid = cid, Codecid = (int?)track["codecid"] ?? 0, Format = "dash", From = "bilibili", Headers = headers,
                                QualityInfo = new QualityInfo { Qn = (int)video["id"], Description = quality.description },
                                DashFileType = track == video ? "video" : "audio",
                                Backups = track["sources"].Values<string>().Skip(1).ToList(),
                                Url = (string)track["baseUrl"], Length = (long?)data["timelength"] ?? 0
                            });
                    }
                }
                if (urls.Count == 0)
                {
                    var data = season ? await NativeVideo.PlayAnimeAsync(episodeId, aid, cid, quality.qn, seasonType, false)
                        : await NativeVideo.PlayAsync(aid, cid, quality.qn, false);
                    if ((int?)data["quality"] != quality.qn)
                        return new ReturnModel<List<DownloadUrlInfo>> { message = "当前格式不支持所选画质，请检查账号权限或关闭强制 FLV" };
                    foreach (var part in data["durl"] as JArray ?? new JArray())
                    {
                        var urlsForPart = NativeVideo.Sources(part);
                        var url = urlsForPart.FirstOrDefault();
                        if (url == null) throw new InvalidOperationException("下载地址无效");
                        urls.Add(new DownloadUrlInfo
                        {
                            Aid = aid, Cid = cid, Format = (string)data["format"] ?? "mp4", Headers = headers,
                            From = "bilibili", QualityInfo = new QualityInfo { Qn = (int?)data["quality"] ?? quality.qn, Description = quality.description },
                            Backups = urlsForPart.Skip(1).ToList(),
                            Url = url, Size = (long?)part["size"] ?? 0, Length = (long?)part["length"] ?? 0,
                            Order = (int?)part["order"] ?? urls.Count + 1
                        });
                    }
                }
                return new ReturnModel<List<DownloadUrlInfo>> { success = urls.Count != 0, data = urls,
                    message = urls.Count == 0 ? "该视频没有可用的下载地址" : "" };
            }
            catch (Exception ex)
            {
                return new ReturnModel<List<DownloadUrlInfo>> { success = false, message = ex.Message };
            }
        }
    }

    public class QualityInfo
    {
        public int Qn { get; set; }
        public string Description { get; set; }
    }

    public class DownloadUrlInfo
    {
        public string Cid { get; set; }
        public string Aid { get; set; }
        public QualityInfo QualityInfo { get; set; }
        public string Url { get; set; }
        public int Order { get; set; }
        public long Length { get; set; }
        public long Size { get; set; }
        public int Codecid { get; set; }
        public string Format { get; set; }
        public string From { get; set; }
        public List<string> Backups { get; set; }
        public string DashFileType { get; set; }
        public IDictionary<string, string> Headers { get; set; }
    }
    public class VideoUrlInfo
    {
        public int code { get; set; }
        public string message { get; set; }
        public SeasonUrlInfo data { get; set; }

    }

    public class SeasonUrlInfo
    {
        public int code { get; set; }
        public string message { get; set; }
        public List<durl> durl { get; set; }
        public int is_preview { get; set; }
        public string type { get; set; }
        public int video_codecid { get; set; }
        public List<int> accept_quality { get; set; }
        public List<string> accept_description { get; set; }
        public string format { get; set; }

    }

    public class durl
    {
        public int order { get; set; }
        public long size { get; set; }
        public long length { get; set; }
        public string url { get; set; }
    }


}
