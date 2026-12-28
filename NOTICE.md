# BiliUWP Native · 第三方组件与权利说明

Komorebi-Luna 独立维护的社区 fork。与哔哩哔哩及其关联公司无隶属、合作或代言关系，未经其官方认证或背书。上游作者不对本分支的修改和安装包负责。

## 原作者与授权范围

- 上游项目 https://github.com/xiaoyaocz/biliuwp ，Copyright (c) 2019 xiaoyaocz。保留 MIT 许可全文，见 LICENSE。修改记录见 https://github.com/Komorebi-Luna/biliuwp/commits/master/ 。
- MIT 只覆盖相应软件。名称、商标、图标、字体、界面素材、站点内容、用户投稿及接口权益仍归各自权利人。历史包保留旧名称和图标，仅用于识别兼容对象。项目不授予第三方品牌、素材、接口或音视频的再利用许可。
- 本项目不提供会员权益或内容授权。仅在平台协议、所在地区法律和内容授权允许的范围内访问及缓存。不得利用旧功能绕过付费、地区或访问限制，不得擅自传播缓存或投稿内容。
- 旧版含第三方授权、错误报告和部分 HTTP 请求代码。请勿授权 BiliPlus 或发送含敏感信息的报告，建议免登录使用。安装程序仅做本地部署，客户端使用在线功能时会访问网络。

## 主要依赖与来源

版本据项目文件及还原记录整理。下列链接方便核查来源。各组件适用自身条款，安装包内 licenses 目录附有收集到的许可及通知文本。

| 组件 | 版本 | 项目、许可或源代码 |
| --- | --- | --- |
| NSDanmaku · xiaoyaocz | 1.5.1 | https://github.com/xiaoyaocz/NSDanmaku |
| PullToRefresh.UWP · MS-UAP | 0.3.4 | https://github.com/MS-UAP/PullToRefresh.UWP |
| VLC.MediaElement · Stéphane Mitermite | 3.1.0.1 | https://github.com/kakone/VLC.MediaElement · LGPL 2.1 |
| libVLCX · VideoLAN | 3.1.0.1 | https://code.videolan.org/videolan/vlc-winrt · https://www.videolan.org/vlc/download-sources.html |
| SYEngine.uwp · ZhuiMeng | 1.0.7 | https://www.nuget.org/packages/SYEngine.uwp/1.0.7 · 历史镜像 https://github.com/mematrix/SYEngine |
| FFmpeg 相关解码组件 | 随播放器分发 | https://ffmpeg.org/legal.html · https://ffmpeg.org/download.html |
| ZXing.Net · Michael Jahn | 0.16.5 | https://github.com/micjahn/ZXing.Net · Apache 2.0 |
| SQLite.uwp / SQLite.Net-PCL | 3.31.0 / 3.1.1 | https://sqlite.org/copyright.html · https://github.com/oysteinkrog/SQLite.Net-PCL |
| RestSharp.Portable · FubarCoder | 3.3.0 | https://www.nuget.org/packages/FubarCoder.RestSharp.Portable/3.3.0 |
| HtmlAgilityPack / Newtonsoft.Json | 1.11.18 / 13.0.3 | https://github.com/zzzprojects/html-agility-pack · https://github.com/JamesNK/Newtonsoft.Json |
| NLog / NLog.Config | 4.7.0 | https://github.com/NLog/NLog |
| Microsoft.Toolkit.Uwp 及控件 / ColorCode | 6.0.0 / 2.0.6 | https://github.com/CommunityToolkit/WindowsCommunityToolkit · https://github.com/CommunityToolkit/ColorCode-Universal |
| Microsoft.Xaml.Behaviors / Win2D / Nito.AsyncEx | 2.0.1 / 1.24.0 / 4.0.1 | https://github.com/microsoft/XamlBehaviors · https://github.com/microsoft/Win2D · https://github.com/StephenCleary/AsyncEx |
| Microsoft.NETCore.UniversalWindowsPlatform / Microsoft.UI.Xaml | 6.2.14 / 2.3.200213001 | https://www.nuget.org/packages/Microsoft.NETCore.UniversalWindowsPlatform/6.2.14 · https://www.nuget.org/packages/Microsoft.UI.Xaml/2.3.200213001 |

Windows 框架由 Microsoft 提供，包含 .NET Native Framework / Runtime 2.2、UI.Xaml 2.3 和 VCLibs 12 / 14。按其许可随应用配套使用。Microsoft 组件可能按自身条款处理诊断信息，参见 https://privacy.microsoft.com/privacystatement 。

## 核查限制与反馈

SYEngine 原包中的许可链接已失效，附带的 LGPL 3.0 来自历史镜像。NSDanmaku 的 NuGet 元数据未声明独立许可。历史播放器、插件、编解码器的精确源码版本及部分图标和字体的授权尚未逐项确认。附带的部分文本取自当前上游，仅供核查。请在另行分发前复核确切版本的版权、许可、对应源码和替换或重新链接要求。本文不限制适用开源许可授予的权利。

如发现授权、商标或隐私问题，请通过 https://github.com/Komorebi-Luna/biliuwp/pulls 提交文档更正或下架请求，注明版本、文件、权利依据链接和期望处理方式。公开页面请勿附上身份证件、账号凭据或未打码的日志。GitHub 版权通知流程见 https://docs.github.com/site-policy/content-removal-policies/dmca-takedown-policy 。
