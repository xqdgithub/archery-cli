#!/usr/bin/env pwsh
<#
.SYNOPSIS
    安装 Archery CLI 到本地系统

.DESCRIPTION
    将 archery.exe 安装到用户目录并添加到 PATH

.PARAMETER Source
    archery.exe 的源目录路径 (默认: 自动查找 publish 目录)

.PARAMETER Uninstall
    卸载 Archery CLI

.EXAMPLE
    # 从发布目录安装
    ./scripts/install.ps1
    
    # 从指定目录安装
    ./scripts/install.ps1 -Source ./publish/win-x64
    
    # 卸载
    ./scripts/install.ps1 -Uninstall
#>

param(
    [string]$Source,
    [switch]$Uninstall
)

$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectRoot = Split-Path -Parent $ScriptDir
$InstallDir = "$env:LOCALAPPDATA\archery-cli"
$ExeName = "archery.exe"

# 卸载模式
if ($Uninstall) {
    Write-Host "Uninstalling Archery CLI..." -ForegroundColor Yellow
    
    if (Test-Path $InstallDir) {
        Remove-Item $InstallDir -Recurse -Force
        Write-Host "Removed: $InstallDir" -ForegroundColor Green
    }
    
    # 从 PATH 移除
    $userPath = [Environment]::GetEnvironmentVariable("Path", "User")
    if ($userPath -like "*$InstallDir*") {
        $newPath = ($userPath -split ';' | Where-Object { $_ -ne $InstallDir }) -join ';'
        [Environment]::SetEnvironmentVariable("Path", $newPath, "User")
        Write-Host "Removed from PATH: $InstallDir" -ForegroundColor Green
    }
    
    Write-Host "Uninstall complete!" -ForegroundColor Green
    exit 0
}

# 安装模式
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Archery CLI Installer" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# 查找源目录：优先使用脚本同目录（发布包内），否则回退到项目 publish 目录
if (-not $Source) {
    if (Test-Path (Join-Path $ScriptDir $ExeName)) {
        $Source = $ScriptDir
    } else {
        $Source = Join-Path $ProjectRoot "publish\win-x64"
    }
}

$SourceExe = Join-Path $Source $ExeName

if (-not (Test-Path $SourceExe)) {
    Write-Host "Error: Cannot find $SourceExe" -ForegroundColor Red
    Write-Host ""
    Write-Host "Please run publish first:" -ForegroundColor Yellow
    Write-Host "  ./scripts/publish.ps1" -ForegroundColor White
    exit 1
}

Write-Host "Source: $SourceExe" -ForegroundColor White

# 创建安装目录
if (-not (Test-Path $InstallDir)) {
    New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
    Write-Host "Created: $InstallDir" -ForegroundColor Green
}

# 复制文件
Write-Host "Copying files..." -ForegroundColor Yellow

# 复制主程序和 Display 服务
Copy-Item $SourceExe $InstallDir -Force

# 复制 archery-display.exe（独立进程模式需要）
$displayExe = Join-Path $Source "archery-display.exe"
if (Test-Path $displayExe) {
    Copy-Item $displayExe $InstallDir -Force
    Write-Host "  Copied: archery-display.exe" -ForegroundColor Gray
}

# 复制必要的支持文件
$filesToCopy = @(
    "skills",
    "wwwroot",
    "appsettings.json",
    "appsettings.Development.json",
    "*.runtimeconfig.json",
    "*.staticwebassets.endpoints.json"
)

foreach ($file in $filesToCopy) {
    $src = Join-Path $Source $file
    if (Test-Path $src) {
        Copy-Item $src $InstallDir -Recurse -Force
        Write-Host "  Copied: $file" -ForegroundColor Gray
    }
}

Write-Host "Files copied to: $InstallDir" -ForegroundColor Green

# 添加到 PATH
$userPath = [Environment]::GetEnvironmentVariable("Path", "User")
if ($userPath -notlike "*$InstallDir*") {
    $newPath = "$userPath;$InstallDir"
    [Environment]::SetEnvironmentVariable("Path", $newPath, "User")
    Write-Host "Added to PATH: $InstallDir" -ForegroundColor Green
} else {
    Write-Host "Already in PATH: $InstallDir" -ForegroundColor Gray
}

# 显示文件大小
$installedExe = Join-Path $InstallDir $ExeName
$size = (Get-Item $installedExe).Length / 1MB

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Installation Complete!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "  Executable: $installedExe" -ForegroundColor White
Write-Host "  Size:       $([math]::Round($size, 2)) MB" -ForegroundColor White
Write-Host ""
Write-Host "  To get started:" -ForegroundColor Yellow
Write-Host "    1. Open a NEW terminal window" -ForegroundColor White
Write-Host "    2. Run: archery --help" -ForegroundColor White
Write-Host ""
