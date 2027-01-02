# Changelog

## 0.3.4 (2027-01-02)

- 修复应用运行期间切换 Windows 深色 / 浅色系统模式后，顶部 Dock 与挂件文字颜色、
  边框和 Mica 背景不跟随变化的问题：新增 `SystemThemeMonitor` 持续检测系统主题偏好，
  并订阅 Avalonia `ActualThemeVariantChanged`；主题翻转时重新应用
  `DWMWA_USE_IMMERSIVE_DARK_MODE` 并刷新所有文字与边框画笔
- 新增 2 项系统主题切换单元测试

## 0.3.3 (2027-01-02)

- 修复切换到「壁纸展板 + 浮层」后无法再切回顶部 Dock / 桌面挂件 / 普通置顶的问题：
  在设置里选择其他显示模式会自动关闭壁纸引擎并退出壁纸模式；保存时以显示模式为准，
  不再因 `WallpaperEnabled` 残留把模式强行改回壁纸模式
- 进入壁纸模式时在设置写入后捕获原壁纸，退出壁纸模式时再按需还原并清理快照；
  新增 `DisplayModePolicy` 与 10 项回归测试（设置页切换、保存策略）
- 新增三端一键安装脚本：`scripts/install.ps1`（Windows，安装到 `%LOCALAPPDATA%\Programs\Hitokoto`，
  建开始菜单快捷方式并启动，重复执行即升级）、`scripts/install.sh`（macOS 安装到 `/Applications/Hitokoto.app`
  并移除 quarantine 隔离；Linux 安装到 `~/.local/opt/hitokoto` 并建 `hitokoto` 命令与 `.desktop` 入口）、
  `scripts/install.cmd`（Windows 双击入口）；自动解析最新 Release，支持指定版本/目录/不自动启动
- README 与 INSTALL 增加一键安装章节

## 0.3.2 (2027-01-02)

三端构建统一（macOS 原生 `.app` 自包含包）：

- macOS 发布产物改为自包含的 `Hitokoto.app`：交叉发布 `osx-arm64` + `scripts/package-macos.sh`
  生成标准应用包（`Info.plist`、`AppIcon.icns`、`Contents/MacOS` 运行时与 Avalonia 原生库），
  不再依赖用户预装 .NET 11 运行时；补齐 `NSAppleEventsUsageDescription` 供壁纸自动化的 System Events 授权
- CI / Release 的 macOS 任务改为在 `ubuntu-latest` 上交叉构建并校验 Mach-O arm64 与包结构，
  不再被不可用的 `macos-latest` runner 阻塞；Linux、Windows、macOS 三端在同一流水线内一次产出
- 本机验证 `.app` 包结构、图标、版本号与 Info.plist；Windows 自包含单文件与 Linux framework-dependent 包保持不变

## 0.3.1 (2027-01-02)

顶部 Dock 自动隐藏与全英文界面：

- 顶部 Dock 支持自动隐藏（`AppSettings.DockAutoHide`，默认开启）：隐藏时上滑到屏幕外只留 4px
  触发条并释放工作区，鼠标碰到顶部边缘滑出，移开约 0.65 秒后收起；显示时贴靠顶部并覆盖在
  其他窗口上方，类似系统任务栏的自动隐藏
- 自动隐藏模式下不注册 AppBar 工作区预留（隐藏时不占工作区、展开时不挤压窗口）；
  关闭自动隐藏则恢复 `WindowsAppBar` 贴靠预留，模式切换 / 退出时正确释放
- 新增 `WidgetGeometry.Dock` 纯几何（显示 / 隐藏矩形）与设置默认值单测（共 47 项）
- 全英文界面：新增 Core `Language` 与 App `UiText`，设置页语言切换即时生效并持久化；
  主窗口按钮 / 提示 / 状态行、托盘菜单、设置窗口、历史窗口、分类名、模式描述、刷新状态与
  更新状态全部双语；切换语言时重建托盘菜单
- 设置页新增「自动隐藏 Dock」开关与说明，显示模式描述与提示同步双语

## 0.3.0 (2027-01-02)

壁纸引擎：把 hitokoto.cn 主页海报句子展板作为系统桌面壁纸（Win11 真机回归）：

- 1:1 复刻官网 Welcome 展板：下载并缓存官方 `index_background`（2160p / 1440p / 1080p webp → jpg 降级，
  离线渐变兜底）、`brightness(.55)` 压暗、『』直角引号、居中句子、右对齐「—— 作者「作品」」与官方页脚；
  不含主页交互按钮；输出跟随主屏分辨率，按屏幕比例缩放与自动换行，长句缩小字号不溢出
- 随句刷新自动重新渲染并更换系统壁纸；同句去重避免重复生成；最多保留 8 张历史 PNG
- 新增第四种显示模式「壁纸展板 + 浮层」：系统壁纸承载全屏海报，桌面层仅保留底部一行轻量操作条
  （换一句 / 复制 / 收藏 / 在官网查看本句 / 设置），固定 48px 底部居中，不遮挡图标、不与海报叠字
