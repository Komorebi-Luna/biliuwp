# “该动态内容暂不可见 / 只能在浏览器查看”原因分析与排查方向

2027-01-01

## 结论

截图里的两条“不可见”动态并不是被删除，也不是账号权限不足。用平台接口实测，它们满足 `visible=true`、`basic.is_only_fans=false`、`basic.in_audit=false`，且点赞、评论、转发计数正常返回（截图中的赞 9280、116 均来自 `module_stat`，与正文解析无关）。

真正原因有两层：

1. 旧“相簿/图文”动态已逐步迁移到新版 OPUS 结构。流接口（`feed/all`、`feed/space`）在 `features` 参数未带齐时，返回的是 `DYNAMIC_TYPE_DRAW` / `MAJOR_TYPE_DRAW` 的兼容外壳，其中 `desc` 为 `null`、`draw.items` 为空（个别卡片只有图片无文字）。
2. 详情接口 `x/polymer/web-dynamic/v1/detail?id=...&features=itemOpusStyle` 对同一动态返回的是完整 `MAJOR_TYPE_OPUS`：`opus.title`（常带 `\u200b` 零宽字符）、`opus.summary.text` 和 `rich_text_nodes`、`opus.pics`。

而客户端原有判定 `HasContent(item)`（正文、图片、视频标题、转发任一存在即为有内容）在正文和图片都为空时直接置 `Unavailable=true`，显示统一的“该动态内容暂不可见（可能仅粉丝可见、已删除或暂不支持的类型）”加“在浏览器查看”。这个提示把“客户端没解析出来”和“内容被删除/仅粉丝可见”混在了一起。

## 为什么浏览器能看，编辑器或其他环境不能看

- 网页前端请求时带有完整的 `features`（如 `itemOpusStyle`、`itemProfileStyle`）以及浏览器 Cookie（`buvid3`/`SESSDATA` 等）、WBI 签名和页面 Referer，服务端按新版 OPUS 结构下发，浏览器原生支持该渲染模型。
- 非浏览器请求（例如脚本、其他客户端或未登录环境）若只按旧接口参数拉取，除了拿到残缺的 DRAW 外壳，还可能遇到平台风控：本次实测就碰到 `code=-352`，以及 `code=0` 但 `items=[]`、`total=0` 的限流返回。这是接口风控/反爬策略，不是单条动态“不可见”。
- 如果“编辑器”指 XAML 设计器或预览窗格：设计器不会执行 `OnNavigatedTo`、网络请求与运行时绑定，只能看到静态占位或空集合；运行时数据卡片必须在应用运行并登录后才能渲染。只有静态文本占位卡会在这个状态下看起来正常。

## 显示“不可见”的触发条件与分类

3.10.9.11 及以前，只要满足 `HasContent(item)==false`（无正文、无图片、无视频标题、无转发）就统一显示“暂不可见”。按成因分三类：

1. 客户端解析/参数问题（本次修复重点）：内容实际公开可见，但流接口给了空 `draw.items` 或不完整 OPUS 字段。浏览器可正常查看，详情接口 + `itemOpusStyle` 可取得完整数据。
2. 平台风控/请求环境差异：非浏览器或未登录请求遇到 `-352` 或空列表。表现为列表整体拉不到或批量空卡，而非单条带赞卡。
3. 真实权限或状态限制：
   - `basic.is_only_fans=true`：仅粉丝/充电专属可见，未满足身份时浏览器同样只能看提示页；
   - `basic.in_audit=true`：内容审核中；
   - `visible=false`：删除、隐藏或不可见；
   - `major.blocked` 非空或充电付费墙：平台限制或付费内容；
   - 不支持的特殊活动/投票/抽奖卡结构：本地无对应渲染器。

## 本次 3.10.9.12 的处理方式（保持连续性）

- 不改动三栏布局、卡片交互、点赞/分享/评论按钮、播放器与直播逻辑，仅调整数据请求参数与 `ModernDynamic` 解析/补全。
- `feed/all`（含回退请求）与 `feed/space`（个人空间动态、作者筛选、投稿回退缓存）统一带 `features=itemOpusStyle,itemProfileStyle`。
- OPUS 解析补充标题（去除 `\u200b` 等零宽字符）、正文富文本与图片/`thumb`；DRAW 图片兼容 `src`/`url`/`live_src`；`major` 分支判断改为明确的 `is JObject` 类型判断。
- 在 `ModernDynamicControl.LoadData` 中对 `NeedsHydration`（初始无内容但未被权限标记阻止，或转发原文为空）的卡片限量、顺序请求详情接口补全，原地合并正文与媒体并触发 `NotifyContentChanged()`，保留本地点赞/评论/转发计数；列表 `ClearData` 时作废未完成的补全任务。
- 对仍需浏览器查看的卡片按权限/审核/删除/限制分别显示准确文案。
