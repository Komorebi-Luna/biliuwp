## 哔哩哔哩 UWP 修复版 3.10.8.0（2026-12-27）

基于 [xiaoyaocz/biliuwp](https://github.com/xiaoyaocz/biliuwp) 提交 `4ad270115dd261d9c65381acc96ab7ff0135489f` 继续维护的原生 UWP 分支，MIT 许可证。保留原 XAML 页面、原生 MediaPlayer/AdaptiveMediaSource 播放器、弹幕、分集、离线下载与本地回放，没有引入 WebView2 或网页套壳。

### 当前版本

Ver 3.10.8.0  UWP 修复版  2026-12-27

01、番剧详情在后台解析，批量读取观看记录，长剧集列表按可见区域加载，评论选集延后初始化。

02、番剧下载使用当前登录状态和分集编号，按首个选中分集读取实际画质，逐集核对音视频轨道。

03、处理清晰度不匹配和部分加入失败，提示会员、片源或格式限制，不再把低清任务标为高清。

04、设置 → 视频/直播新增简洁、详细和平台原名，分别标明 1080P60 高帧率与 1080P+ 高码率。

05、设置 → 常规/外观新增方形与圆形头像，应用于评论、动态、用户空间和直播等页面。

06、直播互动列表读取平台下发的行内表情及图片弹幕，图片缺失时保留原文字。

07、分区首页移除四条上限和空白横幅，支持加载更多、去重，子分区按需读取。

08、首页和发现页统一扫码入口，相机启动、取帧与关闭串行执行，异常可重试。

09、话题中心改用现行话题接口，显示简介、浏览和讨论数据，支持分页和浏览器查看详情。

10、修复钱包余额及硬币记录旧接口失效，未登录或缺少数据时给出提示。

11、首页推荐与热门视频右键菜单新增“在浏览器打开”。

12、优化下载期间切页、列表刷新和播放快退边界处理，减少异步任务引发的错误。

13、增加 Xbox 开发模式实验支持，优化手柄焦点、播放暂停、快进快退和单窗口导航。


    
### 3.10.8.0 回归测试

在 VS 开发人员终端中还原依赖后运行 python Tests/run3108.py。附加 --online 可只读测试分区、话题和番剧可用画质，网络数据会变化。可设置 CSC 指定 Roslyn csc.exe，NUGET_PACKAGES 指定包缓存。用例编译项目中的适配器和相关模型字段，不需要真实用户令牌。界面验证范围见测试报告。

### 3.10.7.0 历史记录

Ver 3.10.7.0  UWP 修复版  2026-12-27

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


    
### 3.10.7.0 回归测试

在 VS 开发人员终端中还原依赖后运行 python Tests/run3107.py。附加 --online 可只读测试公开番剧资料和礼物列表，网络数据会变化。可设置 CSC 指定 Roslyn csc.exe，NUGET_PACKAGES 指定包缓存。用例编译项目中的适配器和相关模型字段，不需要真实用户令牌。界面验证范围见测试报告。

### 3.10.6.0 历史记录

Ver 3.10.6.0  UWP 修复版  2026-12-27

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



### 3.10.6.0 回归测试

在 VS 开发人员终端中还原依赖，使用 Python 3 运行 python Tests/run3106.py。如需对公开列表做只读测试则添加 --online。脚本从实际项目中提取对应的追番模型，链接扫码解码、链接解析和直播包解析代码。CSC 可指定 Roslyn csc.exe，NUGET_PACKAGES 可指定还原目录。脚本只覆盖部分逻辑，实机结果与边界见测试报告。NativeApiSmoke.cs 是更早版本保留的参考程序，不作为本次测试依据。

### 3.10.5.0 历史记录

* 登录：改用新版网页扫码登录（`passport-login/web/qrcode/*`）+ 内置网页登录（Edge 兼容的快速登录页），Cookie 持久化到应用设置并同步到 `Windows.Web.Http` Cookie 容器与所有 API 请求；登录后通过 `x/web-interface/nav` 校验并保存头像、昵称、UID、会员状态。
* 扫码相机：改用低延迟拍照识别（不中断预览），修复预览黑屏；退出页面时正确释放 `MediaCapture`/`LowLagPhotoCapture` 与定时器。
* 清晰度：所有播放地址请求携带登录 Cookie 与 buvid，普通视频使用 `fnval=4048&fourk=1`，番剧改用 `pgc/player/web/playurl`（DASH/MP4），清晰度列表按服务端实际返回的音视频轨生成，高清晰度可切换；移除第三方解析回退（遵守平台授权与地区限制）。
* 番剧：`episodesModel.cid` 改为 `long` 修复大 cid 溢出闪退；我的追番改用 `x/space/bangumi/follow/list`；番剧首页/新番推荐/国漫推荐/放送表改用 `pgc/season/index/result`、`pgc/web/rank/list`、`pgc/web/timeline`。
* 首页：移除用前三个视频封面冒充 Banner 的逻辑；刷新改用新的 `fresh_idx` 批次并回到顶部；刷新按钮常显。
* 频道/分区：频道页不再调用已下线的 `app.bilibili.com/x/channel/*`；分区视频改用 `x/web-interface/newlist`，子分区退回 `ranking/region`，标签使用 `x/tag/hots`。
* 直播：直播首页改用 `room/v1/room/get_user_recommend`、`Area/getList`、`Area/getRecList`，隐藏不存在的 Banner/小时榜并避免数组越界；直播间信息改用 `room/v1/room/get_info`、`Master/info`；分区列表/房间列表改用公开接口。
* 个人空间：改用 `x/web-interface/card` + `x/relation`；投稿列表使用 `x/space/wbi/arc/search`，失败时从空间动态中的视频提取。
* 动态：新增原生 `ModernDynamicControl` 渲染 `x/polymer/web-dynamic/v1/feed/all` 与 `feed/space`（支持转发、图片、视频卡片、专栏/番剧卡片）；热门沿用仍可用的旧推荐接口。修复 `MessageCenter.SendLogined` 空引用。
* 评论：主评论改用 `x/v2/reply/wbi/main`（WBI 签名 + buvid），楼中楼用 `x/v2/reply/reply`；点赞、回复、删除改为 Cookie + `csrf`；登录后显示接口返回的 `IP属地`。
* 收藏/历史/关注：收藏夹使用 `x/v3/fav/*`，历史使用 `x/web-interface/history/cursor`，关注使用 `x/relation/modify`（csrf 表单），番剧追更/取消使用 `pgc/web/follow/*`。
* 其它：移除失效的第三方启动公告/广告接口（`pic.iliili.cn`）；日志去除 query 避免泄露凭据；更新日志补全日期并支持滚动显示完整内容；版本号 3.10.5.0。

### 从源码构建

1. 安装 Visual Studio 2022 的 UWP 开发组件、C#、.NET Native 工具、Windows 10 SDK 10.0.19041.0 和适用于通用应用的 VC++ 2013 SDK 扩展 Microsoft.VCLibs.120（Version=14.0）。NuGet 使用 nuget.org。
2. 在开发人员命令提示符进入本目录执行：

```bat
msbuild BiliBili.UWP\BiliBili.UWP.csproj /restore /t:Build /p:Configuration=Release /p:Platform=x64 /p:AppxPackageSigningEnabled=false
msbuild BiliBili.UWP\BiliBili.UWP.csproj /restore /t:Build /p:Configuration=Release /p:Platform=x86 /p:AppxPackageSigningEnabled=false
```

3. 发行需要自己的代码签名证书；`Package.appxmanifest` 中 `MinVersion` 保持 `10.0.17763.0`（1809，已覆盖 1903/18362 及更新版本），`TargetPlatformVersion` 为 19041。签名用 SDK 的 SignTool（SHA256）。

### 兼容范围与已知限制

* 最低系统 17763，x64 和 x86。详见本次测试报告。账户功能需要用户自己登录确认。直播间改用 WSS，连接可用性和数据由平台决定。内嵌网页受系统 WebView 支持范围限制。
* 从 3.10.7.0 源码包继续维护，保留三项原生工程、分集、弹幕与离线缓存。原安装包与本版本均为独立签名。源码不含私钥。更换签名时请核对 Publisher、包名与安装脚本，勿擅自卸载旧版或清除数据。

### 上游说明（节选）

弹幕使用 [NSDanmaku](https://github.com/xiaoyaocz/NSDanmaku)；参考 [You-get](https://github.com/soimort/you-get)、[SYEngine](https://github.com/amamiya/SYEngine)、[VLC.MediaElement](https://github.com/kakone/VLC.MediaElement) 等。原项目版权归 xiaoyaocz 所有，遵循 MIT License。
