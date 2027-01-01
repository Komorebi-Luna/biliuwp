using BiliBili.UWP.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.UI.Xaml.Controls;

namespace BiliBili.UWP.Controls
{
    public sealed class UpdateNoteCard
    {
        public string Header { get; set; }
        public List<string> Lines { get; set; }
    }

    public sealed partial class UpdateDialogContent : UserControl
    {
        public ContentDialog Host { get; set; }
        private UpdateCheckResult currentResult;
        private CancellationTokenSource cts;
        private bool busy;
        private bool fallbackDownloadMode;

        public UpdateDialogContent()
        {
            this.InitializeComponent();
        }

        public void SetHost(ContentDialog host)
        {
            Host = host;
            double w = 800, h = 800;
            try { w = Windows.UI.Xaml.Window.Current.Bounds.Width; h = Windows.UI.Xaml.Window.Current.Bounds.Height; } catch (Exception) { }
            double contentW = w > 1000 ? 680 : Math.Max(280, w - 200);
            rootPanel.Width = contentW;
            rootPanel.HorizontalAlignment = Windows.UI.Xaml.HorizontalAlignment.Stretch;
            host.HorizontalAlignment = Windows.UI.Xaml.HorizontalAlignment.Center;
            host.VerticalAlignment = Windows.UI.Xaml.VerticalAlignment.Center;
            host.HorizontalContentAlignment = Windows.UI.Xaml.HorizontalAlignment.Stretch;
            scrollNotes.MaxHeight = Math.Max(160, Math.Min(420, h - 310));
        }

        public void ConfigureChangelogOnly(List<UpdateNoteCard> cards, string summary, string title)
        {
            Host.Title = title;
            Host.PrimaryButtonText = "";
            Host.IsPrimaryButtonEnabled = false;
            Host.SecondaryButtonText = "";
            Host.IsSecondaryButtonEnabled = false;
            Host.CloseButtonText = "知道了";
            txtSummary.Text = summary;
            txtSource.Text = "";
            notesList.ItemsSource = cards;
        }

        public void ConfigureUpdateResult(UpdateCheckResult result)
        {
            currentResult = result;
            fallbackDownloadMode = false;
            if (!result.Success)
            {
                Host.Title = "检查更新失败";
                Host.PrimaryButtonText = "";
                Host.IsPrimaryButtonEnabled = false;
                Host.SecondaryButtonText = "在浏览器打开";
                Host.IsSecondaryButtonEnabled = true;
                Host.CloseButtonText = "关闭";
                txtSummary.Text = result.Error ?? "无法连接更新服务器，请检查网络后重试。";
                txtSource.Text = "提示：当前网络若无法直连 GitHub，稍后可点击左下角「检查更新」重试，或点击「在浏览器打开」下载。";
                notesList.ItemsSource = new List<UpdateNoteCard>();
                return;
            }

            if (!result.HasUpdate)
            {
                Host.Title = "已是最新版本";
                Host.PrimaryButtonText = "";
                Host.IsPrimaryButtonEnabled = false;
                Host.SecondaryButtonText = "";
                Host.IsSecondaryButtonEnabled = false;
                Host.CloseButtonText = "知道了";
                txtSummary.Text = "当前版本 Ver " + result.CurrentVersion + " 已是最新版本（最新版本号 Ver " + result.LatestVersion + "）。以下是本版完整更新日志。";
                txtSource.Text = "来源：" + result.Source;
                var lines = (AppHelper.GetLastVersionStr() ?? "").Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).Skip(1).ToList();
                notesList.ItemsSource = new List<UpdateNoteCard>()
                {
                    new UpdateNoteCard() { Header = "Ver " + result.CurrentVersion, Lines = lines }
                };
                return;
            }

            Host.Title = "发现新版本 Ver " + result.LatestVersion;
            Host.PrimaryButtonText = "增量更新";
            Host.IsPrimaryButtonEnabled = true;
            Host.SecondaryButtonText = "单架构包下载";
            Host.IsSecondaryButtonEnabled = true;
            Host.CloseButtonText = "稍后";
            int count = result.PendingReleases.Count;
            txtSummary.Text = "当前版本 Ver " + result.CurrentVersion + "，最新版本 Ver " + result.LatestVersion +
                "。检测到您有 " + count + " 个版本未更新，下面完整列出全部未更新版本的日志（最新版本在最上方）。";
            txtSource.Text = "来源：" + result.Source + " · 数据与登录态保留（原地覆盖）";

