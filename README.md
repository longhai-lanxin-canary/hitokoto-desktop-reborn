# Hitokoto Desktop Reborn

一言桌面挂件的全新实现：C# / .NET 11 + Avalonia UI 11，一套代码覆盖 Windows、macOS、Linux。

## 特性

- 按 [官方语句接口](https://developer.hitokoto.cn/sentence/) 契约取句：多分类（`c` 可重复）、
  `min_length`/`max_length`、`encode=json&charset=utf-8`、全球/海外/自部署线路、HTTPS 强制
- 公益服务友好的请求策略：2 秒全局最小间隔、失败指数退避、线路缓存去重、真实状态反馈
- 半透明圆角卡片（阴影、无边框），可拖拽；双击句子跳转官网 uuid 页，悬停浮出操作条，支持快捷键
- 托盘菜单支持换一句、复制、收藏、官网溯源、历史、设置、退出
- 三种显示模式：桌面挂件（默认）/ 顶部 Dock（Windows 11 原生 Mica + AppBar 贴靠）/ 普通置顶窗口
- 工作区边界检测：刷新后句子变长只调整卡片高度，锚点吸附，绝不出屏
- 历史记录与收藏（含可视化窗口），设置持久化
- 可配置刷新间隔、分类多选、句子长度、字体族与字号（带预览）、透明度、开机自启、自定义 API
- 高对比度设置窗口：SVG 矢量图标、卡片式分组、固定浅色主题，设置/历史窗口置顶不被挂件遮挡
- 开机自启三平台落地：Windows 注册表 `Run`、Linux XDG `autostart`、macOS LaunchAgent
- 轻量更新检查：跟随 GitHub Releases `/releases/latest` 重定向读取 tag，不走 REST API、
  不需要服务器，也不内嵌 token；发现新版本后在托盘提示并打开下载页（手动升级）

## 项目结构

```
src/Hitokoto.Core                    业务领域：模型、API 客户端、缓存、设置、历史
src/Hitokoto.App                    Avalonia UI：主窗口、设置窗口、托盘
src/Hitokoto.App/Platform           三平台桌面层、悬挂布局/边界检测、Windows AppBar 贴靠、云母背景、字体目录
src/Hitokoto.App/Assets/icons       设置页使用的 SVG 矢量图标
tests/Hitokoto.Tests                xUnit 单元测试
docs                               与官方 API 的对齐说明、交互方案
.github/workflows                   CI 与发布流水线
platform/linux/gnome-extension      GNOME Shell 扩展（Mutter 无 layer-shell）
platform/linux/layer-shell-helper   Wayland background layer 原生伴生进程（C）
```

## 交互与 API 契约

请求参数、限流、缓存去重、uuid 溯源链接与交互设计的完整说明见
[`docs/api-contract-and-interaction.md`](docs/api-contract-and-interaction.md)。

要点：官方全球线路仅 2 QPS、海外线路有 2 秒缓存、`max_length` 默认为 30 字、
`c` 支持重复传参、分类 `j`（网易云）已停用、域名强制 HTTPS，
官方还明确希望客户端附加 `https://hitokoto.cn?uuid=[uuid]` 链接。这些都已在本项目落地。

## 桌面层实现状态

| 平台 | 桌面挂件模式实现 | 验证情况 |
| --- | --- | --- |
| Windows | Win32 Progman 子 `WorkerW` + `WS_EX_TOOLWINDOW` | **0.1.0 本机实测通过**：挂件成为 Progman 子窗口，Win+D 后仍可见 |
| macOS | `CGWindowLevelForKey(kCGDesktopWindowLevelKey)` + collectionBehavior | CI 编译通过，行为待真机回归 |
| Linux X11 / XWayland | EWMH `_NET_WM_WINDOW_TYPE_DESKTOP` + `_NET_WM_STATE_BELOW` 等 | CI 编译通过，行为待真机回归 |
| Linux Wayland (KWin、Sway、Hyprland、niri、COSMIC…) | `zwlr_layer_shell_v1` background layer，独立原生渲染进程 | helper 在 CI 编译验证，行为待真机回归 |
| Linux GNOME / Mutter | 随包 GNOME Shell 扩展经 D-Bus 维持 below 状态（近似） | 静态检查，行为待真机回归 |

任何后端初始化失败都会自动降级为普通置顶窗口，不会让挂件消失。
顶部 Dock 模式不进入桌面层：Windows 11 由 Avalonia Mica + DWM 属性绘制系统原生云母背景，
并通过 `SHAppBarMessage`（`ABE_TOP`）注册为系统 AppBar，Shell 把这条 52px 顶栏从所有窗口的
工作区里扣除，最大化 / 贴靠窗口自动从它下方开始，且始终置顶不被遮住（0.2.1 本机实测通过）。
顶栏为直角矩形（DWM `DWMWCP_DONOTROUND`）并带 1px 细边框，底边即与下方窗口的分界线，像任务栏一样有硬边界；
单行显示「状态/分类 ｜ 句子 ｜ 作者「作品」」，长文本用省略号 + 悬停 ToolTip。
模式切走或退出时释放预留；非 Windows / 旧版 Windows 降级为半透明顶栏（无工作区预留）。
桌面层在窗口 `Opened` 之后才应用——此时平台原生句柄（HWND / XID / NSWindow）才存在。
详见 [`platform/linux/README.md`](platform/linux/README.md)。

## 构建

```bash
dotnet build HitokotoDesktop.sln
dotnet test HitokotoDesktop.sln
dotnet run --project src/Hitokoto.App
```

需要 .NET 11 SDK。Linux 的完整桌面挂件模式还需要编译原生伴生进程：

```bash
sudo apt install cmake pkg-config libwayland-dev libwayland-bin libcairo2-dev libpango1.0-dev
cmake -S platform/linux/layer-shell-helper -B build/layer-helper -DCMAKE_BUILD_TYPE=Release
cmake --build build/layer-helper
cp build/layer-helper/hitokoto-layer-helper <应用目录>/
```

没有该伴生进程时，Wayland 下会自动使用普通置顶窗口。

## 许可

MIT。旧版 `hitokoto-desktop` 为 GPL-3.0，本项目**未复制其代码**，仅继承交互需求，致谢见 `ACKNOWLEDGMENTS.md`。
