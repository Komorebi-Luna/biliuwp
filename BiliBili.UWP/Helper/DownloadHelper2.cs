using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.Storage.AccessCache;
using Newtonsoft.Json;
using Newtonsoft;
using Windows.Networking.BackgroundTransfer;
using System.IO;
using Windows.Storage.Streams;
using Windows.UI.Popups;
using System.Diagnostics;
using BiliBili.UWP.Pages;
using NSDanmaku;
using BiliBili.UWP.Modules;
using BiliBili.UWP.Controls;

namespace BiliBili.UWP.Helper
{
    public enum DownloadMode
    {
        Video = 0,
        Anime = 1,
        Movie = 2
    }
    /*
     * create 2018/2/13
     * 支持多段flv视频的下载
     */
    /// <summary>
    /// 新的下载帮助类
    /// </summary>
    public class DownloadHelper2
    {


        /*
         * 文件路径
         * 选择路径
         *  /AID/SID
         *   Info.json 存储任务信息
         *   /CID/EPID
         *    video 0.flv/1.flv/2.flv/3.flv
         *    CID.json
         *    CID.xml
         */
        public static Dictionary<string, string> downloadeds = new Dictionary<string, string>();
        public static BackgroundTransferGroup group = BackgroundTransferGroup.CreateGroup("BILIBILIUWP");//下载组，方便管理
        public List<string> downedList;
        public static List<VideoProcessingDialog> videoProcessingDialogs=new List<VideoProcessingDialog>();
        public static async Task<bool> CreateDownload(DownloadTaskModel m, List<DownloadUrlInfo> downloadUrls)
        {
            if (downloadUrls == null || downloadUrls.Count == 0) return false;
            try
            {
                var folder = await GetCIDFolder(m);
                var active = await BackgroundDownloader.GetCurrentDownloadsForTransferGroupAsync(group);
                if (active.Any(x => Path.GetDirectoryName(x.ResultFile.Path) == folder.Path))
                {
                    Utils.ShowMessageToast("该分集正在下载");
                    return false;
                }
                await SetVideoInfo(m, folder);
                m.quality = downloadUrls[0].QualityInfo?.Qn ?? 0;
                m.is_dash = downloadUrls.Any(x => x.Format == "dash");
                await SetPartInfo(m, folder, downloadUrls.Select((url, i) => MediaName(i, url)).ToArray());
                var jobs = new List<DownloadOperation>();
                for (int i = 0; i < downloadUrls.Count; i++)
                    jobs.Add(await CreateDown(m, i, downloadUrls[i], folder));
                _ = ObservePartAsync(jobs, m, downloadUrls, folder);
                _ = DownloadDanmu(m.cid, folder);
                _ = DownThumb(m.thumb, await folder.GetParentAsync());
                return true;
            }
            catch (Exception ex)
            {
                await new MessageDialog("无法创建下载任务：" + ex.Message).ShowAsync();
                return false;
            }
        }

        public static event Action Retrying;
        public static event Action Completed;
        private static async Task ObservePartAsync(List<DownloadOperation> jobs, DownloadTaskModel task,
            List<DownloadUrlInfo> urls, StorageFolder folder)
        {
            try
            {
                var results = await Task.WhenAll(jobs.Select((op, i) => ObserveDownloadAsync(op, task, i, urls[i], folder)));
                if (!results.All(ok => ok)) return;
                downloadeds[task.cid] = folder.Path;
                Completed?.Invoke();
            }
            catch (Exception ex) { LogHelper.WriteLog("更新离线目录失败", LogType.ERROR, ex); }
        }