- 三平台系统壁纸后端：Windows `SPI_GET/SETDESKWALLPAPER` + 样式注册表保存与还原、
  macOS `osascript System Events`、Linux GNOME `gsettings` / KDE `plasma-apply-wallpaperimage` / XFCE `xfconf-query`
- 首次启用前记录原壁纸，关闭引擎或正常退出时自动还原（可配置）；托盘新增「立即应用一言壁纸 / 还原原壁纸」，
  设置页新增壁纸引擎分组与 SVG 图标，快捷键 `W`
- 8 项展板几何 / 换行 / 设置迁移单测（共 45 项）

## 0.2.1 (2026-12-31)

界面与显示模式打磨（本机 Win11 真机回归）：

- 设置窗口重做：固定高对比浅色主题，辅助文字改用明确前景色（不再用 0.4~0.6 透明度），
  卡片式分组、16 个 SVG 矢量图标；历史窗口同样提高对比度并置顶，避免被挂件遮住
- 支持字体族选择（枚举系统已安装字体）与实时字体预览；语言下拉改用字符串列表，修复空白显示
- 三种显示模式：桌面挂件 / 顶部 Dock（Windows 11 原生 Mica）/ 普通置顶；
  旧版 `DesktopMode` 布尔值自动迁移，三平台桌面层对非挂件模式统一走普通窗口
- 悬挂视觉：无挂环短绳、阴影 + 圆角卡片，宽度收窄到 760；顶栏单行布局显示「状态/分类 ｜ 句子 ｜ 作者「作品」」，
  长文本省略号 + 悬停 ToolTip，顶栏不可拖动
- 新增 `WidgetPlacement` / `WidgetGeometry`：工作区边界检测、内容自适应高度、拖拽后锚点吸附，
  刷新 / 字体 / 模式变化后夹紧，长句不出屏；12 项几何与设置迁移单测（共 39 项）
- 顶部 Dock 改为直角矩形：DWM `DWMWCP_DONOTROUND` 去掉系统圆角，加 1px 随主题变色的细边框，
  底边成为与下方窗口的分界线，视觉上是任务栏式的硬边界
- 顶部 Dock 通过 `WindowsAppBar`（`SHAppBarMessage` / `ABE_TOP`）注册为系统 AppBar：
  Shell 预留 52px 固定顶栏区，最大化与贴靠窗口自动从下方开始，顶栏置顶不被越过或遮住；
  处理 `ABN_POSCHANGED`，切走模式 / 退出时释放预留
- Windows 11 通过 Avalonia Mica + DWM 属性（backdrop / dark mode / 圆角）绘制系统原生云母，
  文字色跟随系统 `AppsUseLightTheme`；其他平台降级为半透明顶栏

## 0.2.0 (合入 0.2.1 发布，未单独发版)

依据 https://developer.hitokoto.cn/sentence/ 修正并优化交互：

- 多分类 `c` 重复参数、中文分类多选（不含已停用的 j）、`min_length`/`max_length`、
  `charset=utf-8`、HTTPS/HSTS 校验、全球/海外/自部署线路
- 补全返回字段（`creator_uid`/`reviewer`/`commit_from`/`length`）与 uuid 永久链接
- 公益服务友好的请求策略：2 秒最小间隔、串行化、失败指数退避、线路缓存去重、
  结构化刷新结果（不再把缓存谎报为「已更新」）
- 旧版单分类设置自动迁移；所有设置项钳制到合法区间
- 交互优化：双击句子跳官网、悬停浮出操作条、快捷键、真实状态反馈、
  托盘菜单分组、新增历史与收藏窗口、设置页重做
- 新增 10 项契约与节流单元测试；新增 `docs/api-contract-and-interaction.md`

## 0.1.0 (2026-12-13)

- 初始项目骨架
- 取句 API 客户端、缓存、设置、历史与收藏
- Avalonia 主挂件与托盘菜单
- Windows 桌面挂件模式（Win32 WorkerW）
- macOS 桌面层（CoreGraphics desktop level + NSWindow collectionBehavior）
- Linux 三后端桌面层：X11 EWMH、Wayland `zwlr_layer_shell_v1` 原生 helper、
  GNOME Shell 扩展（D-Bus），以及统一的降级逻辑
- CI 三端构建矩阵 + Linux 原生 helper 编译验证
- 开机自启（三平台），设置保存后立即生效
- GitHub Releases 轻量更新检查器、托盘菜单与设置页版本信息；15 项新增单元测试
- 打 tag 时自动构建三端产物并创建 GitHub Release（Windows 为自包含单文件）
- 本机安装测试发现并修复：托盘菜单 `NativeMenuItem` 无 DataContext 导致启动崩溃；
  桌面层在窗口句柄就绪前调用而完全不生效；Win11 的桌面层 `WorkerW` 是 Progman 子窗口而非顶层窗口
