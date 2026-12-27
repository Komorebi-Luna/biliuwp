# 3.10.9.0 与 3.10.9.1

两个版本分别对应仓库标签 v3.10.9.0 和 v3.10.9.1。选择相应标签即可获取当时的桌面源码、应用内更新日志和测试程序。本目录保存两次迭代的修改记录及最终版验证结果。SHA256 清单对应本地打包的交付文件，GitHub 自动生成的压缩包有不同的目录名和时间戳。

## 实验版构建差异

请在独立副本中操作，使用与标签对应的桌面项目。应用签名需自行准备，请同时核对发布者和包标识。

- Xbox 开发模式版使用相同的 x64 Release 产物。用 Windows SDK MakeAppx 解开安装包，将 Xbox-Manifest.xml 作为 AppxManifest.xml 替换原清单，重新打包并签名。
- Mobile ARM32 使用 Mobile-overrides.zip 中的 9 个文件覆盖同版本源码。下载 [NSDanmaku 源码](https://github.com/xiaoyaocz/NSDanmaku/tree/8a0fcd0ea0cad964b49c793d8618d2e68a48174a)，将其中 NSDanmaku 子目录放在解决方案根目录。原项目和第三方依赖的授权范围分别以各自作者的声明为准。
- 在 NSDanmaku.csproj 中设置 TargetPlatformVersion 为 10.0.19041.0，TargetPlatformMinVersion 为 10.0.15063.0。将 Microsoft.NETCore.UniversalWindowsPlatform、Microsoft.Toolkit.Uwp.UI.Controls、Newtonsoft.Json 依次设为 6.2.14、3.0.0、13.0.3。用 README 中的 MSBuild 命令将 Platform 改为 ARM，直接还原和构建 BiliBili.UWP.csproj。

实验包尚未在对应设备上测试。安装包、签名证书和构建缓存均不随本次提交发布。
