# hitokoto-layer-helper

Wayland 桌面挂件模式的原生伴生进程。Avalonia 11 的 Wayland 后端无法自行创建
`zwlr_layer_shell_v1` surface，因此在支持该协议的合成器上（KWin/KDE Plasma 6、
Sway、Hyprland、niri、river、labwc、Wayfire、COSMIC 等）由本程序在 **background
layer** 单独绘制一句话；.NET 主程序保留设置、取句、托盘、历史与收藏，并通过 stdin
把显示内容推给本进程。

GNOME / Mutter 不支持 layer-shell，走 `../gnome-extension/` 的路径。

## 构建

依赖：`cmake`、`pkg-config`、`wayland-client`、`wayland-scanner`、`cairo`、`pangocairo`。

```bash
sudo apt install build-essential cmake pkg-config \
  libwayland-dev wayland-protocols libcairo2-dev libpango1.0-dev
cmake -S . -B build -DCMAKE_BUILD_TYPE=Release
cmake --build build
# 产物：build/hitokoto-layer-helper
```

打包时把可执行文件放到与主程序相同目录（或设置 `HITOKOTO_LAYER_HELPER` 环境变量
指向它）。GitHub Actions 的 `native-linux` job 会在 Ubuntu 上编译验证。

## 行协议（stdin，UTF-8，每行一条）

| 命令 | 说明 |
| --- | --- |
| `TEXT <text>` | 设置正文并立即重绘（不支持换行，主程序会把来源拼进同一行） |
| `FONT <px>` | 字号，8–200 |
| `OPACITY <0..1]` | 前景不透明度 |
| `SIZE <w> <h>` | 期望 surface 尺寸，最终以合成器 `configure` 返回值为准 |
| `HIDE` / `SHOW` | 隐藏 / 显示（attach NULL buffer / 重绘） |
| `QUIT` | 正常退出 |

退出码：`0` 正常结束；`1` 无 Wayland display；`2` 合成器不提供 layer-shell。
主程序检测到任何非零退出都会自动降级为普通置顶窗口。

## 实现要点

- 用 `wayland-scanner` 从随仓库附带的 `wlr-layer-shell-unstable-v1.xml` 生成协议绑定，
  不依赖发行版是否打包 `wlr-protocols`。
- 文本用 pangocairo 绘制，支持中文与字体回退；cairo toy font API 不支持 UTF-8 中文。
- `wl_shm` 的后备内存保留到 `wl_buffer.release`，避免在合成器读取前 `munmap`。
- 同时 `poll` Wayland fd 与 stdin，stdin 设为 `O_NONBLOCK`，不会阻塞合成器事件循环。
