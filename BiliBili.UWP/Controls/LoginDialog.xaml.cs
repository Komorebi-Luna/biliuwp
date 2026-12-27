using BiliBili.UWP.Helper;
using BiliBili.UWP.Modules;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Navigation;

namespace BiliBili.UWP.Controls
{
    public sealed partial class LoginDialog : ContentDialog
    {
        Account account;
        DispatcherTimer qrTimer;
        DispatcherTimer webTimer;
        bool qrPolling = false;
        bool webPolling = false;
        bool loginFinished = false;
        WebAuth.QrCodeInfo qrInfo;

        public LoginDialog()
        {
            this.InitializeComponent();
            account = new Account();
            this.Closed += LoginDialog_Closed;
            this.Opened += LoginDialog_Opened;
        }

        private async void LoginDialog_Opened(ContentDialog sender, ContentDialogOpenedEventArgs args)
        {
            await GetQRAuthInfo();
        }

        private void LoginDialog_Closed(ContentDialog sender, ContentDialogClosedEventArgs args)
        {
            loginFinished = true;
            StopQrTimer();
            StopWebTimer();
        }

        private void StopQrTimer()
        {
            if (qrTimer != null)
            {
                qrTimer.Stop();
                qrTimer.Tick -= QrTimer_Tick;
                qrTimer = null;
            }
        }

        private void StopWebTimer()
        {
            if (webTimer != null)
            {
                webTimer.Stop();
                webTimer.Tick -= WebTimer_Tick;
                webTimer = null;
            }
        }

        protected async override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
        }

