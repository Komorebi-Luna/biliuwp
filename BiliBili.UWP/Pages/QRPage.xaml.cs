using BiliBili.UWP.Helper;
using System;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Devices.Enumeration;
using Windows.Graphics.Imaging;
using Windows.Media;
using Windows.Media.Capture;
using Windows.Media.Devices;
using Windows.Media.MediaProperties;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;
using ZXing;

namespace BiliBili.UWP.Pages
{
    public sealed partial class QRPage : Page
    {
        MediaCapture _mediaCapture;
        LowLagPhotoCapture _photoCapture;
        DispatcherTimer _timer;
        bool _scanning;
        bool _scanned;
        bool _navigatedFrom;

        public QRPage()
        {
            this.InitializeComponent();
            LineStoryboard.Begin();
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            _navigatedFrom = false;
            _scanned = false;
            await InitVideoCaptureAsync();
            if (_navigatedFrom) { await ReleaseCameraAsync(); return; }
            if (_photoCapture != null)
            {
                _timer = new DispatcherTimer();
                _timer.Interval = TimeSpan.FromMilliseconds(450);
                _timer.Tick += Timer_Tick;
                _timer.Start();
            }
        }

        protected override async void OnNavigatedFrom(NavigationEventArgs e)
        {
            _navigatedFrom = true;
            if (_timer != null)
            {
                _timer.Stop();
                _timer.Tick -= Timer_Tick;
                _timer = null;
            }
            await ReleaseCameraAsync();
            base.OnNavigatedFrom(e);
        }

