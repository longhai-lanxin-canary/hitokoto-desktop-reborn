#!/usr/bin/env bash
# Hitokoto Desktop one-click installer for macOS (Apple Silicon) and Linux (x64).
#
# Usage:
#   curl -fsSL https://raw.githubusercontent.com/longhai-lanxin-canary/hitokoto-desktop-reborn/main/scripts/install.sh | bash
#   bash scripts/install.sh --version v0.3.2 --no-launch
#
# Options:
#   --version <tag>   Install a specific release tag (default: latest)
#   --dir <path>      Custom install location
#                     macOS default: /Applications/Hitokoto.app
#                     Linux default: ~/.local/opt/hitokoto
#   --no-launch       Do not start the app after install
#   --no-shortcut     Linux only: skip ~/.local/bin/hitokoto + .desktop entry
#   -h, --help        Show this help
set -euo pipefail

REPO="longhai-lanxin-canary/hitokoto-desktop-reborn"
VERSION="latest"
INSTALL_DIR=""
LAUNCH=1
SHORTCUT=1
APP_NAME="Hitokoto"

say()  { printf '%s\n' "$*"; }
warn() { printf '[警告] %s\n' "$*" >&2; }
die()  { printf '[错误] %s\n' "$*" >&2; exit 1; }

usage() {
  cat <<'EOF'
Install Hitokoto Desktop on macOS (Apple Silicon) or Linux (x64).

Options:
  --version <tag>   Install a specific release tag (default: latest)
  --dir <path>      Custom install location
                    macOS default: /Applications/Hitokoto.app
                    Linux default: ~/.local/opt/hitokoto
  --no-launch       Do not start the app after install
  --no-shortcut     Linux only: skip ~/.local/bin/hitokoto + .desktop entry
  -h, --help        Show this help
EOF
}

while [ $# -gt 0 ]; do
  case "$1" in
    --version)    [ $# -ge 2 ] || die "--version 需要参数"; VERSION="$2"; shift 2 ;;
    --version=*)  VERSION="${1#*=}"; shift ;;
    --dir)        [ $# -ge 2 ] || die "--dir 需要参数"; INSTALL_DIR="$2"; shift 2 ;;
    --dir=*)      INSTALL_DIR="${1#*=}"; shift ;;
    --no-launch)  LAUNCH=0; shift ;;
    --no-shortcut) SHORTCUT=0; shift ;;
    -h|--help)    usage; exit 0 ;;
    *)            die "未知参数: $1（--help 查看用法）" ;;
  esac
done

OS="$(uname -s)"
ARCH="$(uname -m)"
case "$OS:$ARCH" in
  Darwin:arm64)             RID="osx-arm64"; ASSET="hitokoto-osx-arm64.zip" ;;
  Darwin:x86_64)            die "目前仅提供 Apple Silicon (arm64) 的 macOS 包，Intel Mac 暂不支持。" ;;
  Linux:x86_64|Linux:amd64) RID="linux-x64"; ASSET="hitokoto-linux-x64.zip" ;;
  *)                        die "不支持的平台: $OS / $ARCH（支持 macOS arm64、Linux x86_64）" ;;
esac

fetch() { # url
  if command -v curl >/dev/null 2>&1; then
    curl -fsSL --connect-timeout 20 --max-time 60 "$1"
  elif command -v wget >/dev/null 2>&1; then
    wget -qO- --timeout=60 "$1"
  else
    die "需要 curl 或 wget。"
  fi
}

download() { # url out
  if command -v curl >/dev/null 2>&1; then
    curl -fL --retry 3 --connect-timeout 20 --progress-bar -o "$2" "$1"
  else
    wget -O "$2" "$1"
  fi
}

resolve_latest() {
  local tag="" effective=""
  tag="$(fetch "https://api.github.com/repos/$REPO/releases/latest" 2>/dev/null \
    | sed -n 's/.*"tag_name"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' | head -n 1)" || true
  if ! printf '%s' "$tag" | grep -Eq '^v[0-9]'; then
    # 兜底：跟随 /releases/latest 重定向解析 tag，不依赖 API 配额
    if command -v curl >/dev/null 2>&1; then
      effective="$(curl -fsSIL -o /dev/null -w '%{url_effective}' --connect-timeout 20 --max-time 60 \
        "https://github.com/$REPO/releases/latest" 2>/dev/null)" || true
      tag="${effective##*/}"
    else
      effective="$(wget --server-response --spider --max-redirect=10 "https://github.com/$REPO/releases/latest" 2>&1 \
        | sed -n 's/^[[:space:]]*Location:.*\/releases\/tag\/\([^[:space:]]*\).*/\1/p' | tr -d '\r' | tail -n 1)" || true
      tag="$effective"
    fi
  fi
  printf '%s' "$tag" | grep -Eq '^v[0-9][A-Za-z0-9._-]*$' || die "无法解析最新版本号，请用 --version vX.Y.Z 指定。"
  printf '%s' "$tag"
}

if [ "$VERSION" = "latest" ]; then
  VERSION="$(resolve_latest)"
else
  case "$VERSION" in v*) ;; *) VERSION="v$VERSION" ;; esac
  printf '%s' "$VERSION" | grep -Eq '^v[0-9][A-Za-z0-9._-]*$' || die "版本号格式无效: $VERSION"
fi

say ""
say "Hitokoto Desktop 安装程序 ($RID)"
say "----------------------------------------"
say "目标版本: $VERSION"

TMP="$(mktemp -d "${TMPDIR:-/tmp}/hitokoto-install.XXXXXX")"
cleanup() { rm -rf "$TMP"; }
trap cleanup EXIT