        private static async Task<bool> ObserveDownloadAsync(DownloadOperation operation, DownloadTaskModel task,
            int index, DownloadUrlInfo info, StorageFolder folder)
        {
            var backups = new Queue<string>(info.Backups ?? new List<string>());
            while (true)
            {
                try
                {
                    var pending = operation.StartAsync();
                    if (operation.RequestedUri.AbsoluteUri != new Uri(info.Url).AbsoluteUri)
                        Retrying?.Invoke();
                    await pending;
                    var result = operation.GetResponseInformation();
                    if (result == null || result.StatusCode < 200 || result.StatusCode >= 300 ||
                        operation.Progress.BytesReceived == 0)
                        throw new InvalidDataException("下载响应无效");
                    return true;
                }
                catch (OperationCanceledException) { return false; }
                catch (Exception ex)
                {
                    if (operation.Progress.Status == BackgroundTransferStatus.Canceled) return false;
                    LogHelper.WriteLog("下载失败", LogType.ERROR, ex);
                    try { await operation.ResultFile.DeleteAsync(); } catch (Exception) { }
                    if (backups.Count == 0) break;
                    try
                    {
                        operation = await CreateDown(task, index, info, folder, backups.Dequeue());
                    }
                    catch (Exception retryError)
                    {
                        LogHelper.WriteLog("无法切换下载线路", LogType.ERROR, retryError);
                        break;
                    }
                }
            }
            Utils.ShowMessageToast("下载失败，请检查网络和磁盘空间后重试");
            return false;
        }

        private static string MediaName(int index, DownloadUrlInfo url)
        {
            if (url.Format == "dash") return url.DashFileType + ".m4s";
            return index.ToString("000") + (url.Url.Contains(".mp4") || (url.Format ?? "").Contains("mp4") ? ".mp4" : ".flv");
        }

        private static async Task<DownloadOperation> CreateDown(DownloadTaskModel m, int index, DownloadUrlInfo url, StorageFolder folder, string alternate = null)
        {
            BackgroundDownloader downloader = new BackgroundDownloader();
            foreach (var item in url.Headers)
            {
                downloader.SetRequestHeader(item.Key, item.Value);
            }
            //downloader.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:67.0) Gecko/20100101 Firefox/67.0");
            //if (!url.Contains("360.cn"))
            //{
            //    downloader.SetRequestHeader("Origin", "https://www.bilibili.com/");
            //    downloader.SetRequestHeader("Referer", "https://www.bilibili.com/");
            //}
            //设置下载模式
            if (SettingHelper.Get_DownMode() == 0)
            {
                group.TransferBehavior = BackgroundTransferBehavior.Serialized;
            }
            else
            {
                group.TransferBehavior = BackgroundTransferBehavior.Parallel;
            }
            downloader.TransferGroup = group;
            //创建视频文件
            StorageFile file = await folder.CreateFileAsync(MediaName(index, url), CreationCollisionOption.OpenIfExists);
            DownloadOperation downloadOp = downloader.CreateDownload(new Uri(alternate ?? url.Url), file);
            //设置下载策略
            if (SettingHelper.Get_Use4GDown())
            {
                downloadOp.CostPolicy = BackgroundTransferCostPolicy.Always;
            }
            else
            {
                downloadOp.CostPolicy = BackgroundTransferCostPolicy.UnrestrictedOnly;
            }
            SqlHelper.InsertDownload(new DownloadGuidClass()
            {
                guid = downloadOp.Guid.ToString(),
                cid = m.cid,
                index = index,
                aid = (m.downloadMode == DownloadMode.Anime) ? m.sid : m.avid,
                eptitle = m.epTitle,
                title = m.title,
                mode = (m.downloadMode == DownloadMode.Anime) ? "anime" : "video"
            });
            return downloadOp;
        }

