using System.Collections.Generic;
using Newtonsoft.Json;

namespace RSPixelTexture.Shared.Models
{
    /// <summary>
    /// 核心像素贴图配置模型 — 在服务端和客户端之间共享
    /// </summary>
    public class PixelTextureConfig
    {
        /// <summary>是否启用贴图像素化</summary>
        [JsonProperty("enabled")]
        public bool Enabled { get; set; } = true;

        /// <summary>分辨率缩放比例 (0.05 ~ 1.0), 0.25 表示缩小到原来的 1/4</summary>
        [JsonProperty("resolutionScale")]
        public float ResolutionScale { get; set; } = 0.25f;

        /// <summary>使用绝对分辨率模式时目标最大宽度</summary>
        [JsonProperty("targetWidth")]
        public int TargetWidth { get; set; } = 64;

        /// <summary>使用绝对分辨率模式时目标最大高度</summary>
        [JsonProperty("targetHeight")]
        public int TargetHeight { get; set; } = 64;

        /// <summary>true=使用绝对分辨率, false=使用缩放比例</summary>
        [JsonProperty("useAbsoluteResolution")]
        public bool UseAbsoluteResolution { get; set; } = false;

        /// <summary>是否启用 Point (No Filter) 模式</summary>
        [JsonProperty("enablePointFilter")]
        public bool EnablePointFilter { get; set; } = true;

        /// <summary>目标 FilterMode, 默认为 Point</summary>
        [JsonProperty("targetFilterMode")]
        public int TargetFilterMode { get; set; } = 0; // 0 = Point

        /// <summary>是否处理漫反射/Albedo 贴图</summary>
        [JsonProperty("processAlbedo")]
        public bool ProcessAlbedo { get; set; } = true;

        /// <summary>是否处理法线贴图</summary>
        [JsonProperty("processNormal")]
        public bool ProcessNormal { get; set; } = false;

        /// <summary>是否处理高光/金属度贴图</summary>
        [JsonProperty("processSpecular")]
        public bool ProcessSpecular { get; set; } = false;

        /// <summary>排除关键词 — 贴图名称包含这些词的将被跳过</summary>
        [JsonProperty("excludeKeywords")]
        public string[] ExcludeKeywords { get; set; } = new[]
        {
            "ui_", "_ui", "icon_", "font_", "hud_",
            "inventory", "menu_", "healthbar", "crosshair"
        };

        /// <summary>最大处理贴图尺寸 — 超过此尺寸的贴图将被跳过</summary>
        [JsonProperty("maxTextureSizeToProcess")]
        public int MaxTextureSizeToProcess { get; set; } = 4096;

        /// <summary>最小处理贴图尺寸 — 小于此尺寸的贴图将被跳过</summary>
        [JsonProperty("minTextureSizeToProcess")]
        public int MinTextureSizeToProcess { get; set; } = 16;

        /// <summary>Debug 配置</summary>
        [JsonProperty("debug")]
        public DebugConfig Debug { get; set; } = new DebugConfig();

        /// <summary>
        /// 创建默认配置的深拷贝
        /// </summary>
        public PixelTextureConfig Clone()
        {
            var json = JsonConvert.SerializeObject(this);
            return JsonConvert.DeserializeObject<PixelTextureConfig>(json);
        }
    }

    /// <summary>
    /// Debug 日志配置
    /// </summary>
    public class DebugConfig
    {
        /// <summary>是否启用 Debug</summary>
        [JsonProperty("enabled")]
        public bool Enabled { get; set; } = true;

        /// <summary>是否记录每个处理的贴图（会产生大量日志）</summary>
        [JsonProperty("logProcessedTextures")]
        public bool LogProcessedTextures { get; set; } = false;

        /// <summary>是否记录每个跳过的贴图</summary>
        [JsonProperty("logSkippedTextures")]
        public bool LogSkippedTextures { get; set; } = false;

        /// <summary>是否记录性能统计信息</summary>
        [JsonProperty("logPerformanceStats")]
        public bool LogPerformanceStats { get; set; } = true;

        /// <summary>日志级别: Debug, Info, Warn, Error</summary>
        [JsonProperty("logLevel")]
        public string LogLevel { get; set; } = "Info";
    }
}
