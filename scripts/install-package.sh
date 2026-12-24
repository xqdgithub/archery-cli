#!/bin/bash
#
# Archery CLI 跨平台安装入口（发布包根目录）
# 自动检测 Linux/macOS 及 CPU 架构，调用对应平台目录下的 install.sh
#
# Usage:
#   ./install.sh              # Install
#   ./install.sh --uninstall  # Uninstall
#

set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

if [ "$1" == "--uninstall" ]; then
    echo "Uninstalling Archery CLI..."
    rm -f "$HOME/.local/bin/archery"
    rm -rf "$HOME/.local/share/archery-cli"
    echo "Uninstall complete!"
    exit 0
fi

OS=$(uname -s | tr '[:upper:]' '[:lower:]')
ARCH=$(uname -m)

case "$OS" in
    linux)  RID="linux-x64" ;;
    darwin) RID="osx-x64" ;;
    *)      echo "Unsupported OS: $OS (Windows 请使用 win-x64/install.ps1)"; exit 1 ;;
esac

case "$ARCH" in
    x86_64|amd64)  ;;
    arm64|aarch64) RID="${RID%-x64}-arm64" ;;
    *)             echo "Unsupported architecture: $ARCH"; exit 1 ;;
esac

PLATFORM_DIR="$SCRIPT_DIR/$RID"
INSTALLER="$PLATFORM_DIR/install.sh"

if [ ! -f "$INSTALLER" ]; then
    echo "Error: This package does not include a build for $RID"
    echo ""
    echo "Available platforms:"
    for dir in "$SCRIPT_DIR"/*-*/; do
        [ -f "${dir}install.sh" ] && echo "  $(basename "$dir")"
    done
    exit 1
fi

exec bash "$INSTALLER" "$@"
