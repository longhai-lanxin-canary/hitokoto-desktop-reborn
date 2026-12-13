# Linux 桌面层说明

- **X11**：支持通过 `_NET_WM_WINDOW_TYPE_DESKTOP` / 桌面窗口层级实现挂件模式。
- **Wayland (wlroots / KDE Plasma 6 / COSMIC / Sway / Hyprland / niri 等)**：使用 `zwlr-layer-shell-v1` 的 background layer。
- **GNOME**：Mutter 不支持 layer-shell，需要安装本目录的 Shell 扩展；扩展通过 D-Bus 将窗口降到桌面层。

当前仓库已提供接口与 GNOME 扩展骨架；X11/Wayland 协议绑定仍在实现中，未验证前请勿在 Linux 上依赖桌面挂件模式。托盘图标在 Linux 需要桌面环境支持 StatusNotifierItem/AppIndicator（GNOME 需安装 AppIndicator 扩展）。
