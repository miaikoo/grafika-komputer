using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CoffeeCorner.EditorTools
{
    /// <summary>
    /// Membuat Volume Profile Day/Night + profile DoF lokal untuk shot cangkir,
    /// serta Lighting Settings asset per scene. Aset yang sudah ada tidak ditimpa.
    /// </summary>
    public static class VolumeProfileFactory
    {
        public const string SettingsFolder = "Assets/_Project/Settings";
        public const string DayPath = SettingsFolder + "/VP_Day.asset";
        public const string NightPath = SettingsFolder + "/VP_Night.asset";
        public const string CupDoFPath = SettingsFolder + "/VP_CupDoF.asset";
        public const string LightingDayPath = SettingsFolder + "/LS_Day.lighting";
        public const string LightingNightPath = SettingsFolder + "/LS_Night.lighting";

        /// <summary>Jarak fokus DoF (m) untuk shot cangkir.</summary>
        public const float CupFocusDistance = 0.41f; // = jarak kamera 3 ke permukaan kopi (CupCameraInstaller.CameraOffset)

        [MenuItem("Tools/Coffee Corner/Create Volume Profiles", priority = 2)]
        public static void CreateVolumeProfilesMenu()
        {
            CreateAll();
            var ssao = FindSSAOFeatures();
            if (ssao.Count > 0)
                Debug.Log($"[CoffeeCorner] SSAO Renderer Feature sudah aktif di renderer ({ssao.Count} ditemukan).");
            else
                Debug.LogWarning("[CoffeeCorner] SSAO Renderer Feature belum ada. Tambahkan manual: lihat Docs/MANUAL_STEPS.md langkah 4.");
            Debug.Log("[CoffeeCorner] Create Volume Profiles selesai.");
        }

        public static void CreateAll()
        {
            MaterialFactory.EnsureFolder(SettingsFolder);
            GetOrCreateProfile(DayPath, p => FillMain(p, night: false));
            GetOrCreateProfile(NightPath, p => FillMain(p, night: true));
            GetOrCreateProfile(CupDoFPath, FillCupDoF);
            GetOrCreateLightingSettings(LightingDayPath);
            GetOrCreateLightingSettings(LightingNightPath);
            AssetDatabase.SaveAssets();
        }

        public static VolumeProfile GetProfile(bool night)
        {
            CreateAll();
            return AssetDatabase.LoadAssetAtPath<VolumeProfile>(night ? NightPath : DayPath);
        }

        public static VolumeProfile GetCupDoFProfile()
        {
            CreateAll();
            return AssetDatabase.LoadAssetAtPath<VolumeProfile>(CupDoFPath);
        }

        public static LightingSettings GetLightingSettings(bool night)
        {
            return GetOrCreateLightingSettings(night ? LightingNightPath : LightingDayPath);
        }

        // ---------------------------------------------------------------- profiles

        private static VolumeProfile GetOrCreateProfile(string path, System.Action<VolumeProfile> fill)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            fill(profile);
            // Komponen volume harus disimpan sebagai sub-asset profile.
            foreach (var component in profile.components)
            {
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            Debug.Log($"[CoffeeCorner] Volume Profile dibuat: {path}");
            return profile;
        }

        private static void FillMain(VolumeProfile p, bool night)
        {
            var tone = p.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);

            var color = p.Add<ColorAdjustments>();
            color.postExposure.Override(night ? 0.3f : 0f);
            color.contrast.Override(night ? 15f : 5f);
            color.saturation.Override(night ? -5f : 10f);
            color.colorFilter.Override(night ? MaterialFactory.Hex("#DDE6FF") : Color.white);

            var bloom = p.Add<Bloom>();
            bloom.threshold.Override(night ? 0.9f : 1.1f);
            bloom.intensity.Override(night ? 0.7f : 0.4f);
            bloom.scatter.Override(night ? 0.7f : 0.6f);

            var vignette = p.Add<Vignette>();
            vignette.intensity.Override(night ? 0.25f : 0.15f);

            // DoF ada tapi nonaktif (shot cangkir memakai Local Volume VP_CupDoF).
            var dof = p.Add<DepthOfField>();
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(0.6f);
            dof.active = false;
        }

        private static void FillCupDoF(VolumeProfile p)
        {
            var dof = p.Add<DepthOfField>();
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(CupFocusDistance);
            dof.focalLength.Override(50f);
            dof.aperture.Override(2.8f);
            dof.active = true;
        }

        // ---------------------------------------------------------------- lighting settings

        private static LightingSettings GetOrCreateLightingSettings(string path)
        {
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (ls != null) return ls;

            MaterialFactory.EnsureFolder(SettingsFolder);
            ls = new LightingSettings
            {
                name = System.IO.Path.GetFileNameWithoutExtension(path),
                bakedGI = true,
                realtimeGI = false,
                mixedBakeMode = MixedLightingMode.Shadowmask,
                lightmapper = LightingSettings.Lightmapper.ProgressiveGPU,
                lightmapResolution = 20f,
                lightmapMaxSize = 1024,
                // Day: pantulan cahaya dari jendela dikuatkan supaya interior tidak terlalu gelap setelah bake.
                indirectScale = path == LightingDayPath ? 1.5f : 1f,
            };
            // Catatan: bake TIDAK dijalankan dari kode. Bake manual via Window > Rendering > Lighting.
            AssetDatabase.CreateAsset(ls, path);
            Debug.Log($"[CoffeeCorner] Lighting Settings dibuat: {path}");
            return ls;
        }

        // ---------------------------------------------------------------- SSAO

        /// <summary>
        /// Cari Renderer Feature SSAO di semua renderer milik URP asset yang aktif.
        /// (URP template sudah menyertakan SSAO di PC_Renderer.)
        /// </summary>
        public static List<ScriptableRendererFeature> FindSSAOFeatures()
        {
            var result = new List<ScriptableRendererFeature>();
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)) return result;

            foreach (var data in urp.rendererDataList)
            {
                if (data == null) continue;
                foreach (var feature in data.rendererFeatures)
                    if (feature is ScreenSpaceAmbientOcclusion && !result.Contains(feature))
                        result.Add(feature);
            }
            return result;
        }
    }
}
