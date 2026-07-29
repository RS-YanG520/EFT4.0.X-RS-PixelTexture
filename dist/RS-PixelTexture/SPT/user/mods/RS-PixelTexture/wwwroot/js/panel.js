/**
 * RS-PixelTexture — F12 配置面板交互逻辑
 */

document.addEventListener('DOMContentLoaded', () => {
    // ---- DOM 元素引用 ----
    const $ = (sel) => document.querySelector(sel);
    const $$ = (sel) => document.querySelectorAll(sel);

    // 状态
    let currentConfig = null;
    let statusOk = false;

    // ---- 初始化 ----
    initTabs();
    loadConfig();
    checkHealth();

    // ---- Tab 切换 ----
    function initTabs() {
        $$('.tab-btn').forEach(btn => {
            btn.addEventListener('click', () => {
                $$('.tab-btn').forEach(b => b.classList.remove('active'));
                $$('.tab-content').forEach(c => c.classList.remove('active'));
                btn.classList.add('active');
                const tabId = 'tab-' + btn.dataset.tab;
                $(`#${tabId}`)?.classList.add('active');

                // 切换到 Debug tab 时自动刷新日志
                if (btn.dataset.tab === 'debug') refreshLogs();
                if (btn.dataset.tab === 'tools') refreshStats();
            });
        });
    }

    // ---- 加载配置 ----
    async function loadConfig() {
        try {
            currentConfig = await ApiClient.getConfig();
            renderConfig(currentConfig);
            updateStatus('ok');
        } catch (err) {
            showToast('无法加载配置: ' + err.message, 'error');
            updateStatus('error');
        }
    }

    // ---- 渲染配置到 UI ----
    function renderConfig(cfg) {
        // 通用设置
        $('#enabled').checked = cfg.enabled;
        $('#enablePointFilter').checked = cfg.enablePointFilter;
        $('#useAbsoluteResolution').checked = cfg.useAbsoluteResolution;
        $('#resolutionScale').value = cfg.resolutionScale;
        $('#scaleValue').textContent = cfg.resolutionScale;
        $('#targetWidth').value = cfg.targetWidth;
        $('#targetHeight').value = cfg.targetHeight;
        $('#processAlbedo').checked = cfg.processAlbedo;
        $('#processNormal').checked = cfg.processNormal;
        $('#processSpecular').checked = cfg.processSpecular;

        // 分辨率模式切换
        toggleResolutionMode(cfg.useAbsoluteResolution);

        // 高级参数
        $('#maxTextureSize').value = cfg.maxTextureSizeToProcess;
        $('#minTextureSize').value = cfg.minTextureSizeToProcess;
        $('#excludeKeywords').value = (cfg.excludeKeywords || []).join('\n');

        // Debug
        const dbg = cfg.debug || {};
        $('#debugEnabled').checked = dbg.enabled !== false;
        $('#logProcessedTextures').checked = dbg.logProcessedTextures === true;
        $('#logSkippedTextures').checked = dbg.logSkippedTextures === true;
        $('#logPerformanceStats').checked = dbg.logPerformanceStats !== false;
    }

    // ---- 从 UI 收集配置 ----
    function collectConfig() {
        return {
            ...currentConfig,
            enabled: $('#enabled').checked,
            enablePointFilter: $('#enablePointFilter').checked,
            useAbsoluteResolution: $('#useAbsoluteResolution').checked,
            resolutionScale: parseFloat($('#resolutionScale').value),
            targetWidth: parseInt($('#targetWidth').value) || 64,
            targetHeight: parseInt($('#targetHeight').value) || 64,
            processAlbedo: $('#processAlbedo').checked,
            processNormal: $('#processNormal').checked,
            processSpecular: $('#processSpecular').checked,
            maxTextureSizeToProcess: parseInt($('#maxTextureSize').value) || 4096,
            minTextureSizeToProcess: parseInt($('#minTextureSize').value) || 16,
            excludeKeywords: $('#excludeKeywords').value
                .split('\n')
                .map(k => k.trim())
                .filter(k => k.length > 0),
            debug: {
                enabled: $('#debugEnabled').checked,
                logProcessedTextures: $('#logProcessedTextures').checked,
                logSkippedTextures: $('#logSkippedTextures').checked,
                logPerformanceStats: $('#logPerformanceStats').checked,
                logLevel: 'Info'
            }
        };
    }

    // ---- 分辨率模式切换 ----
    function toggleResolutionMode(useAbsolute) {
        $('#scaleGroup').style.display = useAbsolute ? 'none' : 'block';
        $('#absoluteGroup').style.display = useAbsolute ? 'flex' : 'none';
    }

    $('#useAbsoluteResolution').addEventListener('change', function() {
        toggleResolutionMode(this.checked);
    });

    // ---- 滑块值显示 ----
    $('#resolutionScale').addEventListener('input', function() {
        $('#scaleValue').textContent = this.value;
    });

    // ---- 保存配置 ----
    $('#btnSave').addEventListener('click', async () => {
        try {
            const cfg = collectConfig();
            await ApiClient.updateConfig(cfg);
            currentConfig = cfg;
            showToast('✅ 配置已保存', 'success');
        } catch (err) {
            showToast('❌ 保存失败: ' + err.message, 'error');
        }
    });

    $('#btnSaveAdvanced').addEventListener('click', async () => {
        try {
            const cfg = collectConfig();
            await ApiClient.updateConfig(cfg);
            currentConfig = cfg;
            showToast('✅ 高级配置已保存', 'success');
        } catch (err) {
            showToast('❌ 保存失败: ' + err.message, 'error');
        }
    });

    // ---- 重置配置 ----
    $('#btnReset').addEventListener('click', async () => {
        if (!confirm('确定要重置为默认配置吗？当前配置将丢失。')) return;
        try {
            currentConfig = await ApiClient.resetConfig();
            renderConfig(currentConfig);
            showToast('🔄 配置已重置', 'info');
        } catch (err) {
            showToast('❌ 重置失败: ' + err.message, 'error');
        }
    });

    // ---- Debug 日志 ----
    async function refreshLogs() {
        const level = $('#logLevelFilter').value || null;
        try {
            const logs = await ApiClient.getLogs(level, 200);
            renderLogs(logs);
        } catch (err) {
            $('#logContainer').innerHTML =
                `<div class="log-empty">加载失败: ${err.message}</div>`;
        }
    }

    function renderLogs(logs) {
        const container = $('#logContainer');
        if (!logs || logs.length === 0) {
            container.innerHTML = '<div class="log-empty">暂无日志</div>';
            return;
        }

        container.innerHTML = logs.reverse().map(log =>
            `<div class="log-entry level-${log.level}">
                <span class="log-time">[${log.timestamp?.substring(11, 19) || ''}]</span>
                <span class="log-level">[${log.level}]</span>
                <span class="log-source">[${log.source}]</span>
                <span class="log-msg">${escapeHtml(log.message)}</span>
            </div>`
        ).join('');
    }

    $('#btnRefreshLogs').addEventListener('click', refreshLogs);
    $('#btnClearLogs').addEventListener('click', async () => {
        if (!confirm('确定清空所有日志？')) return;
        try {
            await ApiClient.clearLogs();
            $('#logContainer').innerHTML = '<div class="log-empty">日志已清空</div>';
            showToast('🗑️ 日志已清空', 'info');
        } catch (err) {
            showToast('❌ 清空失败: ' + err.message, 'error');
        }
    });

    // ---- 工具 ----
    $('#btnExport').addEventListener('click', async () => {
        try {
            const result = await ApiClient.exportConfig();
            // 复制到剪贴板
            await navigator.clipboard.writeText(result.config);
            showToast('📋 配置 JSON 已复制到剪贴板', 'success');
        } catch (err) {
            showToast('❌ 导出失败: ' + err.message, 'error');
        }
    });

    $('#btnImport').addEventListener('click', async () => {
        const json = $('#importJson').value.trim();
        if (!json) {
            showToast('请粘贴配置 JSON', 'error');
            return;
        }
        try {
            currentConfig = await ApiClient.importConfig(json);
            renderConfig(currentConfig);
            $('#importJson').value = '';
            showToast('✅ 配置已导入并应用', 'success');
        } catch (err) {
            showToast('❌ 导入失败: ' + err.message, 'error');
        }
    });

    // ---- 状态刷新 ----
    async function refreshStats() {
        try {
            const stats = await ApiClient.getStats();
            $('#statStatus').textContent = stats.config?.enabled ? '运行中' : '已暂停';
            $('#statVersion').textContent = stats.configVersion;
            $('#statHash').textContent = (stats.configHash || '').substring(0, 16) + '...';
            $('#statLogCount').textContent = stats.debugStats?.totalEntries || 0;
        } catch (err) {
            $('#statStatus').textContent = '连接失败';
        }
    }

    $('#btnRefreshStats').addEventListener('click', refreshStats);

    // ---- 健康检查 ----
    async function checkHealth() {
        try {
            await ApiClient.health();
            updateStatus('ok');
        } catch (err) {
            updateStatus('error');
        }
    }

    function updateStatus(state) {
        const indicator = $('#statusIndicator');
        if (state === 'ok') {
            indicator.textContent = '🟢';
            indicator.title = '服务正常';
            statusOk = true;
        } else if (state === 'error') {
            indicator.textContent = '🔴';
            indicator.title = '连接失败';
            statusOk = false;
        } else {
            indicator.textContent = '🟡';
            indicator.title = '正在连接...';
        }
    }

    // ---- Toast 通知 ----
    function showToast(message, type) {
        const toast = $('#toast');
        toast.textContent = message;
        toast.className = `toast show ${type}`;
        clearTimeout(toast._timeout);
        toast._timeout = setTimeout(() => {
            toast.classList.remove('show');
        }, 3000);
    }

    // ---- 工具函数 ----
    function escapeHtml(text) {
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }

    // ---- 定期健康检查 ----
    setInterval(checkHealth, 30000);
});
