# 3.10.9.11 安装与构建

本项目是基于 xiaoyaocz/biliuwp 的独立非官方修复版，与哔哩哔哩官方无隶属、合作或背书关系。请核对文件来源、SHA-256 和随附的授权说明。应用由本项目自签名证书签署，非 Microsoft Store 签名。公钥证书 SHA-1 指纹为 15033EC71C0DFE43EEA266A92E43442DD6AD7DA7。首次安装可能需要同意将该证书添加至本机受信任人。请勿关闭签名校验。

## Windows 10 1809 及以上桌面系统

退出正在运行的旧版。原修复版可覆盖升级，无需卸载。首次安装推荐运行离线 EXE，自动选择架构和所需框架。EXE 外壳未签名，内含已签名应用和微软框架。也可直接使用 Windows-APPX 文件夹。

- 已具备依赖和证书时，双击对应架构的 APPX，使用 Windows 应用安装程序更新。
- 首次安装可在完整解压目录中右键 Install.ps1，使用 Windows PowerShell 运行。脚本和同目录的应用、证书和 Dependencies 需保持在一起。此处的 [Install.ps1](Install.ps1) 对应展开的 APPX 目录，EXE 仍使用 [原有的安装脚本](../../installer/Install.ps1)。
- 桌面 APPX 与 EXE 内同架构的 MSIX 是完全相同的已签名单架构包，使用 APPX 扩展名供系统安装程序打开。Windows SDK 可以校验和解包。不要把解包后的文件当作安装程序。

## Windows 10 Mobile

仅 ARM32，系统最低版本 10.0.15063.0。保留 Dependencies/ARM 和证书。手机需要允许侧载并信任签名证书，按需安装 ARM 框架后打开 BiliUWP-ARM.appx，或通过设备门户同时部署主包及缺少的依赖。请勿在手机上使用桌面脚本。未进行手机实机验证。

## 源码

桌面使用解决方案内的项目，Windows SDK 10.0.19041.0 和 .NET Native，分别以 Release x64 和 x86 编译 BiliBili.UWP.csproj。对手机另建独立源码副本，在解决方案根目录展开 Mobile-overrides.zip 并覆盖其中的十个文件，按 [NSDanmaku 依赖说明](../3.10.9.1/README.md) 放置指定版本源码并调整依赖，以 Release ARM 还原和编译。移动版将 StackPanel.Spacing 换为子控件边距，适配 15063。签名私钥不在源码包中。
