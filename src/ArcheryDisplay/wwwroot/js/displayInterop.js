// Archery Display JS Interop
// 文件下载：通过隐藏 <a> 标签触发浏览器下载
window.downloadFile = function (url, filename) {
    const link = document.createElement('a');
    link.href = url;
    link.download = filename || '';
    link.style.display = 'none';
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
};

// 复制到剪贴板
window.copyToClipboard = function (text) {
    if (navigator.clipboard && navigator.clipboard.writeText) {
        navigator.clipboard.writeText(text).catch(function (err) {
            console.error('Clipboard API failed:', err);
            fallbackCopy(text);
        });
    } else {
        fallbackCopy(text);
    }
};

function fallbackCopy(text) {
    const textarea = document.createElement('textarea');
    textarea.value = text;
    textarea.style.position = 'fixed';
    textarea.style.opacity = '0';
    document.body.appendChild(textarea);
    textarea.focus();
    textarea.select();
    try {
        document.execCommand('copy');
    } catch (err) {
        console.error('Fallback copy failed:', err);
    }
    document.body.removeChild(textarea);
}

// 复制单元格内容（返回 Promise，支持成功/失败回调）
window.copyCellContent = function(text) {
    if (navigator.clipboard && navigator.clipboard.writeText) {
        return navigator.clipboard.writeText(text).then(function() {
            return true;
        }).catch(function(err) {
            console.error('Clipboard API failed:', err);
            return fallbackCopyWithResult(text);
        });
    } else {
        return Promise.resolve(fallbackCopyWithResult(text));
    }
};

function fallbackCopyWithResult(text) {
    const textarea = document.createElement('textarea');
    textarea.value = text;
    textarea.style.position = 'fixed';
    textarea.style.opacity = '0';
    document.body.appendChild(textarea);
    textarea.focus();
    textarea.select();
    try {
        document.execCommand('copy');
        document.body.removeChild(textarea);
        return true;
    } catch (err) {
        console.error('Fallback copy failed:', err);
        document.body.removeChild(textarea);
        return false;
    }
}

// 打开 URL（新标签页）
window.openUrl = function (url) {
    window.open(url, '_blank');
};

// 注册全局键盘快捷键
window.registerKeyboardShortcuts = function(dotNetHelper) {
    document.addEventListener('keydown', function(e) {
        // Ctrl+Shift+C: 复制整个表格
        if ((e.ctrlKey || e.metaKey) && e.shiftKey && e.key === 'C') {
            e.preventDefault();
            dotNetHelper.invokeMethodAsync('CopyTableShortcut');
        }
        // Ctrl+Shift+S: 复制当前SQL
        else if ((e.ctrlKey || e.metaKey) && e.shiftKey && e.key === 'S') {
            e.preventDefault();
            dotNetHelper.invokeMethodAsync('CopySqlShortcut');
        }
        // Ctrl+W / Cmd+W: 关闭当前Tab
        else if ((e.ctrlKey || e.metaKey) && e.key === 'w') {
            e.preventDefault();
            dotNetHelper.invokeMethodAsync('CloseTabShortcut');
        }
        // Ctrl+Tab: 下一个Tab
        else if (e.ctrlKey && !e.shiftKey && e.key === 'Tab') {
            e.preventDefault();
            dotNetHelper.invokeMethodAsync('NextTabShortcut');
        }
        // Ctrl+Shift+Tab: 上一个Tab
        else if (e.ctrlKey && e.shiftKey && e.key === 'Tab') {
            e.preventDefault();
            dotNetHelper.invokeMethodAsync('PrevTabShortcut');
        }
        // 1-9: 快速切换Tab（仅在无修饰键时）
        else if (!e.ctrlKey && !e.metaKey && !e.altKey && e.key >= '1' && e.key <= '9') {
            var activeEl = document.activeElement;
            if (!activeEl || (activeEl.tagName !== 'INPUT' && activeEl.tagName !== 'TEXTAREA' && !activeEl.isContentEditable)) {
                dotNetHelper.invokeMethodAsync('SwitchTabShortcut', parseInt(e.key));
            }
        }
        // ?: 显示帮助面板
        else if (e.key === '?' && !e.ctrlKey && !e.metaKey && !e.altKey) {
            showShortcutHelp();
        }
        // Esc: 关闭帮助面板
        else if (e.key === 'Escape') {
            hideShortcutHelp();
        }
    });
};

// 显示快捷键帮助面板
window.showShortcutHelp = function() {
    var modal = document.getElementById('shortcut-help-modal');
    if (modal) {
        modal.style.display = 'flex';
    }
};

// 隐藏快捷键帮助面板
window.hideShortcutHelp = function() {
    var modal = document.getElementById('shortcut-help-modal');
    if (modal) {
        modal.style.display = 'none';
    }
};
