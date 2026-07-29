using System;
using Newtonsoft.Json;

namespace RSPixelTexture.Shared.Models
{
    /// <summary>
    /// Debug 日志条目 — 记录单条调试信息
    /// </summary>
    public class DebugLogEntry
    {
        /// <summary>日志时间戳</summary>
        [JsonProperty("timestamp")]
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        /// <summary>日志级别</summary>
        [JsonProperty("level")]
        public string Level { get; set; } = "Info";

        /// <summary>来源模块</summary>
        [JsonProperty("source")]
        public string Source { get; set; } = "Unknown";

        /// <summary>日志消息</summary>
        [JsonProperty("message")]
        public string Message { get; set; } = string.Empty;

        /// <summary>附加上下文数据</summary>
        [JsonProperty("data")]
        public object? Data { get; set; }

        public override string ToString()
        {
            return $"[{Timestamp:HH:mm:ss}] [{Level}] [{Source}] {Message}";
        }
    }
}
