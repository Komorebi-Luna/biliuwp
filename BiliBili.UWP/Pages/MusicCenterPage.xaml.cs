using System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

namespace BiliBili.UWP.Pages
{
    public sealed partial class MusicCenterPage : Page
    {
        private static readonly Uri Desktop = new Uri("https://music.bilibili.com/pc/music-center/");
        private WebView browser;
        private bool fit = true;
        private readonly DispatcherTimer timeout = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };

        public MusicCenterPage()
        {
            InitializeComponent();
            timeout.Tick += (s, e) => Failed();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            LoadDesktop();
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            ReleaseBrowser();
            base.OnNavigatedFrom(e);
        }

        private void ReleaseBrowser()
        {
            timeout.Stop();
            var previous = browser;
            browser = null;
            host.Children.Clear();
            if (previous == null) return;
            try { previous.Stop(); } catch (Exception) { }
        }

        private void Failed()
        {
            ReleaseBrowser();
            busy.Visibility = scale.Visibility = Visibility.Collapsed;
            fallback.Visibility = Visibility.Visible;
        }

        private void LoadDesktop()
        {
            ReleaseBrowser();
            fallback.Visibility = Visibility.Collapsed;
            busy.Visibility = Visibility.Visible;
            try
            {
                // Keep the legacy browser in its own process. This page needs no account bridge.
                var view = new WebView(WebViewExecutionMode.SeparateProcess);
                browser = view;
                view.SeparateProcessLost += (sender, args) => { if (browser == view) Failed(); };
                view.NavigationStarting += (sender, args) =>
                {
                    if (args.Uri != null && args.Uri.Scheme != "https") args.Cancel = true;
                };
                view.NavigationCompleted += (sender, args) =>
                {
                    if (browser != view) return;
                    timeout.Stop();
                    busy.Visibility = Visibility.Collapsed;
                    if (!args.IsSuccess) Failed();
                };
                view.NewWindowRequested += async (sender, args) =>
                {
                    args.Handled = true;
                    var target = args.Uri;
                    if (browser != view || target == null || !BiliLinks.IsSite(target.AbsoluteUri)) return;
                    try
                    {
                        if (!await MessageCenter.HandelUrl(target.AbsoluteUri) && browser == view)
                            view.Navigate(target);
                    }
                    catch (Exception) { if (browser == view) Failed(); }
                };
                host.Children.Add(view);
                LayoutDesktop();
                timeout.Start();
                view.Navigate(Desktop);
            }
            catch (Exception) { Failed(); }
        }

        private void LayoutDesktop()
        {
            var w = host.ActualWidth;
            var h = host.ActualHeight;
            if (browser == null || w < 1 || h < 1) return;
            bool narrow = w < 1200;
            scale.Visibility = narrow ? Visibility.Visible : Visibility.Collapsed;
            scale.Content = fit ? "原始大小" : "适应窗口";
            double ratio = narrow && fit ? w / 1200.0 : 1.0;
            browser.Width = w / ratio;
            browser.Height = h / ratio;
            browser.RenderTransform = new ScaleTransform { ScaleX = ratio, ScaleY = ratio };
        }

        private void Host_SizeChanged(object sender, SizeChangedEventArgs e) => LayoutDesktop();
        private void Scale_Click(object sender, RoutedEventArgs e) { fit = !fit; LayoutDesktop(); }
        private void Reload_Click(object sender, RoutedEventArgs e) => LoadDesktop();
        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (browser?.CanGoBack == true) browser.GoBack();
            else if (Frame.CanGoBack) Frame.GoBack();
        }
        private async void Browser_Click(object sender, RoutedEventArgs e)
        {
            try { await Windows.System.Launcher.LaunchUriAsync(Desktop); }
            catch (Exception) { Utils.ShowMessageToast("请检查系统默认浏览器设置"); }
        }
    }
}
