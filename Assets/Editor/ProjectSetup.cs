using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace Stillwater.EditorTools
{
    /// One-shot project configuration for Quest 3, plus the APK build entry point.
    public static class ProjectSetup
    {
        const string PackageId = "com.stillwater.bonecisterns";

        [MenuItem("Stillwater/1. Configure project for Quest 3")]
        public static void Configure()
        {
            Directory.CreateDirectory("Assets/Settings");
            ConfigurePipeline();
            ConfigurePlayer();
            ConfigureXR();
            AssetDatabase.SaveAssets();
            Debug.Log("[SW] CONFIGURE OK");
        }

        static void Set(SerializedObject so, string name, object v)
        {
            var p = so.FindProperty(name);
            if (p == null) { Debug.LogWarning("[SW] missing property " + name); return; }
            switch (v)
            {
                case bool b: p.boolValue = b; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
            }
        }

        static void ConfigurePipeline()
        {
            const string rp = "Assets/Settings/SW_Renderer.asset", ap = "Assets/Settings/SW_URP.asset";
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rp);
            if (rd == null)
            {
                rd = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rd, rp);
            }
            rd.renderingMode = RenderingMode.Forward;
            EditorUtility.SetDirty(rd);
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ap);
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create(rd);
                AssetDatabase.CreateAsset(urp, ap);
            }
            var so = new SerializedObject(urp);
            Set(so, "m_RequireDepthTexture", false);
            Set(so, "m_RequireOpaqueTexture", false);
            Set(so, "m_SupportsHDR", false);
            Set(so, "m_MSAA", 4);
            Set(so, "m_RenderScale", 1f);
            Set(so, "m_MainLightRenderingMode", 0);
            Set(so, "m_MainLightShadowsSupported", false);
            Set(so, "m_AdditionalLightsRenderingMode", 1);
            Set(so, "m_AdditionalLightsPerObjectLimit", 4);
            Set(so, "m_AdditionalLightShadowsSupported", true);
            Set(so, "m_AdditionalLightsShadowmapResolution", 1024);
            Set(so, "m_SoftShadowsSupported", true);
            Set(so, "m_ShadowDistance", 14f);
            Set(so, "m_UseSRPBatcher", true);
            so.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = urp;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
                QualitySettings.vSyncCount = 0;
                QualitySettings.skinWeights = SkinWeights.TwoBones;
            }
        }

        static void ConfigurePlayer()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.companyName = "Stillwater";
            PlayerSettings.productName = "Stillwater";
            PlayerSettings.bundleVersion = "0.1.1"; PlayerSettings.Android.bundleVersionCode = 2;
            PlayerSettings.SetApplicationIdentifier(android, PackageId);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.SetMobileMTRendering(android, true);
            PlayerSettings.SplashScreen.showUnityLogo = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            var ps = Resources.FindObjectsOfTypeAll<PlayerSettings>().First();
            var so = new SerializedObject(ps);
            Set(so, "activeInputHandler", 1);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ConfigureXR()
        {
            Directory.CreateDirectory("Assets/XR");
            string key = XRGeneralSettings.k_SettingsKey;
            EditorBuildSettings.TryGetConfigObject(key, out XRGeneralSettingsPerBuildTarget per);
            if (per == null)
            {
                per = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(per, "Assets/XR/XRGeneralSettings.asset");
                EditorBuildSettings.AddConfigObject(key, per, true);
            }
            var grp = BuildTargetGroup.Android;
            if (!per.HasSettingsForBuildTarget(grp)) per.CreateDefaultSettingsForBuildTarget(grp);
            if (!per.HasManagerSettingsForBuildTarget(grp)) per.CreateDefaultManagerSettingsForBuildTarget(grp);
            var gs = per.SettingsForBuildTarget(grp);
            gs.InitManagerOnStart = true;
            bool ok = XRPackageMetadataStore.AssignLoader(gs.Manager, "UnityEngine.XR.OpenXR.OpenXRLoader", grp);
            Debug.Log("[SW] OpenXR loader assigned: " + ok + ", loaders=" + gs.Manager.activeLoaders.Count);
            EditorUtility.SetDirty(gs); EditorUtility.SetDirty(per);

            FeatureHelpers.RefreshFeatures(grp);
            var ox = OpenXRSettings.GetSettingsForBuildTargetGroup(grp);
            ox.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            string[] want = { "MetaQuestFeature", "FoveatedRenderingFeature", "OculusTouchControllerProfile", "MetaQuestTouchPlusControllerProfile" };
            foreach (var f in ox.GetFeatures())
            {
                if (f == null) continue;
                if (want.Contains(f.GetType().Name)) { f.enabled = true; if (f.GetType().Name == "MetaQuestFeature") { var fo = new SerializedObject(f); var fp = fo.FindProperty("m_foveatedRenderingApi"); if (fp != null) { fp.intValue = 1;
                    // Quest Pro would add a required eye tracking feature and permission that Quest 3 does not have; Quest 1 is too old
                    var td = fo.FindProperty("targetDevices"); for (int i = 0; td != null && i < td.arraySize; i++) { var e = td.GetArrayElementAtIndex(i); string n = e.FindPropertyRelative("manifestName").stringValue; e.FindPropertyRelative("enabled").boolValue = n != "cambria" && n != "quest"; }
                    fo.ApplyModifiedPropertiesWithoutUndo(); } } EditorUtility.SetDirty(f); Debug.Log("[SW] feature on: " + f.GetType().Name); }
            }
            EditorUtility.SetDirty(ox);
        }

        [MenuItem("Stillwater/3. Build Quest APK")]
        public static void BuildApk()
        {
            Directory.CreateDirectory("Builds");
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                var sc = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
                EditorSceneManager.SaveScene(sc, "Assets/Probe.unity");
                scenes = new[] { "Assets/Probe.unity" };
            }
            var rep = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android,
                locationPathName = "Builds/Stillwater.apk", options = BuildOptions.CompressWithLz4HC
            });
            Debug.Log($"[SW] BUILD {rep.summary.result} size={rep.summary.totalSize / 1048576}MB time={rep.summary.totalTime} errors={rep.summary.totalErrors}");
            if (Application.isBatchMode) EditorApplication.Exit(rep.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
