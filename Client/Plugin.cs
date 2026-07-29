using System;
using System.Collections;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RSPixelTexture.Client
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("com.SPT.core", BepInDependency.DependencyFlags.HardDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.rs.pixeltexture";
        public const string PluginName = "RS-PixelTexture";
        public const string PluginVersion = "1.0.0";

        internal static Plugin Instance;

        private ConfigEntry<bool> _cfgEnabled;
        private ConfigEntry<float> _cfgResolutionScale;
        private ConfigEntry<bool> _cfgEnablePointFilter;
        private ConfigEntry<bool> _cfgDebugEnabled;

        private Harmony _harmony;
        private int _totalFound, _totalProcessed, _totalSkipped;
        private Coroutine _scanCoroutine;

        internal bool IsEnabled => _cfgEnabled?.Value ?? false;

        // 只排除 UI 和特效 Shader，角色/武器/场景全部像素化
        private static readonly HashSet<string> ExcludedShaderKeywords = new HashSet<string>
        {
            "UI/", "Hidden/", "Sprites/",
            "ScreenMask", "OpticGlass", "OpticCullingMask", "Collimator",
            "BackLens", "ChromaticAberration",
            "Custom Global Fog", "Custom_multiFlareOffScreen",
        };

        private static readonly HashSet<string> UIComponentNames = new HashSet<string>
        {
            "Canvas", "CanvasRenderer", "RectTransform"
        };

        private void Awake()
        {
            Instance = this;

            _cfgEnabled = Config.Bind("General", "Enabled", true, "启用贴图像素化");
            _cfgResolutionScale = Config.Bind("Texture", "Resolution Scale", 0.25f,
                new ConfigDescription("贴图缩放比例 (0.05 ~ 1.0)", new AcceptableValueRange<float>(0.05f, 1.0f)));
            _cfgEnablePointFilter = Config.Bind("Texture", "Point Filter", true,
                "启用 Point (No Filter) 像素模式");
            _cfgDebugEnabled = Config.Bind("Debug", "Enable Debug", true, "启用 Debug 日志");

            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll(typeof(InstantiatePatch));
            SceneManager.sceneLoaded += OnSceneLoaded;

            Logger.LogInfo($"[RS-PixelTexture] v{PluginVersion} | Enabled={_cfgEnabled.Value} | Scale={_cfgResolutionScale.Value} | Point={_cfgEnablePointFilter.Value}");

            // F12 改参数 → 清缓存 + 重新扫描
            _cfgResolutionScale.SettingChanged += OnConfigChanged;
            _cfgEnablePointFilter.SettingChanged += OnConfigChanged;
            _cfgEnabled.SettingChanged += OnConfigChanged;
        }

        private void OnConfigChanged(object s, EventArgs e)
        {
            _pixelCache.Clear(); // 清除像素缓存（保留原始贴图引用！）
            _blitOK = 0;
            _blitFail = 0;
            Logger.LogInfo($"[RS-PixelTexture] 配置变更: Scale={_cfgResolutionScale.Value} Point={_cfgEnablePointFilter.Value} — 重新扫描");

            if (_scanCoroutine != null) StopCoroutine(_scanCoroutine);
            _scanCoroutine = StartCoroutine(FullScan());
        }

        private void Start()
        {
            if (!_cfgEnabled.Value) return;
            Logger.LogInfo("[RS-PixelTexture] 已启动，2秒后初始扫描...");
            _scanCoroutine = StartCoroutine(FullScan());
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchAll(PluginGuid);
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Logger.LogInfo("[RS-PixelTexture] 插件已卸载");
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!_cfgEnabled.Value) return;
            // 只响应非纯UI场景
            if (scene.name == "EnvironmentUIScene" || scene.name == "EnvironmentUISceneWood" ||
                scene.name == "LoginUIScene" || scene.name == "PreloaderUIScene" ||
                scene.name == "CommonUIScene" || scene.name == "MenuUIScene" ||
                scene.name == "GameUIScene" || scene.name == "DissonanceSetup" ||
                scene.name == "Empty")
                return;

            Logger.LogInfo($"[RS-PixelTexture] 场景加载: {scene.name}，2秒后扫描...");
            if (_scanCoroutine != null) StopCoroutine(_scanCoroutine);
            _scanCoroutine = StartCoroutine(DelayedGameScan());
        }

        private IEnumerator DelayedGameScan()
        {
            yield return new WaitForSeconds(2f);
            if (!_cfgEnabled.Value) yield break;
            _pixelCache.Clear();
            DoScan("场景扫描");
        }

        private IEnumerator FullScan()
        {
            yield return new WaitForSeconds(3f);
            if (!_cfgEnabled.Value) yield break;
            DoScan("主扫描");
            yield return new WaitForSeconds(8f);
            if (!_cfgEnabled.Value) yield break;
            DoScan("补扫");
        }

        private void DoScan(string label)
        {
            _totalFound = 0; _totalProcessed = 0; _totalSkipped = 0;
            _blitOK = 0; _blitFail = 0;
            ProcessAllRenderers();
            Logger.LogInfo($"[RS-PixelTexture] {label} -> Found:{_totalFound} Processed:{_totalProcessed} Skipped:{_totalSkipped} BlitOK:{_blitOK} BlitFail:{_blitFail}");
        }

        // ===== 核心处理 =====

        // 双向映射解决 InstanceID 变化问题：
        // 原始贴图引用 → (原图, 原始w, 原始h)
        private Dictionary<Texture2D, (Texture2D tex, int w, int h)> _originals = new Dictionary<Texture2D, (Texture2D, int, int)>();
        // 反向映射：像素贴图 → 原始贴图引用
        private Dictionary<Texture2D, Texture2D> _pixelToOriginal = new Dictionary<Texture2D, Texture2D>();
        // 像素缓存：(原始贴图, prop) → 像素版本
        private Dictionary<(Texture2D, string), Texture2D> _pixelCache = new Dictionary<(Texture2D, string), Texture2D>();

        private static readonly string[] AllTexProps = {
            "_MainTex", "_BaseMap", "_Albedo",
            "_BumpMap", "_NormalMap",
            "_SpecGlossMap", "_MetallicGlossMap", "_GlossMap",
            "_ParallaxMap", "_OcclusionMap",
            "_DetailTex", "_DetailMap",
            "_EmissionMap", "_EmissiveMap",
            "_MaskTex", "_OpacityTex"
        };

        private void ProcessAllRenderers()
        {
            var renderers = FindObjectsOfType<Renderer>();
            if (renderers == null || renderers.Length == 0) return;
            _totalFound = renderers.Length;

            foreach (var renderer in renderers)
            {
                if (renderer == null) continue;
                string tn = renderer.GetType().Name;
                if (tn == "ParticleSystemRenderer" || tn == "LineRenderer" ||
                    tn == "TrailRenderer" || tn == "SpriteRenderer" || tn == "CanvasRenderer")
                { _totalSkipped++; continue; }
                if (HasUIComponentInHierarchy(renderer.gameObject)) { _totalSkipped++; continue; }

                bool processed = false;

                // 处理 MaterialPropertyBlock（贴花/无缝贴图常用）
                var mpb = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(mpb);
                foreach (var pn in AllTexProps)
                {
                    var t = mpb.GetTexture(pn) as Texture2D;
                    if (t == null || t.width < 8) continue;
                    var ptex = ResolvePixelTex(t, pn);
                    if (ptex != t) { mpb.SetTexture(pn, ptex); processed = true; }
                }
                if (processed) renderer.SetPropertyBlock(mpb);

                var materials = renderer.materials;
                foreach (var mat in materials)
                {
                    if (mat == null || mat.shader == null) continue;
                    bool excluded = false;
                    foreach (var kw in ExcludedShaderKeywords)
                        if (mat.shader.name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                        { excluded = true; break; }
                    if (excluded) continue;

                    var texProps = new List<(string propName, Texture2D tex)>();
                    var main = mat.mainTexture as Texture2D;
                    if (main != null && main.width >= 8) texProps.Add(("_MainTex", main));
                    foreach (var pn in AllTexProps)
                    {
                        var t = mat.GetTexture(pn) as Texture2D;
                        if (t != null && t != main && t.width >= 8)
                            texProps.Add((pn, t));
                    }

                    foreach (var (prop, tex) in texProps)
                    {
                        if (tex.width < 8 || tex.width > 8192) continue;

                        // 找到真正的原始贴图
                        Texture2D origTex = tex;
                        if (_pixelToOriginal.TryGetValue(tex, out var o))
                            origTex = o;
                        else if (!_originals.ContainsKey(tex))
                            _originals[tex] = (tex, tex.width, tex.height);

                        var (srcRef, origW, origH) = _originals[origTex];

                        var cacheKey = (origTex, prop);
                        if (!_pixelCache.TryGetValue(cacheKey, out var pixelTex))
                        {
                            pixelTex = CreatePixelTexture(srcRef, origW, origH);
                            _pixelCache[cacheKey] = pixelTex;
                            if (pixelTex != srcRef)
                                _pixelToOriginal[pixelTex] = origTex;
                        }

                        if (prop == "_MainTex") mat.mainTexture = pixelTex;
                        else mat.SetTexture(prop, pixelTex);
                        processed = true;
                    }
                }
                if (processed) _totalProcessed++; else _totalSkipped++;
            }
        }

        /// <summary>
        /// 解析贴图 → 返回当前配置下的像素版本（首次调用时创建，之后走缓存）
        /// </summary>
        private Texture2D ResolvePixelTex(Texture2D tex, string prop)
        {
            if (tex == null || tex.width < 8 || tex.width > 8192) return tex;

            Texture2D origTex = tex;
            if (_pixelToOriginal.TryGetValue(tex, out var o)) origTex = o;
            else if (!_originals.ContainsKey(tex)) _originals[tex] = (tex, tex.width, tex.height);

            var (srcRef, ow, oh) = _originals[origTex];
            var ck = (origTex, prop);
            if (!_pixelCache.TryGetValue(ck, out var pixelTex))
            {
                pixelTex = CreatePixelTexture(srcRef, ow, oh);
                _pixelCache[ck] = pixelTex;
                if (pixelTex != srcRef) _pixelToOriginal[pixelTex] = origTex;
            }
            return pixelTex;
        }

        private int _blitOK, _blitFail;

        private Texture2D CreatePixelTexture(Texture2D src, int origW, int origH)
        {
            float scale = _cfgResolutionScale.Value;

            if (_cfgEnablePointFilter.Value)
            {
                src.filterMode = FilterMode.Point;
                src.wrapMode = TextureWrapMode.Clamp;
                src.anisoLevel = 0;
            }

            if (scale > 0.95f) return src;

            int targetW = Math.Max(8, Mathf.RoundToInt(origW * scale));
            int targetH = Math.Max(8, Mathf.RoundToInt(origH * scale));
            if (targetW >= origW && targetH >= origH) return src;

            try
            {
                var rt = RenderTexture.GetTemporary(targetW, targetH, 0, RenderTextureFormat.Default);
                rt.filterMode = FilterMode.Point;
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var result = new Texture2D(targetW, targetH, TextureFormat.RGBA32, false);
                result.ReadPixels(new Rect(0, 0, targetW, targetH), 0, 0);
                result.Apply(false);
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(rt);

                // 继承原贴图名字，避免 key 冲突
                result.name = src.name + "_px";
                result.filterMode = FilterMode.Point;
                result.wrapMode = TextureWrapMode.Clamp;
                result.anisoLevel = 0;
                _blitOK++;
                return result;
            }
            catch
            {
                _blitFail++;
                return src;
            }
        }

        private bool HasUIComponentInHierarchy(GameObject obj)
        {
            Transform t = obj.transform;
            for (int i = 0; i < 10 && t != null; i++, t = t.parent)
                foreach (var comp in t.GetComponents<Component>())
                    if (comp != null && UIComponentNames.Contains(comp.GetType().Name))
                        return true;
            return false;
        }

        // ===== Instantiate 补丁 =====

        [HarmonyPatch(typeof(UnityEngine.Object), nameof(UnityEngine.Object.Instantiate),
            new Type[] { typeof(UnityEngine.Object) })]
        internal static class InstantiatePatch
        {
            [HarmonyPostfix]
            static void Postfix(UnityEngine.Object __result)
            {
                if (__result == null || Instance == null || !Instance.IsEnabled) return;
                if (__result is GameObject go)
                    foreach (var r in go.GetComponentsInChildren<Renderer>())
                        Instance.HandleNewRenderer(r);
                else if (__result is Component comp)
                    foreach (var r in comp.GetComponentsInChildren<Renderer>())
                        Instance.HandleNewRenderer(r);
            }
        }

        internal void HandleNewRenderer(Renderer renderer)
        {
            if (!_cfgEnabled.Value || renderer == null) return;
            if (HasUIComponentInHierarchy(renderer.gameObject)) return;

            var materials = renderer.materials;
            foreach (var mat in materials)
            {
                if (mat == null || mat.shader == null) continue;
                foreach (var kw in ExcludedShaderKeywords)
                    if (mat.shader.name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) return;

                var texProps = new List<(string, Texture2D)>();
                var main = mat.mainTexture as Texture2D;
                if (main != null && main.width >= 8) texProps.Add(("_MainTex", main));
                foreach (var pn in AllTexProps)
                {
                    var t = mat.GetTexture(pn) as Texture2D;
                    if (t != null && t != main && t.width >= 8) texProps.Add((pn, t));
                }

                foreach (var (prop, tex) in texProps)
                {
                    Texture2D origTex = tex;
                    if (_pixelToOriginal.TryGetValue(tex, out var o)) origTex = o;
                    else if (!_originals.ContainsKey(tex)) _originals[tex] = (tex, tex.width, tex.height);

                    var (srcRef, ow, oh) = _originals[origTex];
                    var ck = (origTex, prop);
                    if (!_pixelCache.TryGetValue(ck, out var pixelTex))
                    {
                        pixelTex = CreatePixelTexture(srcRef, ow, oh);
                        _pixelCache[ck] = pixelTex;
                        if (pixelTex != srcRef) _pixelToOriginal[pixelTex] = origTex;
                    }
                    if (prop == "_MainTex") mat.mainTexture = pixelTex;
                    else mat.SetTexture(prop, pixelTex);
                }
            }
        }
    }
}
