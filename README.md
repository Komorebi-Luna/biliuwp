## 哔哩哔哩 UWP 修复版 3.10.5.0（2026-12-26）

基于 [xiaoyaocz/biliuwp](https://github.com/xiaoyaocz/biliuwp) 提交 `4ad270115dd261d9c65381acc96ab7ff0135489f` 继续维护的原生 UWP 分支，MIT 许可证。保留原 XAML 页面、原生 MediaPlayer/AdaptiveMediaSource 播放器、弹幕、分集、离线下载与本地回放，没有引入 WebView2 或网页套壳。

### 本版主要修复（3.10.5.0）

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

* 安装包最低 Windows.Desktop 17763（1809 / LTSC 2019），覆盖 1903（18362）、1909 及后续 Windows 10 与 Windows 11；x64、x86 独立包。
* 实际实机测试环境见发布包内的《测试报告.txt》。未登录状态下的浏览、播放、刷新、分区、番剧、直播、评论加载等已实测；登录、追番、收藏、历史、个人空间动态、评论 IP 属地等需要真实账号的流程只完成接口契约与渲染逻辑核对，未使用真实账号实测，请在登录后确认。
* 直播弹幕仍使用旧版长连接通道，部分房间可能无法显示；直播中心/关注页等需要登录的老旧子页面未全面翻新。
* 旧版第三方解析/区域绕过（BiliPlus、23moe）已从播放链路移除，受地区或会员限制的内容将按平台规则提示无可用片源。
* 源码不包含原签名私钥；新构建包使用 `CN=BiliUWP Native Repair` 测试证书签名，与旧版 3.10.4.0 同包名同证书，可直接覆盖升级；若更换证书需先卸载旧版。

### 上游说明（节选）

弹幕使用 [NSDanmaku](https://github.com/xiaoyaocz/NSDanmaku)；参考 [You-get](https://github.com/soimort/you-get)、[SYEngine](https://github.com/amamiya/SYEngine)、[VLC.MediaElement](https://github.com/kakone/VLC.MediaElement) 等。原项目版权归 xiaoyaocz 所有，遵循 MIT License。
