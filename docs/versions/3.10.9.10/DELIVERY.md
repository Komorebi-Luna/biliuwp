# 3.10.9.10 安装与源码说明

本项目由社区独立维护，基于 xiaoyaocz/biliuwp，与哔哩哔哩及其关联公司无隶属、合作或背书关系。原作者署名、第三方许可与历史授权限制见仓库根目录的 LICENSE 和 NOTICE.md。旧版登录授权功能仍有风险，请勿授权 BiliPlus，建议免登录使用。

## 安装

适用于 Windows 10 1809 或更新桌面系统及 Windows 11。核对 SHA256SUMS.txt 后，双击 BiliUWP-Native-3.10.9.10-Windows-x64-x86.exe，阅读提示并确认安装。安装程序自动选择 x64 或 x86，已包含两套依赖，无需另行下载开发工具或运行库。若旧版正在运行，请先正常退出，保留原安装以便升级。

外层 EXE 未签名。内层 MSIX 使用与 3.10.9.9 一致的自签名证书，指纹为 15033EC71C0DFE43EEA266A92E43442DD6AD7DA7。首次信任需要管理员确认，证书会进入本机“受信任人”，卸载应用后仍会保留。请只在信任来源与证书时继续，遇到系统拦截请停止。更多说明见 [安装文档](../../INSTALL.md)。

## 源码与构建

本次是本地源码快照，包含解决方案、UWP 项目、后台任务、JSBridge、测试、部署工具和文档。版本以 Package.appxmanifest 为准。未包含私钥、包缓存、构建输出及上游遗留的 ARM appxupload 文件。历史发布清单仅用于查阅已发布版本。

使用带 UWP 工作负载的 MSBuild 17、Windows SDK 10.0.19041.0 和还原后的 NuGet 依赖，在仓库根目录分别构建两个架构。独立编译请使用自己的签名证书。自行更换发布者或证书时需同步核对包身份、安装器中的指纹、证书散列和信任说明。

~~~powershell
MSBuild.exe BiliBili.UWP/BiliBili.UWP.csproj /restore /t:Build /p:Configuration=Release /p:Platform=x64 /p:VisualStudioVersion=17.0
MSBuild.exe BiliBili.UWP/BiliBili.UWP.csproj /restore /t:Build /p:Configuration=Release /p:Platform=x86 /p:VisualStudioVersion=17.0
~~~

安装器封装和自检方法见 [docs/installer](../../installer/README.md)。本版本已通过 GitHub 标签与 Releases 提供源码归档和离线安装包。
