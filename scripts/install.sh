#!/bin/bash
#
# Archery CLI Installer for Linux/macOS
#
# Usage:
#   ./scripts/install.sh           # Install
#   ./scripts/install.sh --uninstall  # Uninstall
#

set -e

INSTALL_DIR="$HOME/.local/bin"
EXE_NAME="archery"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(dirname "$SCRIPT_DIR")"

# 卸载
if [ "$1" == "--uninstall" ]; then
    echo "Uninstalling Archery CLI..."
    
    if [ -f "$INSTALL_DIR/$EXE_NAME" ]; then
        rm -f "$INSTALL_DIR/$EXE_NAME"
        echo "Removed: $INSTALL_DIR/$EXE_NAME"
    fi
    
    # 删除支持文件
    rm -rf "$HOME/.local/share/archery-cli"
    
    echo "Uninstall complete!"
    exit 0
fi

echo "========================================"
echo "  Archery CLI Installer"
echo "========================================"
echo ""

# 检测平台
OS=$(uname -s | tr '[:upper:]' '[:lower:]')
ARCH=$(uname -m)

case "$OS" in
    linux)  RID="linux-x64" ;;
    darwin) RID="osx-x64" ;;
    *)      echo "Unsupported OS: $OS"; exit 1 ;;
esac

case "$ARCH" in
    x86_64|amd64)  ;;
    arm64|aarch64) RID="${RID%-x64}-arm64" ;;
    *)             echo "Unsupported architecture: $ARCH"; exit 1 ;;
esac

# 查找源目录
SOURCE="${1:-$PROJECT_ROOT/publish/$RID}"
SOURCE_EXE="$SOURCE/$EXE_NAME"

if [ ! -f "$SOURCE_EXE" ]; then
    echo "Error: Cannot find $SOURCE_EXE"
    echo ""
    echo "Please run publish first:"
    echo "  ./scripts/publish.ps1 -Platform $RID"
    echo ""
    echo "Or on Linux/macOS:"
    echo "  dotnet publish src/ArcheryCli -c Release -r $RID --self-contained"
    exit 1
fi

echo "Source: $SOURCE_EXE"
echo "Platform: $RID"

# 创建安装目录
mkdir -p "$INSTALL_DIR"

# 复制主程序
cp "$SOURCE_EXE" "$INSTALL_DIR/"
chmod +x "$INSTALL_DIR/$EXE_NAME"

# 复制支持文件
DATA_DIR="$HOME/.local/share/archery-cli"
mkdir -p "$DATA_DIR"

for item in skills wwwroot appsettings.json; do
    if [ -e "$SOURCE/$item" ]; then
        cp -r "$SOURCE/$item" "$DATA_DIR/"
        echo "  Copied: $item"
    fi
done

echo "Installed to: $INSTALL_DIR/$EXE_NAME"

# 检查 PATH
if [[ ":$PATH:" != *":$INSTALL_DIR:"* ]]; then
    echo ""
    echo "WARNING: $INSTALL_DIR is not in your PATH" >&2
    echo ""
    echo "Add this to your ~/.bashrc or ~/.zshrc:" >&2
    echo "  export PATH=\"\$HOME/.local/bin:\$PATH\"" >&2
    echo ""
    echo "Or run:" >&2
    echo "  echo 'export PATH=\"\$HOME/.local/bin:\$PATH\"' >> ~/.bashrc" >&2
    echo "  source ~/.bashrc" >&2
fi

# 显示文件大小
SIZE=$(du -h "$INSTALL_DIR/$EXE_NAME" | cut -f1)

echo ""
echo "========================================"
echo "  Installation Complete!"
echo "========================================"
echo ""
echo "  Executable: $INSTALL_DIR/$EXE_NAME"
echo "  Size:       $SIZE"
echo ""
echo "  To get started:"
echo "    archery --help"
echo ""
