# 与官方 API 对齐及交互方案（0.2.0）

依据 [一言开发者中心](https://developer.hitokoto.cn/) 的
[语句接口](https://developer.hitokoto.cn/sentence/)、
[使用示例](https://developer.hitokoto.cn/sentence/demo.html)、
[部署实例](https://developer.hitokoto.cn/sentence/deploy.html)。

## 一、按官方文档修正的内容

| 官方约定 | 0.1.0 的问题 | 0.2.0 的修正 |
| --- | --- | --- |
| `c` 可重复：`?c=a&c=c` | 只有一个字符串分类，手填 `a,b` 会被当成无效值 → 按 a（动画）处理 | 设置页中文多选，生成重复 `c` 参数；仅输出合法代码 |
| 分类 a–l，其中 **j（网易云）2022-11-18 停用** | 无分类表，UI 提示「例如 a / b / c」具误导性 | 内置 11 个可用分类及中文名，明确注明 j 已停用 |
| `min_length` 默认 0、`max_length` 默认 **30** | 完全不传长度，永远只拿到 ≤30 字，且不可调 | 暴露长度范围，默认放宽到 0–100 以适配宽挂件 |
| `encode=json`；`charset=utf-8` 默认 utf-8 | 只传 `encode=json` | 显式 `encode=json&charset=utf-8` |
| 域名加入 HSTS 预加载，一律 HTTPS | 自定义地址无校验，可能发出明文请求 | 远程地址强制 HTTPS；仅本机自部署实例允许 HTTP loopback |
| 全球 `v1.hitokoto.cn` **2 QPS**；海外 `international.v1.hitokoto.cn` 20 QPS | 无限流：启动、定时器、连点「刷新」可超频 | 全局 2 秒最小间隔 + 串行化 + 失败指数退避（4→…→60 秒） |
| 海外线路「缓存 2s 过期，同参数短时返回相同句子」 | 无去重，用户连点会看到同一句却显示「已更新」 | uuid 相同时等待缓存过期后重试一次，仍相同则回报「线路缓存」 |
| 返回字段含 `creator_uid` / `reviewer` / `commit_from` / `length` | 缺字段 | 补齐，并暴露 `type` 的中文分类名 |
| 「恳求您在使用一言服务的同时**尽可能**加入一言的链接，例如 `https://hitokoto.cn?uuid=[uuid]`」 | 客户端无任何溯源入口 | 句子可双击跳转 `https://hitokoto.cn/?uuid=...`，托盘/操作条/历史窗口均有入口 |
| 「建议使用缓存减轻请求压力」「流量大请自行部署」 | 有 last.json 缓存，但设置无自部署引导 | 线路选择含全球/海外/自部署，设置页写明 QPS 与部署建议；缓存与历史复用 |
| 不欢迎爬虫式不断刷新接口爬取句子库 | 无状态语义，刷新失败仍显示「已更新」 | 结构化 `RefreshResult`，UI 如实区分「已更新 / 线路缓存 / 请求过于频繁 / 网络异常（显示缓存）」 |

设置兼容：`Category`（旧单值）在加载时迁移进 `Categories`，支持 `a` / `a,c` / `a&c` 写法，
并过滤已停用的 `j`；所有数值字段钳制到合法区间。

## 二、交互方案

### 1. 主挂件（透明无边框，拖动区）

- **拖动**：左键按下即拖，保持无边框窗口最可靠的手感（已在本机实测）。
- **双击句子**：打开该句在一言官网的 uuid 页面 —— 落实官方「附加超链接」的请求，
  同时提供溯源、反馈、收藏的天然去处。
- **悬停浮出操作条**：换一句 / 复制 / 收藏 / 在官网查看本句 / 历史与收藏 / 设置。
  不常驻按钮，避免破坏「贴在桌面的一句话」的观感；鼠标离开自动收起。
  悬停时背景自动加深，保证按钮在花哨壁纸或浏览器文字上仍可辨；
  「不透明度」设置现在真正作用于主挂件背景。
- **状态行**：左上角显示真实刷新结果，成功信息 4 秒后淡出，失败/限流信息常驻直到恢复。
  右上角显示当前句子的中文分类名。
- **长句自适应**：`max_length` 放宽后会出现远长于 30 字的句子，按长度自动把字号降到
  22 / 18，并按估算行数增高卡片；每次刷新后都会做工作区边界检测，不会因句子变长而跑出屏幕。
- **快捷键**（窗口获得焦点时）：`空格` 或 `→` 换一句、`C` 复制、`F` 收藏、
  `O` 官网、`H` 历史、`S` 设置；操作条最后一行有提示。

### 2. 托盘菜单（分组）

`换一句 · 复制 · 收藏/取消收藏 · 在官网查看本句` →
`历史与收藏… · 设置…` → `检查更新 · 打开下载页` → `退出`。

### 3. 设置页

固定高对比浅色主题（辅助文字用明确前景色而非低透明度），卡片式分组 + 16 个 SVG 矢量图标；
分类中文多选、句子长度范围、刷新间隔、API 线路（全球 / 海外 / 自部署）、自定义地址校验、
显示模式、字体族（枚举系统字体）与字体大小（带实时预览）、不透明度、开机自启、语言、
版本与更新状态；底部展示公益服务 QPS 说明与自部署建议。
保存后立即生效并触发一次取句，便于确认新线路/新长度可用。

### 4. 历史与收藏窗口

已有 `HistoryStore` 此前没有 UI。新增列表窗口：仅看收藏筛选、回显到挂件（不重新取句）、
复制、在官网查看、双击回显。回显句子不写入历史，避免污染顺序。

### 5. 请求策略

```
手动/定时刷新 → 串行闸门 → 冷却中? 返回 Throttled(剩余秒数)
                        → 请求 → uuid 相同? 等 2.2s 重试一次 → Duplicate
                        → 成功: 写 last.json + history.json, 冷却 2s
                        → 失败: 显示缓存, 退避 4/8/16/32/60s
```

刷新间隔下限 5 秒，远低于 2 QPS；即使连续手动点击，客户端也不会超过公益服务的承载预期。
海外线路 2 秒缓存导致的重复句不再被误报为新句子。

### 6. 显示模式、贴靠与边界检测

四种模式在 `AppSettings.Mode`（旧版 `DesktopMode` 布尔值由 `Normalize()` 自动迁移）：

| 模式 | 表现 | 桌面层 |
| --- | --- | --- |
| 桌面挂件 | 760px 圆角半透明卡片与阴影，宽度稳定、高度随内容变化，可拖动 | 平台桌面层（Win32 WorkerW / Cocoa level / X11+Wayland） |
| 顶部 Dock（云母） | 贴屏幕顶边的全宽固定高度直角矩形栏（1px 细边框，底边为分界线）：状态/分类 ｜ 句子 ｜ 作者「作品」；Windows 11 由 DWM 绘制 Mica；默认自动隐藏 | 普通置顶窗口；显示且关闭自动隐藏时注册系统 AppBar，不进桌面层 |
| 普通置顶窗口 | 可自由拖动的置顶窗口，同样是圆角卡片外观 | 普通置顶窗口 |
| 壁纸展板 + 浮层 | 系统壁纸承载 hitokoto.cn 主页 1:1 海报，桌面层仅留底部一行 48px 操作条 | 平台桌面层（仅操作条） |

顶栏的「作者「作品」」来自 `Sentence.DisplaySource`（优先 `from_who`，无作者时用 `from`），
与挂件一致；单行显示放不下时用 `CharacterEllipsis` 截断，悬停 ToolTip 看完整内容。
顶栏高度固定为 `WidgetGeometry.DockHeight`（52 DIP），不随句子长度变化。

`WidgetGeometry` 是与 UI 框架无关的纯几何计算（`Clamp` / `FromAnchor` / `FitHeight` /
`FitWidth` / `Snap`），`WidgetPlacement` 用 `Screens.WorkingArea`（Windows 上优先用实时的
`SPI_GETWORKAREA`）把它接到真实屏幕：刷新、字体变化、模式切换与拖拽结束后都会重新锚定并夹紧；
拖拽到屏幕边缘时会吸附为对应锚点，使后续尺寸变化保持同一悬挂点。

顶部 Dock 在 Windows 上通过 `WindowsAppBar` 注册为 `ABE_TOP` 系统 AppBar
（`SHAppBarMessage` 的 `ABM_NEW` / `ABM_QUERYPOS` / `ABM_SETPOS` / `ABM_REMOVE`）：
Shell 把顶栏从所有窗口的工作区中扣除，因此最大化与贴靠窗口自动从顶栏下方开始，
顶栏本身 `WS_EX_TOPMOST` 且不被任何窗口越过或遮住，等价于任务栏的「墙」。
`ABN_POSCHANGED` 由窗口子类回调接收并重新声明位置；切走模式、退出或进程销毁都会释放预留
（后者由 Shell 自动清理）。顶栏几何基于 `Screens.Bounds` 而不是已被自己压缩的 `WorkingArea`，
避免每次刷新把自己往下推。顶栏通过 DWM `DWMWA_WINDOW_CORNER_PREFERENCE=DWMWCP_DONOTROUND`
抑制 Win11 对无边框窗口的默认圆角，并在 Avalonia 侧画 1px 矩形边框（颜色随系统主题），
形成任务栏式的硬边界。云母顶栏只读系统 `AppsUseLightTheme` 决定文字明暗，
在不支持 Mica 的平台降级为半透明顶栏。

**Dock 自动隐藏**（`AppSettings.DockAutoHide`，默认 `true`）：

- 自动隐藏开启时**不注册 AppBar**：隐藏期间工作区保持完整，其他窗口可以使用整屏；
  展开时顶栏以 `WS_EX_TOPMOST` 覆盖在工作区顶边（与系统任务栏自动隐藏一致，不挤压窗口）。
- 隐藏矩形由 `WidgetGeometry.Dock(area, hidden)` 计算：`Y = area.Y - 52 + 4`，即只留
  `DockRevealStrip = 4` DIP 的触发条在顶边；显示时 `Y = area.Y`，高度固定 52。
- 进入 Dock 模式先展开约 2.2 秒让用户看到位置，随后自动收起；`MainWindow` 的
  `PointerEntered` 通过 `MainWindowViewModel.NotifyPointerOver(true)` 立即滑出，
  `PointerExited` 后延迟 0.65 秒收起（若指针仍在窗口上则取消）。
- 关闭自动隐藏后恢复 AppBar 预留（`WindowsAppBar.Reserve`），窗口位置取 Shell 批准的矩形；
  在设置里切换开关时 `WidgetPlacement.SetMode` 负责释放 / 重新注册，切走模式或退出同样释放。

### 7. 界面语言（简体中文 / English）

- Core 侧 `Hitokoto.Core.Localization.Language` 提供 `Current`、`Set()`、`Pick(zh, en)`；
  分类名（`SentenceCategories.DisplayName`）与 `QuoteService` 的状态消息（已更新、缓存重复、
  限流 / 退避、离线缓存、占位句）按当前语言生成。默认 `zh-CN`，保证既有单测与旧配置不变。
- App 侧 `Hitokoto.App.Localization.UiText` 是全部界面文案的单一来源，XAML 通过
  ViewModel 基类的 `L` 属性绑定（`{Binding L.SettingsTitle}` 等）；`Reload()` 会逐个触发
  属性变更并广播 `LanguageChanged`，`App` 据此重建原生托盘菜单与提示文字。
- 设置页语言下拉为 `LanguageOption(Label, Value)`（`简体中文` / `English`），保存后：
  `AppSettings.Language` 持久化 → `Language.Set()` → `UiText.Reload()` → 主窗口绑定即时更新；
  设置与历史窗口每次打开都按当前语言重新构造；Core 状态消息在下一次刷新时使用新语言。
- 系统字体名、句子正文与来源、官网展板页脚不翻译；字体目录的默认项标签随语言切换。

### 8. 壁纸引擎：官网展板复刻与系统壁纸

`hitokoto.cn` 主页是运行时渲染的 Vue SPA，没有官方海报导出接口；展板视觉来自线上前端资源
（`app-4bMNBmzE.css` / `app-B06RnhC9.js`）：`.welcome-bg` 使用
`https://v2-jsdelivr-proxy.hitokoto.cn/gh/hitokoto-osc/resources@master/pic/index_background*.webp`
并按 `filter: brightness(.55)` 压暗，`.hitokoto-hero` 宽 55%，`.hitokoto-text` 为 `2.3rem / 50px`
居中，`.bracket` 为 30px 白色 `『』`，`.hitokoto-author` 为 `#fffc / 20px / margin-top 40px`
且内容为 ` —— 作者「作品」`，`.welcome-footer` 为 13px 右下角页脚。

`WallpaperLayout`（Core 纯几何，可单测）与 `WallpaperRenderer`（SkiaSharp）据此复刻展板：
按主屏像素渲染、等比缩放、`cover` 裁切背景与 0.55 亮度矩阵、`『』` 角标、按字宽测量的
rune 安全换行、长句自动缩字号、右对齐作者行与官方页脚；主页的点赞/分享/抽屉按钮不绘制。
`WallpaperAssets` 下载并缓存官方 2160p / 1440p / 1080p webp（jpg 兜底，30 天有效，
离线降级为渐变底图）；输出 PNG 存 `%APPDATA%\HitokotoDesktop\wallpapers\`，最多保留 8 张。

`WallpaperService` 在每次成功取句或回显历史句后异步渲染并调用 `IWallpaperBackend`，
同句去重避免重复写盘；首次启用前记录原壁纸与样式，关闭引擎或正常退出时还原：

| 平台 | 后端 | 读取与还原 |
| --- | --- | --- |
| Windows | `SPI_GET/SETDESKWALLPAPER` | 同时保存 `HKCU\Control Panel\Desktop` 的 `WallpaperStyle` / `TileWallpaper` |
| macOS | `/usr/bin/osascript` → System Events | `picture of current desktop` 读写 |
| Linux | GNOME `gsettings` / KDE `plasma-apply-wallpaperimage` / XFCE `xfconf-query` | GNOME 读取 `picture-uri` 并还原；KDE 解析 plasma 配置；XFCE 记录属性路径 |

系统壁纸与桌面层职责分离：壁纸负责全屏展板，桌面层只显示底部固定的轻量操作条
（`WidgetGeometry.OverlayHeight = 48`，`WidgetAnchor.BottomCenter`），避免重复叠字与遮挡桌面图标。
快捷键 `W` 与托盘「立即应用一言壁纸 / 还原原壁纸」可手动触发。

## 三、仍然存在的边界

- 壁纸后端的 macOS / Linux 实现只有编译验证，未做真机回归；Windows 焦点/幻灯片壁纸
  还原后为对应静态图（系统不暴露原幻灯片配置）；Linux 除 GNOME / KDE / XFCE 外的桌面环境
  不支持自动设壁纸，仍可单独使用轻量浮层。
- 桌面挂件模式在 macOS / Linux 各后端仍只有编译验证，未做真机回归；顶部 Dock 的
  原生 Mica 与 AppBar 工作区预留仅 Windows 可用（Win11 本机实测通过），
  其他平台 / 旧版 Windows 为半透明顶栏降级且不会预留工作区。
- 自部署实例的 API 若返回非官方字段结构，客户端会回退到缓存；未做多版本兼容探测。
- `charset=gbk` / `encode=js` / `callback` / `select` 是网页脚本用法，桌面客户端不使用。
- 官方「v1 功能锁定、v2 规划」尚未落地；若 v2 上线需重新评估端点与返回结构。
- 界面仅提供简体中文与英文两种语言；系统字体名与历史时间戳沿用系统 / ISO 原样显示。
