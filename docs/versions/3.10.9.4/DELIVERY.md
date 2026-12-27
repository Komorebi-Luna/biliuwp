# 3.10.9.4 安装与构建

## Windows 桌面

Windows 10 1809 或更新版本。解压桌面安装包到独立目录，保留 Dependencies，运行 Install.cmd。已有修复版可以直接升级，无需卸载。首次安装请核对来源和证书指纹（15033EC71C0DFE43EEA266A92E43442DD6AD7DA7）。自签名证书仅用于本修复版，不是商店签名。源码构建时请自行准备签名证书。

## Xbox 开发模式

以桌面 x64 Release 编译结果为基础，通过 Windows SDK MakeAppx 解包，使用本目录的 Xbox-Manifest.xml 替换 AppxManifest.xml 后重新打包签名。清单声明 Windows.Xbox 17763，移除桌面协议注册、文件关联、摄像头、图片库与可移动存储能力。开发模式中通过 Device Portal 部署，按需添加 x64 依赖。零售模式未验证。

## Windows 10 Mobile

ARM32，系统版本下限 15063。在单独的 v3.10.9.4 源码副本上解压 Mobile-overrides.zip 并覆盖 9 个文件。按照 [此前的依赖说明](../3.10.9.1/README.md) 放置相同提交的 NSDanmaku 项目并设置版本。以 Release、ARM 还原和编译 BiliBili.UWP.csproj。开发者模式下按需安装 ARM 依赖和受信任的签名包。

两个实验平台均需实机验证登录、遥控或触屏、硬件解码、后台任务及离线文件访问。请保留原项目和依赖的授权说明。仓库不包含签名私钥。