ZIP="$TMP/$ASSET"
URL="https://github.com/$REPO/releases/download/$VERSION/$ASSET"
say "正在下载 $ASSET ..."
download "$URL" "$ZIP" || die "下载失败: $URL"
[ -s "$ZIP" ] || die "下载文件为空: $URL"

if command -v unzip >/dev/null 2>&1; then
  unzip -q "$ZIP" -d "$TMP/extract" || die "解压失败（unzip）。"
elif python3 -c 'import zipfile' >/dev/null 2>&1; then
  python3 - "$ZIP" "$TMP/extract" <<'PY' || die "解压失败（python3）。"
import sys, zipfile
zipfile.ZipFile(sys.argv[1]).extractall(sys.argv[2])
PY
else
  die "需要 unzip 或 python3 来解压。"
fi

if [ "$RID" = "osx-arm64" ]; then
  SRC="$(find "$TMP/extract" -maxdepth 2 -type d -name '*.app' -print -quit 2>/dev/null || true)"
  [ -n "$SRC" ] || die "压缩包内未找到 Hitokoto.app。"
  TARGET="${INSTALL_DIR:-/Applications}/Hitokoto.app"
  case "$TARGET" in *.app) ;; *) TARGET="$TARGET/Hitokoto.app" ;; esac

  PARENT="$(dirname "$TARGET")"
  if ! mkdir -p "$PARENT" 2>/dev/null || [ ! -w "$PARENT" ]; then
    if [ -z "$INSTALL_DIR" ]; then
      warn "无权限写入 $PARENT，改为安装到 ~/Applications。"
      TARGET="$HOME/Applications/Hitokoto.app"
      PARENT="$(dirname "$TARGET")"
      mkdir -p "$PARENT" || die "无法创建目录: $PARENT"
    else
      die "无法写入目录: $PARENT（可尝试 sudo，或用 --dir 指定其他目录）"
    fi
  fi

  # / 与 $HOME 等危险目标保护
  case "$TARGET" in "/Hitokoto.app"|"$HOME/Hitokoto.app") die "拒绝安装到: $TARGET" ;; esac

  rm -rf "$TARGET"
  cp -R "$SRC" "$TARGET"
  chmod +x "$TARGET/Contents/MacOS/Hitokoto.App"

  # 未做 Apple 签名/公证：移除下载隔离属性，避免 Gatekeeper 拦截
  xattr -dr com.apple.quarantine "$TARGET" 2>/dev/null || true

  say ""
  say "安装完成: $VERSION -> $TARGET"
  say "已移除 quarantine 隔离属性（本包未签名/未公证，如仍被拦截请在「系统设置 → 隐私与安全性」点击「仍要打开」）。"
  if [ "$LAUNCH" -eq 1 ]; then
    open "$TARGET"
    say "已启动 Hitokoto。"
  fi
else
  SRC="$(find "$TMP/extract" -maxdepth 2 -type d -name 'hitokoto-linux-*' -print -quit 2>/dev/null || true)"
  [ -n "$SRC" ] || die "压缩包内未找到 hitokoto-linux-x64 目录。"
  TARGET="${INSTALL_DIR:-$HOME/.local/opt/hitokoto}"
  case "$TARGET" in "/"|"$HOME"|"") die "拒绝安装到: $TARGET" ;; esac

  mkdir -p "$TARGET"
  if [ -n "$(ls -A "$TARGET" 2>/dev/null || true)" ]; then
    # 清空旧版本内容（保留目录本身）
    find "$TARGET" -mindepth 1 -maxdepth 1 -exec rm -rf {} +
  fi
  cp -R "$SRC"/. "$TARGET"/
  chmod +x "$TARGET/Hitokoto.App"
  [ -f "$TARGET/hitokoto-layer-helper" ] && chmod +x "$TARGET/hitokoto-layer-helper"

  if [ "$SHORTCUT" -eq 1 ]; then
    mkdir -p "$HOME/.local/bin"
    ln -sf "$TARGET/Hitokoto.App" "$HOME/.local/bin/hitokoto"
    APPS="$HOME/.local/share/applications"
    mkdir -p "$APPS"
    cat > "$APPS/hitokoto-desktop.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=Hitokoto Desktop
Comment=一言桌面挂件
Exec=$TARGET/Hitokoto.App
Terminal=false
Categories=Utility;
StartupNotify=false
EOF
  fi

  say ""
  say "安装完成: $VERSION -> $TARGET"
  if [ "$SHORTCUT" -eq 1 ]; then
    say "命令入口: ~/.local/bin/hitokoto （若该目录不在 PATH 中，请自行加入）"
    say "应用菜单: 已写入 ~/.local/share/applications/hitokoto-desktop.desktop"
  fi

  if command -v dotnet >/dev/null 2>&1; then
    if ! dotnet --list-runtimes 2>/dev/null | grep -q 'Microsoft.NETCore.App 11\.'; then
      warn "未检测到 .NET 11 运行时（Microsoft.NETCore.App 11.x），Linux 包需要它才能运行。"
      warn "请先安装: https://dotnet.microsoft.com/download/dotnet/11.0"
    fi
  else
    warn "未检测到 dotnet，Linux 包需要 .NET 11 运行时: https://dotnet.microsoft.com/download/dotnet/11.0"
  fi

  if [ "$LAUNCH" -eq 1 ]; then
    if command -v dotnet >/dev/null 2>&1 && dotnet --list-runtimes 2>/dev/null | grep -q 'Microsoft.NETCore.App 11\.'; then
      (cd "$TARGET" && nohup ./Hitokoto.App >/dev/null 2>&1 &) || warn "启动失败，可手动运行: $TARGET/Hitokoto.App"
      say "已启动 Hitokoto。"
    else
      say "请先安装 .NET 11 运行时，然后运行: $TARGET/Hitokoto.App"
    fi
  fi
fi
