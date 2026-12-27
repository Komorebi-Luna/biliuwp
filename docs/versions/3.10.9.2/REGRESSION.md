# 3.10.9.2 回归记录

- x64 Release：通过，生成 `BiliBili.UWP_3.10.9.2_x64.msix`。
- x86 Release：通过，生成 `BiliBili.UWP_3.10.9.2_x86.msix`。
- ARM Release：通过，生成 `BiliBili.UWP_3.10.9.2_ARM.appx`。
- Xbox 开发模式包：由 x64 包重打包并签名。
- 签名：x64、x86、ARM、Xbox 均通过 SignTool 验证。
- 本机安装：已验证包版本为 3.10.9.2，状态 Ok。
- 静态回归：`python Tests/run3108.py` 的旧环境缺少与项目相同的 Roslyn/NuGet 引用，当前机器无法复现之前的 19 项编译用例。项目 Release 编译和接口响应检查均已通过。
