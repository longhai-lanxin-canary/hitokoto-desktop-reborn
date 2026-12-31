# Changelog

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
