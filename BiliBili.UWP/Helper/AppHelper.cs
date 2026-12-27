using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft;
using Newtonsoft.Json;
using Windows.Storage;
using Windows.UI.Xaml.Controls;

namespace BiliBili.UWP.Helper
{
    public class AppHelper
    {
        public async void GetDeveloperMessage()
        {
            try
            {
                var results = await WebClientClass.GetResultsUTF8Encode(new Uri("http://pic.iliili.cn/bilimessageV3.json?rnd=" + ApiHelper.GetTimeSpan_2));
                DeveloperMessageModel messageModel = JsonConvert.DeserializeObject<DeveloperMessageModel>(results);
                if (!messageModel.showAD)
                {
                    MessageCenter.SendHideAd();
                }
                if (Get_FirstShowMessage(messageModel.messageId) && messageModel.startdate < DateTime.Now && messageModel.enddate > DateTime.Now)
                {
                    var cd = new ContentDialog();
                    StackPanel stackPanel = new StackPanel();
                    //TextBlock title = new TextBlock() {
                    //    Text= messageModel.title,
                    //    TextWrapping= Windows.UI.Xaml.TextWrapping.Wrap,
                    //    IsTextSelectionEnabled = true
                    //};
                    //stackPanel.Children.Add(title);
                    cd.Title = messageModel.title;
                    TextBlock content = new TextBlock()
                    {
                        Text = messageModel.message,
                        TextWrapping = Windows.UI.Xaml.TextWrapping.Wrap,
                        IsTextSelectionEnabled = true
                    };
                    stackPanel.Children.Add(content);
                    cd.Content = stackPanel;
                    cd.PrimaryButtonText = "不再显示";
                    cd.SecondaryButtonText = "知道了";

                    cd.PrimaryButtonClick += new Windows.Foundation.TypedEventHandler<ContentDialog, ContentDialogButtonClickEventArgs>((sender, e) =>
                    {
                        Set_FirstShowMessage(messageModel.messageId, false);
                    });
                    await cd.ShowAsync();
                }

            }
            catch (Exception)
            {

            }

        }

        static ApplicationDataContainer container;
        public static bool Get_FirstShowMessage(string code)
        {
            container = ApplicationData.Current.LocalSettings;
            if (container.Values["FirstShowMessage" + code] != null)
            {
                return (bool)container.Values["FirstShowMessage" + code];
            }
            else
            {
                Set_FirstShowMessage(code, true);
                return true;
            }
        }

        public static void Set_FirstShowMessage(string code, bool value)
        {
            container = ApplicationData.Current.LocalSettings;
            container.Values["FirstShowMessage" + code] = value;
        }

