# 3.10.9.12 安装与构建

本项目是基于 xiaoyaocz/biliuwp 的独立非官方修复版，与哔哩哔哩官方无隶属、合作或背书关系。应用由项目自签名证书签署，非商店签名。证书指纹为 `15033EC71C0DFE43EEA266A92E43442DD6AD7DA7`。

## Windows 桌面安装

支持 Windows 10 1809 及以上和 Windows 11，最低目标系统 `10.0.17763.0`。

1. 推荐直接双击离线安装包 `BiliUWP-Native-3.10.9.12-Windows-x64-x86.exe`，阅读说明并确认；程序自动选择 x64 或 x86 并附带依赖，无需卸载旧版。
2. 也可以使用 `01_安装包` ZIP：完整解压后保留 `Dependencies` 目录，运行 `Install.cmd`（内部调用 `Install.ps1 -Version 3.10.9.12`）。若旧版正在运行请先正常退出。
3. 首次安装可能需要管理员确认，将证书加入本机“受信任人”。EXE 外层未签名，内部 MSIX 已签名并验签。

## 源码与构建

源码 ZIP 对应标签 `v3.10.9.12`。使用 Visual Studio 2022 的 UWP 工作负载、Windows SDK 10.0.19041.0 和 NuGet 依赖构建，分别编译 `BiliBili.UWP.csproj` 的 Release x64 与 Release x86。安装器源码位于 `docs/installer`。签名私钥不在源码包中。
