#!/usr/bin/env bash
# Builds a macOS .app bundle from a published osx-arm64 directory.
# Runs on any hosted runner (the app itself is cross-compiled from .NET).
# Usage: bash scripts/package-macos.sh <publish-dir> <output-dir> <version>
set -euo pipefail

SRC="${1:?publish dir}"
OUT="${2:?output dir}"
VERSION="${3:?version}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
APP="$OUT/Hitokoto.app"

rm -rf "$OUT"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"

cp -R "$SRC"/. "$APP/Contents/MacOS/"
chmod +x "$APP/Contents/MacOS/Hitokoto.App"
cp "$ROOT/platform/macos/AppIcon.icns" "$APP/Contents/Resources/AppIcon.icns"

cat > "$APP/Contents/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleDevelopmentRegion</key><string>zh_CN</string>
  <key>CFBundleDisplayName</key><string>一言桌面挂件</string>
  <key>CFBundleName</key><string>Hitokoto Desktop</string>
  <key>CFBundleExecutable</key><string>Hitokoto.App</string>
  <key>CFBundleIdentifier</key><string>com.hitokoto.desktop</string>
  <key>CFBundleIconFile</key><string>AppIcon</string>
  <key>CFBundleInfoDictionaryVersion</key><string>6.0</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>${VERSION}</string>
  <key>CFBundleVersion</key><string>${VERSION}</string>
  <key>LSMinimumSystemVersion</key><string>11.0</string>
  <key>LSApplicationCategoryType</key><string>public.app-category.utilities</string>
  <key>NSHighResolutionCapable</key><true/>
  <key>NSPrincipalClass</key><string>NSApplication</string>
  <key>NSAppleEventsUsageDescription</key>
  <string>用于通过 System Events 读取并设置当前系统桌面壁纸（一言展板模式）。</string>
</dict>
</plist>
EOF

# Sanity checks so a broken bundle fails the build instead of shipping silently.
# Use -f (not -x) so the script also runs on Windows Git Bash, where chmod
# does not flip the test -x bit; on Linux/macOS chmod above makes it executable
# and the zip preserves that mode.
test -f "$APP/Contents/Info.plist"
test -f "$APP/Contents/MacOS/Hitokoto.App"
test -f "$APP/Contents/Resources/AppIcon.icns"
grep -q "<string>${VERSION}</string>" "$APP/Contents/Info.plist"
echo "Packaged $APP (version ${VERSION})"
