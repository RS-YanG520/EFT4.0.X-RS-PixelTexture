using System.Collections.Generic;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SemanticVersioning;

namespace RSPixelTexture.Server
{
    /// <summary>
    /// RS-PixelTexture 服务端元数据 — 仅用于在 SPT 启动器模组列表中显示
    /// </summary>
    public record ModMetadata : AbstractModMetadata
    {
        public override string ModGuid { get; init; } = "com.rs.pixeltexture";
        public override string Name { get; init; } = "RS-PixelTexture";
        public override string Author { get; init; } = "兔子奶糖";
        public override List<string> Contributors { get; init; } = null;
        public override Version Version { get; init; } = new("1.0.0");
        public override Range SptVersion { get; init; } = new("~4.0.0");
        public override List<string> Incompatibilities { get; init; } = null;
        public override Dictionary<string, Range> ModDependencies { get; init; } = null;
        public override string Url { get; init; } = null;
        public override bool? IsBundleMod { get; init; } = false;
        public override string License { get; init; } = "MIT";
    }
}
