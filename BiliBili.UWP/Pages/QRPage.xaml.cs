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

        // MediaCapture must outlive the current frame and may not overlap a closing preview.
        private static readonly System.Threading.SemaphoreSlim CameraGate = new System.Threading.SemaphoreSlim(1, 1);
        private int generation;
        private bool ready, starting;
        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            _navigatedFrom = false;
            _scanned = false;
            Loaded += PageLoaded;
            if (IsLoaded) PageLoaded(this, null);
        }
        private async void PageLoaded(object sender, RoutedEventArgs args)
        {
            Loaded -= PageLoaded;
            if (!_navigatedFrom) await StartCameraAsync();
        }
        private async void RetryCamera_Click(object sender, RoutedEventArgs e) => await StartCameraAsync();

        private async Task StartCameraAsync()
        {
            if (_navigatedFrom || starting) return;
            starting = true;
            int token = ++generation;
            RetryCamera.Visibility = Visibility.Collapsed;
            StopTimer();
            await CameraGate.WaitAsync();
            try
            {
                if (_navigatedFrom || token != generation) return;
                await ReleaseCameraAsync();
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    if (attempt > 0) await Task.Delay(450);
                    if (_navigatedFrom || token != generation || !IsLoaded) return;
                    try
                    {
                        await InitVideoCaptureAsync();
                        break;
                    }
                    catch (Exception ex)
                    {
                        await ReleaseCameraAsync();
                        if (_navigatedFrom || token != generation) return;
                        if (ex is UnauthorizedAccessException) { tbkTip.Text = "没有相机权限，请检查系统隐私设置"; break; }
                        if (attempt == 0) { tbkTip.Text = "正在重新连接相机…"; continue; }
                        tbkTip.Text = "相机忙或启动中断，请关闭其他占用相机的应用后重试";
                    }
                }
                if (_navigatedFrom || token != generation) { await ReleaseCameraAsync(); return; }
                if (ready)
                {
                    _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
                    _timer.Tick += Timer_Tick;
                    _timer.Start();
                }
                else RetryCamera.Visibility = Visibility.Visible;
            }
            catch (Exception) { if (!_navigatedFrom) RetryCamera.Visibility = Visibility.Visible; }
            finally { starting = false; CameraGate.Release(); }
        }
        private void StopTimer()
        {
            if (_timer == null) return;
            _timer.Stop();
            _timer.Tick -= Timer_Tick;
            _timer = null;
        }
        protected override async void OnNavigatedFrom(NavigationEventArgs e)
        {
            ++generation;
            _navigatedFrom = true;
            Loaded -= PageLoaded;
            StopTimer();
            base.OnNavigatedFrom(e);
            await CameraGate.WaitAsync();
            try { await ReleaseCameraAsync(); }
            finally { CameraGate.Release(); }
        }

        private async Task ReleaseCameraAsync()
        {
            ready = false;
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

                ready = true;
                tbkTip.Text = "将二维码图案置于取景框内";
                tbkResult.Text = "";
        }

        private async Task<string> DecodeAsync()
        {
            using (var target = new VideoFrame(BitmapPixelFormat.Bgra8, 640, 480, BitmapAlphaMode.Premultiplied))
            {
                var captured = await _mediaCapture.GetPreviewFrameAsync(target);
                var bitmap = captured.SoftwareBitmap;
                if (bitmap == null) return null;
                int width = bitmap.PixelWidth, height = bitmap.PixelHeight;
                byte[] pixels = new byte[checked(width * height * 4)];
                bitmap.CopyToBuffer(pixels.AsBuffer());
                return await Task.Run(() => QrFrame.Decode(pixels, width, height));
            }
        }

        private async void Timer_Tick(object sender, object e)
        {
            if (_scanning || _scanned || _navigatedFrom || !ready || !CameraGate.Wait(0)) return;
            int token = generation;
            _scanning = true;
            string result = null;
            try
            {
                if (_photoCapture == null) result = await DecodeAsync();
                else
                {
                    var photo = await _photoCapture.CaptureAsync();
                    using (var frame = photo.Frame)
                    using (var source = frame.SoftwareBitmap)
                    using (var bitmap = SoftwareBitmap.Convert(source, BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied))
                    {
                        int w = bitmap.PixelWidth, h = bitmap.PixelHeight;
                        var pixels = new byte[checked(w * h * 4)];
                        bitmap.CopyToBuffer(pixels.AsBuffer());
                        result = await Task.Run(() => QrFrame.Decode(pixels, w, h));
                    }
                }
                if (!_navigatedFrom && token == generation)
                {
                    tbkTip.Text = "将二维码图案置于取景框内";
                    RetryCamera.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception)
            {
                if (_photoCapture != null)
                {
                    try { await _photoCapture.FinishAsync(); } catch (Exception) { }
                    _photoCapture = null;
                }
                if (!_navigatedFrom) { tbkTip.Text = "暂时无法读取图像，正在重试"; RetryCamera.Visibility = Visibility.Visible; }
            }
            finally { _scanning = false; CameraGate.Release(); }
            if (!_navigatedFrom && token == generation && !string.IsNullOrWhiteSpace(result))
            {
                try { await HandleScanResultAsync(result.Trim()); }
                catch (Exception) { if (!_navigatedFrom) tbkTip.Text = "无法打开该二维码"; }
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
