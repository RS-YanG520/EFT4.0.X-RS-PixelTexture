# RS-PixelTexture — SPT 4.0 像素贴图模组

将所有场景贴图修改为像素化/低分辨率风格（类似 Minecraft），Filter Mode 改为 Point（no filter），同时保留 UI 贴图不变。

## 功能特性

- 🎮 **像素化场景贴图** — 降采样所有场景贴图到可配置的分辨率
- 🔲 **Point Filter（No Filter）** — 实现 Minecraft 式的像素块风格
- 🛡️ **UI 保留** — 智能分类器自动跳过 UI 贴图（图标、字体、HUD等）
- ⚙️ **双端配置面板** — 客户端 F12 配置管理器 + 服务端 Web 面板
- 🐛 **Debug 日志** — F12 中可开关的详细调试日志
- 🔄 **运行时更新** — 配置变更即时生效，无需重启

## 目录结构

```
RS-PixelTexture/
├── Shared/            # 共享模型库 (netstandard2.0)
│   └── Models/        # PixelTextureConfig, DebugLogEntry, etc.
├── Server/            # SPT 服务端模组 (net9.0)
│   ├── Controllers/   # Web API 控制器
│   ├── Services/      # ConfigService, DebugLogService
│   └── wwwroot/       # F12 Web 配置面板
├── Client/            # BepInEx 客户端插件 (netstandard2.1)
│   ├── Patches/       # Harmony 补丁 (Texture2D, Material)
│   ├── Services/      # TextureProcessor, TextureClassifier, ConfigClient
│   └── Components/    # MonoBehaviour 运行时组件
└── build-deploy.ps1   # 构建部署脚本
```

## 快速开始

### 构建和部署

```powershell
.\build-deploy.ps1
```

### 手动部署

**服务端：** 复制到 `SPT/user/mods/RS-PixelTexture/`
- `RS-PixelTexture.Server.dll`
- `RS-PixelTexture.Shared.dll`
- `wwwroot/` 目录

**客户端：** 复制到 `BepInEx/plugins/RS-PixelTexture/`
- `RS-PixelTexture.dll`
- `RS-PixelTexture.Shared.dll`

## 配置说明

### 客户端 F12 配置管理器
游戏内按 F12 → 找到 "RS-PixelTexture" → 可直接调整以下参数：

| 分类 | 参数 | 默认值 | 说明 |
|------|------|--------|------|
| General | Enabled | true | 启用/禁用贴图像素化 |
| Texture | Resolution Scale | 0.25 | 缩放比例 (0.05 ~ 1.0) |
| Texture | Point Filter | true | 启用 Point (No Filter) 模式 |
| Debug | Enable Debug | true | 启用/禁用 Debug 日志 |

修改后立即生效，无需重启。

## API 端点

服务端 Web 面板可访问以下 API（需要 SPT 服务运行）：

```
GET  /pixel-texture/api/config     获取当前配置
POST /pixel-texture/api/config     更新配置
POST /pixel-texture/api/config/reset  重置默认
POST /pixel-texture/api/config/export 导出配置
POST /pixel-texture/api/config/import 导入配置
GET  /pixel-texture/api/debug/logs   获取调试日志
DELETE /pixel-texture/api/debug/logs 清空调试日志
GET  /pixel-texture/api/stats      获取统计信息
GET  /pixel-texture/api/health     健康检查
```

## 技术架构

- **客户端：** BepInEx 插件 + Harmony 补丁拦截 Unity Texture2D/Material 加载
- **贴图分类：** 4 层智能过滤（名称、路径、Shader、尺寸）
- **降采样：** CPU 最近邻 + GPU Blit（Point采样）双模式
- **服务端：** ASP.NET Core Web API + 静态 HTML5 配置面板
- **通信：** HTTP 轮询配置同步

## 许可

MIT License