            var cards = new List<UpdateNoteCard>();
            foreach (var r in result.PendingReleases)
            {
                string header = "Ver " + r.Version + (string.IsNullOrWhiteSpace(r.Date) ? "" : ("（" + r.Date + "）"));
                cards.Add(new UpdateNoteCard()
                {
                    Header = header,
                    Lines = r.Notes != null && r.Notes.Count > 0 ? r.Notes : new List<string>() { "本版本未提供文字更新说明。" }
                });
            }
            notesList.ItemsSource = cards;
        }

        public async void OnPrimaryClick(ContentDialogButtonClickEventArgs args)
        {
            args.Cancel = true;
            if (busy || currentResult == null || !currentResult.HasUpdate) return;
            if (fallbackDownloadMode)
            {
                await UpdateService.OpenReleasesInBrowserAsync(currentResult.LatestVersion);
                return;
            }
            await StartUpdateAsync(true);
        }

        public async void OnSecondaryClick(ContentDialogButtonClickEventArgs args)
        {
            args.Cancel = true;
            if (busy || currentResult == null) return;
            if (!currentResult.HasUpdate || fallbackDownloadMode)
            {
                args.Cancel = false;
                await UpdateService.OpenReleasesInBrowserAsync(currentResult.LatestVersion);
                return;
            }
            await StartUpdateAsync(false);
        }

        public void OnCloseClick(ContentDialogButtonClickEventArgs args)
        {
            if (busy)
            {
                args.Cancel = true;
                try { cts?.Cancel(); } catch (Exception) { }
            }
        }

