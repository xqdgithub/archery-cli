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
    # 显式按 UTF-8 读取，避免 Windows PowerShell 5.1 按 ANSI 解码导致中文乱码；输出无 BOM、LF 换行
    $content = [System.IO.File]::ReadAllText($Source, [System.Text.Encoding]::UTF8)
    $content = $content -replace "`r`n", "`n"
    [System.IO.File]::WriteAllText($Dest, $content, (New-Object System.Text.UTF8Encoding($false)))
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
    
    # 显示结果（仅发布 CLI，ArcheryDisplay 已废弃不参与打包）
    $cliExe = if ($rid -like "win-*") { "archery.exe" } else { "archery" }
    
    Write-Host ""
    Write-Host "  Outputs:" -ForegroundColor Green
    
    $cliPath = Join-Path $outputDir $cliExe
    if (Test-Path $cliPath) {
        $size = (Get-Item $cliPath).Length / 1MB
        Write-Host "    $cliExe : $([math]::Round($size, 2)) MB" -ForegroundColor White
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

function Add-ZipEntryFile {
    param(
        [System.IO.Compression.ZipArchive]$Zip,
        [string]$EntryName,
        [string]$SourcePath,
        [int]$UnixMode
    )
    $entry = [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
        $Zip, $SourcePath, $EntryName, [System.IO.Compression.CompressionLevel]::Optimal)
    $entry.ExternalAttributes = ($UnixMode -bor 0x8000) -shl 16
}

function Add-ZipEntryDirectory {
    param(
        [System.IO.Compression.ZipArchive]$Zip,
        [string]$EntryName
    )
    $entry = $Zip.CreateEntry("$EntryName/", [System.IO.Compression.CompressionLevel]::NoCompression)
    $entry.ExternalAttributes = (0x41ED -shl 16) -bor 0x10  # Unix 0755 + DOS directory 标志
}

# .NET ZipArchive 写出的 "version made by" 主机类型是 MS-DOS，macOS/Linux 解压时不会还原 Unix 权限位，
# 这里把中央目录里的主机类型改为 Unix(3)，使 archery/install.sh 解压后自带可执行权限。
function Set-ZipUnixHost {
    param([string]$ZipPath)

    $bytes = [System.IO.File]::ReadAllBytes($ZipPath)

    $minOffset = [Math]::Max(0, $bytes.Length - 22 - 65535)
    $eocdOffset = -1
    for ($i = $bytes.Length - 22; $i -ge $minOffset; $i--) {
        if ($bytes[$i] -eq 0x50 -and $bytes[$i + 1] -eq 0x4B -and
            $bytes[$i + 2] -eq 0x05 -and $bytes[$i + 3] -eq 0x06) {
            $eocdOffset = $i
            break
        }
    }
    if ($eocdOffset -lt 0) { return }

    $entryCount = [BitConverter]::ToUInt16($bytes, $eocdOffset + 10)
    $offset = [BitConverter]::ToUInt32($bytes, $eocdOffset + 16)
    for ($n = 0; $n -lt $entryCount; $n++) {
        if ($offset + 46 -gt $bytes.Length) { break }
        if (-not ($bytes[$offset] -eq 0x50 -and $bytes[$offset + 1] -eq 0x4B -and
                  $bytes[$offset + 2] -eq 0x01 -and $bytes[$offset + 3] -eq 0x02)) { break }

        $bytes[$offset + 4] = 30  # ZIP 规范版本
        $bytes[$offset + 5] = 3   # 主机系统: Unix

        $nameLen = [BitConverter]::ToUInt16($bytes, $offset + 28)
        $extraLen = [BitConverter]::ToUInt16($bytes, $offset + 30)
        $commentLen = [BitConverter]::ToUInt16($bytes, $offset + 32)
        $offset += 46 + $nameLen + $extraLen + $commentLen
    }

    [System.IO.File]::WriteAllBytes($ZipPath, $bytes)
}

function New-PlatformZip {
    param([string]$rid)

    $platformDir = Join-Path $PublishDir $rid
    $zipPath = Join-Path $PublishDir "$rid.zip"
    if (Test-Path $zipPath) {
        Remove-Item $zipPath -Force
    }

    $isWindowsPlatform = $rid -like "win-*"
    $fs = [System.IO.File]::Open($zipPath, [System.IO.FileMode]::CreateNew)
    $zip = New-Object System.IO.Compression.ZipArchive(
        $fs, [System.IO.Compression.ZipArchiveMode]::Create, $false, [System.Text.Encoding]::UTF8)
    try {
        # Linux/macOS 包根目录附带跨平台安装入口（自动识别 OS/CPU 后转调对应平台 install.sh）
        if (-not $isWindowsPlatform) {
            Add-ZipEntryFile $zip "install.sh" (Join-Path $PublishDir "install.sh") 0x1ED
        }

        Add-ZipEntryDirectory $zip $rid

        foreach ($item in Get-ChildItem $platformDir -Recurse) {
            $rel = "$rid/" + $item.FullName.Substring($platformDir.Length + 1).Replace('\', '/')
            if ($item.PSIsContainer) {
                Add-ZipEntryDirectory $zip $rel
            } else {
                $executableNames = @("archery", "archery.exe", "install.sh", "install.ps1")
                $mode = if ($executableNames -contains $item.Name) { 0x1ED } else { 0x1A4 }
                Add-ZipEntryFile $zip $rel $item.FullName $mode
            }
        }
    } finally {
        $zip.Dispose()
        $fs.Dispose()
    }

    Set-ZipUnixHost $zipPath

    $sizeMB = [math]::Round((Get-Item $zipPath).Length / 1MB, 2)
    Write-Host "    $rid.zip ($sizeMB MB, 含安装脚本)" -ForegroundColor White
}

# 执行发布
$Targets = if ($Platform -eq "all") {
    @("win-x64", "linux-x64", "linux-arm64", "osx-x64", "osx-arm64")
} else {
    @($Platform)
}

foreach ($rid in $Targets) {
    Publish-Platform $rid
}

if ($Targets | Where-Object { $_ -notlike "win-*" }) {
    Copy-UnixScript (Join-Path $ScriptDir "install-package.sh") (Join-Path $PublishDir "install.sh")
    Write-Host "Created: publish/install.sh (Linux/macOS 跨平台安装入口)" -ForegroundColor Green
    Write-Host ""
}

Write-Host "Packing archives..." -ForegroundColor Yellow
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach ($rid in $Targets) {
    New-PlatformZip $rid
}
Write-Host ""

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Publish Complete!" -ForegroundColor Green
Write-Host "  Output: $PublishDir" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "  To install:" -ForegroundColor Yellow
if ($Platform -eq "all") {
    Write-Host "    Windows:      ./publish/win-x64/install.ps1" -ForegroundColor White
    Write-Host "    Linux/macOS:  chmod +x ./publish/install.sh && ./publish/install.sh" -ForegroundColor White
    Write-Host "    或解压对应 zip 后运行其中的 install 脚本" -ForegroundColor White
} elseif ($Platform -like "win-*") {
    Write-Host "    ./publish/$Platform/install.ps1" -ForegroundColor White
    Write-Host "    或解压 ./publish/$Platform.zip 后运行 $Platform/install.ps1" -ForegroundColor White
} else {
    Write-Host "    chmod +x ./publish/$Platform/install.sh && ./publish/$Platform/install.sh" -ForegroundColor White
    Write-Host "    或解压 ./publish/$Platform.zip 后 chmod +x install.sh && ./install.sh" -ForegroundColor White
}
Write-Host ""
