# 3.10.9.13 安装与增量更新说明

本项目为独立维护的非官方社区 fork，自签名证书指纹为 `15033EC71C0DFE43EEA266A92E43442DD6AD7DA7`，包身份 `BiliUWP.NativeRepair`，发布者 `CN=BiliUWP Native Repair`。

## 首次安装 / 从未带更新功能的老版本迁移

此前发布的 3.10.9.5～3.10.9.12 都没有内置更新检测代码，因此老版本无法自己“点检查更新”升到本版。第一次必须手动安装本版（或从本版开始以后的版本）：

1. 下载 `BiliUWP-Native-3.10.9.13-Windows-x64-x86.exe` 双击确认，或解压安装包运行 `Install.cmd`。
2. 也可以下载本 Release 中对应架构的 `BiliUWP-x64.msix` 或 `BiliUWP-x86.msix`，使用系统安装窗口原地覆盖安装。
3. 包名与签名证书与此前修复版一致，覆盖安装不会卸载旧包、不清除应用数据，登录 Cookie 与设置全部保留（请勿先卸载旧版再装，卸载会清除应用数据）。

## 从 3.10.9.13 起的后续更新

- 每次启动应用后自动检测更新；点击左侧栏左下角「检查更新」可随时手动检测。
- 检测到新版本后弹窗完整显示所有未更新版本的更新日志（最新版本在最上方）。
- 点击「增量更新」会优先通过系统 **App Installer** 调用 `.appinstaller` 差量源：系统按 BlockMap 只下载变化的块（GitHub Releases 已支持 HTTP Range），原地覆盖安装，不重打包、不改变签名。
- 若系统未安装 App Installer 桌面应用（如部分精简系统/LTSC），自动改用对应架构的 `.msix` 下载并校验 SHA-256 后调起安装。

## 国内线路配置（无第三方反代）

更新清单位于仓库 `docs/update/manifest.json`（客户端通过 raw 与 API 双链路并发读取）：

- `manifestMirrors`：填写境内官方平台（如 Gitee、GitCode）托管的同一个 `manifest.json` 原始地址，客户端将优先从国内地址获取清单。
- `assets.<版本>.<架构>.mirrors`：填写同一 MSIX 在境内官方平台的附件直链。填入后客户端下载与差量 `.appinstaller` 地址都会**优先使用国内镜像**，失败自动回退 GitHub 官方链接。
- 镜像托管的包必须与 GitHub 发布的 MSIX 字节完全相同（同一签名文件原样同步），这样系统 BlockMap 与签名校验均能通过。
