using BiliBili.UWP.Helper;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Windows.UI.Text;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Controls.Primitives;
using Windows.UI.Xaml.Data;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;
using System.Collections.ObjectModel;
using System.ComponentModel;
using Newtonsoft.Json;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Windows.UI.Popups;
using System.Text;
using System.Text.RegularExpressions;


// “空白页”项模板在 http://go.microsoft.com/fwlink/?LinkId=234238 上有介绍

namespace BiliBili.UWP.Pages
{
    public enum PartOrderBy
    {
        danmaku,
        view,
        senddate,
        reply,
        favorite
    }
    public enum Parts
    {
        douga,
        bangumi,
        music,
        dance,
        game,
        technology,
        life,
        kichiku,
        fashion,
        ent,
        movie,
        tv,
        ad,
        cn
    }
    /// <summary>
    /// 可用于自身或导航至 Frame 内部的空白页。
    /// </summary>
    public sealed partial class PartsPage : Page
    {
        public PartsPage()
        {
            this.InitializeComponent();
            TestClass.d1 = this.Resources["HomeTemplate"] as DataTemplate;
            TestClass.d2 = this.Resources["ItemsTemplate"] as DataTemplate;
            this.NavigationCacheMode = NavigationCacheMode.Required;
        }
        int Part_Id = 1;
        private void btn_back_Click(object sender, RoutedEventArgs e)
        {
            if (this.Frame.CanGoBack)
            {
                this.Frame.GoBack();
            }
           
        }

        protected async override void OnNavigatedTo(NavigationEventArgs e)
        {
            if (e.NavigationMode != NavigationMode.New) return;
            pivot.ItemsSource = null;
            GetSetting();
            pr_Laod.Visibility = Visibility.Visible;
            try
            {
                var value = (e.Parameter as object[])?.FirstOrDefault();
                if (value is Parts part) await LoadPart(part);
                else if (value is RegionModel region) await LoadPart(region);
            }
            catch (Exception) { Utils.ShowMessageToast("分区暂时不可用，请刷新重试"); }
            finally { pr_Laod.Visibility = Visibility.Collapsed; }
        }

