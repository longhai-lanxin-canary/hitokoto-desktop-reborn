# Linux 桌面层说明

Linux 的桌面挂件模式按会话类型和桌面环境分三条路径，由
`src/Hitokoto.App/Platform/LinuxDesktopIntegration.cs` 自动选择，全部失败时
降级为普通置顶窗口（设置界面里的模式标签会显示当前生效的后端）。

| 会话 | 实现 | 依赖 |
| --- | --- | --- |
| X11 / XWayland | `X11DesktopLayer.cs`：EWMH `_NET_WM_WINDOW_TYPE_DESKTOP`、`_NET_WM_STATE_BELOW/SKIP_TASKBAR/SKIP_PAGER/STICKY`，并 `XLowerWindow` | `libX11`（系统自带） |
| Wayland + 支持 layer-shell 的合成器 | `layer-shell-helper/`：原生进程在 `zwlr_layer_shell_v1` 的 **background** layer 绘制句子 | `wayland-client`、`cairo`、`pangocairo` |
| Wayland + GNOME / Mutter | `gnome-extension/`：Shell 扩展经 D-Bus 持续把窗口压到栈底 | GNOME Shell 扩展已启用 |

支持 layer-shell 的合成器包括 KWin（KDE Plasma 6）、Sway、Hyprland、niri、river、
labwc、Wayfire、System76 COSMIC 等。**GNOME/Mutter 不支持该协议**，这是唯一需要
扩展的环境。

## Wayland layer-shell helper

Avalonia 11 的 Wayland 后端不能创建 layer surface，因此由
`layer-shell-helper/hitokoto-layer-helper` 独立渲染：主程序保留取句、设置、托盘、
历史与收藏，通过 stdin 行协议把文本/字号/透明度推给 helper。helper 输出 `READY`
表示协议协商成功；主程序在 900ms 内收不到就降级。

helper 需要用 `cmake` 编译（见 `layer-shell-helper/README.md`），放到应用同目录，
或用 `HITOKOTO_LAYER_HELPER` 环境变量指定路径。协议 XML 随仓库附带，由
`wayland-scanner` 生成绑定，不依赖发行版是否打包 `wlr-protocols`。

## GNOME Shell 扩展

```bash
mkdir -p ~/.local/share/gnome-shell/extensions/hitokoto-desktop-layer@longhai-lanxin-canary.github.com
cp gnome-extension/* ~/.local/share/gnome-shell/extensions/hitokoto-desktop-layer@longhai-lanxin-canary.github.com/
gnome-extensions enable hitokoto-desktop-layer@longhai-lanxin-canary.github.com
# X11 会话可直接重启 Shell；Wayland 会话需注销后重新登录
```

扩展导出 `org.gnome.Shell` 上的
`/com/github/hitokoto/DesktopLayer`（`Register` / `Unregister` / `SetEnabled`），
每 2 秒把匹配 wm_class 或已注册 XID 的窗口 `lower()`，避免点击和窗口重排把它抬上来。

**这是近似方案**：Mutter 不允许普通客户端真正进入桌面图标层，效果与 wlroots 的
background layer 不完全等价。

## 其它注意事项

- 托盘图标在 Linux 依赖 StatusNotifierItem/AppIndicator；GNOME 需额外安装
  AppIndicator 扩展。
- 所有后端目前只在 CI 中做了编译验证，**尚未在真实 Linux 桌面环境中做行为回归**。
