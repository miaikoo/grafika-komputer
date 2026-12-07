using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CoffeeCorner.EditorTools
{
    /// <summary>
    /// Memasang 2 efek partikel (Particle System bawaan, URP Particles/Unlit):
    /// 1) "Steam"      : uap kopi mengepul terus-menerus (ambient/continuous), ditaruh di prefab PF_CoffeeCup
    ///                   → otomatis ada di semua cangkir di Day & Night.
    /// 2) "SteamBurst" : semburan uap dari steam wand mesin kopi (event/burst), dipicu interaksi E
    ///                   lewat CoffeeMachineBrew di root "CoffeeMachine".
    /// Texture asap dibuat prosedural (T_Steam.png) dan material M_Steam (transparan, alpha blend).
    /// Aman dijalankan berulang; pengaturan partikel yang sudah ada tidak ditimpa.
    /// Menu: Tools > Coffee Corner > Pasang VFX Uap (Cangkir & Mesin Kopi). Dipanggil juga di akhir Build scene.
    /// </summary>
    public static class VfxInstaller
    {
        public const string VfxFolder = "Assets/_Project/VFX";
        public const string SteamTexturePath = VfxFolder + "/T_Steam.png";
        public const string SteamMaterialPath = VfxFolder + "/M_Steam.mat";
        private const string CupPrefabPath = "Assets/_Project/Prefabs/PF_CoffeeCup.prefab";
        private const string CupSteamName = "Steam";
        private const string BurstName = "SteamBurst";

        // Ketinggian permukaan kopi di model cangkir (m, dari pivot bawah) dan ujung steam wand mesin kopi (lokal).
        private const float CoffeeSurfaceY = 0.072f;
        private static readonly Vector3 SteamWandTip = new Vector3(0.18f, 0.12f, -0.25f);

        [MenuItem("Tools/Coffee Corner/Pasang VFX Uap (Cangkir & Mesin Kopi)", priority = 43)]
        public static void InstallBothScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Coffee Corner", "Keluar dari Play Mode dulu, lalu jalankan menu ini lagi.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            bool cup = EnsureCupSteam();
            string startScene = SceneManager.GetActiveScene().path;
            var done = new List<string>();
            foreach (string path in new[] { CoffeeCornerSceneBuilder.DayScenePath, CoffeeCornerSceneBuilder.NightScenePath })
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (InstallInOpenScene())
                {
                    EditorSceneManager.SaveScene(scene);
                    done.Add(scene.name);
                }
            }
            if (!string.IsNullOrEmpty(startScene) && SceneManager.GetActiveScene().path != startScene &&
                AssetDatabase.LoadAssetAtPath<SceneAsset>(startScene) != null)
                EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);

            EditorUtility.DisplayDialog("Coffee Corner",
                $"Uap cangkir (prefab PF_CoffeeCup): {(cup ? "terpasang" : "sudah ada / prefab tidak ditemukan")}\n" +
                $"Semburan uap mesin kopi (E): {(done.Count > 0 ? string.Join(", ", done) : "tidak ada scene yang berubah")}\n\n" +
                "Tekan Play: uap mengepul dari cangkir; di meja bar arahkan ke mesin kopi lalu tekan E.\nTidak perlu bake ulang.",
                "OK");
        }

        /// <summary>Pasang semburan uap + interaksi di mesin kopi scene yang sedang terbuka.</summary>
        public static bool InstallInOpenScene()
        {
            EnsureCupSteam(); // prefab cangkir (sekali saja)
            var env = GameObject.Find("--- Environment ---");
            Transform machine = env != null ? env.transform.Find("Props/CoffeeMachine") : null;
            if (machine == null)
            {
                Debug.LogError("[CoffeeCorner] '--- Environment ---/Props/CoffeeMachine' tidak ditemukan.");
                return false;
            }

            Transform burstT = machine.Find(BurstName);
            ParticleSystem burst;
            if (burstT == null)
            {
                var go = new GameObject(BurstName);
                go.transform.SetParent(machine, false);
                go.transform.localPosition = SteamWandTip;
                go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // cone memancar ke atas
                burst = go.AddComponent<ParticleSystem>();
                ConfigureBurst(burst);
            }
            else burst = burstT.GetComponent<ParticleSystem>();
            GameObjectUtility.SetStaticEditorFlags(burst.gameObject, 0); // partikel bergerak, jangan static

            var brew = machine.GetComponent<CoffeeMachineBrew>();
            if (brew == null) brew = machine.gameObject.AddComponent<CoffeeMachineBrew>();
            var so = new SerializedObject(brew);
            so.FindProperty("steamBurst").objectReferenceValue = burst;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"[CoffeeCorner] Semburan uap mesin kopi (E) terpasang di {SceneManager.GetActiveScene().name}.");
            return true;
        }

        /// <summary>Tambah partikel uap ke prefab PF_CoffeeCup (semua cangkir ikut). Return true jika baru dipasang.</summary>
        public static bool EnsureCupSteam()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CupPrefabPath) == null) return false;
            var root = PrefabUtility.LoadPrefabContents(CupPrefabPath);
            try
            {
                if (root.transform.Find(CupSteamName) != null) return false;
                var go = new GameObject(CupSteamName);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(0f, CoffeeSurfaceY, 0f);
                go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                ConfigureCupSteam(go.AddComponent<ParticleSystem>());
                PrefabUtility.SaveAsPrefabAsset(root, CupPrefabPath);
                Debug.Log("[CoffeeCorner] Uap kopi ditambahkan ke PF_CoffeeCup.");
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ================================================================ partikel

        private static void ConfigureCupSteam(ParticleSystem ps)
        {
            var main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.05f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.95f, 0.93f, 0.9f, 0.5f);
            main.gravityModifier = -0.012f;   // naik perlahan
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;

            var emission = ps.emission;
            emission.rateOverTime = 7f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.022f;

            ApplyCommon(ps, sizeEnd: 1.8f, noiseStrength: 0.03f, fadeInTime: 0.2f);
        }

        private static void ConfigureBurst(ParticleSystem ps)
        {
            var main = ps.main;
            main.duration = 1f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.95f, 0.95f, 0.95f, 0.7f);
            main.gravityModifier = -0.08f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;

            var emission = ps.emission;
            emission.rateOverTime = 0f; // hanya lewat Emit() saat interaksi

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 25f;
            shape.radius = 0.015f;

            // Semburan cepat lalu melambat menjadi kepulan.
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0.15f;
            limit.dampen = 0.15f;

            ApplyCommon(ps, sizeEnd: 2.5f, noiseStrength: 0.08f, fadeInTime: 0.1f);
        }

        /// <summary>Modul yang sama untuk kedua efek: membesar, memudar, berputar, bergoyang, renderer.</summary>
        private static void ApplyCommon(ParticleSystem ps, float sizeEnd, float noiseStrength, float fadeInTime)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, sizeEnd)));

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeInTime), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(g);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = noiseStrength;
            noise.frequency = 1.2f;
            noise.scrollSpeed = 0.4f;
            noise.damping = true;

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = SteamMaterial();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 0.5f;
        }

        // ================================================================ aset

        private static Material SteamMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SteamMaterialPath);
            if (mat != null) return mat;

            MaterialFactory.EnsureFolder(VfxFolder);
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = "M_Steam" };
            mat.SetTexture("_BaseMap", SteamTexture());
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha blend
            BaseShaderGUI.SetupMaterialBlendMode(mat);
            AssetDatabase.CreateAsset(mat, SteamMaterialPath);
            return mat;
        }

        /// <summary>Texture asap lembut 128x128: putih, alpha = gradasi radial × noise halus (dibuat sekali).</summary>
        private static Texture2D SteamTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(SteamTexturePath);
            if (existing != null) return existing;

            MaterialFactory.EnsureFolder(VfxFolder);
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n - 0.5f, v = (y + 0.5f) / n - 0.5f;
                float r = Mathf.Sqrt(u * u + v * v) * 2f;                  // 0 di tengah, 1 di tepi
                float radial = Mathf.Clamp01(1f - r);
                radial = radial * radial * (3f - 2f * radial);               // smoothstep
                float noise = 0.65f + 0.35f * Mathf.PerlinNoise(x * 0.06f + 3.1f, y * 0.06f + 7.7f);
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(radial * noise) * 255f);
                px[y * n + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(SteamTexturePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(SteamTexturePath);

            if (AssetImporter.GetAtPath(SteamTexturePath) is TextureImporter ti)
            {
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(SteamTexturePath);
        }
    }
}
