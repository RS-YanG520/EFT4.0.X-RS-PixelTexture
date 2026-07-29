/**
 * RS-PixelTexture API 调用封装
 * 所有服务端 API 请求的统一入口
 */

const API_BASE = '/pixel-texture/api';

const ApiClient = {
    /**
     * GET 请求
     */
    async get(endpoint) {
        try {
            const response = await fetch(`${API_BASE}${endpoint}`, {
                method: 'GET',
                headers: { 'Accept': 'application/json' }
            });
            if (!response.ok) {
                throw new Error(`HTTP ${response.status}: ${response.statusText}`);
            }
            return await response.json();
        } catch (err) {
            console.error(`[API] GET ${endpoint} 失败:`, err);
            throw err;
        }
    },

    /**
     * POST 请求
     */
    async post(endpoint, data = {}) {
        try {
            const response = await fetch(`${API_BASE}${endpoint}`, {
                method: 'POST',
                headers: {
                    'Accept': 'application/json',
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify(data)
            });
            if (!response.ok) {
                const errText = await response.text();
                throw new Error(errText || `HTTP ${response.status}`);
            }
            return await response.json();
        } catch (err) {
            console.error(`[API] POST ${endpoint} 失败:`, err);
            throw err;
        }
    },

    /**
     * DELETE 请求
     */
    async del(endpoint) {
        try {
            const response = await fetch(`${API_BASE}${endpoint}`, {
                method: 'DELETE',
                headers: { 'Accept': 'application/json' }
            });
            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }
            return await response.json();
        } catch (err) {
            console.error(`[API] DELETE ${endpoint} 失败:`, err);
            throw err;
        }
    },

    // ---- 便捷方法 ----

    /** 获取完整配置 */
    getConfig() { return this.get('/config'); },

    /** 更新配置 */
    updateConfig(config) { return this.post('/config', config); },

    /** 获取配置 Hash/版本 */
    getConfigHash() { return this.get('/config/hash'); },

    /** 重置配置 */
    resetConfig() { return this.post('/config/reset'); },

    /** 导出配置 */
    exportConfig() { return this.post('/config/export'); },

    /** 导入配置 */
    importConfig(configJson) { return this.post('/config/import', { configJson }); },

    /** 获取 Debug 日志 */
    getLogs(level, count) {
        const params = new URLSearchParams();
        if (level) params.set('level', level);
        if (count) params.set('count', count.toString());
        const qs = params.toString();
        return this.get(`/debug/logs${qs ? '?' + qs : ''}`);
    },

    /** 清空 Debug 日志 */
    clearLogs() { return this.del('/debug/logs'); },

    /** 获取统计信息 */
    getStats() { return this.get('/stats'); },

    /** 健康检查 */
    health() { return this.get('/health'); }
};
