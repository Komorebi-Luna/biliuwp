using BiliBili.UWP.Helper;
using Newtonsoft.Json.Linq;
using System;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace BiliBili.UWP.Pages.FindMore
{
    /// <summary>
    /// 可用于自身或导航至 Frame 内部的空白页。
    /// </summary>
    public sealed partial class ArticleContentPage : Page
    {
        public ArticleContentPage()
        {
            this.InitializeComponent();
            this.NavigationCacheMode = NavigationCacheMode.Required;
        }
      
        public sealed class ArticlePart
        {
            public string Text { get; set; }
            public string Picture { get; set; }
            public double Size { get; set; }
            public Visibility ShowText => Picture == null ? Visibility.Visible : Visibility.Collapsed;
            public Visibility ShowImage => Picture != null ? Visibility.Visible : Visibility.Collapsed;
        }

        private Uri articleUri;
        private int request;
        private static readonly HttpClient articles = new HttpClient(new HttpClientHandler { UseCookies = false })
        {
            Timeout = TimeSpan.FromSeconds(10)
        };

        private static async Task<JArray> ReadArticle(Uri uri)
        {
            using (var message = new HttpRequestMessage(HttpMethod.Get, uri))
            {
                message.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131.0.0.0 Safari/537.36");
                message.Headers.Referrer = new Uri("https://www.bilibili.com/");
                using (var response = await articles.SendAsync(message).ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();
                    var html = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    return ClientData8.ArticleBlocks(html);
                }
            }
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            var current = ++request;
            var value = e.Parameter is object[] args ? args.FirstOrDefault() : e.Parameter;
            var id = Regex.Match(Convert.ToString(value) ?? "", @"(?:^(?:cv)?|read/(?:cv|app|mobile)/?)(\d+)", RegexOptions.IgnoreCase).Groups[1].Value;
            articleUri = string.IsNullOrEmpty(id) ? null : new Uri("https://www.bilibili.com/read/cv" + id);
            reader.ItemsSource = null;
            txt_Header.Text = "专栏";
            openOriginal.Visibility = Visibility.Collapsed;
            pr_Load.Visibility = Visibility.Visible;
            try
            {
                if (articleUri == null) throw new FormatException();
                var parts = await ReadArticle(articleUri);
                if (current != request) return;
                if (parts == null)
                    parts = await ReadArticle(new Uri(articleUri.AbsoluteUri + "/"));
                if (current != request) return;
                if (parts == null) throw new FormatException();
                reader.ItemsSource = parts.Select(p => new ArticlePart {
                    Text = (string)p["title"] ?? (string)p["text"],
                    Size = p["title"] != null ? 23 : 16,
                    Picture = (string)p["image"]
                }).ToList();
            }
            catch (Exception)
            {
                if (current == request)
                    txt_Header.Text = articleUri == null ? "专栏地址无效" : "无法读取正文，请在浏览器中查看";
            }
            finally
            {
                if (current == request)
                {
                    pr_Load.Visibility = Visibility.Collapsed;
                    openOriginal.Visibility = articleUri == null ? Visibility.Collapsed : Visibility.Visible;
                }
            }
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            request++;
            base.OnNavigatedFrom(e);
        }

        private async void OpenArticle_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (articleUri != null && await Windows.System.Launcher.LaunchUriAsync(articleUri)) return;
            }
            catch (Exception) { }
            Utils.ShowMessageToast("无法打开浏览器，可复制地址后查看");
        }

        private void btn_Back_Click(object sender, RoutedEventArgs e)
        {
            if (this.Frame.CanGoBack)
            {
                this.Frame.GoBack();
            }
        }

        private void btn_Share_Click(object sender, RoutedEventArgs e)
        {
            if (articleUri == null) return;
            var url = articleUri.AbsoluteUri;
            Windows.ApplicationModel.DataTransfer.DataPackage pack = new Windows.ApplicationModel.DataTransfer.DataPackage();
            pack.SetText(url);
            Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(pack); 
            Windows.ApplicationModel.DataTransfer.Clipboard.Flush();
            Utils.ShowMessageToast("已将地址复制到剪切板", 3000);

        }

    }
}