        private async void ContentDialog_PrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            args.Cancel = true;
            if (txt_Username.Text.Length == 0)
            {
                txt_Username.Focus(FocusState.Pointer);
                Utils.ShowMessageToast("请输入用户名");
                return;
            }
            if (txt_Password.Password.Length == 0)
            {
                txt_Password.Focus(FocusState.Pointer);
                Utils.ShowMessageToast("请输入密码");
                return;
            }
            if (chatcha.Visibility == Visibility.Visible && txt_captcha.Text.Length == 0)
            {
                txt_Password.Focus(FocusState.Pointer);
                Utils.ShowMessageToast("请输入验证码");
                return;
            }
            IsPrimaryButtonEnabled = false;
            var results = await account.LoginV3(txt_Username.Text, txt_Password.Password);
            switch (results.status)
            {
                case Modules.LoginStatus.Success:
                    this.Hide();
                    break;
                case Modules.LoginStatus.Fail:
                case Modules.LoginStatus.Error:
                    IsPrimaryButtonEnabled = true;
                    break;
                case Modules.LoginStatus.NeedCaptcha:
                case Modules.LoginStatus.NeedValidate:
                    // 新版网页登录已支持短信/密码/扫码和安全验证，统一转到内置网页完成
                    IsPrimaryButtonEnabled = true;
                    Utils.ShowMessageToast("账号需要安全验证，已切换到网页登录");
                    ShowWebLogin();
                    break;
                default:
                    break;
            }
            if (results.status != Modules.LoginStatus.Success)
            {
                Utils.ShowMessageToast(results.message);
            }
        }

        private void ContentDialog_SecondaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
        }

        private void txt_Password_GotFocus(object sender, RoutedEventArgs e)
        {
            hide.Visibility = Visibility.Visible;
        }

        private void txt_Password_LostFocus(object sender, RoutedEventArgs e)
        {
            hide.Visibility = Visibility.Collapsed;
        }

        private void Image_Tapped(object sender, TappedRoutedEventArgs e)
        {
            GetCaptcha();
        }

        private async void GetCaptcha()
        {
            try
            {
                var m = await WebClientClass.GetBuffer(new Uri("https://passport.bilibili.com/captcha?ts=" + ApiHelper.GetTimeSpan));
                var steam = m.AsStream();
                var img = new BitmapImage();
                await img.SetSourceAsync(steam.AsRandomAccessStream());
                img_Captcha.Source = img;
            }
            catch (Exception)
            {
                Utils.ShowMessageToast("无法加载验证码");
            }
        }

        private async void webView_NavigationStarting(WebView sender, WebViewNavigationStartingEventArgs args)
        {
            // 登录成功后会跳转到站内页面，此时直接尝试读取 WebView 的登录 Cookie
            if (args.Uri != null && args.Uri.Host.EndsWith("bilibili.com") && !args.Uri.AbsoluteUri.Contains("passport.bilibili.com/login"))
            {
                await TryFinishWebLoginAsync();
            }
        }

        private void webView_ScriptNotify(object sender, NotifyEventArgs e)
        {
        }

        private void BtnWebLogin_Click(object sender, RoutedEventArgs e)
        {
            ShowWebLogin();
        }

        private void ShowWebLogin()
        {
            Title = "网页登录";
            pwdLogin.Visibility = Visibility.Collapsed;
            qrLogin.Visibility = Visibility.Collapsed;
            webView.Visibility = Visibility.Visible;
            webView.Width = 440;
            webView.Height = 480;
            IsPrimaryButtonEnabled = false;
            try
            {
                webView.Source = new Uri("https://passport.bilibili.com/ajax/miniLogin/minilogin");
            }
            catch (Exception)
            {
                webView.NavigateToString("<html><body style='font-family:Microsoft YaHei;padding:24px'><h3>无法打开登录页面</h3><p>请检查网络连接后重试。</p></body></html>");
            }
            StopWebTimer();
            webTimer = new DispatcherTimer();
            webTimer.Interval = TimeSpan.FromSeconds(2);
            webTimer.Tick += WebTimer_Tick;
            webTimer.Start();
        }

        private async void WebTimer_Tick(object sender, object e)
        {
            await TryFinishWebLoginAsync();
        }

        private async Task TryFinishWebLoginAsync()
        {
            if (loginFinished || webPolling || webView.Visibility != Visibility.Visible)
            {
                return;
            }
            webPolling = true;
            try
            {
                var result = await WebAuth.TryLoginFromWebViewAsync(webView);
                if (result.success)
                {
                    loginFinished = true;
                    StopWebTimer();
                    Utils.ShowMessageToast("登录成功");
                    this.Hide();
                }
            }
            finally
            {
                webPolling = false;
            }
        }

        private async void WebView_NavigationCompleted(WebView sender, WebViewNavigationCompletedEventArgs args)
        {
            if (!args.IsSuccess && args.WebErrorStatus != Windows.Web.WebErrorStatus.Unknown)
            {
                Utils.ShowMessageToast("登录页面加载失败，请检查网络连接");
            }
            await TryFinishWebLoginAsync();
        }

        private async void btnQRLogin_Click(object sender, RoutedEventArgs e)
        {
            pwdLogin.Visibility = Visibility.Collapsed;
            webView.Visibility = Visibility.Collapsed;
            qrLogin.Visibility = Visibility.Visible;
            StopWebTimer();
            if (qrInfo == null || qrTimer == null)
            {
                await GetQRAuthInfo();
            }
        }

        private async Task GetQRAuthInfo()
        {
            try
            {
                StopQrTimer();
                imgQR.Source = null;
                if (txtQRStatus != null) txtQRStatus.Text = "正在获取二维码...";
                var result = await WebAuth.GenerateQrAsync();
                if (result.success)
                {
                    qrInfo = result;
                    ZXing.BarcodeWriter barcodeWriter = new ZXing.BarcodeWriter();
                    barcodeWriter.Format = ZXing.BarcodeFormat.QR_CODE;
                    barcodeWriter.Options = new ZXing.Common.EncodingOptions()
                    {
                        Margin = 1,
                        Height = 200,
                        Width = 200
                    };
                    imgQR.Source = barcodeWriter.Write(result.url);
                    if (txtQRStatus != null) txtQRStatus.Text = "请使用哔哩哔哩手机客户端扫描二维码";
                    qrTimer = new DispatcherTimer();
                    qrTimer.Interval = TimeSpan.FromSeconds(2.5);
                    qrTimer.Tick += QrTimer_Tick;
                    qrTimer.Start();
                }
                else
                {
                    if (txtQRStatus != null) txtQRStatus.Text = result.message;
                    Utils.ShowMessageToast(result.message);
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取和加载登录二维码失败", LogType.ERROR, ex);
                if (txtQRStatus != null) txtQRStatus.Text = "二维码加载失败，请点击刷新";
                Utils.ShowMessageToast("加载二维码失败");
            }
        }

        private async void QrTimer_Tick(object sender, object e)
        {
            if (qrPolling || loginFinished || qrInfo == null || string.IsNullOrEmpty(qrInfo.qrcode_key))
            {
                return;
            }
            qrPolling = true;
            try
            {
                var result = await WebAuth.PollQrAsync(qrInfo.qrcode_key);
                if (result.success)
                {
                    loginFinished = true;
                    StopQrTimer();
                    if (txtQRStatus != null) txtQRStatus.Text = "登录成功";
                    Utils.ShowMessageToast("登录成功");
                    this.Hide();
                    return;
                }
                if (txtQRStatus != null)
                {
                    txtQRStatus.Text = result.message;
                }
                if (result.code == 86038)
                {
                    StopQrTimer();
                }
            }
            finally
            {
                qrPolling = false;
            }
        }

        private void btnPasswordLogin_Click(object sender, RoutedEventArgs e)
        {
            pwdLogin.Visibility = Visibility.Visible;
            qrLogin.Visibility = Visibility.Collapsed;
            webView.Visibility = Visibility.Collapsed;
            StopWebTimer();
            Title = "登录";
            IsPrimaryButtonEnabled = true;
        }

        private async void btnRefreshQR_Click(object sender, RoutedEventArgs e)
        {
            if (qrPolling)
                return;
            await GetQRAuthInfo();
        }
    }
}
