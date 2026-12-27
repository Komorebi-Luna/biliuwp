## 哔哩哔哩 UWP 修复版 3.10.4

基于 [xiaoyaocz/biliuwp](https://github.com/xiaoyaocz/biliuwp) 的 4ad270115dd261d9c65381acc96ab7ff0135489f 修改。原项目采用 MIT 许可证。此包为独立签名的第三方分支，保留原 XAML 页、播放器、弹幕、下载管理与本地播放。请从安装包外层的使用说明开始。

### 从源码构建

1. 安装 Visual Studio 2022 的 UWP 开发组件、C#、.NET Native 工具、Windows 10 SDK 10.0.19041.0 和适用于通用应用的 VC++ 2013 SDK 扩展 Microsoft.VCLibs.120（Version=14.0）。NuGet 使用 nuget.org。
2. 在开发人员命令提示符进入本目录，执行下列命令。也可以打开 BiliBili.sln，选择 BiliBili.UWP 启动项目以及 Release 和 x64 或 x86。

```bat
msbuild BiliBili.UWP\BiliBili.UWP.csproj /restore /t:Build /p:Configuration=Release /p:Platform=x64 /p:AppxPackageSigningEnabled=false
msbuild BiliBili.UWP\BiliBili.UWP.csproj /restore /t:Build /p:Configuration=Release /p:Platform=x86 /p:AppxPackageSigningEnabled=false
```

3. 发行需要自己的代码签名证书。修改 Package.appxmanifest 中的包名和 Publisher，使后者与证书主体完全一致，用 SDK 的 SignTool 对生成的 MSIX 进行 SHA256 签名。外层安装脚本仅适用于随附的原签名包。此源码不含任何签名私钥。

### 主要修改与验证

* 三个工程统一定位到 SDK 19041，最低系统为 Windows.Desktop 17763，使用独立应用标识。去除对移动设备状态栏的依赖。
* Helper/NativeVideo.cs 负责首页和普通视频接口、分集、DASH 与 MP4 地址选择。沿用原有视图模型、原生媒体源和离线列表。下载遵守接口返回的下载权限，优先选用直连线路，前台存活时支持自动更换备用地址。
* Tests/NativeApiSmoke.cs 可与 BiliBili.UWP/Helper/NativeVideo.cs 一起用 Roslyn csc 编译为 .NET Framework 控制台程序，引用 System.Net.Http 和 Newtonsoft.Json 13.0.3 的 net45 版本，运行时 DLL 放在 exe 旁。测试需要联网，接口或测试视频的可用性可能变化。
* 下方为上游历史说明，商店与历史发布链接不指向本次修复包。

## 哔哩哔哩第三方UWP客户端

### 介绍
这是一个水平很菜的半个开发者写的UWP项目，由于项目开始是两三年前刚学习UWP写的，所以没有使用什么框架之类的，后面在此基础上迭代，存在一堆BUG及辣鸡代码，阅读代码请做好瞎眼准备。

![biliuwp](https://i.loli.net/2018/12/20/5c1bb55577b8e.png)

### 体验
* [应用商店](https://www.microsoft.com/zh-cn/store/p/%E5%93%94%E5%93%A9%E5%93%94%E5%93%A9uwp/9n7c87236453)

### 注意
* 弹幕使用的我的另一个项目[NSDanmaku](https://github.com/xiaoyaocz/NSDanmaku)
* 该项目现在不能很好兼容Win10 Mobile(~~额..应该没人用了吧~~)

### 引用及参考
* [You-get](https://github.com/soimort/you-get)
* [SYEngine](https://github.com/amamiya/SYEngine)
* [VLC.MediaElement](https://github.com/kakone/VLC.MediaElement)
* [biliroku](https://github.com/zyzsdy/biliroku)
* [bilibili-service](https://github.com/WhiteBlue/bilibili-service)
* [弹弹Play](https://api.acplay.net/swagger/ui/index)
* [Biliplus](https://www.biliplus.com)
