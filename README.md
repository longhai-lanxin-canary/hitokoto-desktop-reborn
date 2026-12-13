# Hitokoto Desktop Reborn

一言桌面挂件的全新实现：C# / .NET 11 + Avalonia UI 11，一套代码覆盖 Windows、macOS、Linux。

## 特性

- 从 `https://v1.hitokoto.cn` 获取句子，支持分类、自定义 API、失败时回退到上一条缓存
- 透明无边框挂件，可拖拽；托盘菜单支持刷新、复制、收藏、设置、退出
- 桌面挂件模式（默认）/ 普通置顶模式可切换
- 历史记录与收藏，设置持久化
- 可配置刷新间隔、字体大小、透明度、开机自启、自定义 API

## 项目结构

```
src/Hitokoto.Core       业务领域：模型、API 客户端、缓存、设置、历史
src/Hitokoto.App        Avalonia UI：主窗口、设置窗口、托盘、平台适配入口
src/Hitokoto.Platform   三平台桌面层实现（Windows 已实现，macOS/Linux 见说明）
tests/Hitokoto.Tests    xUnit 单元测试
.github/workflows       CI 与发布流水线
platform/linux          GNOME Shell 扩展等平台附属资源
```

## 构建

```bash
dotnet build HitokotoDesktop.sln
dotnet test HitokotoDesktop.sln
dotnet run --project src/Hitokoto.App
```

需要 .NET 11 SDK。

## 许可

MIT。旧版 `hitokoto-desktop` 为 GPL-3.0，本项目**未复制其代码**，仅继承交互需求，致谢见 `ACKNOWLEDGMENTS.md`。
