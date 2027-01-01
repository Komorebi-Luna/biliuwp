# BiliUWP Native · 非官方 Windows 客户端

> **本项目与哔哩哔哩官方无关。** 由 [Komorebi-Luna](https://github.com/Komorebi-Luna) 独立维护，基于 [xiaoyaocz/biliuwp](https://github.com/xiaoyaocz/biliuwp) 的社区 fork。与哔哩哔哩及其关联公司无隶属、合作或代言关系，未获官方认证或背书。

原生 UWP 客户端，保留 XAML 界面、系统播放器、弹幕、分集和离线回放。历史接口可能失效。请遵守平台协议、内容版权和访问限制，仅在获准范围内使用。

## [下载 Windows 离线安装包 · 3.10.9.16 · x64 / x86](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.13/BiliUWP-Native-3.10.9.16-Windows-x64-x86.exe)

从本版起客户端内置自动检测更新：每次启动自动检测，左下角「检查更新」可手动检测；应用内更新优先通过系统 App Installer 块级差量下载并原地覆盖（保留数据与登录状态），不下载全量 EXE。

适用于常规 Windows 10 1809 及以上和 Windows 11。[核对 SHA-256](docs/SHA256SUMS.txt) 后双击 EXE，阅读许可并确认。程序自动选择架构、补齐随包附带的依赖。无需另装运行库、商店安装程序或开发工具。

> [!IMPORTANT]
> EXE 外层未签名，内含原始自签名 MSIX。首次安装需管理员同意将证书加入本机“受信任人”，信任会在卸载后保留。证书指纹为 `15033EC71C0DFE43EEA266A92E43442DD6AD7DA7`。不信任来源或系统拦截时请停止安装。
>
> 历史版本仍有第三方授权入口，可能向外站传递账号信息。**请勿授权 BiliPlus，建议免登录使用。**

[安装、升级和卸载](docs/INSTALL.md) · [隐私与账号风险](PRIVACY.md) · [第三方许可与权利反馈](NOTICE.md) · [上游 MIT 许可](LICENSE)

## 历史版本

版本号链接至发布说明。源码 ZIP 来自现有 Git 标签，安装程序单独提供。[全部 Releases](https://github.com/Komorebi-Luna/biliuwp/releases) · [安装工具源码](docs/installer) · [发布检查清单](docs/RELEASING.md)

| 版本 | Windows 桌面 | 源码 | 主要变化 |
| --- | --- | --- | --- |
| [3.10.9.16](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.16) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.16/BiliUWP-Native-3.10.9.16-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.16.zip) | 更新弹窗水平居中修复 |
| [3.10.9.15](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.15) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.15/BiliUWP-Native-3.10.9.15-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.15.zip) | 原生弹窗居中显示 |
| [3.10.9.14](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.14) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.14/BiliUWP-Native-3.10.9.14-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.14.zip) | 加宽更新弹窗、多链路修复 |
| [3.10.9.13](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.13) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.13/BiliUWP-Native-3.10.9.13-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.13.zip) | 自动检测更新与差量增量安装 |
| [3.10.9.12](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.12) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.12/BiliUWP-Native-3.10.9.12-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.12.zip) | 图文长文动态解析与详情补全 |
| [3.10.9.11](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.11) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.11/BiliUWP-Native-3.10.9.11-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.11.zip) | 动态三栏、发布动态和首页缓存 |
| [3.10.9.10](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.10) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.10/BiliUWP-Native-3.10.9.10-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.10.zip) | 更新日志标题修复 |
| [3.10.9.9](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.9) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.9/BiliUWP-Native-3.10.9.9-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.9.zip) | 自定义倍速、空间背景和字幕语言 |
| [3.10.9.8](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.8) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.8/BiliUWP-Native-3.10.9.8-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.8.zip) | 字幕串台与连播修复 |
| [3.10.9.7](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.7) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.7/BiliUWP-Native-3.10.9.7-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.7.zip) | 动态单列、倍速与字幕修复 |
| [3.10.9.6](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.6) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.6/BiliUWP-Native-3.10.9.6-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.6.zip) | 动态页整页三栏布局修正 |
| [3.10.9.5](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.5) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.5/BiliUWP-Native-3.10.9.5-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.5.zip) | 图片评论、动态表情与三栏布局 |
| [3.10.9.4](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.4) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.4/BiliUWP-Native-3.10.9.4-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.4.zip) | 专栏图文、活动状态和分页 |
| [3.10.9.3](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.3) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.3/BiliUWP-Native-3.10.9.3-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.3.zip) | 直播选轨、放映厅与排行榜 |
| [3.10.9.2](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.2) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.2/BiliUWP-Native-3.10.9.2-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.2.zip) | 直播、番剧和缓存画质 |
| [3.10.9.1](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.1) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.1/BiliUWP-Native-3.10.9.1-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.1.zip) | 动态首屏和分页重试 |
| [3.10.9.0](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.9.0) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.9.0/BiliUWP-Native-3.10.9.0-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.9.0.zip) | 直播昵称、空间双列和离线索引 |
| [3.10.8.0](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.8.0) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.8.0/BiliUWP-Native-3.10.8.0-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.8.0.zip) | 分集加载与下载画质 |
| [3.10.7.0](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.7.0) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.7.0/BiliUWP-Native-3.10.7.0-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.7.0.zip) | 直播关注、礼物面板和番剧交互 |
| [3.10.6.0](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.6.0) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.6.0/BiliUWP-Native-3.10.6.0-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.6.0.zip) | 直播互动、追番分页和扫码预览 |
| [3.10.5.0](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.5.0) | [离线安装](https://github.com/Komorebi-Luna/biliuwp/releases/download/v3.10.5.0/BiliUWP-Native-3.10.5.0-Windows-x64-x86.exe) | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.5.0.zip) | 扫码登录、画质选择、追番和动态接口 |
| [3.10.4.0](https://github.com/Komorebi-Luna/biliuwp/releases/tag/v3.10.4.0) | **仅源码** | [ZIP](https://github.com/Komorebi-Luna/biliuwp/archive/refs/tags/v3.10.4.0.zip) | 早期播放及下载含第三方解析回退，存在凭据外传风险，请勿部署。 |

本次只整理历史版本的发布方式。Xbox 开发模式和 Windows 10 Mobile 留有实验构建记录，不适用桌面安装程序。下方历史测试文档中的 ZIP、脚本和校验值属于当时的交付文件。

## 版本记录

### 3.10.9.16（2027-01-01）

- 修复更新弹窗水平偏左问题：不再修改 `ContentDialog` 的 `MaxWidth` 与默认宽度资源，交由原生弹窗模板按内容宽度自动居中显示。
- 保留加宽日志区域、浅色/深色主题配色、自动/手动检测与系统差量原地覆盖升级。

[安装说明](docs/versions/3.10.9.16/DELIVERY.md)

### 3.10.9.15（2027-01-01）

- 修复更新弹窗位置偏到左上角的问题：改用原生 `ContentDialog` 承载 `UserControl` 内容，由系统原生弹窗居中显示，保持加宽布局与主题配色。
- 保留自动/手动检测更新、多版本完整日志最新在上、多链路清单、App Installer 差量原地覆盖安装。

[安装说明](docs/versions/3.10.9.15/DELIVERY.md)

### 3.10.9.14（2027-01-01）

- 加宽更新日志弹窗并解除系统默认宽度上限，修复日志文字溢出弹窗外框被截断的问题。
- 修正多链路竞速等待与 `Task.WhenAny` 判断问题，更新请求关闭代理自动探测（避免无代理环境下 WPAD 导致连接失败）。
- 保留每次启动自动检测、左下角手动检测、跨多版本完整日志按最新在上方显示，以及系统 App Installer 差量原地覆盖升级。

[安装说明](docs/versions/3.10.9.14/DELIVERY.md)

### 3.10.9.13（2027-01-01）

- 每次启动自动检测新版本；左下角新增「检查更新」按钮支持手动检测。
- 首次打开默认弹出当前最新版本完整更新日志；检测出新版本时弹窗完整列出所有未更新版本的更新日志，最新版本在最上方。
- 更新弹窗主题配色跟随软件整体风格（自动适配浅色/深色主题）；多链路并发拉取 GitHub 更新清单，支持失败回退。
- 增量更新优先调用系统 App Installer 按 BlockMap 差量下载（只拉取变化的块），原地覆盖保留数据与登录状态；无差量组件时回退单架构包（带多链路测速、断点续传与 SHA-256 校验）。
- 国内线路优先通过清单 `mirrors` / `manifestMirrors` 配置境内官方镜像（Gitee/GitCode 等），不内置任何第三方加速反代。

[安装说明](docs/versions/3.10.9.13/DELIVERY.md)

### 3.10.9.12（2027-01-01）

- 修复部分图文/长文动态在列表中显示为空白并提示“暂不可见”、只能在浏览器查看的问题。
- 动态流和空间动态请求补充 `features=itemOpusStyle,itemProfileStyle` 参数；卡片解析支持图文长文标题、正文、内嵌表情和图片。
- 对仍未能展开的公开卡片自动请求详情接口补全，原转发内容为空时同样补全，补全后保留点赞/评论/转发数。
- 区分仅粉丝可见、审核中、已删除与普通加载失败提示；确实受限内容仍可浏览器查看。

[原因分析](docs/versions/3.10.9.12/ANALYSIS.md) · [验证记录](docs/versions/3.10.9.12/REGRESSION.md) · [安装说明](docs/versions/3.10.9.12/DELIVERY.md)

### 3.10.9.11（2026-12-29）

- 动态页在宽屏上分成个人信息与关注直播、编辑与动态、社区中心与全站热搜三栏。小窗口可通过「直播」「热搜」打开侧栏，再点「返回动态」。
- 在动态页直接写文字，点「发布」提交。发布结果不明确时保留正文，请先核实自己的动态以免重复发送。图片和更多选项保留原有入口。
- 关注栏支持触摸滑动、鼠标拖动、滚轮和左右按钮。向右靠近末尾自动加载下一页，点头像看该作者最近动态。点顶部作者条或「综合」取消筛选。列表读到末尾后停止。
- 空间动态遵循宽屏双列开关，内容区达到 840 个有效像素时分两列。修复话题编号被清空的问题，旧接口没有内容时提供搜索或网页入口。
- 常规设置默认显示中、英、日、韩字幕。其他语言填写语言代码，如 es,fr,th。字幕菜单在打开下一视频或点击「重新加载字幕」时更新。原有字幕与当前分集的匹配校验仍然生效。
- 默认启动时刷新首页推荐。在「设置 → 常规/外观」关闭此开关后，保留本机同账号的推荐列表及停止滚动时的位置。改变窗口宽度时尽量定位到上次可见的卡片。缓存不可用时重新获取推荐。此项只影响首页推荐，手动刷新继续生效。

[验证记录](docs/versions/3.10.9.11/REGRESSION.md) · [安装说明](docs/versions/3.10.9.11/DELIVERY.md)

### 3.10.9.10（2026-12-29）

- 修复「设置 → 更新日志」缺少 3.10.9.5 标题的问题。原先误列在 3.10.9.6 下的十条记录已归回 3.10.9.5，同时恢复 3.10.9.6 的动态页整页布局说明。
- 3.10.9.9 的功能保持不变。为让已安装该版本的电脑能正常覆盖升级，末位版本号递增至 10。

[验证记录](docs/versions/3.10.9.10/REGRESSION.md) · [安装说明](docs/versions/3.10.9.10/DELIVERY.md)

### 3.10.9.9（2026-12-29）

- 上一集、播放或暂停、下一集位于底栏中央。两侧使用等宽区域，空间不足时让辅助操作进入更多菜单。紧凑模式保留中央按钮。
- 点播放器的「倍速」，在列表上方输入 0.5 到 4 的数字，点「＋」或按回车保存并切换。常用预设保留，从下往上递增。自定义档位最多保存 24 个，保留两位小数，相同倍速不会重复添加。点「×」可移除自定义档位，移除正在使用的档位会回到 1×。
- 投稿与动态页共用空间背景。点空间头图左上方的图片按钮可实时调整，也可在「设置 → 常规/外观」更改。透明度 0% 显示原图，100% 隐藏，初始值 82%。共用本机设置，支持原来的本地图选项。高对比度模式下隐藏背景。
- 字幕列表核对视频和分集编号，自动选择未标记为 AI 的中文轨。AI 识别和其他语言可在字幕菜单手动启用。读取失败可点「重新加载字幕」。切换视频清空旧文本，字幕重叠时优先显示较晚开始的一句。下载字幕文件时不附带登录 Cookie。
- 播放器只能控制独立字幕轨。画面内压制的字幕不能单独关闭，平台未提供的字幕和错误的转写内容无法由客户端补全或纠正。

[验证记录](docs/versions/3.10.9.9/REGRESSION.md) · [安装说明](docs/versions/3.10.9.9/DELIVERY.md)

### 3.10.9.8（2026-12-29）

- 字幕列表和字幕正文都按当前分集检查。换集或进入互动视频新分支后清空上一段的菜单，忽略过期响应。关闭播放器时停止字幕计时器。
- 修复相同字幕隔一段时间再次出现时不显示的问题。暂停后拖动进度条也更新字幕，两个字幕交界点显示新一句。
- 修复连播倒计时期间手动选集后又跳一集的问题。倒计时结束时若播放器已在重播，也不会跳转。
- 切换分集、画质或缓存文件时检查请求是否仍对应当前选择，防止后返回的旧结果覆盖当前内容。
- 修正工具栏倍速菜单顺序，靠下为 0.5×，靠上为 4×。重新建立控件时保留选中倍速，过滤 NaN 和无穷大，保留播放设置中的手动输入和预设选项。

[验证记录](docs/versions/3.10.9.8/REGRESSION.md) · [安装与源码说明](docs/versions/3.10.9.8/DELIVERY.md)

### 3.10.9.7（2026-12-29）

- 动态页恢复居中单列显示，避免宽窗口下内容左移和横向滚动。
- 播放器倍速改为竖向调节，支持当前页面直接输入数值和选择常用倍数。
- 字幕加载绑定当前视频，避免快速切换视频后显示上一条视频的字幕。
- 直播关注栏和分区栏显示横向滚动条。
- 视频和番剧简介展开时隐藏“复制全文”，折叠后恢复显示。
- 背景图默认使用铺满窗口的等比裁剪，修正旧设置导致的自然尺寸缩放。

[验证记录](docs/versions/3.10.9.7/REGRESSION.md)

### 3.10.9.6（2026-12-28）

- 动态页改为整页宽度显示，宽窗口下完整呈现左侧个人资料、中间动态流和右侧热门推荐；点击右侧推荐视频后在右栏打开详情，切回动态页恢复整页布局。

[验证记录](docs/versions/3.10.9.6/REGRESSION.md) · [历史构建记录](docs/versions/3.10.9.6/DELIVERY.md)

### 3.10.9.5（2026-12-28）

- 评论支持显示图片缩略图，点击可查看大图。
- 动态正文支持内嵌表情与富文本链接；修正纯图片、转发及多种卡片显示为空白的问题，不可见内容给出提示。
- 动态操作栏常显点赞、评论和分享图标及计数，支持直接点赞和复制分享链接。
- 个人空间头图改为读取用户自定义头图，读取失败保留默认图。
- 历史记录显示精确到分钟的时间和观看进度，并增加半透明空间头图背景。
- 视频详情补全标签（tag）显示。
- 播放器工具条新增倍速、字幕和选集按钮；字幕改读新版接口，单集或多集自动显示选集入口。
- 直播分区扩展到全部分区，包含主机游戏等；修正分区标题显示为网址编码的问题。
- 直播关注头像栏支持左右拖动和两端箭头翻动。
- 动态页按网页版改为三栏布局：左侧个人资料、关注与快捷入口，中间动态流，右侧热门推荐，窄窗口自动收起侧栏。

[验证记录](docs/versions/3.10.9.5/REGRESSION.md) · [历史构建记录](docs/versions/3.10.9.5/DELIVERY.md)

### 3.10.9.4（2026-12-27）


- 专栏阅读器直接显示新版公开图文页中的文字和图片，支持选取复制。复杂卡片、旧版文章或受限内容可通过右上角的地球按钮在浏览器查看。
- 专栏列表兼容多种封面字段，无横幅时收起占位区域。
- 活动中心根据起止时间显示未开始、进行中或已结束。刷新时重新加载第一页，到达末页后停止请求。

[验证记录](docs/versions/3.10.9.4/REGRESSION.md) · [历史构建记录](docs/versions/3.10.9.4/DELIVERY.md)

### 3.10.9.3 历史记录

- 直播默认请求原画。菜单列出当前编码可选的清晰度，选中项反映服务端实际返回结果。切换线路只在同一档位和编码内进行。
- 贡献榜读取更多头像字段，缺少头像时使用默认图。醒目留言（Super Chat）按互动消息显示金额和正文，关闭礼物显示时仍可接收。
- 关注主播页新增正在直播的头像栏和封面卡片，房间缺少封面时依次尝试关键帧、其他封面和头像。
- 个人空间宽屏双列模式按卡片高度补齐较短的一列。常规设置可选择等比大封面、空间背景和快速导航插画。
- 放映厅支持新版筛选字段和文字排序。全站、原创两个入口分别选择对应榜单，显示点赞数，移除接口不再支持的周期选项。
- 专栏提供浏览器按钮和地址复制。活动详情通过默认浏览器打开，并兼容缺少电脑端地址的活动。
- 整理应用内更新日志，补回 3.10.9.1 的独立记录。保留旧标签，使用新版本号解决 3.10.9.2 同号安装包不能覆盖的问题。
- 分别为 Windows.Xbox 和 Windows.Mobile 生成实验包。

清晰度取决于房间、账号和可用线路。醒目留言与视频充电、普通礼物是不同事件。未验证其他付费消息或实际付款流程。

[验证记录](docs/versions/3.10.9.3/REGRESSION.md) · [安装和实验平台构建说明](docs/versions/3.10.9.3/DELIVERY.md)

### 3.10.9.2 历史记录

01、直播间切换到现行 `getRoomPlayInfo` 接口，按服务端返回的清晰度重新选轨，降低旧接口导致的 480P 问题。

02、直播贡献榜补充用户头像字段，并识别 `SUPER_CHAT_MESSAGE` 醒目留言，沿用互动列表展示充电弹幕。

03、番剧/电影索引迁移到现行 `pgc/season/index` 接口，修复放映厅和部分详情加载失败，兼容旧返回结构。

04、专栏统一使用当前 `read/cv` 页面，移除已下线的旧专栏路由转换，减少白屏。

05、活动中心更换现行接口，排行榜区分全站与原创榜，避免两个入口显示相同数据。

06、缓存列表显示实际缓存画质并标记“已缓存”，下载记录保存画质编号，离线播放继续按分集轨道选择。

07、播放器倍速范围扩展到 0.5～4.0 倍，设置中可用 0.05 步进自定义，兼容不支持倍速的旧系统。

08、个人空间支持应用内/浏览器打开，投稿和动态视频增加右键菜单，空间背景可切换为本地淡化图。

09、动态卡片增加大卡片选项和响应式双列布局，窗口放大时同步调整内容区，修复测量循环造成的卡顿风险。

10、简介默认折叠，提供展开、收起和复制全文。背景和导航插画加载失败时不再阻塞页面。

11、首页、空间和播放器的异步背景、窗口缩放与列表刷新增加失败保护，减少拖动窗口卡死和旧请求覆盖。

原标签保留该版源码。应用内更新说明在标签之后的提交 460a7ce 中补充，3.10.9.3 已修正显示顺序。已安装同号测试包时请直接升级。

### 3.10.9.1 历史记录

- 复用个人空间首屏动态，避免重复请求和空分页参数。
- 加载失败或列表为空时可重试，切换用户后忽略旧响应。
- 调整双列动态卡片的绑定和间距，改善旧系统兼容性。

### 3.10.9.0 历史记录

Ver 3.10.9.0  UWP 修复版  2026-12-27

01、直播互动区兼容多种昵称字段，历史弹幕和实时弹幕统一显示发言人。缺少昵称时显示“观众”。

02、历史弹幕补充可用的粉丝牌，按消息编号去重，保留不同观众发送的相同内容。

03、设置 → 视频/直播可选 1080P60 或 1080P+，统一普通视频和番剧的播放、下载标签。两档同时可用时另标高帧率或高码率，实际轨道不变。

04、个人空间动态默认使用淡化的空间头图，可在设置 → 常规/外观关闭。高对比度模式下自动隐藏背景。

05、常规/外观新增“空间动态显示更多内容”，可用宽度达到 1000 时按时间顺序双列显示，窄窗自动回到单列。

06、动态正文、转发文字支持选取复制，部分活动卡片可在浏览器查看原动态。

07、下载任务记录预期文件，整集传输成功后通知列表刷新，合并并发刷新请求，避免旧结果覆盖新列表。

08、统一启动索引、已完成列表和本地播放的轨道识别，兼容旧版番剧音视频分轨。排除传输中、缺轨和空文件。

09、离线目录按分集容错，损坏的封面不再中断扫描。信息缺失时尝试从目录恢复编号，保留原文件。

10、修正番剧任务创建失败仍计入成功的问题，离线连续播放逐集使用各自的格式和剧集编号。

### 3.10.9.0 回归测试

还原依赖后运行 `python Tests/run3108.py`，覆盖画质别名、弹幕昵称、离线轨道选择及旧版播放用例。

### 3.10.8.0 历史记录

Ver 3.10.8.0  UWP 修复版  2026-12-27

01、番剧详情在后台解析，批量读取观看记录，长剧集列表按可见区域加载，评论选集延后初始化。

02、番剧下载使用当前登录状态和分集编号，按首个选中分集读取实际画质，逐集核对音视频轨道。

03、处理清晰度不匹配和部分加入失败，提示会员、片源或格式限制，不再把低清任务标为高清。

04、设置 → 视频/直播新增简洁、详细和平台原名，分别标明 1080P60 高帧率与 1080P+ 高码率。

05、设置 → 常规/外观新增方形与圆形头像，应用于评论、动态、用户空间和直播等页面。

06、直播互动列表读取平台下发的行内表情及图片弹幕，图片缺失时保留原文字。

07、分区首页移除四条上限和空白横幅，支持加载更多、去重，子分区按需读取。

08、首页和发现页统一扫码入口，相机启动、取帧与关闭串行执行，异常可重试。

09、话题中心改用现行话题接口，显示简介、浏览和讨论数据，支持分页和浏览器查看详情。

10、修复钱包余额及硬币记录旧接口失效，未登录或缺少数据时给出提示。

11、首页推荐与热门视频右键菜单新增“在浏览器打开”。

12、优化下载期间切页、列表刷新和播放快退边界处理，减少异步任务引发的错误。

13、增加 Xbox 开发模式实验支持，优化手柄焦点、播放暂停、快进快退和单窗口导航。


    
### 3.10.8.0 回归测试

在 VS 开发人员终端中还原依赖后运行 python Tests/run3108.py。附加 --online 可只读测试分区、话题和番剧可用画质，网络数据会变化。可设置 CSC 指定 Roslyn csc.exe，NUGET_PACKAGES 指定包缓存。用例编译项目中的适配器和相关模型字段，不需要真实用户令牌。界面验证范围见测试报告。

### 3.10.7.0 历史记录

Ver 3.10.7.0  UWP 修复版  2026-12-27

01、直播关注改用网页登录状态，按开播状态分组，支持翻页、去重和重试。

02、按直播间读取礼物面板，合并房间与基础配置，按平台顺序展示图标、名称和价格。

03、礼物背包改用新版接口，兼容长背包编号，分开提示未登录、空背包与请求失败。

04、礼物与背包加载互不阻塞，读取异常在面板内提示，不再打断直播。

05、番剧播放、弹幕与收藏计数改为 64 位，解决热门作品无法切换的问题。

06、番剧详情使用官方剧集资料，恢复简介、地区、声优和制作人员，移除失效的补充请求。

07、切换番剧时清空上一部内容并忽略旧请求，下载清晰度单独加载。

08、个人空间修正投稿封面地址，兼容完整链接和省略协议的链接。

09、二级评论新增圆形头像，点击头像或昵称可进入该用户空间。

10、视频和番剧简介默认可选中，支持右键复制、Ctrl+C 和一键复制全文。

11、个人空间主动读取首屏投稿，兼容带“万”的播放和弹幕数，防止跨用户显示旧列表。


    
### 3.10.7.0 回归测试

在 VS 开发人员终端中还原依赖后运行 python Tests/run3107.py。附加 --online 可只读测试公开番剧资料和礼物列表，网络数据会变化。可设置 CSC 指定 Roslyn csc.exe，NUGET_PACKAGES 指定包缓存。用例编译项目中的适配器和相关模型字段，不需要真实用户令牌。界面验证范围见测试报告。

### 3.10.6.0 历史记录

Ver 3.10.6.0  UWP 修复版  2026-12-27

01、更新日志改为整窗居中，长内容纵向滚动，设置页保留完整版本历史。

02、首页推荐卡片恢复右键和长按菜单，可打开视频、稍后再看、复制链接或本次隐藏。

03、稍后再看改用现有网页登录授权，保留添加结果提示。

04、番剧首页和我的追番兼容文字、空值及对象格式的观看进度，兼容长分集编号。

05、追番和追剧新增“全部”，首屏自动读取，支持同页重试、分页去重和分类更新。

06、直播推荐的“查看更多”改用原生热门直播、最新开播列表，直接进入桌面直播间。

07、频道“新歌热榜”改用官方 PC 页面，窄栏可切换适应窗口和原始大小，页面独立运行，失败可重试或用浏览器打开。

08、主播资料独立加载，修正等级颜色解析、长 UID、头像、认证信息和关注按钮状态。

09、直播间从房间信息读取人气，补充标题、分区和简介，未提供的资料不再留空占位。

10、直播互动改用加密 WebSocket，按包解析压缩弹幕，读取近期消息并提示连接异常。

11、直播间退出时释放连接和屏幕常亮请求，互动记录超限后逐条清理。

12、扫码预览与二维码解码分开处理，提示取帧失败，退出后忽略迟到结果。登录码请用手机客户端确认。

13、直播贡献榜默认显示在线贡献，保留七日榜、粉丝榜。舰队合并前三名与普通列表，区分空榜与请求失败。



### 3.10.6.0 回归测试

在 VS 开发人员终端中还原依赖，使用 Python 3 运行 python Tests/run3106.py。如需对公开列表做只读测试则添加 --online。脚本从实际项目中提取对应的追番模型，链接扫码解码、链接解析和直播包解析代码。CSC 可指定 Roslyn csc.exe，NUGET_PACKAGES 可指定还原目录。脚本只覆盖部分逻辑，实机结果与边界见测试报告。NativeApiSmoke.cs 是更早版本保留的参考程序，不作为本次测试依据。

### 3.10.5.0 历史记录

* 登录：改用新版网页扫码登录（`passport-login/web/qrcode/*`）+ 内置网页登录（Edge 兼容的快速登录页），Cookie 持久化到应用设置并同步到 `Windows.Web.Http` Cookie 容器与所有 API 请求；登录后通过 `x/web-interface/nav` 校验并保存头像、昵称、UID、会员状态。
* 扫码相机：改用低延迟拍照识别（不中断预览），修复预览黑屏；退出页面时正确释放 `MediaCapture`/`LowLagPhotoCapture` 与定时器。
* 清晰度：所有播放地址请求携带登录 Cookie 与 buvid，普通视频使用 `fnval=4048&fourk=1`，番剧改用 `pgc/player/web/playurl`（DASH/MP4），清晰度列表按服务端实际返回的音视频轨生成，高清晰度可切换；移除第三方解析回退（遵守平台授权与地区限制）。
* 番剧：`episodesModel.cid` 改为 `long` 修复大 cid 溢出闪退；我的追番改用 `x/space/bangumi/follow/list`；番剧首页/新番推荐/国漫推荐/放送表改用 `pgc/season/index/result`、`pgc/web/rank/list`、`pgc/web/timeline`。
* 首页：移除用前三个视频封面冒充 Banner 的逻辑；刷新改用新的 `fresh_idx` 批次并回到顶部；刷新按钮常显。
* 频道/分区：频道页不再调用已下线的 `app.bilibili.com/x/channel/*`；分区视频改用 `x/web-interface/newlist`，子分区退回 `ranking/region`，标签使用 `x/tag/hots`。
* 直播：直播首页改用 `room/v1/room/get_user_recommend`、`Area/getList`、`Area/getRecList`，隐藏不存在的 Banner/小时榜并避免数组越界；直播间信息改用 `room/v1/room/get_info`、`Master/info`；分区列表/房间列表改用公开接口。
* 个人空间：改用 `x/web-interface/card` + `x/relation`；投稿列表使用 `x/space/wbi/arc/search`，失败时从空间动态中的视频提取。
* 动态：新增原生 `ModernDynamicControl` 渲染 `x/polymer/web-dynamic/v1/feed/all` 与 `feed/space`（支持转发、图片、视频卡片、专栏/番剧卡片）；热门沿用仍可用的旧推荐接口。修复 `MessageCenter.SendLogined` 空引用。
* 评论：主评论改用 `x/v2/reply/wbi/main`（WBI 签名 + buvid），楼中楼用 `x/v2/reply/reply`；点赞、回复、删除改为 Cookie + `csrf`；登录后显示接口返回的 `IP属地`。
* 收藏/历史/关注：收藏夹使用 `x/v3/fav/*`，历史使用 `x/web-interface/history/cursor`，关注使用 `x/relation/modify`（csrf 表单），番剧追更/取消使用 `pgc/web/follow/*`。
* 其它：移除失效的第三方启动公告/广告接口（`pic.iliili.cn`）；日志去除 query 避免泄露凭据；更新日志补全日期并支持滚动显示完整内容；版本号 3.10.5.0。

## 从源码构建

1. 安装 Visual Studio 2022 的 UWP 开发组件、C#、.NET Native 工具、Windows 10 SDK 10.0.19041.0 和适用于通用应用的 VC++ 2013 SDK 扩展 Microsoft.VCLibs.120（Version=14.0）。NuGet 使用 nuget.org。
2. 在开发人员命令提示符进入本目录执行：

```bat
msbuild BiliBili.UWP\BiliBili.UWP.csproj /restore /t:Build /p:Configuration=Release /p:Platform=x64 /p:AppxPackageSigningEnabled=false
msbuild BiliBili.UWP\BiliBili.UWP.csproj /restore /t:Build /p:Configuration=Release /p:Platform=x86 /p:AppxPackageSigningEnabled=false
```

3. 发行需要自己的代码签名证书；`Package.appxmanifest` 中 `MinVersion` 保持 `10.0.17763.0`（1809，已覆盖 1903/18362 及更新版本），`TargetPlatformVersion` 为 19041。签名用 SDK 的 SignTool（SHA256）。

## 兼容范围与已知限制

* 最低系统 17763，x64 和 x86。详见本次测试报告。账户功能需要用户自己登录确认。直播间改用 WSS，连接可用性和数据由平台决定。内嵌网页受系统 WebView 支持范围限制。
* 从 3.10.7.0 源码包继续维护，保留三项原生工程、分集、弹幕与离线缓存。桌面历史包使用项目自签名证书。源码不含私钥。更换签名时请核对 Publisher、包名与安装脚本，勿擅自卸载旧版或清除数据。

## 上游说明（节选）

弹幕使用 [NSDanmaku](https://github.com/xiaoyaocz/NSDanmaku)；参考 [You-get](https://github.com/soimort/you-get)、[SYEngine](https://www.nuget.org/packages/SYEngine.uwp/1.0.7)、[VLC.MediaElement](https://github.com/kakone/VLC.MediaElement) 等。原项目版权归 xiaoyaocz 所有，遵循 MIT License。
