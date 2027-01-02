# Hitokoto Desktop Reborn

一言桌面挂件的全新实现：C# / .NET 11 + Avalonia UI 11，一套代码覆盖 Windows、macOS、Linux。

## 特性

- 按 [官方语句接口](https://developer.hitokoto.cn/sentence/) 契约取句：多分类（`c` 可重复）、
  `min_length`/`max_length`、`encode=json&charset=utf-8`、全球/海外/自部署线路、HTTPS 强制
- 公益服务友好的请求策略：2 秒全局最小间隔、失败指数退避、线路缓存去重、真实状态反馈
- 半透明圆角卡片（阴影、无边框），可拖拽；双击句子跳转官网 uuid 页，悬停浮出操作条，支持快捷键
- 托盘菜单支持换一句、复制、收藏、官网溯源、历史、设置、退出
- **壁纸引擎**：按 hitokoto.cn 主页 1:1 渲染海报展板并设为系统壁纸，随句自动刷新；
  桌面层仅留一行轻量操作条，关闭或退出可还原原壁纸
- 四种显示模式：桌面挂件（默认）/ 顶部 Dock（Windows 11 原生 Mica + AppBar 贴靠，支持任务栏式自动隐藏）/ 普通置顶窗口 / 壁纸展板 + 浮层
- 顶部 Dock 自动隐藏（默认开启）：隐藏时上滑出屏只留 4px 触发条并释放工作区，鼠标碰到顶部边缘滑出
- 界面中英文双语：设置页切换语言即时生效并持久化，主窗口 / 托盘 / 设置 / 历史窗口与状态提示全部翻译
- 工作区边界检测：刷新后句子变长只调整卡片高度，锚点吸附，绝不出屏
- 历史记录与收藏（含可视化窗口），设置持久化
- 可配置刷新间隔、分类多选、句子长度、字体族与字号（带预览）、透明度、开机自启、自定义 API
- 高对比度设置窗口：SVG 矢量图标、卡片式分组、固定浅色主题，设置/历史窗口置顶不被挂件遮挡
- 开机自启三平台落地：Windows 注册表 `Run`、Linux XDG `autostart`、macOS LaunchAgent
- 轻量更新检查：跟随 GitHub Releases `/releases/latest` 重定向读取 tag，不走 REST API、
  不需要服务器，也不内嵌 token；发现新版本后在托盘提示并打开下载页（手动升级）

## 项目结构

```
src/Hitokoto.Core                    业务领域：模型、API 客户端、缓存、设置、历史、语言
src/Hitokoto.Core/Localization       Core 文案切换（中 / 英）
src/Hitokoto.App                    Avalonia UI：主窗口、设置窗口、托盘
src/Hitokoto.App/Localization       全部界面文案（UiText），切换语言时统一刷新
src/Hitokoto.App/Platform           三平台桌面层、悬挂布局/边界检测、Windows AppBar 贴靠、云母背景、
                                    字体目录、官网展板 Skia 渲染、三平台系统壁纸后端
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
| macOS | `CGWindowLevelForKey(kCGDesktopWindowLevelKey)` + collectionBehavior（自 0.3.2 起打包为标准自包含 `Hitokoto.app`，CI 交叉构建校验） | CI 构建与包校验通过，行为待真机回归 |
| Linux X11 / XWayland | EWMH `_NET_WM_WINDOW_TYPE_DESKTOP` + `_NET_WM_STATE_BELOW` 等 | CI 编译通过，行为待真机回归 |
| Linux Wayland (KWin、Sway、Hyprland、niri、COSMIC…) | `zwlr_layer_shell_v1` background layer，独立原生渲染进程 | helper 在 CI 编译验证，行为待真机回归 |
| Linux GNOME / Mutter | 随包 GNOME Shell 扩展经 D-Bus 维持 below 状态（近似） | 静态检查，行为待真机回归 |

任何后端初始化失败都会自动降级为普通置顶窗口，不会让挂件消失。
顶部 Dock 模式不进入桌面层：Windows 11 由 Avalonia Mica + DWM 属性绘制系统原生云母背景，
并通过 `SHAppBarMessage`（`ABE_TOP`）注册为系统 AppBar，Shell 把这条 52px 顶栏从所有窗口的
工作区里扣除，最大化 / 贴靠窗口自动从它下方开始，且始终置顶不被遮住（0.2.1 本机实测通过）。
顶栏为直角矩形（DWM `DWMWCP_DONOTROUND`）并带 1px 细边框，底边即与下方窗口的分界线，像任务栏一样有硬边界；
单行显示「状态/分类 ｜ 句子 ｜ 作者「作品」」，长文本用省略号 + 悬停 ToolTip。
开启「自动隐藏 Dock」（默认）后不再注册 AppBar 预留：隐藏时窗口上移只留 4px 触发条在工作区顶边，
工作区保持完整；鼠标进入触发条即滑出并覆盖在顶部，鼠标移开约 0.65 秒后自动收起。
模式切走或退出时释放预留；非 Windows / 旧版 Windows 降级为半透明顶栏（无工作区预留）。
界面语言在设置页切换（简体中文 / English），保存后主窗口、托盘菜单、设置与历史窗口即时更新。
桌面层在窗口 `Opened` 之后才应用——此时平台原生句柄（HWND / XID / NSWindow）才存在。
详见 [`platform/linux/README.md`](platform/linux/README.md)。

## 壁纸引擎

开启「随句刷新系统壁纸」后，应用按 `hitokoto.cn` 主页 Welcome 页的 CSS/文案 1:1 渲染展板：
运行时下载并缓存官方 `index_background`（2160p / 1440p / 1080p webp，jpg 兜底，离线用渐变），
`brightness(.55)` 压暗，叠加 『』 直角引号、居中句子、右对齐「—— 作者「作品」」与官方页脚；
不含主页的点赞/分享/抽屉等按钮。输出分辨率跟随主屏，按屏幕比例缩放并自动换行。

系统壁纸由三平台后端设置并支持还原：

| 平台 | 后端 | 验证情况 |
| --- | --- | --- |
| Windows | `SPI_GET/SETDESKWALLPAPER` + `HKCU\Control Panel\Desktop` 样式 | **0.3.0 本机实测**：生成、自动换壁纸、退出还原均通过 |
| macOS | `/usr/bin/osascript` → System Events desktop picture | 编译通过，行为待真机回归 |
| Linux | GNOME `gsettings` / KDE `plasma-apply-wallpaperimage` / XFCE `xfconf-query` | 编译通过，行为待真机回归 |

壁纸模式自动切到「壁纸展板 + 浮层」：桌面层只在底部中央保留一条 48px 操作条，不与海报文字重叠。
首次启用前记录原壁纸，关闭引擎或正常退出时还原。已知边界：Windows 焦点/幻灯片壁纸还原后为对应静态图；
Linux 其他桌面环境不支持自动设壁纸时仍可使用浮层与手动壁纸。

## 下载

[v0.3.2 Release](https://github.com/longhai-lanxin-canary/hitokoto-desktop-reborn/releases/tag/v0.3.2) 三端资产统一发布：

| 平台 | 资产 |
| --- | --- |
| Windows x64 | [hitokoto-win-x64.zip](https://github.com/longhai-lanxin-canary/hitokoto-desktop-reborn/releases/download/v0.3.2/hitokoto-win-x64.zip)（自包含单文件） |
| macOS Apple Silicon | [hitokoto-osx-arm64.zip](https://github.com/longhai-lanxin-canary/hitokoto-desktop-reborn/releases/download/v0.3.2/hitokoto-osx-arm64.zip)（自包含 `Hitokoto.app`，无需安装 .NET，解压后拖入「应用程序」即可） |
| Linux x64 | [hitokoto-linux-x64.zip](https://github.com/longhai-lanxin-canary/hitokoto-desktop-reborn/releases/download/v0.3.2/hitokoto-linux-x64.zip)（需 .NET 11 运行时，含 Wayland helper 与 GNOME 扩展） |

macOS 包未做 Apple 开发者签名与公证（无 Developer ID 证书），首次打开会被 Gatekeeper 拦截并提示“无法验证开发者”。**绕过 Gatekeeper 的方法（任选其一）：**

- **首次打开时右键选择“打开”**：在 Finder 中右键 `Hitokoto.app` → 选择“打开” → 在弹窗中再次点击“打开”（适用于 macOS 14 及更早版本）。
- **“仍要打开”放行**：macOS 15 Sequoia 及更高版本已移除右键绕过入口，请进入「系统设置 → 隐私与安全性」，滚动到底部找到被拦截提示，点击「仍要打开」。
- **终端移除隔离属性**：
  ```bash
  xattr -dr com.apple.quarantine Hitokoto.app
  ```
  执行后再双击打开即可。

放行一次后系统会记住该 App，后续可直接打开。完整的三端安装步骤见 [`INSTALL.md`](INSTALL.md)。
壁纸引擎首次使用时，macOS 会请求控制 `System Events` 的自动化权限，允许后即可读写桌面壁纸。

### 一键安装脚本

自动解析最新 Release、下载对应平台资产并安装（Windows 可用 `install.ps1 -Version v0.3.2`、macOS/Linux 可用 `install.sh --version v0.3.2` 指定版本）：

**Windows（PowerShell，安装到当前用户目录，创建开始菜单快捷方式并启动）**

```powershell
irm https://raw.githubusercontent.com/longhai-lanxin-canary/hitokoto-desktop-reborn/main/scripts/install.ps1 | iex
```

**macOS / Linux（Bash）**

```bash
curl -fsSL https://raw.githubusercontent.com/longhai-lanxin-canary/hitokoto-desktop-reborn/main/scripts/install.sh | bash
```

- macOS：默认安装到 `/Applications/Hitokoto.app`（无权限时回退 `~/Applications`），自动移除 `com.apple.quarantine` 隔离属性；仅支持 Apple Silicon。
- Linux：默认安装到 `~/.local/opt/hitokoto`，自动创建 `~/.local/bin/hitokoto` 与 `.desktop` 应用入口；需要 .NET 11 运行时。
- 可选参数：`install.ps1 -Version <tag> -InstallDir <dir> -NoLaunch -NoShortcut`；`install.sh --version <tag> --dir <path> --no-launch --no-shortcut`。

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
