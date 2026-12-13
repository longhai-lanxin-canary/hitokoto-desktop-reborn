# Hitokoto Desktop Reborn

一言桌面挂件的全新实现：C# / .NET 11 + Avalonia UI 11，一套代码覆盖 Windows、macOS、Linux。

## 特性

- 从 `https://v1.hitokoto.cn` 获取句子，支持分类、自定义 API、失败时回退到上一条缓存
- 透明无边框挂件，可拖拽；托盘菜单支持刷新、复制、收藏、设置、退出
- 桌面挂件模式（默认）/ 普通置顶模式可切换
- 历史记录与收藏，设置持久化
- 可配置刷新间隔、字体大小、透明度、开机自启、自定义 API
- 开机自启三平台落地：Windows 注册表 `Run`、Linux XDG `autostart`、macOS LaunchAgent
- 轻量更新检查：跟随 GitHub Releases `/releases/latest` 重定向读取 tag，不走 REST API、
  不需要服务器，也不内嵌 token；发现新版本后在托盘提示并打开下载页（手动升级）

## 项目结构

```
src/Hitokoto.Core                    业务领域：模型、API 客户端、缓存、设置、历史
src/Hitokoto.App                    Avalonia UI：主窗口、设置窗口、托盘
src/Hitokoto.App/Platform           三平台桌面层适配（Win32 / Cocoa-CG / X11+Wayland）
tests/Hitokoto.Tests                xUnit 单元测试
.github/workflows                   CI 与发布流水线
platform/linux/gnome-extension      GNOME Shell 扩展（Mutter 无 layer-shell）
platform/linux/layer-shell-helper   Wayland background layer 原生伴生进程（C）
```

## 桌面层实现状态

| 平台 | 桌面挂件模式实现 | 验证情况 |
| --- | --- | --- |
| Windows | Win32 Progman 子 `WorkerW` + `WS_EX_TOOLWINDOW` | **0.1.0 本机实测通过**：挂件成为 Progman 子窗口，Win+D 后仍可见 |
| macOS | `CGWindowLevelForKey(kCGDesktopWindowLevelKey)` + collectionBehavior | CI 编译通过，行为待真机回归 |
| Linux X11 / XWayland | EWMH `_NET_WM_WINDOW_TYPE_DESKTOP` + `_NET_WM_STATE_BELOW` 等 | CI 编译通过，行为待真机回归 |
| Linux Wayland (KWin、Sway、Hyprland、niri、COSMIC…) | `zwlr_layer_shell_v1` background layer，独立原生渲染进程 | helper 在 CI 编译验证，行为待真机回归 |
| Linux GNOME / Mutter | 随包 GNOME Shell 扩展经 D-Bus 维持 below 状态（近似） | 静态检查，行为待真机回归 |

任何后端初始化失败都会自动降级为普通置顶窗口，不会让挂件消失。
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
