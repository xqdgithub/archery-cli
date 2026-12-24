#!/bin/bash
#
# Archery CLI Installer for Linux/macOS
#
# Usage:
#   ./install.sh              # Install (from publish package or scripts/)
#   ./install.sh --uninstall  # Uninstall
#   ./install.sh /path/to/publish/linux-x64
#

set -e

INSTALL_DIR="$HOME/.local/share/archery-cli"
BIN_DIR="$HOME/.local/bin"
BIN_LINK="$BIN_DIR/archery"
EXE_NAME="archery"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(dirname "$SCRIPT_DIR")"

# 卸载
if [ "$1" == "--uninstall" ]; then
    echo "Uninstalling Archery CLI..."

    rm -f "$BIN_LINK"
    if [ -d "$INSTALL_DIR" ]; then
        rm -rf "$INSTALL_DIR"
        echo "Removed: $INSTALL_DIR"
    fi

    echo "Uninstall complete!"
    exit 0
fi

echo "========================================"
echo "  Archery CLI Installer"
echo "========================================"
echo ""

# 检测平台（用于回退到项目 publish 目录）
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

# 查找源目录：优先使用脚本同目录（发布包内），否则回退到项目 publish 目录
if [ -n "$1" ] && [ "$1" != "--uninstall" ]; then
    SOURCE="$1"
elif [ -f "$SCRIPT_DIR/$EXE_NAME" ]; then
    SOURCE="$SCRIPT_DIR"
else
    SOURCE="$PROJECT_ROOT/publish/$RID"
fi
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

echo "Source:   $SOURCE_EXE"
echo "Platform: $RID"
echo "Install:  $INSTALL_DIR"

mkdir -p "$INSTALL_DIR" "$BIN_DIR"

echo "Copying files..."

cp "$SOURCE_EXE" "$INSTALL_DIR/"
chmod +x "$INSTALL_DIR/$EXE_NAME"

for item in skills; do
    if [ -e "$SOURCE/$item" ]; then
        rm -rf "$INSTALL_DIR/$item"
        cp -r "$SOURCE/$item" "$INSTALL_DIR/"
        echo "  Copied: $item"
    fi
done

for f in "$SOURCE"/*.runtimeconfig.json "$SOURCE"/*.staticwebassets.endpoints.json; do
    if [ -e "$f" ]; then
        cp "$f" "$INSTALL_DIR/"
        echo "  Copied: $(basename "$f")"
    fi
done

# macOS: 移除从其他平台/网络传输带来的隔离属性，并 ad-hoc 签名（Apple Silicon 必需）
if [ "$OS" = "darwin" ]; then
    xattr -dr com.apple.quarantine "$INSTALL_DIR" 2>/dev/null || true
    if command -v codesign >/dev/null 2>&1; then
        codesign --force --sign - "$INSTALL_DIR/$EXE_NAME" >/dev/null 2>&1 || true
    fi
fi

ln -sf "$INSTALL_DIR/$EXE_NAME" "$BIN_LINK"

echo "Linked: $BIN_LINK -> $INSTALL_DIR/$EXE_NAME"

if [[ ":$PATH:" != *":$BIN_DIR:"* ]]; then
    echo ""
    echo "WARNING: $BIN_DIR is not in your PATH" >&2
    echo ""
    echo "Add this to your ~/.bashrc or ~/.zshrc:" >&2
    echo "  export PATH=\"\$HOME/.local/bin:\$PATH\"" >&2
    echo ""
    echo "Or run:" >&2
    echo "  echo 'export PATH=\"\$HOME/.local/bin:\$PATH\"' >> ~/.bashrc" >&2
    echo "  source ~/.bashrc" >&2
fi

SIZE=$(du -h "$INSTALL_DIR/$EXE_NAME" | cut -f1)

echo ""
echo "========================================"
echo "  Installation Complete!"
echo "========================================"
echo ""
echo "  Executable: $BIN_LINK"
echo "  App files:  $INSTALL_DIR"
echo "  Size:       $SIZE"
echo ""
echo "  To get started:"
echo "    archery --help"
echo ""
