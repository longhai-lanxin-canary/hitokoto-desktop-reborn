#Requires -Version 5.1
<#
.SYNOPSIS
    Hitokoto Desktop for Windows 一键安装 / 升级脚本。

.DESCRIPTION
    从 GitHub Release 下载最新（或指定）版本的 hitokoto-win-x64.zip，
    解压安装到用户目录并创建开始菜单快捷方式，默认安装后直接启动。
    无需管理员权限（安装到当前用户目录）。

.EXAMPLE
    irm https://raw.githubusercontent.com/longhai-lanxin-canary/hitokoto-desktop-reborn/main/scripts/install.ps1 | iex

.EXAMPLE
    .\install.ps1 -Version v0.3.2 -NoLaunch

.EXAMPLE
    .\install.ps1 -InstallDir "D:\Apps\Hitokoto"
#>
[CmdletBinding()]
param(
    [string]$Version = "latest",
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA "Programs\Hitokoto"),
    [switch]$NoLaunch,
    [switch]$NoShortcut
)

$ErrorActionPreference = "Stop"
try {
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
} catch { }

$Repo = "longhai-lanxin-canary/hitokoto-desktop-reborn"
$Asset = "hitokoto-win-x64.zip"
$Ui = "Hitokoto Desktop"

function Fail([string]$Message) {
    Write-Host ""
    Write-Host "[错误] $Message" -ForegroundColor Red
    exit 1
}

function Resolve-Version([string]$Requested) {
    if ($Requested -and $Requested -ne "latest") {
        if ($Requested -notmatch '^v') { return "v$Requested" }
        return $Requested
    }
    try {
        $release = Invoke-RestMethod -Uri "https://api.github.com/repos/$Repo/releases/latest" `
            -Headers @{ "User-Agent" = "hitokoto-installer" } -TimeoutSec 20
        if ($release.tag_name) { return [string]$release.tag_name }
    } catch {
        Write-Host "GitHub API 不可用，改用 Release 重定向解析版本..." -ForegroundColor DarkYellow
    }
    # 兜底：跟随 /releases/latest 重定向，不依赖 REST API 配额
    $resp = Invoke-WebRequest -Uri "https://github.com/$Repo/releases/latest" -UseBasicParsing -TimeoutSec 30
    $candidates = @()
    if ($resp.BaseResponse) {
        $br = $resp.BaseResponse
        if ($br -is [System.Net.HttpWebResponse]) {
            $candidates += [string]$br.ResponseUri
        } else {
            try { $candidates += [string]$br.RequestMessage.RequestUri } catch { }
        }
    }
    foreach ($uri in $candidates) {
        if ($uri -match '/releases/tag/([^/?#]+)') { return $Matches[1] }
    }
    throw "无法解析最新版本号，请用 -Version vX.Y.Z 手动指定。"
}

if ([string]::IsNullOrWhiteSpace($InstallDir)) { Fail "安装目录不能为空。" }
$InstallDir = [System.IO.Path]::GetFullPath($InstallDir)
$root = [System.IO.Path]::GetPathRoot($InstallDir)
if ($InstallDir.TrimEnd('\') -eq $root.TrimEnd('\') -or $InstallDir -eq $HOME) {
    Fail "拒绝安装到根目录或用户主目录：$InstallDir"
}

Write-Host ""
Write-Host "Hitokoto Desktop 安装程序" -ForegroundColor Cyan
Write-Host "----------------------------------------"

try {
    $tag = Resolve-Version $Version
} catch {
    Fail $_.Exception.Message
}
Write-Host "目标版本: $tag"
Write-Host "安装目录: $InstallDir"

$zipUrl = "https://github.com/$Repo/releases/download/$tag/$Asset"
$work = Join-Path ([System.IO.Path]::GetTempPath()) ("hitokoto-install-" + [guid]::NewGuid().ToString("N"))
$zipPath = Join-Path $work $Asset
$extractDir = Join-Path $work "extract"
New-Item -ItemType Directory -Path $work -Force | Out-Null

try {
    Write-Host "正在下载 $Asset ..."
    $oldProgress = $ProgressPreference
    $ProgressPreference = "SilentlyContinue"
    try {
        Invoke-WebRequest -Uri $zipUrl -OutFile $zipPath -UseBasicParsing -TimeoutSec 900
    } finally {
        $ProgressPreference = $oldProgress
    }
    if (-not (Test-Path $zipPath) -or (Get-Item $zipPath).Length -lt 1MB) {
        throw "下载失败或文件不完整：$zipUrl"
    }
    Write-Host "下载完成: $([math]::Round((Get-Item $zipPath).Length / 1MB, 2)) MB"

    Write-Host "正在解压..."
    Expand-Archive -LiteralPath $zipPath -DestinationPath $extractDir -Force

    $exe = Get-ChildItem -Path $extractDir -Recurse -Filter "Hitokoto.App.exe" -File |
        Select-Object -First 1
    if (-not $exe) { throw "压缩包内未找到 Hitokoto.App.exe。" }
    $sourceDir = $exe.Directory.FullName

    # 仅结束从本安装目录运行的旧实例，避免覆盖文件被占用；不影响其他位置的安装
    Get-Process -Name "Hitokoto.App" -ErrorAction SilentlyContinue | ForEach-Object {
        $p = $null
        try { $p = $_.Path } catch { }
        if ($p -and $p.StartsWith($InstallDir, [System.StringComparison]::OrdinalIgnoreCase)) {
            Write-Host "正在结束旧实例 (PID $($_.Id))..."
            Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue
        }
    }
    Start-Sleep -Milliseconds 600

    if (Test-Path $InstallDir) {
        Remove-Item -LiteralPath $InstallDir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
    Copy-Item -Path (Join-Path $sourceDir "*") -Destination $InstallDir -Recurse -Force

    $targetExe = Join-Path $InstallDir "Hitokoto.App.exe"
    if (-not (Test-Path $targetExe)) { throw "安装失败：未找到 $targetExe" }
    Write-Host "文件已安装。"

    if (-not $NoShortcut) {
        try {
            $menuDir = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
            New-Item -ItemType Directory -Path $menuDir -Force | Out-Null
            $lnk = Join-Path $menuDir "$Ui.lnk"
            $shell = New-Object -ComObject WScript.Shell
            $sc = $shell.CreateShortcut($lnk)
            $sc.TargetPath = $targetExe
            $sc.WorkingDirectory = $InstallDir
            $sc.IconLocation = "$targetExe,0"
            $sc.Description = $Ui
            $sc.Save()
            Write-Host "已创建开始菜单快捷方式: $Ui"
        } catch {
            Write-Host "跳过快捷方式（$($_.Exception.Message)）" -ForegroundColor DarkYellow
        }
    }

    Write-Host ""
    Write-Host "安装完成: $tag -> $InstallDir" -ForegroundColor Green
    Write-Host "配置与历史保存在: $(Join-Path $env:APPDATA 'HitokotoDesktop')"

    if (-not $NoLaunch) {
        Start-Process -FilePath $targetExe -WorkingDirectory $InstallDir
        Write-Host "已启动 $Ui。"
    }
} catch {
    Fail "安装失败：$($_.Exception.Message)"
} finally {
    if (Test-Path $work) {
        Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
    }
}
