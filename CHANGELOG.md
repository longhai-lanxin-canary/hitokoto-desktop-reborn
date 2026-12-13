# Changelog

## 0.2.0 (未发版)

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