        private static async Task DownloadDanmu(string cid, StorageFolder folder)
        {
            try
            {
                if (await ExistsFile(folder.Path + @"\" + cid + ".xml"))
                {
                    return;
                }
                string results = await new NSDanmaku.Helper.DanmakuParse().GetBiliBili(Convert.ToInt64(cid));
                //将弹幕存在在应用文件夹
                //StorageFolder folder = ApplicationData.Current.LocalFolder;
                //StorageFolder DowFolder = await KnownFolders.VideosLibrary.CreateFolderAsync("Bili-Download", CreationCollisionOption.OpenIfExists);
                StorageFile fileWrite = await folder.CreateFileAsync(cid + ".xml", CreationCollisionOption.ReplaceExisting);
                await FileIO.WriteTextAsync(fileWrite, results);
            }
            catch (Exception)
            {
                //return null;
            }
        }

        public static async Task UpdateDanmu(string path, string cid)
        {
            try
            {
                string results = await new NSDanmaku.Helper.DanmakuParse().GetBiliBili(Convert.ToInt64(cid));

                StorageFile fileWrite = await StorageFile.GetFileFromPathAsync(path);
                await FileIO.WriteTextAsync(fileWrite, results);

            }
            catch (Exception ex)
            {
                await new MessageDialog(cid + "更新失败").ShowAsync();
                //return null;
            }
        }

        private static async Task DownThumb(string url, StorageFolder folder)
        {
            try
            {
                if (await ExistsFile(folder.Path + @"\thumb.jpg"))
                {
                    return;
                }
                StorageFile file = await folder.CreateFileAsync("thumb.jpg", CreationCollisionOption.OpenIfExists);
                IBuffer bu = await WebClientClass.GetBuffer(new Uri(url));
                CachedFileManager.DeferUpdates(file);
                await FileIO.WriteBufferAsync(file, bu);
                await CachedFileManager.CompleteUpdatesAsync(file);

            }
            catch (Exception)
            {
                //return null;
            }

        }


        private static async Task<StorageFolder> GetCIDFolder(DownloadTaskModel m)
        {
            var DownFolder = await GetDownloadFolder();
            StorageFolder avidFolder = null;
            if (m.downloadMode == DownloadMode.Video)
            {
                avidFolder = await DownFolder.CreateFolderAsync(m.avid, CreationCollisionOption.OpenIfExists);
            }
            else
            {
                avidFolder = await DownFolder.CreateFolderAsync("s_" + m.sid, CreationCollisionOption.OpenIfExists);
            }

            StorageFolder cidFolder = await avidFolder.CreateFolderAsync(m.cid, CreationCollisionOption.OpenIfExists);

            return cidFolder;
        }

        public static async Task<StorageFolder> GetDownloadFolder()
        {
            string setting = SettingHelper.Get_DownPath();

            StorageFolder DownFolder = null;
            try
            {
                if (SettingHelper.Get_CustomDownPath() && setting != "系统视频库")
                {

                    string mruFirstToken = StorageApplicationPermissions.MostRecentlyUsedList.Entries.First(x => x.Metadata == setting).Token;
                    var settingFolder = await StorageApplicationPermissions.MostRecentlyUsedList.GetFolderAsync(mruFirstToken);
                    DownFolder = await settingFolder.CreateFolderAsync("BiliBiliDownload", CreationCollisionOption.OpenIfExists);
                }
                else
                {
                    DownFolder = await KnownFolders.VideosLibrary.CreateFolderAsync("BiliBiliDownload", CreationCollisionOption.OpenIfExists);
                }
            }
            catch (Exception)
            {
                DownFolder = await KnownFolders.VideosLibrary.CreateFolderAsync("BiliBiliDownload", CreationCollisionOption.OpenIfExists);
            }



            return DownFolder;
        }


        private static async Task SetVideoInfo(DownloadTaskModel m, StorageFolder folder)
        {
            try
            {
                var f = await folder.GetParentAsync();
                StorageFile file = null;
                if (await ExistsFile(f.Path + @"/info.json"))
                {
                    return;
                }
                else
                {
                    file = await f.CreateFileAsync("info.json", CreationCollisionOption.OpenIfExists);
                }
                DownloadVideonInfoModel downloadVideonInfoModel = new DownloadVideonInfoModel()
                {
                    thumb = m.thumb,
                    title = m.title
                };
                if (m.downloadMode == DownloadMode.Video)
                {
                    downloadVideonInfoModel.id = m.avid;
                    downloadVideonInfoModel.type = "video";
                }
                else
                {
                    downloadVideonInfoModel.id = m.sid;
                    downloadVideonInfoModel.type = "anime";
                }

                var infoJson = JsonConvert.SerializeObject(downloadVideonInfoModel);

                await FileIO.WriteTextAsync(file, infoJson);
            }
            catch (Exception ex)
            {
                throw new IOException("无法写入下载信息", ex);
            }

        }
        private static async Task SetPartInfo(DownloadTaskModel m, StorageFolder folder, string[] files)
        {
            try
            {
                StorageFile file = null;
                file = await folder.CreateFileAsync("info.json", CreationCollisionOption.ReplaceExisting);
                DownloadPartnInfoModel downloadVideonInfoModel = new DownloadPartnInfoModel()
                {
                    index = m.epIndex,
                    title = m.epTitle,
                    cid = m.cid,
                    path = folder.Path,
                    epid = m.epid, quality = m.quality,
                    files = files,
                    is_dash=m.is_dash
                };

                var infoJson = JsonConvert.SerializeObject(downloadVideonInfoModel);

                await FileIO.WriteTextAsync(file, infoJson);
            }
            catch (Exception ex)
            {
                throw new IOException("无法写入下载信息", ex);
            }

        }

        public async static Task<bool> ExistsFile(string path)
        {
            //File.Exists始终返回False。。。
            var dir = Path.GetDirectoryName(path);
            var fileName = Path.GetFileName(path);
            StorageFile file;
            StorageFolder folder =await StorageFolder.GetFolderFromPathAsync(dir);
            file = await folder.TryGetItemAsync(fileName) as StorageFile;
            return file != null;
        }

        public static async void UpdateDowningStatus()
        {
            try
            {
                bool use = SettingHelper.Get_Use4GDown();

                var downloading = await BackgroundDownloader.GetCurrentDownloadsForTransferGroupAsync(DownloadHelper2.group);
                if (downloading.Count == 0)
                {
                    return;
                }
                foreach (var item in downloading)
                {
                    if (use)
                    {
                        item.CostPolicy = BackgroundTransferCostPolicy.Always;
                    }
                    else
                    {
                        item.CostPolicy = BackgroundTransferCostPolicy.UnrestrictedOnly;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
            }


        }
        public async static Task<ulong> GetFileSize(string path)
        {
            ulong re = 0;
            try
            {
                StorageFile file = await StorageFile.GetFileFromPathAsync(path);
                re = (await file.GetBasicPropertiesAsync()).Size;
            }
            catch (Exception)
            {
            }
            return re;
        }
       

        public static async Task DeleteFolder(string id, string cid, string mode)
        {
            try
            {
                if (mode == "anime")
                {
                    id = "s_" + id;
                }
                var folder = await DownloadHelper2.GetDownloadFolder();
                var avFolder = await folder.GetFolderAsync(id);
                var videoFolder = await avFolder.GetFolderAsync(cid);
                await videoFolder.DeleteAsync(StorageDeleteOption.PermanentDelete);
            }
            catch (Exception ex)
            {

            }
        }

        public static async Task DeleteFolder(string id, string mode)
        {
            try
            {
                if (mode == "anime")
                {
                    id = "s_" + id;
                }
                var folder = await DownloadHelper2.GetDownloadFolder();
                var avFolder = await folder.GetFolderAsync(id);
                await avFolder.DeleteAsync(StorageDeleteOption.PermanentDelete);
            }
            catch (Exception)
            {
            }


        }

        private static readonly System.Threading.SemaphoreSlim scanLock = new System.Threading.SemaphoreSlim(1, 1);

        public static async Task LoadDowned()
        {
            try { await ScanAsync(false); }
            catch (Exception ex) { LogHelper.WriteLog("读取离线索引失败", LogType.ERROR, ex); }
        }

        internal static async Task<T> ReadInfo<T>(StorageFolder folder) where T : class
        {
            try
            {
                var file = await folder.TryGetItemAsync("info.json") as StorageFile;
                return file == null ? null : JsonConvert.DeserializeObject<T>(await FileIO.ReadTextAsync(file));
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("离线信息损坏，尝试从目录恢复", LogType.ERROR, ex);
                return null;
            }
        }

        // Library enumeration can omit tracks that are accessible directly by name.
        public static async Task<List<StorageFile>> LocalFiles(StorageFolder folder, string[] expected = null)
        {
            var files = (await folder.GetFilesAsync()).ToList();
            foreach (var name in new[] { "video.m4s", "audio.m4s" })
            {
                if (files.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase))) continue;
                if (await folder.TryGetItemAsync(name) is StorageFile file) files.Add(file);
            }
            var valid = new List<string>();
            foreach (var file in files)
            {
                var ext = file.FileType.ToLowerInvariant();
                if ((ext == ".m4s" || ext == ".mp4" || ext == ".flv") && (await file.GetBasicPropertiesAsync()).Size > 0)
                    valid.Add(file.Name);
            }
            var selected = ClientData8.MediaNames(valid, expected);
            return files.Where(x => selected.Contains(x.Name, StringComparer.OrdinalIgnoreCase) ||
                x.FileType.Equals(".xml", StringComparison.OrdinalIgnoreCase)).ToList();
        }

        public static async Task<List<VideoDiaplayModel>> ScanAsync(bool covers)
        {
            await scanLock.WaitAsync();
            try
            {
                var root = await GetDownloadFolder();
                var active = await BackgroundDownloader.GetCurrentDownloadsForTransferGroupAsync(group);
                var busy = new HashSet<string>(active.Where(x => x.Progress.Status != BackgroundTransferStatus.Completed)
                    .Select(x => Path.GetDirectoryName(x.ResultFile.Path)), StringComparer.OrdinalIgnoreCase);
                var paths = new Dictionary<string, string>();
                var list = new List<VideoDiaplayModel>();
                foreach (var folder in await root.GetFoldersAsync())
                {
                    try
                    {
                        bool season = folder.Name.StartsWith("s_", StringComparison.Ordinal);
                        string id = season ? folder.Name.Substring(2) : folder.Name;
                        var meta = await ReadInfo<DownloadVideonInfoModel>(folder);
                        if (meta == null && !ulong.TryParse(id, out _)) continue;
                        var video = new VideoDiaplayModel {
                            id = id, mode = season ? "anime" : "video", title = meta?.title ?? folder.Name,
                            thumb = meta?.thumb, videolist = new List<PartDiaplayModel>()
                        };
                        foreach (var part in await folder.GetFoldersAsync())
                        {
                            if (busy.Contains(part.Path) || !ulong.TryParse(part.Name, out _)) continue;
                            try
                            {
                                var info = await ReadInfo<DownloadPartnInfoModel>(part);
                                var files = await LocalFiles(part, info?.files);
                                if (!files.Any(x => !x.FileType.Equals(".xml", StringComparison.OrdinalIgnoreCase))) continue;
                                video.videolist.Add(new PartDiaplayModel {
                                    cid = part.Name, path = part.Path, id = id, mode = video.mode, title = video.title,
                                    eptitle = string.IsNullOrWhiteSpace(info?.title) ? video.title + " · " + part.Name : info.title,
                                    quality = info?.quality ?? 0, epid = info?.epid, index = info?.index ?? 0,
                                    is_dash = files.Any(x => x.FileType.Equals(".m4s", StringComparison.OrdinalIgnoreCase))
                                });
                                paths[part.Name] = part.Path;
                            }
                            catch (Exception ex) { LogHelper.WriteLog("跳过无法读取的分集", LogType.ERROR, ex); }
                        }
                        if (video.videolist.Count == 0) continue;
                        video.videolist = video.videolist.OrderBy(x => x.index).ToList();
                        list.Add(video);
                        if (covers && await folder.TryGetItemAsync("thumb.jpg") is StorageFile cover)
                        {
                            using (var stream = await cover.OpenReadAsync())
                            {
                                var image = new Windows.UI.Xaml.Media.Imaging.BitmapImage { DecodePixelWidth = 160 };
                                await image.SetSourceAsync(stream);
                                video.thumb_img = image;
                            }
                        }
                    }
                    catch (Exception ex) { LogHelper.WriteLog("跳过无法读取的离线信息或封面", LogType.ERROR, ex); }
                }
                downloadeds = paths;
                return list;
            }
            finally { scanLock.Release(); }
        }
    }

    public class DownloadTaskModel
    {
        public DownloadMode downloadMode { get; set; }
        public string avid { get; set; }//视频用AV号
        public string sid { get; set; }//动漫用Sid
        public string title { get; set; }
        public string thumb { get; set; }


        public string cid { get; set; }
        public string epid { get; set; }
        public int epIndex { get; set; }
        public string epTitle { get; set; }
        public int quality { get; set; }
        public bool is_dash { get; set; }
    }
    public class DownloadVideonInfoModel
    {
        public string id { get; set; }
        public string title { get; set; }
        public string thumb { get; set; }
        public string type { get; set; }
    }
    public class DownloadPartnInfoModel
    {
        public string cid { get; set; }
        public string title { get; set; }
        public string path { get; set; }
        public string epid { get; set; }
        public int index { get; set; }
        public int quality { get; set; }
        public string[] files { get; set; }
        public bool is_dash { get; set; } = false;
    }

}
