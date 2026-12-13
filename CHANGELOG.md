# Changelog

## 0.1.0 (unreleased)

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
- 打 tag 时自动构建三端产物并创建 GitHub Release
