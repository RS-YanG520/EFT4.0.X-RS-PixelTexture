namespace RSPixelTexture.Shared.Models
{
    /// <summary>
    /// 贴图过滤目标 — 区分场景贴图和 UI 贴图
    /// </summary>
    public enum TextureFilterTarget
    {
        /// <summary>场景贴图 — 需要处理</summary>
        Scene = 0,

        /// <summary>UI 贴图 — 跳过处理</summary>
        UI = 1,

        /// <summary>未知 — 根据规则判断</summary>
        Unknown = 2,

        /// <summary>已处理 — 已经像素化</summary>
        Processed = 3,

        /// <summary>跳过 — 明确排除</summary>
        Skipped = 4
    }
}
