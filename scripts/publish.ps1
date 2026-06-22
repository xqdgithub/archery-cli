#!/usr/bin/env pwsh
<#
.SYNOPSIS
    发布 Archery CLI 单文件可执行

.DESCRIPTION
    发布 Windows/Linux/macOS 平台的单文件可执行

.PARAMETER Platform
    目标平台: win-x64, linux-x64, linux-arm64, osx-x64, osx-arm64, all (默认: win-x64)

.PARAMETER Configuration
    构建配置: Release 或 Debug (默认: Release)

.EXAMPLE
    ./scripts/publish.ps1
    ./scripts/publish.ps1 -Platform all
    ./scripts/publish.ps1 -Platform linux-x64
#>

param(
    [ValidateSet("win-x64", "linux-x64", "linux-arm64", "osx-x64", "osx-arm64", "all")]
    [string]$Platform = "win-x64",
    
    [ValidateSet("Release", "Debug")]
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectRoot = Split-Path -Parent $ScriptDir
$PublishDir = Join-Path $ProjectRoot "publish"

function Copy-UnixScript {
    param(
        [string]$Source,
        [string]$Dest
    )
    $content = Get-Content -Path $Source -Raw
    $content = $content -replace "`r`n", "`n"
    [System.IO.File]::WriteAllText($Dest, $content)
}

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Archery CLI Publisher" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

function Publish-Platform {
    param([string]$rid)
    
    Write-Host "Publishing for $rid..." -ForegroundColor Yellow
    
    $outputDir = Join-Path $PublishDir $rid
    
    # 清理旧文件
    if (Test-Path $outputDir) {
        Remove-Item $outputDir -Recurse -Force
    }
    
    # 发布 CLI (单文件)
    dotnet publish "$ProjectRoot/src/ArcheryCli" `
        -c $Configuration `
        -r $rid `
        --self-contained `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -o $outputDir
    
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Failed to publish CLI for $rid" -ForegroundColor Red
        exit 1
    }
    
    # 发布 Display (单文件，独立进程模式需要)
    dotnet publish "$ProjectRoot/src/ArcheryDisplay" `
        -c $Configuration `
        -r $rid `
        --self-contained `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -o $outputDir
    
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Failed to publish Display for $rid" -ForegroundColor Red
        exit 1
    }
    
    # 显示结果
    $cliExe = if ($rid -like "win-*") { "archery.exe" } else { "archery" }
    $displayExe = if ($rid -like "win-*") { "archery-display.exe" } else { "archery-display" }
    
    Write-Host ""
    Write-Host "  Outputs:" -ForegroundColor Green
    
    $cliPath = Join-Path $outputDir $cliExe
    if (Test-Path $cliPath) {
        $size = (Get-Item $cliPath).Length / 1MB
        Write-Host "    $cliExe : $([math]::Round($size, 2)) MB" -ForegroundColor White
    }
    
    $displayPath = Join-Path $outputDir $displayExe
    if (Test-Path $displayPath) {
        $size = (Get-Item $displayPath).Length / 1MB
        Write-Host "    $displayExe : $([math]::Round($size, 2)) MB" -ForegroundColor White
    }

    if ($rid -like "win-*") {
        Copy-Item (Join-Path $ScriptDir "install.ps1") $outputDir -Force
        Write-Host "    install.ps1" -ForegroundColor White
    } else {
        Copy-UnixScript (Join-Path $ScriptDir "install.sh") (Join-Path $outputDir "install.sh")
        Write-Host "    install.sh" -ForegroundColor White
    }
    
    Write-Host ""
}

# 执行发布
$UnixPublished = $false

if ($Platform -eq "all") {
    Publish-Platform "win-x64"
    Publish-Platform "linux-x64"
    Publish-Platform "linux-arm64"
    Publish-Platform "osx-x64"
    Publish-Platform "osx-arm64"
    $UnixPublished = $true
} else {
    Publish-Platform $Platform
    if ($Platform -notlike "win-*") {
        $UnixPublished = $true
    }
}

if ($UnixPublished) {
    Copy-UnixScript (Join-Path $ScriptDir "install-package.sh") (Join-Path $PublishDir "install.sh")
    Write-Host "Created: publish/install.sh (Linux/macOS 跨平台安装入口)" -ForegroundColor Green
    Write-Host ""
}

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Publish Complete!" -ForegroundColor Green
Write-Host "  Output: $PublishDir" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "  To install:" -ForegroundColor Yellow
if ($Platform -eq "all") {
    Write-Host "    Windows:      ./publish/win-x64/install.ps1" -ForegroundColor White
    Write-Host "    Linux/macOS:  chmod +x ./publish/install.sh && ./publish/install.sh" -ForegroundColor White
} elseif ($Platform -like "win-*") {
    Write-Host "    ./publish/$Platform/install.ps1" -ForegroundColor White
} else {
    Write-Host "    chmod +x ./publish/$Platform/install.sh && ./publish/$Platform/install.sh" -ForegroundColor White
}
Write-Host ""
