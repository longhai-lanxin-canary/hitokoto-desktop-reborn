# 安装说明

适用于 v0.3.3 及之后的 GitHub Release 资产（Windows x64 / macOS Apple Silicon / Linux x64）。

## 一键安装（推荐）

脚本会自动解析最新 Release、下载平台资产并完成安装与配置，无需手动解压。

### Windows（PowerShell 5.1+）

```powershell
irm https://raw.githubusercontent.com/longhai-lanxin-canary/hitokoto-desktop-reborn/main/scripts/install.ps1 | iex
```

- 安装到 `%LOCALAPPDATA%\Programs\Hitokoto`，创建开始菜单快捷方式，安装后自动启动
- 无需管理员权限；重复执行即升级，会先结束从该目录运行的旧实例
- 指定版本或目录：
  ```powershell
  & ([scriptblock]::Create((irm https://raw.githubusercontent.com/longhai-lanxin-canary/hitokoto-desktop-reborn/main/scripts/install.ps1))) -Version v0.3.3 -InstallDir "D:\Apps\Hitokoto" -NoLaunch
  ```
  也可下载 `scripts/install.ps1` 后直接运行 `.\install.ps1 -Version v0.3.3 -NoLaunch`；或下载 `scripts/install.cmd` 后双击运行（自动绕过执行策略并暂停显示结果）

### macOS / Linux（Bash）

```bash
curl -fsSL https://raw.githubusercontent.com/longhai-lanxin-canary/hitokoto-desktop-reborn/main/scripts/install.sh | bash
```

- macOS：安装到 `/Applications/Hitokoto.app`（无权限时回退 `~/Applications/Hitokoto.app`），自动执行 `chmod +x` 与 `xattr -dr com.apple.quarantine`，完成后自动打开；仅支持 Apple Silicon
- Linux：安装到 `~/.local/opt/hitokoto`，创建 `~/.local/bin/hitokoto` 软链和 `~/.local/share/applications/hitokoto-desktop.desktop` 应用入口；检测 .NET 11 运行时缺失时会提示
- 可选参数：`--version v0.3.3`（指定版本）、`--dir <path>`（安装位置）、`--no-launch`（不自动启动）、`--no-shortcut`（Linux 不建入口）
  ```bash
  curl -fsSL https://raw.githubusercontent.com/longhai-lanxin-canary/hitokoto-desktop-reborn/main/scripts/install.sh | bash -s -- --version v0.3.3 --no-launch
  ```

## 手动安装

### macOS（Apple Silicon，自包含 `Hitokoto.app`）

1. 下载并解压 `hitokoto-osx-arm64.zip`。
2. 将解压出的 `Hitokoto.app` 拖入「应用程序」（或任意目录）。
3. **绕过 Gatekeeper**：macOS 包未做 Apple 开发者签名与公证（无 Developer ID 证书），首次打开会被 Gatekeeper 拦截并提示“无法验证开发者”。任选一种方式放行：
   - **首次打开时右键选择“打开”**：在 Finder 中右键 `Hitokoto.app` → 选择“打开” → 在弹窗中再次点击“打开”（适用于 macOS 14 及更早版本）。
   - **“仍要打开”放行**：macOS 15 Sequoia 及更高版本已移除右键绕过入口，请进入「系统设置 → 隐私与安全性」，滚动到底部找到被拦截提示，点击「仍要打开」。
   - **终端移除隔离属性**：
     ```bash
     xattr -dr com.apple.quarantine Hitokoto.app
     ```
     执行后再双击打开即可。
4. 放行一次后系统会记住该 App，后续可直接打开。
5. 首次使用壁纸引擎时，macOS 会请求控制 `System Events` 的自动化权限（`NSAppleEventsUsageDescription`），允许后即可读写系统桌面壁纸。

说明：macOS 包为自包含发布，无需安装 .NET 运行时；仅提供 `osx-arm64`（Apple Silicon），未做 Apple 开发者签名与公证。

## Windows（x64，自包含单文件）

1. 下载并解压 `hitokoto-win-x64.zip`。
2. 双击 `Hitokoto.App.exe` 即可；不需要安装 .NET，不写安装目录、无安装程序。
3. 未做代码签名时 SmartScreen 可能拦截：点击「更多信息 → 仍要运行」。

## Linux（x64，framework-dependent）

1. 安装 .NET 11 运行时。
2. 下载并解压 `hitokoto-linux-x64.zip`，运行其中的 `Hitokoto.App`。
3. 包内已附带 Wayland layer-shell helper 与 GNOME Shell 扩展；桌面层实现细节见 `platform/linux/README.md`。

## 数据与卸载

- 配置、缓存、历史与 wallpaper PNG 保存在各平台用户配置目录下的 `HitokotoDesktop`；卸载时删除解压目录即可。
- 开启「开机自启」时会写入系统自启项，取消勾选或手动删除对应项即可。
- 壁纸引擎会记录原壁纸；关闭引擎或正常退出时默认自动还原。