        private async Task ReleaseCameraAsync()
        {
            try
            {
                if (_photoCapture != null)
                {
                    try { await _photoCapture.FinishAsync(); } catch (Exception) { }
                    _photoCapture = null;
                }
                if (_mediaCapture != null)
                {
                    try { VideoCapture.Source = null; } catch (Exception) { }
                    try { await _mediaCapture.StopPreviewAsync(); } catch (Exception) { }
                    _mediaCapture.Dispose();
                    _mediaCapture = null;
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("释放摄像头失败", LogType.ERROR, ex);
            }
        }

        private async Task InitVideoCaptureAsync()
        {
            try
            {
                tbkTip.Text = "正在启动摄像头...";
                var cameraDevice = await FindCameraDeviceByPanelAsync(Windows.Devices.Enumeration.Panel.Back);
                if (cameraDevice == null)
                {
                    tbkTip.Text = "没有找到摄像头";
                    Utils.ShowMessageToast("没有找到摄像头");
                    return;
                }

                _mediaCapture = new MediaCapture();
                var settings = new MediaCaptureInitializationSettings
                {
                    StreamingCaptureMode = StreamingCaptureMode.Video,
                    MediaCategory = MediaCategory.Other,
                    AudioProcessing = AudioProcessing.Default,
                    PhotoCaptureSource = PhotoCaptureSource.VideoPreview,
                    VideoDeviceId = cameraDevice.Id,
                    MemoryPreference = MediaCaptureMemoryPreference.Cpu
                };
                await _mediaCapture.InitializeAsync(settings);
                if (_navigatedFrom)
                {
                    await ReleaseCameraAsync();
                    return;
                }

                try
                {
                    var focusControl = _mediaCapture.VideoDeviceController.FocusControl;
                    if (focusControl != null && focusControl.Supported)
                    {
                        var mode = focusControl.SupportedFocusModes.FirstOrDefault(f => f == FocusMode.Continuous);
                        if (focusControl.SupportedFocusModes.Contains(mode))
                        {
                            focusControl.Configure(new FocusSettings() { Mode = mode, DisableDriverFallback = false });
                        }
                        if (focusControl.SupportedFocusRanges.Count > 0)
                        {
                            try { await focusControl.FocusAsync(); } catch (Exception) { }
                        }
                    }
                }
                catch (Exception) { }

                try
                {
                    if (_mediaCapture.VideoDeviceController.FlashControl.Supported)
                    {
                        _mediaCapture.VideoDeviceController.FlashControl.Enabled = false;
                    }
                }
                catch (Exception) { }

                VideoCapture.Source = _mediaCapture;
                await _mediaCapture.StartPreviewAsync();

                // 低延迟拍照不会中断预览画面，解决此前拍照导致预览黑屏的问题
                try
                {
                    _photoCapture = await _mediaCapture.PrepareLowLagPhotoCaptureAsync(
                        ImageEncodingProperties.CreateUncompressed(MediaPixelFormat.Bgra8));
                }
                catch (Exception ex)
                {
                    LogHelper.WriteLog("初始化低延迟拍照失败", LogType.ERROR, ex);
                }

                tbkTip.Text = _photoCapture == null ? "相机可预览，但无法获取识别帧，请更换摄像头重试" : "将二维码图案置于取景框内";
                tbkResult.Text = "";
            }
            catch (UnauthorizedAccessException)
            {
                tbkTip.Text = "无法访问摄像头，请在系统设置中允许应用使用相机";
                Utils.ShowMessageToast("无法访问摄像头，请检查系统隐私设置");
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("初始化摄像头失败", LogType.ERROR, ex);
                tbkTip.Text = "摄像头启动失败";
                Utils.ShowMessageToast("摄像头启动失败：" + ex.Message);
            }
        }

        private async void Timer_Tick(object sender, object e)
        {
            if (_scanning || _scanned || _navigatedFrom || _photoCapture == null)
            {
                return;
            }
            _scanning = true;
            try
            {
                var photo = await _photoCapture.CaptureAsync();
                if (photo == null || photo.Frame == null)
                {
                    return;
                }
                int width = 0, height = 0;
                byte[] pixels = null;
                using (var frame = photo.Frame)
                {
                    SoftwareBitmap bitmap = frame.SoftwareBitmap;
                    if (bitmap == null) return;
                    SoftwareBitmap converted = null;
                    try
                    {
                        if (bitmap.BitmapPixelFormat != BitmapPixelFormat.Bgra8 || bitmap.BitmapAlphaMode != BitmapAlphaMode.Premultiplied)
                        {
                            converted = SoftwareBitmap.Convert(bitmap, BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
                            bitmap = converted;
                        }
                        width = bitmap.PixelWidth;
                        height = bitmap.PixelHeight;
                        pixels = new byte[width * height * 4];
                        bitmap.CopyToBuffer(pixels.AsBuffer());
                    }
                    finally
                    {
                        if (converted != null) converted.Dispose();
                    }
                }
                if (pixels == null || width == 0 || height == 0) return;
                var localPixels = pixels;
                var w = width;
                var h = height;
                var result = await Task.Run(() => QrFrame.Decode(localPixels, w, h));
                if (!_navigatedFrom && !string.IsNullOrWhiteSpace(result))
                    await HandleScanResultAsync(result.Trim());
            }
            catch (Exception)
            {
                if (!_navigatedFrom) tbkTip.Text = "暂时无法读取图像，正在重试";
            }
            finally
            {
                _scanning = false;
            }
        }

        private async Task HandleScanResultAsync(string text)
        {
            if (_scanned || _navigatedFrom) return;
            _scanned = true;
            try
            {
                // Never render login QR payloads or turn arbitrary query strings into login URLs.
                if (Uri.TryCreate(text, UriKind.Absolute, out var address) &&
                    address.Host.Equals("passport.bilibili.com", StringComparison.OrdinalIgnoreCase))
                {
                    tbkResult.Text = "登录二维码请使用哔哩哔哩手机客户端确认";
                }
                else if (BiliLinks.Resolve(text) != null && await MessageCenter.HandelUrl(text))
                {
                    if (!_navigatedFrom && Frame?.Content == this && Frame.CanGoBack) Frame.GoBack();
                    return;
                }
                else tbkResult.Text = "未识别到支持的哔哩哔哩内容链接";
                await Task.Delay(2000);
                if (!_navigatedFrom) tbkResult.Text = "";
            }
            finally { _scanned = false; }
        }

        private static async Task<DeviceInformation> FindCameraDeviceByPanelAsync(Windows.Devices.Enumeration.Panel desiredPanel)
        {
            var allVideoDevices = await DeviceInformation.FindAllAsync(DeviceClass.VideoCapture);
            var desiredDevice = allVideoDevices.FirstOrDefault(x => x.EnclosureLocation != null && x.EnclosureLocation.Panel == desiredPanel);
            return desiredDevice ?? allVideoDevices.FirstOrDefault();
        }
    }
}