        public static string GetLastVersionStr()
        {
            var text = verStr ?? "";
            int idx = text.IndexOf("\n/Ver ", StringComparison.Ordinal);
            return (idx > 0 ? text.Substring(0, idx) : text).Trim();
        }
        public static string verStr = string.Format(@"Ver {0}  UWP 修复版  2026-12-27
01、直播关注改用网页登录状态，按开播状态分组，支持翻页、去重和重试。
02、按直播间读取礼物面板，合并房间与基础配置，按平台顺序展示图标、名称和价格。
03、礼物背包改用新版接口，兼容长背包编号，分开提示未登录、空背包与请求失败。
04、礼物与背包加载互不阻塞，读取异常在面板内提示，不再打断直播。
05、番剧播放、弹幕与收藏计数改为 64 位，解决热门作品无法切换的问题。
06、番剧详情使用官方剧集资料，恢复简介、地区、声优和制作人员，移除失效的补充请求。
07、切换番剧时清空上一部内容并忽略旧请求，下载清晰度单独加载。
08、个人空间修正投稿封面地址，兼容完整链接和省略协议的链接。
09、二级评论新增圆形头像，点击头像或昵称可进入该用户空间。
10、视频和番剧简介默认可选中，支持右键复制、Ctrl+C 和一键复制全文。
11、个人空间主动读取首屏投稿，兼容带“万”的播放和弹幕数，防止跨用户显示旧列表。

/Ver 3.10.6.0  UWP 修复版  2026-12-27
01、更新日志改为整窗居中，长内容纵向滚动，设置页保留完整版本历史。
02、首页推荐卡片恢复右键和长按菜单，可打开视频、稍后再看、复制链接或本次隐藏。
03、稍后再看改用现有网页登录授权，保留添加结果提示。
04、番剧首页和我的追番兼容文字、空值及对象格式的观看进度，兼容长分集编号。
05、追番和追剧新增“全部”，首屏自动读取，支持同页重试、分页去重和分类更新。
06、直播推荐的“查看更多”改用原生热门直播、最新开播列表，直接进入桌面直播间。
07、频道“新歌热榜”改用官方 PC 页面，窄栏可切换适应窗口和原始大小，页面独立运行，失败可重试或用浏览器打开。
08、主播资料独立加载，修正等级颜色解析、长 UID、头像、认证信息和关注按钮状态。
09、直播间从房间信息读取人气，补充标题、分区和简介，未提供的资料不再留空占位。
10、直播互动改用加密 WebSocket，按包解析压缩弹幕，读取近期消息并提示连接异常。
11、直播间退出时释放连接和屏幕常亮请求，互动记录超限后逐条清理。
12、扫码预览与二维码解码分开处理，提示取帧失败，退出后忽略迟到结果。登录码请用手机客户端确认。
13、直播贡献榜默认显示在线贡献，保留七日榜、粉丝榜。舰队合并前三名与普通列表，区分空榜与请求失败。

/Ver 3.10.5.0  UWP 修复版  2026-12-26
01、重写登录流程：支持手机客户端扫码登录、内置网页登录并持久化登录状态
02、修复扫码取景预览黑屏、相机资源未释放的问题
03、修复清晰度最高只有 480P：播放地址携带登录 Cookie，支持 4K/DASH 清晰度切换
04、修复番剧详情 cid 溢出闪退、我的追番鉴权失败、番剧首页与放送表无法加载
05、修复首页推荐刷新不动、Banner 误用前三视频封面的问题
06、修复频道/分区页面报错与分区视频列表空白
07、修复直播首页 IndexOutOfRange 崩溃与推荐数据加载失败
08、修复个人空间空白、动态加载错误，动态流改用新版接口渲染
09、修复收藏、历史记录、关注、评论、点赞、发送评论与删除评论接口
10、评论新增显示 IP 属地（登录后由接口返回）
11、其余稳定性与内存泄漏修复

/Ver 3.10.4.0  2026-12-26
01、适配 Windows 10 1809 及以上版本和 Windows 11
02、更新首页、视频详情、原生播放和离线下载
03、下载失败时尝试切换备用线路

/Ver 3.9.99&3.9.100 2020-11-19
01、修复一些小问题

/Ver 3.9.97&3.9.98 2020-08-28
01、修复一些BUG

/Ver 3.9.95&3.9.96 2020-06-09
01、修复读取视频下载地址失败问题
02、修复我的番剧显示问题
03、修复其他一些BUG

/Ver 3.9.91&3.9.92 2020-05-29
01、支持优先下载FLV格式视频(设置-下载中设置)
02、修复视频无法打开问题
03、优化下载的视频列表显示
04、优化我的收藏
05、视频增加争议内容提醒
06、修复其他一些问题

/Ver 3.9.83&3.9.84 2020-05-17
01、优化登录(用户名无法登录请使用手机号登录)
02、修复其他一些小问题

/Ver 3.9.81&3.9.82 2020-04-29
01、支持4K视频下载
02、支持360°视频播放
03、优化排行榜
04、优化番剧索引
05、修复直播的一些问题

/Ver 3.9.77&3.9.78 2020-04-23
01、支持4K(需要大会员及设置中打开使用DASH播放)
02、更新LOGO
03、支持自动跳转历史播放进度
04、修复一些BUG

/Ver 3.9.75&3.9.76 2020-04-15
01、修复直播弹幕问题
02、优化BV号跳转
03、修复读取用户信息失败
04、登录更新为V3接口(无法登录可以使用网页登录)
05、修复动态发表失败
06、优化夜间模式显示效果
07、播放器增加快捷键:按O或P跳过OP，D或F9打开或关闭弹幕，N或<上一话，M或>下一话
08、修复排行榜无法打开
09、优化搜索

/Ver 3.9.69&3.9.70 2020-03-23
01、初步支持BV号
02、修复Tab不显示
03、修复磁贴及通知问题
04、pull 23 (@dianlujitao)

/Ver 3.9.65&3.9.66 2020-03-18
01、修复点赞问题
02、修复新窗口播放问题

/Ver 3.9.63&3.9.64 2020-03-16
01、修复视频1080P+播放问题
02、修复无法登录
03、优化代码

/Ver 3.9.60&3.9.61 2019-12-06
01、优化首页热门推荐
02、首页支持设置为分栏显示
03、优化动态、评论表情显示
04、修复番剧预告片观看问题
05、修复其他BUG
06、去除全部涉及交易入口

/Ver 3.9.50&3.9.51 2019-11-21
01、修复BUG

/Ver 3.9.48.0&3.9.49 2019-11-03
01、修复下载列表不显示
02、修复首页跳转问题

/Ver 3.9.46.0&3.9.47.0 2019-11-1
01、优化首页显示
02、修复评论显示错误
03、更新系统版本最低要求至16299

/Ver 3.9.44.0&3.9.45.0 2019-10-01
01、修复直播无法显示弹幕问题
02、修复直播清晰度切换问题
03、增加个人中心显示直播信息
04、优化首页布局

/Ver 3.9.42.0&3.9.43.0 2019-09-29
01、修复首页加载错误

/Ver 3.9.40.0&3.9.41.0 2019-09-25
01、支持设置外挂字幕
02、修复其他一些小问题

/Ver 3.9.32.0&3.9.33.0 2019-09-13
01、更新API

/Ver 3.9.28.0&3.9.29.0 2019-08-25
01、升级直播
02、优化下载
03、新增离线视频转MP4
04、修复优化其他一些小问题

/Ver 3.9.26.0&3.9.27.0 2019-08-15
01、修复番剧播放问题
02、修复动态番剧点击问题
03、首页-热门改版
04、设置默认关闭或者开启弹幕(LiuChangFreeman|pull|4)
05、支持DASH播放(测试阶段,系统1809以上默认开启,出现播放问题可在设置中关闭)
06、修复其他一些小问题

/Ver 3.9.20.0&3.9.21.0  2019-07-10
01、升级部分API
02、支持互动视频！！！
03、支持一键三连
04、升级番剧、影视收藏
05、支持网页登录(支持扫码登录)
06、修复一些小BUG

/Ver 3.9.18.0&3.9.19.0 2019-05-02
01、番剧详情页正片与预告分开显示
02、增加付费电影提示
03、优化播放地址读取
04、合作稿件显示创作团队
05、去除部分失效功能及修复BUG

/Ver 3.9.16.0&3.9.17.0 2019-02
01、修复视频无法下载问题
02、修复番剧索引无法读取问题
03、修复音频只能播放30秒问题
04、修复直播搜索失败问题
05、去除了付费相关功能

/Ver 3.9.10.0 
01、修复视频无法播放

/Ver 3.9.8.0 2018-11
01、支持字幕显示
02、更新API
03、修复无法加载弹弹Play弹幕问题

/Ver 3.9.7.0 2018-09
01、增加弹弹Play弹幕匹配
02、修复播放器亮度调整显示错误
03、修复登录无法输入验证码问题
04、修复其他BUG

/Ver3.9.0.0&3.8.6.0 2018-08-26
01、升级直播间
02、增加频道
03、优化登录体验
04、升级首页
05、弹幕支持设置字体及加粗
06、动态支持抽奖及投票
07、修复弹幕无法发送
08、修复了一些其他BUG

/Ver 3.7.4.0 2018-07-02
01、修复无法收藏
02、修复下载弹幕乱码(已下载的视频请点击更新弹幕)

/Ver 3.7.2.0 2018-06-01
01、修复了一些BUG

/Ver 3.6.9.0 2018-05-23
01、修复1803无法打开分区问题
02、优化直播间
03、新增稍后再看
04、修复历史记录无法清除
05、修复动态保存图片不是原图问题
06、音量亮度设置保存
07、支持高级弹幕(Model 7)

/Ver 3.6.4.0 2018-05-07
01、修复专栏无法打开
02、增加动态话题支持
03、播放器支持手势操作(快进、音量、亮度调节)
04、增加反馈页面
05、修复其他BUG

/Ver 3.6.3.0 2018-04-20
01、重写弹幕引擎
02、优化播放器
03、优化视频清晰度选择
04、修复我的追番无法显示

/Ver 3.5.9.0 2018-04-04
1、更新了一个不可描述的问题
2、弹幕小小优化
3、BUG修复

/Ver 3.5.6.0 2018-03-15
1、更新视频播放API
2、音频增加随机播放
3、修复BUG

/Ver 3.5.4.0 2018-03-01
1、首页升级
2、新增音频区、相簿区
3、新增支持动态(B博)
4、支持搜索用户和专栏
5、优化离线下载
6、新增弹幕合并
7、优化专栏
8、内存占用优化
9、新增小窗播放
10、优化对B站链接的跳转
11、优化评论
12、N个BUG修复

/Ver 3.4.4.0 2018-02-14
1、更新视频播放API
2、修复清晰度设置不生效问题
3、修复投币问题
4、修复直播搜索
5、修复登录失败问题
6、恢复离线下载功能
7、修复其他BUG

/Ver 3.3.9.0 2018-01-27
1、下线离线下载功能回炉重造
2、修复视频收藏和关注UP主
3、其他BUG修复

/Ver 3.3.6.0 2018-01-07
1、修复视频播放BUG
2、修复番剧索引加载失败
3、修复直播无法观看
4、其他BUG修复

/Ver 3.3.5.0 2017-11-01
1、修复视频播放清晰度问题
2、增加专栏分区（发现-专栏）
3、修复其他BUG

/Ver 3.3.3.0 2017-08-17
1、修复视频播放下载
2、恢复直播礼物投送
3、恢复正常登录
4、去重一些失效功能
5、修复其他大量BUG

/Ver 3.3.2.0 2017-06-04
1、诈尸更新，修复部分BUG

/Ver 3.3.0.0 2017-04-21
1、[修复]无法播放


/Ver 3.2.8.0 2017-04-09
1、[修改]我的追番api
2、[修改]个人中心api
3、[修改]历史记录api
4、[新增]flv支持
5、[修复]其它

/Ver 3.2.4.0 2017-04-07
临时修复无法登录问题，登录后可能有部分功能无法使用

/Ver 3.2.4.0 2017-03-27
01.[新增]国创区 (话说为毛要叫国创啊- -)
02.[优化]部分界面UI
03.[新增]搜索输入 av+av号码 快速进入视频
04.[新增]视频番剧直播Pin到开始菜单
05.[其它]修复其它

/Ver 3.2.2.0 2017-3-21
01.[新增]支持FLV格式播放，支持更高清晰度
02.[新增]弹幕屏蔽云同步
03.[新增]弹幕举报(播放器-弹幕屏蔽中)
04.[优化]直播首页
05.[修复]下载问题（出现问题请截图错误信息发给我）
06.[其它]概念版首页开关移至设置-常规
07.[其它]修复其它

/Ver 3.1.6.0  2017-3-3
01.[新增]PC新窗口播放视频
02.[新增]直播不强制横屏
03.[新增]首页支持滑动
04.[修复]修复无法使用URI激活程序
05.[修复]修复发弹幕时某些键盘按键无法使用
06.[其它]修复其它

/Ver 3.1.5.0  2017-2-24
01.[增加]概念版首页(设置-其它中开启) 
02.[新增]标签订阅
03.[新增]鼠标播放隐藏 
04.[修复]投稿时间BUG
05.[修复]无法显示评论客户端
06.[新增]下载完成不显示导入
07.[其它]修复其它

/Ver 3.1.3.0  2017-2-22
01.|[增加]流量观看提醒 
02.[修复]菜单点击不收回
03.[修复]夜间模式分区背景不变
04.[新增]小黑屋 
05.[修复]昵称无法修改
06.[新增]后台播放关闭选项
07.[修复]二维码扫码摄像头不释放
08.[新增]播放默认不横屏选项
09.[新增]播放自动全屏选项
10.[修复]登录失败问题
11.[修复]倍速播放失效
12.[其它]修复其它

/Ver 3.1.2.0  2017-2-17
3.0版本发布
", SettingHelper.GetVersion());


    }

    public class DeveloperMessageModel
    {
        public string title { get; set; }
        public string messageId { get; set; }
        public string message { get; set; }
        public DateTime startdate { get; set; }
        public DateTime enddate { get; set; }
        public bool showAD { get; set; }
    }

}
