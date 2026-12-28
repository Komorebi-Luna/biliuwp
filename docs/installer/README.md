# 历史版离线安装工具

这个目录只用于发行封装，不参与 UWP 应用的构建。每个 EXE 包含同一历史版本的两个原始 MSIX、十个配套 APPX、公开证书、部署脚本、LICENSE、NOTICE.md 及许可文本。安装工具源码沿用仓库 [MIT 许可](../../LICENSE)。

## 校验和提取

先按[校验表](../SHA256SUMS.txt)核对下载的 EXE。下面的命令适用于已信任的文件，在 PowerShell 中执行。提取目录必须不存在。

```powershell
$exe = '.\BiliUWP-Native-3.10.9.4-Windows-x64-x86.exe'
Start-Process -FilePath $exe -ArgumentList '--extract .\payload' -Wait -PassThru
Start-Process -FilePath $exe -ArgumentList '--verify-only' -Wait -PassThru
```

- `--extract` 只校验并解出内嵌文件，可检查各组件的签名、许可和[原始文件散列](payloads.json)。
- `--verify-only` 在临时目录中校验内嵌压缩包，读取本机架构、已注册应用与框架，解析对应架构的依赖清单。不会导入证书或安装。退出码 0 表示预检通过，无法据此证明完整部署一定成功。
- 直接启动才显示许可和安装确认。安装时仅在缺少对应证书时请求提升 Windows 证书工具的权限。脚本按进程使用 RemoteSigned，不修改系统持久策略。应用安装交给 Windows 部署服务。

## 重新封装

开发者可使用 Python 3 和 Windows .NET Framework 自带的 C# 编译器。对照清单确认输入文件来自可信来源。安装脚本固定了本项目历史证书的摘要和指纹。自行构建并签名的应用需要使用自己的身份、证书与对应校验值，勿冒用原发布者。

```powershell
python .\build.py .\payload 3.10.9.4 .\local-test.exe
```

构建脚本读取指定目录的配套文件和本目录的 Install.ps1、Setup.cs，重新生成封装。输出的 EXE 未签名，编译时间及工具版本等可能导致外层摘要变化。请逐个核对内部文件。历史 MSIX 已签名，改动内部内容会使其签名失效。

## 依赖核查线索

- 还原记录包括 VLC.MediaElement 和 libVLCX 3.1.0.1。对应缓存的 x64 libvlc.dll 文件版本为 3.0.4，可查阅 [VideoLAN 的 3.0.4 代码归档](https://download.videolan.org/pub/videolan/vlc/3.0.4/)及 [VLC WinRT 工程](https://code.videolan.org/videolan/vlc-winrt)。
- [SYEngine 历史镜像](https://github.com/mematrix/SYEngine)及 [NuGet 包](https://www.nuget.org/packages/SYEngine.uwp/1.0.7)可用于对照组件。无法根据文件版本确认完整的构建参数、插件及对应源码。
- 其他依赖见[第三方说明](../../NOTICE.md)。早期文档内的 Install.cmd 与校验值针对当时的交付 ZIP，不适用于此次离线 EXE。
