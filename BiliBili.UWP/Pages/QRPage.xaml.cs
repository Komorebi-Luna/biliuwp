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
            await InitVideoCaptureAsync();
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

                tbkTip.Text = "将二维码图案置于取景框内";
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
                Result result = null;
                try
                {
                    result = await Task.Run(() =>
                    {
                        var reader = new BarcodeReader
                        {
                            AutoRotate = true,
                            Options = new ZXing.Common.DecodingOptions
                            {
                                TryHarder = true,
                                PossibleFormats = new[] { BarcodeFormat.QR_CODE }
                            }
                        };
                        return reader.Decode(localPixels, w, h, RGBLuminanceSource.BitmapFormat.BGRA32);
                    });
                }
                catch (Exception) { }
                if (result != null && !string.IsNullOrEmpty(result.Text))
                {
                    await HandleScanResultAsync(result.Text);
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                _scanning = false;
            }
        }

        private async Task HandleScanResultAsync(string text)
        {
            if (_scanned) return;
            _scanned = true;
            try
            {
                await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, async () =>
                {
                    tbkResult.Text = text;
                    if (await MessageCenter.HandelUrl(text))
                    {
                        await Task.Delay(300);
                        if (this.Frame.CanGoBack) this.Frame.GoBack();
                        return;
                    }
                    string oauthKey = Regex.Match(text + "/", @"[?&]oauthKey=(.*?)[/&]").Groups[1].Value;
                    if (oauthKey.Length != 0)
                    {
                        MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(WebPage), "https://passport.bilibili.com/qrcode/h5/login?oauthKey=" + oauthKey);
                        if (this.Frame.CanGoBack) this.Frame.GoBack();
                        return;
                    }
                    tbkResult.Text = "无法识别的类型：" + text;
                    await Task.Delay(2000);
                    _scanned = false;
                });
            }
            catch (Exception)
            {
                _scanned = false;
            }
        }

        private static async Task<DeviceInformation> FindCameraDeviceByPanelAsync(Windows.Devices.Enumeration.Panel desiredPanel)
        {
            var allVideoDevices = await DeviceInformation.FindAllAsync(DeviceClass.VideoCapture);
            var desiredDevice = allVideoDevices.FirstOrDefault(x => x.EnclosureLocation != null && x.EnclosureLocation.Panel == desiredPanel);
            return desiredDevice ?? allVideoDevices.FirstOrDefault();
        }
    }
}