        private async Task StartUpdateAsync(bool preferDelta)
        {
            busy = true;
            fallbackDownloadMode = false;
            Host.IsPrimaryButtonEnabled = false;
            Host.IsSecondaryButtonEnabled = false;
            Host.CloseButtonText = "取消下载";
            proUpdate.Visibility = Windows.UI.Xaml.Visibility.Visible;
            proUpdate.IsIndeterminate = true;
            txtProgress.Visibility = Windows.UI.Xaml.Visibility.Visible;
            cts = new CancellationTokenSource();

            try
            {
                string arch = UpdateService.GetPackageArch();
                var urls = UpdateService.GetMsixCandidates(currentResult.Manifest, currentResult.LatestVersion, arch);

                if (preferDelta)
                {
                    txtProgress.Text = "正在多链路测速，优先探测国内镜像与高速直连线路…";
                    bool hasInstaller = await UpdateService.HasAppInstallerHandlerAsync();
                    if (hasInstaller)
                    {
                        string bestUrl = await UpdateService.MeasureBestLinkAsync(urls);
                        txtProgress.Text = "已选择高速链路，正在调起系统差量增量安装程序…";
                        StorageFile appInstaller = await UpdateService.WriteLocalAppInstallerAsync(currentResult.LatestVersion, bestUrl);
                        bool launched = await UpdateService.LaunchPackageFileAsync(appInstaller);
                        if (launched)
                        {
                            proUpdate.Visibility = Windows.UI.Xaml.Visibility.Collapsed;
                            txtProgress.Text = "已调用系统差量安装程序（App Installer）！\n" +
                                "请查看弹出的系统安装窗口并点击「更新」：系统会按块复用本地已有内容、只下载变化部分，原地覆盖新版本。\n" +
                                "覆盖升级不会清除任何应用数据，登录状态也会保留。若窗口未显示在最前，请查看任务栏。";
                            Host.CloseButtonText = "知道了";
                            busy = false;
                            return;
                        }
                        txtProgress.Text = "系统差量安装窗口未能打开，自动切换为单架构包下载模式…";
                    }
                    else
                    {
                        txtProgress.Text = "当前系统未安装 App Installer 差量组件，自动使用单架构包下载（约 50MB，比全量 EXE 小一半以上）…";
                    }
                }

                string fileName = "BiliUWP-" + arch + ".msix";
                string sha = UpdateService.GetExpectedSha256(currentResult.Manifest, currentResult.LatestVersion, arch);
                var progress = new Progress<UpdateDownloadProgress>(p =>
                {
                    if (p.TotalBytes > 0)
                    {
                        proUpdate.IsIndeterminate = false;
                        proUpdate.Value = Math.Min(100, Math.Max(0, p.Percent));
                        txtProgress.Text = string.Format("{0} · {1}\n{2:0.0} MB / {3:0.0} MB（{4:0.0}%）",
                            p.Stage, p.LinkLabel, p.DownloadedBytes / 1048576.0, p.TotalBytes / 1048576.0, p.Percent);
                    }
                    else
                    {
                        proUpdate.IsIndeterminate = true;
                        txtProgress.Text = p.Stage + " · " + p.LinkLabel;
                    }
                });

                txtProgress.Text = "正在通过多链路下载更新包（支持断点续传）…";
                StorageFile file = await UpdateService.DownloadWithMirrorsAsync(urls, sha, fileName, progress, cts.Token);
                proUpdate.IsIndeterminate = true;
                txtProgress.Text = "下载与 SHA-256 校验完成，正在打开系统安装程序…";
                bool openMsix = await UpdateService.LaunchPackageFileAsync(file);
                if (openMsix)
                {
                    proUpdate.Visibility = Windows.UI.Xaml.Visibility.Collapsed;
                    txtProgress.Text = "已打开系统安装窗口，请确认安装以原地覆盖升级（数据与登录状态保留）。\n安装完成后从开始菜单重新打开应用即可。";
                }
                else
                {
                    fallbackDownloadMode = true;
                    proUpdate.Visibility = Windows.UI.Xaml.Visibility.Collapsed;
                    txtProgress.Text = "系统限制了应用内直接拉起安装窗口。更新包已通过 SHA-256 校验并保存在应用缓存目录：\n" +
                        file.Path + "\n您也可以点击下方「浏览器下载页」手动下载原地安装。";
                    Host.PrimaryButtonText = "浏览器下载页";
                    Host.IsPrimaryButtonEnabled = true;
                }
                Host.CloseButtonText = "关闭";
            }
            catch (OperationCanceledException)
            {
                proUpdate.Visibility = Windows.UI.Xaml.Visibility.Collapsed;
                txtProgress.Text = "已取消本次下载。";
                Host.CloseButtonText = "关闭";
            }
            catch (Exception ex)
            {
                proUpdate.Visibility = Windows.UI.Xaml.Visibility.Collapsed;
                txtProgress.Text = "更新未完成：" + ex.Message + "\n您可重新点击增量更新，或选择单架构包下载重试。";
                Host.CloseButtonText = "关闭";
            }
            finally
            {
                busy = false;
                try { cts?.Dispose(); } catch (Exception) { }
                cts = null;
                Host.IsPrimaryButtonEnabled = true;
                Host.IsSecondaryButtonEnabled = true;
            }
        }
    }

    /// <summary>宿主入口：使用系统原生 ContentDialog（自带居中与默认样式）承载 UpdateDialogContent。</summary>
    public static class UpdateDialog
    {
        private static async Task ShowWithHostAsync(Action<UpdateDialogContent, ContentDialog> setup)
        {
            var content = new UpdateDialogContent();
            var host = new ContentDialog();
            content.SetHost(host);
            host.Content = content;
            host.DefaultButton = ContentDialogButton.Primary;
            host.PrimaryButtonClick += (s, e) => content.OnPrimaryClick(e);
            host.SecondaryButtonClick += (s, e) => content.OnSecondaryClick(e);
            host.CloseButtonClick += (s, e) => content.OnCloseClick(e);
            setup(content, host);
            await host.ShowAsync();
        }

        public static async Task ShowStartupChangelogAsync()
        {
            await UpdateService.RunDialogExclusiveAsync(async () =>
            {
                await ShowWithHostAsync((c, h) =>
                {
                    string cur = UpdateService.CurrentVersion;
                    var lines = (AppHelper.GetLastVersionStr() ?? "").Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
                    if (lines.Count > 0 && lines[0].StartsWith("Ver ")) lines.RemoveAt(0);
                    c.ConfigureChangelogOnly(
                        new List<UpdateNoteCard>() { new UpdateNoteCard() { Header = "Ver " + cur + " 更新日志", Lines = lines } },
                        "已更新至最新版本，本次更新内容如下：",
                        "更新日志");
                });
                return true;
            });
        }

        public static async Task ShowResultAsync(UpdateCheckResult result)
        {
            await UpdateService.RunDialogExclusiveAsync(async () =>
            {
                await ShowWithHostAsync((c, h) => c.ConfigureUpdateResult(result));
                return true;
            });
        }
    }
}