        private void GetSetting()
        {
            defu_Order = "senddate";

        }
        string defu_Order = "senddate";
        private async Task LoadPart(Parts parts)
        {
           
            com_bar.Visibility = Visibility.Collapsed;
            List<PartModel> l = new List<PartModel>();
            // defu_Order = "default";
            switch (parts)
            {
                case Parts.douga:
                    top_txt_Header.Text = "动画区";
                    Part_Id = 1;
                    #region
                    {
                        PartModel p0 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "首页",
                            isHome = true,
                            Banner = await GetBanner(Part_Id),
                            DTs = await GetTuiJianDT(Part_Id),
                            leftVisibility = Visibility.Visible,
                            rightVisibility = Visibility.Visible,
                            grid_c_left = new GridLength(1, GridUnitType.Star),
                            grid_c_right = new GridLength(1, GridUnitType.Star),
                            grid_c_center = new GridLength(0, GridUnitType.Auto)
                        };

                        if (p0.Banner.Count >= 2)
                        {
                            p0.homeBanner = p0.Banner[0];
                            p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                            p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

                        }

                        //this.fvRight.SelectedIndex = this.home_flipView.SelectedIndex + 1;

                        PartModel p1 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "综合",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 27,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(27),
                            VideoList = await GetVideos(27, defu_Order, 1, "")
                        };
                        if (p1.TagsList.Count != 0)
                        {
                            p1.SelectTag = p1.TagsList[0];
                        }
                        PartModel p2 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "MAD·AMV",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 24,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(24),
                            VideoList = await GetVideos(24, defu_Order, 1, "")
                        };
                        if (p2.TagsList.Count != 0)
                        {
                            p2.SelectTag = p2.TagsList[0];
                        }
                        PartModel p3 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "MMD·3D",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 25,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(25),
                            VideoList = await GetVideos(25, defu_Order, 1, "")
                        };
                        if (p3.TagsList.Count != 0)
                        {
                            p3.SelectTag = p3.TagsList[0];
                        }
                        PartModel p4 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "短片·手书·配音",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 47,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(47),
                            VideoList = await GetVideos(47, defu_Order, 1, "")
                        };
                        if (p4.TagsList.Count != 0)
                        {
                            p4.SelectTag = p4.TagsList[0];
                        }
                        l.Add(p0);
                        l.Add(p1);
                        l.Add(p2);
                        l.Add(p3);
                        l.Add(p4);
                    }
                    #endregion
                    break;
                case Parts.bangumi:
                    top_txt_Header.Text = "番剧区";
                    Part_Id = 13;
                    #region
                    {
                        PartModel p0 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "首页",
                            isHome = true,
                            Banner = await GetBanner(Part_Id),
                            DTs = await GetTuiJianDT(Part_Id),
                            leftVisibility = Visibility.Visible,
                            rightVisibility = Visibility.Visible,
                            grid_c_left = new GridLength(1, GridUnitType.Star),
                            grid_c_right = new GridLength(1, GridUnitType.Star),
                            grid_c_center = new GridLength(0, GridUnitType.Auto)
                        };

                        if (p0.Banner.Count >= 2)
                        {
                            p0.homeBanner = p0.Banner[0];
                            p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                            p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

                        }
                        PartModel p1 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "连载动画",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 33,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(33),
                            VideoList = await GetVideos(33, defu_Order, 1, "")
                        };

                        if (p1.TagsList.Count != 0)
                        {
                            p1.SelectTag = p1.TagsList[0];
                        }
                        PartModel p2 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "完结动画",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 32,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(32),
                            VideoList = await GetVideos(32, defu_Order, 1, "")
                        };
                        if (p2.TagsList.Count != 0)
                        {
                            p2.SelectTag = p2.TagsList[0];
                        }
                        
                        PartModel p4 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "资讯",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 51,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(51),
                            VideoList = await GetVideos(51, defu_Order, 1, "")
                        };
                        if (p4.TagsList.Count != 0)
                        {
                            p4.SelectTag = p4.TagsList[0];
                        }
                        PartModel p5 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "官方延伸",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 152,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(152),
                            VideoList = await GetVideos(152, defu_Order, 1, "")
                        };
                        if (p5.TagsList.Count != 0)
                        {
                            p5.SelectTag = p5.TagsList[0];
                        }
                        l.Add(p0);
                        l.Add(p1);
                        l.Add(p2);
                      
                        l.Add(p4);
                        l.Add(p5);
                    }
                    #endregion
                    break;
                case Parts.music:
                    top_txt_Header.Text = "音乐区";
                    Part_Id = 3;
                    #region
                    {
                        PartModel p0 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "首页",
                            isHome = true,
                            Banner = await GetBanner(Part_Id),
                            DTs = await GetTuiJianDT(Part_Id),
                            leftVisibility = Visibility.Visible,
                            rightVisibility = Visibility.Visible,
                            grid_c_left = new GridLength(1, GridUnitType.Star),
                            grid_c_right = new GridLength(1, GridUnitType.Star),
                            grid_c_center = new GridLength(0, GridUnitType.Auto)
                        };

                        if (p0.Banner.Count >= 2)
                        {
                            p0.homeBanner = p0.Banner[0];
                            p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                            p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

                        }

                        PartModel p1 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "原创音乐",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 28,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(28),
                            VideoList = await GetVideos(28, defu_Order, 1, "")
                        };

                        if (p1.TagsList.Count != 0)
                        {
                            p1.SelectTag = p1.TagsList[0];
                        }
                        PartModel p2 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "翻唱",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 31,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(31),
                            VideoList = await GetVideos(31, defu_Order, 1, "")
                        };
                        if (p2.TagsList.Count != 0)
                        {
                            p2.SelectTag = p2.TagsList[0];
                        }
                        PartModel p3 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "VOCALOID·UTAU",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 30,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(30),
                            VideoList = await GetVideos(30, defu_Order, 1, "")
                        };
                        if (p3.TagsList.Count != 0)
                        {
                            p3.SelectTag = p3.TagsList[0];
                        }
                        PartModel p4 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "演奏",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 59,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(59),
                            VideoList = await GetVideos(59, defu_Order, 1, "")
                        };
                        if (p4.TagsList.Count != 0)
                        {
                            p4.SelectTag = p4.TagsList[0];
                        }
                        PartModel p5 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "三次元音乐",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 29,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(29),
                            VideoList = await GetVideos(29, defu_Order, 1, "")
                        };
                        if (p5.TagsList.Count != 0)
                        {
                            p5.SelectTag = p5.TagsList[0];
                        }
                        PartModel p6 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "OP/ED/OST",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 54,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(54),
                            VideoList = await GetVideos(54, defu_Order, 1, "")
                        };
                        if (p6.TagsList.Count != 0)
                        {
                            p6.SelectTag = p6.TagsList[0];
                        }
                        PartModel p7 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "音乐选集",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 130,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(130),
                            VideoList = await GetVideos(130, defu_Order, 1, "")
                        };
                        if (p7.TagsList.Count != 0)
                        {
                            p7.SelectTag = p7.TagsList[0];
                        }
                        l.Add(p0);
                        l.Add(p1);
                        l.Add(p2);
                        l.Add(p3);
                        l.Add(p4);
                        l.Add(p5);
                        l.Add(p6);
                        l.Add(p7);
                    }
                    #endregion
                    break;
                case Parts.dance:
                    top_txt_Header.Text = "舞蹈区";
                    Part_Id = 129;
                    #region
                    {
                        PartModel p0 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "首页",
                            isHome = true,
                            Banner = await GetBanner(Part_Id),
                            DTs = await GetTuiJianDT(Part_Id),
                            leftVisibility = Visibility.Visible,
                            rightVisibility = Visibility.Visible,
                            grid_c_left = new GridLength(1, GridUnitType.Star),
                            grid_c_right = new GridLength(1, GridUnitType.Star),
                            grid_c_center = new GridLength(0, GridUnitType.Auto)
                        };
                        if (p0.Banner.Count >= 2)
                        {
                            p0.homeBanner = p0.Banner[0];
                            p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                            p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

                        }
                        PartModel p1 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "宅舞",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 20,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(20),
                            VideoList = await GetVideos(20, defu_Order, 1, "")
                        };

                        if (p1.TagsList.Count != 0)
                        {
                            p1.SelectTag = p1.TagsList[0];
                        }
                        PartModel p2 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "三次元舞蹈",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 154,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(154),
                            VideoList = await GetVideos(154, defu_Order, 1, "")
                        };
                        if (p2.TagsList.Count != 0)
                        {
                            p2.SelectTag = p2.TagsList[0];
                        }
                        PartModel p3 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "舞蹈教程",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 156,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(156),
                            VideoList = await GetVideos(156, defu_Order, 1, "")
                        };
                        if (p3.TagsList.Count != 0)
                        {
                            p3.SelectTag = p3.TagsList[0];
                        }
                        l.Add(p0);
                        l.Add(p1);
                        l.Add(p2);
                        l.Add(p3);
                    }
                    #endregion
                    break;
                case Parts.game:
                    top_txt_Header.Text = "游戏区";
                    Part_Id = 4;
                    #region
                    {
                        PartModel p0 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "首页",
                            isHome = true,
                            Banner = await GetBanner(Part_Id),
                            DTs = await GetTuiJianDT(Part_Id),
                            leftVisibility = Visibility.Visible,
                            rightVisibility = Visibility.Visible,
                            grid_c_left = new GridLength(1, GridUnitType.Star),
                            grid_c_right = new GridLength(1, GridUnitType.Star),
                            grid_c_center = new GridLength(0, GridUnitType.Auto)
                        };
                        if (p0.Banner.Count >= 2)
                        {
                            p0.homeBanner = p0.Banner[0];
                            p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                            p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

                        }
                        PartModel p1 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "单机联机",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 17,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(17),
                            VideoList = await GetVideos(17, defu_Order, 1, "")
                        };

                        if (p1.TagsList.Count != 0)
                        {
                            p1.SelectTag = p1.TagsList[0];
                        }
                        PartModel p2 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "网游·电竞",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 65,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(65),
                            VideoList = await GetVideos(65, defu_Order, 1, "")
                        };
                        if (p2.TagsList.Count != 0)
                        {
                            p2.SelectTag = p2.TagsList[0];
                        }
                        PartModel p3 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "音游",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 136,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(136),
                            VideoList = await GetVideos(136, defu_Order, 1, "")
                        };
                        if (p3.TagsList.Count != 0)
                        {
                            p3.SelectTag = p3.TagsList[0];
                        }
                        PartModel p4 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "Mugen",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 19,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(19),
                            VideoList = await GetVideos(19, defu_Order, 1, "")
                        };
                        if (p4.TagsList.Count != 0)
                        {
                            p4.SelectTag = p4.TagsList[0];
                        }
                        PartModel p5 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "GMV",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 121,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(121),
                            VideoList = await GetVideos(121, defu_Order, 1, "")
                        };
                        l.Add(p0);
                        l.Add(p1);
                        l.Add(p2);
                        l.Add(p3);
                        l.Add(p4);
                        l.Add(p5);
                    }
                    #endregion
                    break;
                case Parts.technology:
                    top_txt_Header.Text = "科技区";
                    Part_Id = 36;
                    #region
                    {
                        PartModel p0 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "首页",
                            isHome = true,
                            Banner = await GetBanner(Part_Id),
                            DTs = await GetTuiJianDT(Part_Id),
                            leftVisibility = Visibility.Visible,
                            rightVisibility = Visibility.Visible,
                            grid_c_left = new GridLength(1, GridUnitType.Star),
                            grid_c_right = new GridLength(1, GridUnitType.Star),
                            grid_c_center = new GridLength(0, GridUnitType.Auto)
                        };
                        if (p0.Banner.Count >= 2)
                        {
                            p0.homeBanner = p0.Banner[0];
                            p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                            p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

                        }
                        PartModel p1 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "纪录片",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 37,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(37),
                            VideoList = await GetVideos(37, defu_Order, 1, "")
                        };

                        if (p1.TagsList.Count != 0)
                        {
                            p1.SelectTag = p1.TagsList[0];
                        }
                        PartModel p2 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "趣味科普人文",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 124,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(124),
                            VideoList = await GetVideos(124, defu_Order, 1, "")
                        };
                        if (p2.TagsList.Count != 0)
                        {
                            p2.SelectTag = p2.TagsList[0];
                        }
                        PartModel p3 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "野生技术协会",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 122,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(122),
                            VideoList = await GetVideos(122, defu_Order, 1, "")
                        };
                        if (p3.TagsList.Count != 0)
                        {
                            p3.SelectTag = p3.TagsList[0];
                        }
                        PartModel p4 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "演讲•公开课",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 39,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(39),
                            VideoList = await GetVideos(39, defu_Order, 1, "")
                        };
                        if (p4.TagsList.Count != 0)
                        {
                            p4.SelectTag = p4.TagsList[0];
                        }
                        PartModel p5 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "星海",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 96,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(96),
                            VideoList = await GetVideos(96, defu_Order, 1, "")
                        };
                        if (p5.TagsList.Count != 0)
                        {
                            p5.SelectTag = p5.TagsList[0];
                        }
                        PartModel p6 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "数码",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 95,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(95),
                            VideoList = await GetVideos(95, defu_Order, 1, "")
                        };
                        if (p6.TagsList.Count != 0)
                        {
                            p6.SelectTag = p6.TagsList[0];
                        }
                        PartModel p7 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "机械",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 98,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(98),
                            VideoList = await GetVideos(98, defu_Order, 1, "")
                        };
                        if (p7.TagsList.Count != 0)
                        {
                            p7.SelectTag = p7.TagsList[0];
                        }
                        l.Add(p0);
                        l.Add(p1);
                        l.Add(p2);
                        l.Add(p3);
                        l.Add(p4);
                        l.Add(p5);
                        l.Add(p6);
                        l.Add(p7);
                    }
                    #endregion
                    break;
                case Parts.life:
                    top_txt_Header.Text = "生活区";
                    Part_Id = 160;
                    #region
                    {
                        PartModel p0 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "首页",
                            isHome = true,
                            Banner = await GetBanner(Part_Id),
                            DTs = await GetTuiJianDT(Part_Id),
                            leftVisibility = Visibility.Visible,
                            rightVisibility = Visibility.Visible,
                            grid_c_left = new GridLength(1, GridUnitType.Star),
                            grid_c_right = new GridLength(1, GridUnitType.Star),
                            grid_c_center = new GridLength(0, GridUnitType.Auto)
                        };
                        if (p0.Banner.Count >= 2)
                        {
                            p0.homeBanner = p0.Banner[0];
                            p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                            p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

                        }
                        PartModel p1 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "搞笑",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 138,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(138),
                            VideoList = await GetVideos(138, defu_Order, 1, "")
                        };

                        if (p1.TagsList.Count != 0)
                        {
                            p1.SelectTag = p1.TagsList[0];
                        }
                        PartModel p2 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "日常",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 21,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(21),
                            VideoList = await GetVideos(21, defu_Order, 1, "")
                        };
                        if (p2.TagsList.Count != 0)
                        {
                            p2.SelectTag = p2.TagsList[0];
                        }
                        PartModel p3 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "美食圈",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 76,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(76),
                            VideoList = await GetVideos(76, defu_Order, 1, "")
                        };
                        if (p3.TagsList.Count != 0)
                        {
                            p3.SelectTag = p3.TagsList[0];
                        }
                        PartModel p4 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "动物圈",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 75,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(75),
                            VideoList = await GetVideos(75, defu_Order, 1, "")
                        };
                        if (p4.TagsList.Count != 0)
                        {
                            p4.SelectTag = p4.TagsList[0];
                        }
                        PartModel p5 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "手工",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 161,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(161),
                            VideoList = await GetVideos(161, defu_Order, 1, "")
                        };
                        if (p5.TagsList.Count != 0)
                        {
                            p5.SelectTag = p5.TagsList[0];
                        }
                        PartModel p6 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "绘画",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 162,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(162),
                            VideoList = await GetVideos(162, defu_Order, 1, "")
                        };
                        if (p6.TagsList.Count != 0)
                        {
                            p6.SelectTag = p6.TagsList[0];
                        }
                        PartModel p7 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "运动",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 163,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(163),
                            VideoList = await GetVideos(163, defu_Order, 1, "")
                        };
                        if (p7.TagsList.Count != 0)
                        {
                            p7.SelectTag = p7.TagsList[0];
                        }
                        l.Add(p0);
                        l.Add(p1);
                        l.Add(p2);
                        l.Add(p3);
                        l.Add(p4);
                        l.Add(p5);
                        l.Add(p6);
                        l.Add(p7);
                    }
                    #endregion
                    break;
                case Parts.kichiku:
                    top_txt_Header.Text = "鬼畜区";
                    Part_Id = 119;
                    #region
                    {
                        PartModel p0 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "首页",
                            isHome = true,
                            Banner = await GetBanner(Part_Id),
                            DTs = await GetTuiJianDT(Part_Id),
                            leftVisibility = Visibility.Visible,
                            rightVisibility = Visibility.Visible,
                            grid_c_left = new GridLength(1, GridUnitType.Star),
                            grid_c_right = new GridLength(1, GridUnitType.Star),
                            grid_c_center = new GridLength(0, GridUnitType.Auto)
                        };
                        if (p0.Banner.Count >= 2)
                        {
                            p0.homeBanner = p0.Banner[0];
                            p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                            p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

                        }
                        PartModel p1 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "鬼畜调教",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 22,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(22),
                            VideoList = await GetVideos(22, defu_Order, 1, "")
                        };

                        if (p1.TagsList.Count != 0)
                        {
                            p1.SelectTag = p1.TagsList[0];
                        }
                        PartModel p2 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "音MAD",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 26,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(26),
                            VideoList = await GetVideos(26, defu_Order, 1, "")
                        };
                        if (p2.TagsList.Count != 0)
                        {
                            p2.SelectTag = p2.TagsList[0];
                        }
                        PartModel p3 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "人力VOCALOID",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 126,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(126),
                            VideoList = await GetVideos(126, defu_Order, 1, "")
                        };
                        if (p3.TagsList.Count != 0)
                        {
                            p3.SelectTag = p3.TagsList[0];
                        }
                        PartModel p4 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "教程演示",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 127,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(127),
                            VideoList = await GetVideos(127, defu_Order, 1, "")
                        };
                        if (p4.TagsList.Count != 0)
                        {
                            p4.SelectTag = p4.TagsList[0];
                        }
                        l.Add(p0);
                        l.Add(p1);
                        l.Add(p2);
                        l.Add(p3);
                        l.Add(p4);
                    }
                    #endregion
                    break;
                case Parts.fashion:
                    top_txt_Header.Text = "时尚区";
                    Part_Id = 155;
                    #region
                    {
                        PartModel p0 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "首页",
                            isHome = true,
                            Banner = await GetBanner(Part_Id),
                            DTs = await GetTuiJianDT(Part_Id),
                            leftVisibility = Visibility.Visible,
                            rightVisibility = Visibility.Visible,
                            grid_c_left = new GridLength(1, GridUnitType.Star),
                            grid_c_right = new GridLength(1, GridUnitType.Star),
                            grid_c_center = new GridLength(0, GridUnitType.Auto)
                        };
                        if (p0.Banner.Count >= 2)
                        {
                            p0.homeBanner = p0.Banner[0];
                            p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                            p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

                        }
                        PartModel p1 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "美妆",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 157,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(157),
                            VideoList = await GetVideos(157, defu_Order, 1, "")
                        };

                        if (p1.TagsList.Count != 0)
                        {
                            p1.SelectTag = p1.TagsList[0];
                        }
                        PartModel p2 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "服饰",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 158,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(158),
                            VideoList = await GetVideos(158, defu_Order, 1, "")
                        };
                        if (p2.TagsList.Count != 0)
                        {
                            p2.SelectTag = p2.TagsList[0];
                        }
                        PartModel p3 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "健身",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 164,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(164),
                            VideoList = await GetVideos(164, defu_Order, 1, "")
                        };
                        if (p3.TagsList.Count != 0)
                        {
                            p3.SelectTag = p3.TagsList[0];
                        }
                        PartModel p4 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "资讯",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 159,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(159),
                            VideoList = await GetVideos(159, defu_Order, 1, "")
                        };
                        if (p4.TagsList.Count != 0)
                        {
                            p4.SelectTag = p4.TagsList[0];
                        }
                        l.Add(p0);
                        l.Add(p1);
                        l.Add(p2);
                        l.Add(p3);
                        l.Add(p4);
                    }
                    #endregion
                    break;
                case Parts.ent:
                    top_txt_Header.Text = "娱乐区";
                    Part_Id = 5;
                    #region
                    {
                        PartModel p0 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "首页",
                            isHome = true,
                            Banner = await GetBanner(Part_Id),
                            DTs = await GetTuiJianDT(Part_Id),
                            leftVisibility = Visibility.Visible,
                            rightVisibility = Visibility.Visible,
                            grid_c_left = new GridLength(1, GridUnitType.Star),
                            grid_c_right = new GridLength(1, GridUnitType.Star),
                            grid_c_center = new GridLength(0, GridUnitType.Auto)
                        };
                        if (p0.Banner.Count >= 2)
                        {
                            p0.homeBanner = p0.Banner[0];
                            p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                            p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

                        }
                        PartModel p1 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "综艺",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 71,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(71),
                            VideoList = await GetVideos(71, defu_Order, 1, "")
                        };

                        if (p1.TagsList.Count != 0)
                        {
                            p1.SelectTag = p1.TagsList[0];
                        }
                        PartModel p2 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "明星",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 137,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(137),
                            VideoList = await GetVideos(137, defu_Order, 1, "")
                        };
                        if (p2.TagsList.Count != 0)
                        {
                            p2.SelectTag = p2.TagsList[0];
                        }
                        PartModel p3 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "Korea相关",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 131,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(131),
                            VideoList = await GetVideos(131, defu_Order, 1, "")
                        };
                        if (p3.TagsList.Count != 0)
                        {
                            p3.SelectTag = p3.TagsList[0];
                        }
                        l.Add(p0);
                        l.Add(p1);
                        l.Add(p2);
                        l.Add(p3);
                    }
                    #endregion
                    break;
                case Parts.movie:
                    top_txt_Header.Text = "电影区";
                    Part_Id = 23;
                    #region
                    {

                        PartModel p0 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "首页",
                            isHome = true,
                            Banner = await GetBanner(Part_Id),
                            DTs = await GetTuiJianDT(Part_Id),
                            leftVisibility = Visibility.Visible,
                            rightVisibility = Visibility.Visible,
                            grid_c_left = new GridLength(1, GridUnitType.Star),
                            grid_c_right = new GridLength(1, GridUnitType.Star),
                            grid_c_center = new GridLength(0, GridUnitType.Auto)
                        };
                        if (p0.Banner.Count >= 2)
                        {
                            try
                            {
                                p0.homeBanner = p0.Banner[0];
                                p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                                p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

                            }
                            catch (Exception)
                            {
                            }
                          

                        }
                        PartModel p1 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "电影相关",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 82,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(82),
                            VideoList = await GetVideos(82, defu_Order, 1, "")
                        };

                        if (p1.TagsList.Count != 0)
                        {
                            p1.SelectTag = p1.TagsList[0];
                        }
                        PartModel p2 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "短片",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 85,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(85),
                            VideoList = await GetVideos(85, defu_Order, 1, "")
                        };
                        if (p2.TagsList.Count != 0)
                        {
                            p2.SelectTag = p2.TagsList[0];
                        }
                        PartModel p3 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "欧美电影",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 145,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(145),
                            VideoList = await GetVideos(145, defu_Order, 1, "")
                        };
                        if (p3.TagsList.Count != 0)
                        {
                            p3.SelectTag = p3.TagsList[0];
                        }
                        PartModel p4 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "日本电影",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 146,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(146),
                            VideoList = await GetVideos(146, defu_Order, 1, "")
                        };
                        if (p4.TagsList.Count != 0)
                        {
                            p4.SelectTag = p4.TagsList[0];
                        }
                        PartModel p5 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "国产电影",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 147,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(147),
                            VideoList = await GetVideos(147, defu_Order, 1, "")
                        };
                        if (p5.TagsList.Count != 0)
                        {
                            p5.SelectTag = p5.TagsList[0];
                        }
                        PartModel p6 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "其他国家",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 83,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(83),
                            VideoList = await GetVideos(83, defu_Order, 1, "")
                        };
                        if (p6.TagsList.Count != 0)
                        {
                            p6.SelectTag = p6.TagsList[0];
                        }
                        l.Add(p0);
                        l.Add(p1);
                        l.Add(p2);
                        l.Add(p3);
                        l.Add(p4);
                        l.Add(p5);
                        l.Add(p6);
                    }
                    #endregion
                    break;
                case Parts.tv:
                    top_txt_Header.Text = "电视剧区";
                    Part_Id = 11;
                    #region
                    {

                        PartModel p0 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "首页",
                            isHome = true,
                            Banner = await GetBanner(Part_Id),
                            DTs = await GetTuiJianDT(Part_Id),
                            leftVisibility = Visibility.Visible,
                            rightVisibility = Visibility.Visible,
                            grid_c_left = new GridLength(1, GridUnitType.Star),
                            grid_c_right = new GridLength(1, GridUnitType.Star),
                            grid_c_center = new GridLength(0, GridUnitType.Auto)
                        };
                        if (p0.Banner.Count >= 2)
                        {
                            p0.homeBanner = p0.Banner[0];
                            p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                            p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

                        }
                        PartModel p1 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "连载剧集",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 15,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(15),
                            VideoList = await GetVideos(15, defu_Order, 1, "")
                        };

                        if (p1.TagsList.Count != 0)
                        {
                            p1.SelectTag = p1.TagsList[0];
                        }
                        PartModel p2 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "完结剧集",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 34,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(34),
                            VideoList = await GetVideos(34, defu_Order, 1, "")
                        };
                        if (p2.TagsList.Count != 0)
                        {
                            p2.SelectTag = p2.TagsList[0];
                        }
                        PartModel p3 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "特摄·布袋",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 86,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(86),
                            VideoList = await GetVideos(86, defu_Order, 1, "")
                        };
                        if (p3.TagsList.Count != 0)
                        {
                            p3.SelectTag = p3.TagsList[0];
                        }
                        PartModel p4 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "电视剧相关",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 128,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(128),
                            VideoList = await GetVideos(128, defu_Order, 1, "")
                        };
                        if (p4.TagsList.Count != 0)
                        {
                            p4.SelectTag = p4.TagsList[0];
                        }
                        l.Add(p0);
                        l.Add(p1);
                        l.Add(p2);
                        l.Add(p3);
                        l.Add(p4);
                    }
                    #endregion
                    break;
                case Parts.ad:
                    top_txt_Header.Text = "广告区";
                    Part_Id = 165;
                    #region
                    {

                        PartModel p0 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "首页",
                            isHome = true,
                            Banner = await GetBanner(Part_Id),
                            DTs = await GetTuiJianDT(Part_Id),
                            leftVisibility = Visibility.Visible,
                            rightVisibility = Visibility.Visible,
                            grid_c_left = new GridLength(1, GridUnitType.Star),
                            grid_c_right = new GridLength(1, GridUnitType.Star),
                            grid_c_center = new GridLength(0, GridUnitType.Auto)
                        };
                        if (p0.Banner.Count >= 2)
                        {
                            p0.homeBanner = p0.Banner[0];
                            p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                            p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

                        }
                        PartModel p1 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "广告",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 165,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(165),
                            VideoList = await GetVideos(165, defu_Order, 1, "")
                        };

                        if (p1.TagsList.Count != 0)
                        {
                            p1.SelectTag = p1.TagsList[0];
                        }
                      
                        l.Add(p0);
                        l.Add(p1);
                    }
                    #endregion
                    break;
                case Parts.cn:
                    top_txt_Header.Text = "国创区";
                    Part_Id = 167;
                    #region
                    {
                        PartModel p0 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "首页",
                            isHome = true,
                            Banner = await GetBanner(Part_Id),
                            DTs = await GetTuiJianDT(Part_Id),
                            leftVisibility = Visibility.Visible,
                            rightVisibility = Visibility.Visible,
                            grid_c_left = new GridLength(1, GridUnitType.Star),
                            grid_c_right = new GridLength(1, GridUnitType.Star),
                            grid_c_center = new GridLength(0, GridUnitType.Auto)
                        };

                        if (p0.Banner.Count >= 2)
                        {
                            p0.homeBanner = p0.Banner[0];
                            p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                            p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

                        }
                        PartModel p1 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "国产动画",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 153,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(153),
                            VideoList = await GetVideos(153, defu_Order, 1, "")
                        };

                        if (p1.TagsList.Count != 0)
                        {
                            p1.SelectTag = p1.TagsList[0];
                        }
                        PartModel p2 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "国产原创相关",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 168,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(168),
                            VideoList = await GetVideos(168, defu_Order, 1, "")
                        };
                        if (p2.TagsList.Count != 0)
                        {
                            p2.SelectTag = p2.TagsList[0];
                        }
                        PartModel p3 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "国产动画",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 153,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(153),
                            VideoList = await GetVideos(153, defu_Order, 1, "")
                        };
                        if (p3.TagsList.Count != 0)
                        {
                            p3.SelectTag = p3.TagsList[0];
                        }
                        PartModel p4 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "布袋戏",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 169,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(169),
                            VideoList = await GetVideos(169, defu_Order, 1, "")
                        };
                        if (p4.TagsList.Count != 0)
                        {
                            p4.SelectTag = p4.TagsList[0];
                        }
                        PartModel p5 = new PartModel()
                        {
                            fontWeight = FontWeights.Normal,
                            HanderText = "资讯",
                            isHome = false,
                            orderBy = PartOrderBy.senddate,
                            PartId = 170,
                            PageNum = 1,
                            ShowTags = Visibility.Collapsed,
                            TagsList = await GetTags(170),
                            VideoList = await GetVideos(170, defu_Order, 1, "")
                        };
                        if (p5.TagsList.Count != 0)
                        {
                            p5.SelectTag = p5.TagsList[0];
                        }
                        l.Add(p0);
                        l.Add(p1);
                        l.Add(p2);
                        l.Add(p3);
                        l.Add(p4);
                        l.Add(p5);
                    }
                    #endregion
                    break;
                default:
                    break;
            }

            pivot.ItemsSource = l;
            UpdateBannerState();
          
        }

        private async Task LoadPart(RegionModel parts)
        {

            com_bar.Visibility = Visibility.Collapsed;
            List<PartModel> l = new List<PartModel>();
            // defu_Order = "default";

            top_txt_Header.Text = parts.name;
            Part_Id = parts.tid;

            PartModel p0 = new PartModel()
            {
                fontWeight = FontWeights.Normal,
                HanderText = "首页",
                isHome = true,
                Banner = await GetBanner(Part_Id),
                DTs = await GetTuiJianDT(Part_Id),
                leftVisibility = Visibility.Visible,
                rightVisibility = Visibility.Visible,
                grid_c_left = new GridLength(1, GridUnitType.Star),
                grid_c_right = new GridLength(1, GridUnitType.Star),
                grid_c_center = new GridLength(0, GridUnitType.Auto)
            };

            if (p0.Banner.Count >= 2)
            {
                p0.homeBanner = p0.Banner[0];
                p0.leftBanner = p0.Banner[p0.Banner.Count - 1];
                p0.rightBanner = p0.Banner[p0.Banner.IndexOf(p0.homeBanner) + 1];

            }
            l.Add(p0);


            if (parts.children != null)
            foreach (var item in parts.children)
            {
                var all = new TagsModel { tag_name = "全部" };
                l.Add(new PartModel {
                    fontWeight = FontWeights.Normal, HanderText = item.name,
                    isHome = false, orderBy = PartOrderBy.senddate, PartId = item.tid,
                    PageNum = 0, ShowTags = Visibility.Collapsed, SelectTag = all,
                    TagsList = new ObservableCollection<TagsModel> { all },
                    VideoList = new ObservableCollection<DHModel>()
                });
            }
            pivot.ItemsSource = l;
            UpdateBannerState();

        }

        private async Task<ObservableCollection<TagsModel>> GetTags(int id)
        {
            ObservableCollection<TagsModel> list = new ObservableCollection<TagsModel>();
            try
            {
                var obj = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/tag/hots?rid=" + id + "&type=0", false);
                if ((int?)obj["code"] == 0 && obj["data"] is JArray groups)
                {
                    foreach (var group in groups.OfType<JObject>())
                    {
                        foreach (var t in (group["tags"] as JArray ?? new JArray()).OfType<JObject>())
                        {
                            var name = (string)t["tag_name"];
                            if (!string.IsNullOrEmpty(name) && !list.Any(x => x.tag_name == name))
                            {
                                list.Add(new TagsModel() { tag_name = name });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取分区标签失败", LogType.ERROR, ex);
            }
            list.Insert(0, new TagsModel() { tag_name = "全部" });
            return list;
        }

        private async Task<ObservableCollection<DHModel>> GetVideos(int id, string orderBy, int Num, string tag)
        {
            ObservableCollection<DHModel> list = new ObservableCollection<DHModel>();
            try
            {
                if (Num != 1)
                {
                    pr_Laod.Visibility = Visibility.Visible;
                }
                string order = "pubdate";
                switch (orderBy)
                {
                    case "view": order = "click"; break;
                    case "danmaku": order = "danmaku"; break;
                    case "favorite": order = "stow"; break;
                    case "senddate": order = "pubdate"; break;
                    default: order = "pubdate"; break;
                }
                var url = "https://api.bilibili.com/x/web-interface/newlist?rid=" + id + "&ps=50&pn=" + Num + "&order=" + order;
                var obj = await WebAuth.GetJsonAsync(url, false);
                if ((int?)obj["code"] != 0)
                {
                    // 部分排序参数不被支持时退回最新投稿
                    if (order != "pubdate")
                    {
                        obj = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/web-interface/newlist?rid=" + id + "&ps=50&pn=" + Num + "&order=pubdate", false);
                    }
                }
                if ((int?)obj["code"] == 0)
                {
                    foreach (var item in (obj["data"]?["archives"] as JArray ?? new JArray()).OfType<JObject>())
                    {
                        string pic = (string)item["pic"] ?? "";
                        if (!string.IsNullOrEmpty(pic) && !pic.Contains("@"))
                        {
                            pic += "@200w.jpg";
                        }
                        var owner = item["owner"] as JObject;
                        var stat = item["stat"] as JObject;
                        list.Add(new DHModel()
                        {
                            aid = ((string)item["aid"]) ?? "",
                            title = (string)item["title"] ?? "",
                            pic = ClientData7.ImageUrl(pic),
                            author = (string)owner?["name"] ?? "",
                            play = (((long?)stat?["view"] ?? 0)).ToString(),
                            video_review = (((long?)stat?["danmaku"] ?? 0)).ToString()
                        });
                    }
                }
                if (list.Count == 0 && Num == 1)
                {
                    // 子分区不支持 newlist 时退回分区排行榜
                    var rankObj = await WebAuth.GetJsonAsync("https://api.bilibili.com/x/web-interface/ranking/region?rid=" + id + "&day=3", false);
                    if ((int?)rankObj["code"] == 0 && rankObj["data"] is JArray arr)
                    {
                        foreach (var item in arr.OfType<JObject>())
                        {
                            string pic = (string)item["pic"] ?? "";
                            if (!string.IsNullOrEmpty(pic) && !pic.Contains("@"))
                            {
                                pic += "@200w.jpg";
                            }
                            list.Add(new DHModel()
                            {
                                aid = ((string)item["aid"]) ?? "",
                                title = (string)item["title"] ?? "",
                                pic = ClientData7.ImageUrl(pic),
                                author = (string)item["author"] ?? "",
                                play = ((long?)item["play"] ?? 0).ToString(),
                                video_review = ((long?)item["video_review"] ?? 0).ToString()
                            });
                        }
                    }
                }
                return list;
            }
            catch (Exception ex)
            {
                LogHelper.WriteLog("读取分区视频失败", LogType.ERROR, ex);
                return list;
            }
            finally
            {
                pr_Laod.Visibility = Visibility.Collapsed;
            }
        }

        private async Task<List<DHModel>> GetBanner(int Id)
        {
            return new List<DHModel>();
        }
        private async Task<List<DHModel>> GetTuiJianDT(int Id)
        {
            try
            {
                return (await GetVideos(Id, defu_Order, 1, "")).Where(x => !string.IsNullOrEmpty(x.aid)).GroupBy(x => x.aid).Select(g => g.First()).ToList();
            }
            catch (Exception)
            {
                return new List<DHModel>();
            }
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            int d = Convert.ToInt32(this.ActualWidth / 400);
            if (d > 3)
            {
                d = 3;
            }
            bor_Width.Width = this.ActualWidth / d - 22;
            if (this.ActualWidth <= 500)
            {
                ViewBox_num.Width = ActualWidth / 2 - 18;
                ViewBox2_num.Width = ActualWidth / 2 - 18;
                Grid.SetRow(com_bar, 2);
               
                com_bar.HorizontalAlignment = HorizontalAlignment.Stretch;
                com_bar.VerticalAlignment = VerticalAlignment.Bottom;

            }
            else
            {
                int i = Convert.ToInt32(ActualWidth / 200);
                ViewBox_num.Width = ActualWidth / i - 13;
                ViewBox2_num.Width = ActualWidth / i - 13;

                Grid.SetRow(com_bar, 0);
                Grid.SetRowSpan(com_bar, 2);
                com_bar.HorizontalAlignment = HorizontalAlignment.Right;
                com_bar.VerticalAlignment = VerticalAlignment.Top;
            }

           


            if (pivot.Items.Count == 0 || !(pivot.SelectedItem is PartModel))
            {
                return;
            }
            var m = (pivot.ItemsSource as List<PartModel>)[0];
            if (this.ActualWidth <= 640)
            {

                m.leftVisibility = Visibility.Collapsed;
                m.rightVisibility = Visibility.Collapsed;
                m.grid_c_left = new GridLength(0, GridUnitType.Auto);
                m.grid_c_right = new GridLength(0, GridUnitType.Auto);
                m.grid_c_center = new GridLength(1, GridUnitType.Star);
            }
            else
            {
                m.leftVisibility = Visibility.Visible;
                m.rightVisibility = Visibility.Visible;
                m.grid_c_left = new GridLength(1, GridUnitType.Star);
                m.grid_c_right = new GridLength(1, GridUnitType.Star);
                m.grid_c_center = new GridLength(0, GridUnitType.Auto);
            }


        }
        private void UpdateBannerState()
        {
            if (pivot.Items.Count == 0 || !(pivot.SelectedItem is PartModel))
            {
                return;
            }
            var m = (pivot.ItemsSource as List<PartModel>)[0];
            if (this.ActualWidth <= 640)
            {

                m.leftVisibility = Visibility.Collapsed;
                m.rightVisibility = Visibility.Collapsed;
                m.grid_c_left = new GridLength(0, GridUnitType.Auto);
                m.grid_c_right = new GridLength(0, GridUnitType.Auto);
                m.grid_c_center = new GridLength(1, GridUnitType.Star);
            }
            else
            {
                m.leftVisibility = Visibility.Visible;
                m.rightVisibility = Visibility.Visible;
                m.grid_c_left = new GridLength(1, GridUnitType.Star);
                m.grid_c_right = new GridLength(1, GridUnitType.Star);
                m.grid_c_center = new GridLength(0, GridUnitType.Auto);
            }

        }


        private async void LZ_List_ItemClick(object sender, ItemClickEventArgs e)
        {
            await MessageCenter.HandelUrl(((DHModel)e.ClickedItem).aid);
           // MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), ((DHModel)e.ClickedItem).aid);
        }
        bool isLoading = false;
        private async Task MoreAsync(PartModel m, bool reset = false)
        {
            if (m == null || m.Busy || (m.End && !reset)) return;
            m.Busy = true;
            try
            {
                if (reset) { m.PageNum = 0; m.End = false; m.Pending.Clear(); }
                if (m.Pending.Count == 0)
                {
                    int next = Math.Max(1, m.PageNum + 1);
                    var response = await GetVideos(m.isHome ? Part_Id : m.PartId,
                        m.isHome ? defu_Order : m.orderBy.ToString(), next, m.SelectTag?.tag_name ?? "");
                    if (response.Count == 0)
                    {
                        Utils.ShowMessageToast(next == 1 ? "分区暂无内容，请稍后重试" : "暂无更多内容，可稍后重试");
                        return;
                    }
                    if (reset) { if (m.isHome) m.DTs = new List<DHModel>(); else m.VideoList.Clear(); }
                    IEnumerable<DHModel> old = m.isHome ? (IEnumerable<DHModel>)m.DTs : m.VideoList;
                    var known = new HashSet<string>(old.Select(x => x.aid));
                    m.Pending.AddRange(response.Where(x => !string.IsNullOrEmpty(x.aid) && known.Add(x.aid)));
                    m.PageNum = next;
                    if (m.Pending.Count == 0)
                    {
                        m.End = true;
                        Utils.ShowMessageToast("已显示本分区当前返回的全部视频");
                        return;
                    }
                }
                var batch = m.Pending.Take(20).ToList();
                m.Pending.RemoveRange(0, batch.Count);
                if (m.isHome) m.DTs = m.DTs.Concat(batch).ToList();
                else foreach (var item in batch) m.VideoList.Add(item);
            }
            catch (Exception) { Utils.ShowMessageToast("读取分区失败，请重试"); }
            finally { m.Busy = false; }
        }

        private async void sv_LZ_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if (sender is ScrollViewer sv && !e.IsIntermediate && sv.ScrollableHeight > 0 && sv.VerticalOffset >= sv.ScrollableHeight - 1)
                await MoreAsync(sv.DataContext as PartModel);
        }

        private async void grid_tag_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!(sender is GridView grid) || !(grid.DataContext is PartModel m) || m.Busy ||
                !(grid.SelectedItem is TagsModel tag) || tag == m.SelectTag) return;
            m.SelectTag = tag;
            await MoreAsync(m, true);
        }

        private async Task OpenPartAsync(PartModel m)
        {
            if (m.PageNum > 0 || m.Busy) return;
            var tags = GetTags(m.PartId);
            await MoreAsync(m, true);
            var result = await tags;
            if (result.Count > 1) { m.SelectTag = result[0]; m.TagsList = result; }
        }

        private void pivot_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (pivot.Items.Count == 0 || !(pivot.SelectedItem is PartModel))
            {

                return;
            }
            if (pivot.SelectedIndex == 0)
            {
                com_bar.Visibility = Visibility.Collapsed;
            }
            else
            {
                com_bar.Visibility = Visibility.Visible;
                _ = OpenPartAsync((PartModel)pivot.SelectedItem);
            }
            btn_Type.IsChecked = false;
            
            foreach (ToggleMenuFlyoutItem item in menu.Items)
            {
                item.IsChecked = false;
            }
            switch ((pivot.SelectedItem as PartModel).orderBy)
            {
                case PartOrderBy.view:
                    btn_Play.IsChecked = true;
                    break;
                case PartOrderBy.danmaku:
                    btn_Danmaku.IsChecked = true;
                    break;
                case PartOrderBy.reply:
                    btn_Comment.IsChecked = true;
                    break;
                case PartOrderBy.favorite:
                    btn_Sc.IsChecked = true;
                    break;
                case PartOrderBy.senddate:
                    btn_New.IsChecked = true;
                    break;
                default:
                    break;
            }
            //(pivot.SelectedItem as PartModel).fontWeight = FontWeights.Bold;

        }

        private void btn_Type_Checked(object sender, RoutedEventArgs e)
        {
            (pivot.SelectedItem as PartModel).ShowTags = Visibility.Visible;
        }

        private void btn_Type_Unchecked(object sender, RoutedEventArgs e)
        {
            (pivot.SelectedItem as PartModel).ShowTags = Visibility.Collapsed;
        }

        private async void btn_Refresh_Click(object sender, RoutedEventArgs e)
        {
            await MoreAsync(pivot.SelectedItem as PartModel, true);
        }

        private void btn_New_Click(object sender, RoutedEventArgs e)
        {
            foreach (ToggleMenuFlyoutItem item in menu.Items)
            {
                item.IsChecked = false;
            }
            int se = Convert.ToInt32((sender as ToggleMenuFlyoutItem).Tag);
            switch (se)
            {
                case 0:
                    (pivot.SelectedItem as PartModel).orderBy = PartOrderBy.senddate;
                    break;
                case 1:
                    (pivot.SelectedItem as PartModel).orderBy = PartOrderBy.danmaku;
                    break;
                case 2:
                    (pivot.SelectedItem as PartModel).orderBy = PartOrderBy.view;
                    break;
                case 3:
                    (pivot.SelectedItem as PartModel).orderBy = PartOrderBy.reply;
                    break;
                case 4:
                    (pivot.SelectedItem as PartModel).orderBy = PartOrderBy.favorite;
                    break;
                default:
                    break;
            }
            switch ((pivot.SelectedItem as PartModel).orderBy)
            {
                case PartOrderBy.view:
                    btn_Play.IsChecked = true;
                    break;
                case PartOrderBy.danmaku:
                    btn_Danmaku.IsChecked = true;
                    break;
                case PartOrderBy.reply:
                    btn_Comment.IsChecked = true;
                    break;
                case PartOrderBy.favorite:
                    btn_Sc.IsChecked = true;
                    break;
                case PartOrderBy.senddate:
                    btn_New.IsChecked = true;
                    break;
                default:
                    break;
            }
            btn_Refresh_Click(this, e);
        }

        private void home_flipView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void btn_Banner_Ban_Click(object sender, RoutedEventArgs e)
        {
            var m = (DHModel)(sender as HyperlinkButton).DataContext;
            if (m.aid != "0")
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), m.aid);
                //this.Frame.Navigate(typeof(VideoInfoPage), m.aid);
                return;
            }
            string ban = Regex.Match(m.link, @"^http://bangumi.bilibili.com/anime/(.*?)$").Groups[1].Value;
            if (ban.Length != 0)
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(BanInfoPage), ban);
                //this.Frame.Navigate(typeof(BanInfoPage), ban);
                return;
            }
            string ban2 = Regex.Match(m.link, @"^http://www.bilibili.com/bangumi/i/(.*?)$").Groups[1].Value;
            if (ban2.Length != 0)
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(BanInfoPage), ban2);
                //this.Frame.Navigate(typeof(BanInfoPage), ban2);
                return;
            }
            string aid = Regex.Match(m.link, @"^http://www.bilibili.com/video/av(.*?)/$").Groups[1].Value;
            if (aid.Length != 0)
            {
                MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage),aid);
               // this.Frame.Navigate(typeof(VideoInfoPage), aid);
                return;
            }
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(WebPage), m.link);
            //this.Frame.Navigate(typeof(WebViewPage), m.link);
        }

        private async void PullToRefreshBox_RefreshInvoked(DependencyObject sender, object args)
        {
            await MoreAsync(pivot.SelectedItem as PartModel, true);
        }
        private async void btn_Refresh_DT_Click(object sender, RoutedEventArgs e)
        {
            await MoreAsync(pivot.SelectedItem as PartModel, true);
        }

        private void GridView_DT_ItemClick(object sender, ItemClickEventArgs e)
        {
            MessageCenter.SendNavigateTo(NavigateMode.Info, typeof(VideoViewPage), ((DHModel)e.ClickedItem).aid);
            //this.Frame.Navigate(typeof(VideoInfoPage), ((DHModel)e.ClickedItem).aid);
        }

        private async void btn_LoadMore_Click(object sender, RoutedEventArgs e)
        {
            var model = (sender as FrameworkElement)?.DataContext as PartModel;
            if (model?.End == true) { Utils.ShowMessageToast("暂无更多视频，可刷新分区"); return; }
            await MoreAsync(model);
        }
    }
    public static class TestClass
    {
        public static DataTemplate d1;
        public static DataTemplate d2;
    }
    public class MessageItemDataTemplateSelector2 : DataTemplateSelector
    {
        protected override DataTemplate SelectTemplateCore(object item, DependencyObject container)
        {
            var s = item as PartModel;
            if (s.isHome)
            {
                return TestClass.d1;
                //return App.Current.Resources["HomeTemplate"] as DataTemplate;
            }
            else
            {
                return TestClass.d2;
                //return App.Current.Resources["ItemsTemplate"] as DataTemplate;
            }

        }
    }

    public class PartModel : INotifyPropertyChanged
    {
        private FontWeight _fontWeight;
        public FontWeight fontWeight
        {
            get { return _fontWeight; }
            set { _fontWeight = value; RaisePropertyChanged("fontWeight"); }
        }
        public string HanderText { get; set; }
        private ObservableCollection<DHModel> _VideoList;
        public ObservableCollection<DHModel> VideoList
        {
            get { return _VideoList; }
            set { _VideoList = value; RaisePropertyChanged("VideoList"); }
        }
        private List<DHModel> _Banner;
        public List<DHModel> Banner
        {
            get { return _Banner; }
            set { _Banner = value;RaisePropertyChanged("Banner"); }
        }
        public bool Busy, End;
        public List<DHModel> Pending = new List<DHModel>();
        private List<DHModel> _DTs;
        public List<DHModel> DTs
        {
            get { return _DTs; }
            set
            {
                if (PageNum == 0 && value != null && value.Count > 0)
                {
                    PageNum = 1;
                    Pending.AddRange(value.Skip(20));
                    value = value.Take(20).ToList();
                }
                _DTs = value ?? new List<DHModel>();
                RaisePropertyChanged("DTs");
            }
        }
        private DHModel _homeBanner;
        public DHModel homeBanner
        {
            get { return _homeBanner; }
            set
            {
                _homeBanner = value;
                RaisePropertyChanged("homeBanner");
                if (Banner.Count == 0)
                {
                    return;
                }
                if (leftVisibility == Visibility.Collapsed || rightVisibility == Visibility.Collapsed)
                {
                    return;
                }
                try
                {
                    if (Banner.IndexOf(value) == 0)
                    {
                        leftBanner = Banner[Banner.Count - 1];
                        //this.fvLeft.SelectedIndex = this.fvLeft.Items.Count - 1;
                        //this.fvRight.SelectedIndex = 1;
                        rightBanner = Banner[1];
                    }
                    else if (Banner.IndexOf(value) == 1)
                    {
                        leftBanner = Banner[0];
                        rightBanner = Banner[Banner.Count - 1];
                        //this.fvLeft.SelectedIndex = 0;
                        // this.fvRight.SelectedIndex = this.fvRight.Items.Count - 1;
                    }
                    else if (Banner.IndexOf(value) == Banner.Count - 1)
                    {
                        leftBanner = Banner[Banner.Count - 2];
                        rightBanner = Banner[0];
                        //this.fvLeft.SelectedIndex = this.fvLeft.Items.Count - 2;
                        // this.fvRight.SelectedIndex = 0;
                    }
                    else if ((Banner.IndexOf(value) < (Banner.Count - 1)) && Banner.IndexOf(value) > -1)
                    {
                        leftBanner = Banner[Banner.IndexOf(value) - 1];//  this.home_flipView.SelectedIndex - 1;
                        rightBanner = Banner[Banner.IndexOf(value) + 1];
                        //this.fvLeft.SelectedIndex = this.home_flipView.SelectedIndex - 1;
                        //this.fvRight.SelectedIndex = this.home_flipView.SelectedIndex + 1;
                    }
                    else
                    {
                        return;
                    }
                }
                catch (Exception)
                {
                }
                

            }
        }
        private DHModel _leftBanner;
        public DHModel leftBanner
        {
            get { return _leftBanner; }
            set { _leftBanner = value; RaisePropertyChanged("leftBanner"); }
        }
        private DHModel _rightBanner;
        public DHModel rightBanner
        {
            get { return _rightBanner; }
            set { _rightBanner = value; RaisePropertyChanged("rightBanner"); }
        }

        private Visibility _leftVisibility;
        public Visibility leftVisibility
        {
            get { return _leftVisibility; }
            set { _leftVisibility = value; RaisePropertyChanged("leftVisibility"); }
        }

        private Visibility _rightVisibility;
        public Visibility rightVisibility
        {
            get { return _rightVisibility; }
            set { _rightVisibility = value; RaisePropertyChanged("rightVisibility"); }
        }
        private GridLength _grid_c_left;
        public GridLength grid_c_left
        {
            get { return _grid_c_left; }
            set { _grid_c_left = value; RaisePropertyChanged("grid_c_left"); }
        }
        private GridLength _grid_c_right;
        public GridLength grid_c_right
        {
            get { return _grid_c_right; }
            set { _grid_c_right = value; RaisePropertyChanged("grid_c_right"); }
        }
        private GridLength _grid_c_center;
        public GridLength grid_c_center
        {
            get { return _grid_c_center; }
            set { _grid_c_center = value; RaisePropertyChanged("grid_c_center"); }
        }


        private ObservableCollection<TagsModel> _TagsList;
        public ObservableCollection<TagsModel> TagsList
        {
            get { return _TagsList; }
            set { _TagsList = value; RaisePropertyChanged("TagsList"); }
        }
        public bool isHome { get; set; }
        public int PartId { get; set; }
        public int PageNum { get; set; }
        public PartOrderBy orderBy { get; set; }

        private TagsModel _SelectTag;
        public TagsModel SelectTag
        {
            get { return _SelectTag; }
            set { _SelectTag = value; RaisePropertyChanged("SelectTag"); }
        }

        private Visibility _ShowTags;
        public Visibility ShowTags
        {
            get { return _ShowTags; }
            set { _ShowTags = value; RaisePropertyChanged("ShowTags"); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        public void RaisePropertyChanged(string propertyName)
        {
            if (PropertyChanged != null)
            {
                PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
    public class TagsModel
    {
        public int code { get; set; }
        public object data { get; set; }
        public int rid { get; set; }
        public ObservableCollection<TagsModel> tags { get; set; }
        public int tag_id { get; set; }
        public string tag_name { get; set; }
        public int highlight { get; set; }
        public string message { get; set; }
    }
    public class DHModel
    {
        public object result { get; set; }
        public object list { get; set; }

        public object recommends { get; set; }
        public string aid { get; set; }
        public string title { get; set; }
        public string play { get; set; }
        public string video_review { get; set; }
        public string mid { get; set; }
        public string pic { get; set; }
        public string author { get; set; }

        public object banners { get; set; }
        public string img { get; set; }

        public object news { get; set; }
        public string link { get; set; }
    }

}
