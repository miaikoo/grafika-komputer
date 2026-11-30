using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoffeeCorner.EditorTools
{
    /// <summary>
    /// Memasang model Blender buatan kelompok (Assets/_Project/Models/Blender) ke Scene_Day dan Scene_Night:
    /// - WallFrame_Nature : bingkai foto pemandangan di dinding kiri (di atas area meja).
    /// - CoffeeCup        : mengganti isi primitive Cup_01..03 (Cup_01 = objek kamera DoF).
    /// - FlowerPot_Barrel : pot bunga di ambang Window_L dan Window_R.
    /// Juga mengatur import model (Generate Lightmap UVs, remap material ke material project) dan texture.
    /// Aman dijalankan berulang: objek lama dengan nama yang sama diganti.
    /// Menu: Tools > Coffee Corner > Pasang Model Blender (Day & Night). Dipanggil juga di akhir Build scene.
    /// </summary>
    public static class BlenderPropsInstaller
    {
        private const string BlenderFolder = "Assets/_Project/Models/Blender";
        private const string FramePath = BlenderFolder + "/WallFrame_Nature/WallFrame_Nature.fbx";
        private const string CupPath = BlenderFolder + "/CoffeeCup/CoffeeCup.fbx";
        private const string PotPath = BlenderFolder + "/FlowerPot_Barrel/FlowerPot_Barrel.fbx";
        private const string PhotoTex = BlenderFolder + "/WallFrame_Nature/T_NatureLandscape.png";
        private const string LatteTex = BlenderFolder + "/CoffeeCup/T_LatteArt.png";
        private const string PaletteTex = BlenderFolder + "/FlowerPot_Barrel/T_FlowerPalette.png";

        // Objek berulang memakai Prefab Variant dari model FBX: export ulang dari Blender tetap ikut,
        // dan pengaturan tambahan (mis. Static) cukup disimpan sekali di prefab.
        private const string PrefabsFolder = "Assets/_Project/Prefabs";
        private const string CupPrefabPath = PrefabsFolder + "/PF_CoffeeCup.prefab";
        private const string PotPrefabPath = PrefabsFolder + "/PF_FlowerPot.prefab";

        // Ukuran asli di Blender (meter), untuk memeriksa skala hasil import.
        private const float FrameHeight = 0.60f, CupHeight = 0.0793f, PotHeight = 0.1354f;

        // Posisi. Ruangan: x -4..4, z -3..3, dinding kiri di x = -4 (bagian dalam).
        private static readonly Vector3 FramePos = new Vector3(-CoffeeCornerSceneBuilder.HalfX + 0.004f, 1.6f, -1.2f);
        private static readonly float SillTopY = CoffeeCornerSceneBuilder.WinBottom;
        private static readonly float SillZ = CoffeeCornerSceneBuilder.FrontZ + CoffeeCornerSceneBuilder.WallT / 2f + 0.065f;

        // Arah pegangan cangkir (dunia) supaya terlihat dari kamera / kursi pelanggan.
        private static readonly (string slot, Vector3 handleDir)[] CupSlots =
        {
            ("Cup_01", new Vector3(0.96f, 0f, -0.22f)),  // meja bar, terlihat dari kamera DoF (tombol 3)
            ("Cup_02", new Vector3(0f, 0f, 1f)),         // meja pelanggan Table_03
            ("Cup_03", new Vector3(1f, 0f, -0.3f)),      // meja bar dekat mesin kopi
        };

        private static readonly (string name, float x, float yaw)[] PotSlots =
        {
            ("FlowerPot_WinL", -CoffeeCornerSceneBuilder.WinX - 0.45f, 20f),
            ("FlowerPot_WinR", CoffeeCornerSceneBuilder.WinX + 0.45f, -35f),
        };

        // Material dari FBX (nama di Blender) -> material project (URP Lit, bisa diedit untuk eksperimen).
        private static readonly (string fbx, string project)[] FrameRemaps =
            { ("M_Frame_Wood", "M_Wood"), ("M_Frame_Mat", "M_FramePaper"), ("M_Frame_Photo", "M_FramePhoto") };
        private static readonly (string fbx, string project)[] CupRemaps =
            { ("M_Cup_Ceramic", "M_Ceramic"), ("M_Cup_Coffee", "M_CoffeeLatte") };
        private static readonly (string fbx, string project)[] PotRemaps =
            { ("M_Pot_Wood", "M_Door"), ("M_Pot_Metal", "M_DarkIron"), ("M_Pot_Flowers", "M_FlowerPalette") };

        private const StaticEditorFlags PropFlags =
            StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic |
            StaticEditorFlags.ReflectionProbeStatic;

        // ================================================================ menu

        [MenuItem("Tools/Coffee Corner/Pasang Model Blender (Day & Night)", priority = 40)]
        public static void InstallBothScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Coffee Corner", "Keluar dari Play Mode dulu, lalu jalankan menu ini lagi.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string startScene = SceneManager.GetActiveScene().path;
            var done = new List<string>();
            foreach (string path in new[] { CoffeeCornerSceneBuilder.DayScenePath, CoffeeCornerSceneBuilder.NightScenePath })
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                {
                    Debug.LogWarning($"[CoffeeCorner] {path} belum ada, dilewati. Build scene dulu.");
                    continue;
                }
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (InstallInOpenScene())
                {
                    EditorSceneManager.SaveScene(scene);
                    done.Add(Path.GetFileNameWithoutExtension(path));
                }
            }

            if (!string.IsNullOrEmpty(startScene) && SceneManager.GetActiveScene().path != startScene &&
                AssetDatabase.LoadAssetAtPath<SceneAsset>(startScene) != null)
                EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);

            EditorUtility.DisplayDialog("Coffee Corner",
                done.Count > 0
                    ? $"Model Blender terpasang & tersimpan di: {string.Join(", ", done)}.\n\n" +
                      "- Bingkai foto: dinding kiri, di atas area meja\n" +
                      "- Cangkir: Cup_01..03 dari prefab PF_CoffeeCup (Cup_01 = kamera DoF, tombol 3)\n" +
                      "- Pot bunga: ambang Window_L & Window_R dari prefab PF_FlowerPot\n\n" +
                      "Lakukan bake lighting SETELAH ini (objek baru ikut static)."
                    : "Tidak ada scene yang diubah. Lihat pesan di Console.",
                "OK");
        }

        /// <summary>Pasang semua model ke scene yang sedang terbuka. Return true jika ada yang dipasang.</summary>
        public static bool InstallInOpenScene()
        {
            ConfigureTextures();
            var frame = PrepareModel(FramePath, FrameRemaps);
            var cup = EnsureVariant(PrepareModel(CupPath, CupRemaps), CupPrefabPath, 0);           // cangkir: tidak static
            var pot = EnsureVariant(PrepareModel(PotPath, PotRemaps), PotPrefabPath, PropFlags);   // pot: static (ikut bake)

            var env = GameObject.Find("--- Environment ---");
            Transform props = env != null ? env.transform.Find("Props") : null;
            if (props == null)
            {
                Debug.LogError("[CoffeeCorner] Objek '--- Environment ---/Props' tidak ditemukan di scene ini.");
                return false;
            }

            // Objek static yang belum ikut Reflection Probe (scene lama) -> tambahkan flag-nya.
            int flagged = EnsureReflectionProbeStatic(env);
            int placed = 0;

            if (frame != null)
            {
                RemoveChild(props, "WallFrame_Nature");
                var go = Spawn(frame, props, "WallFrame_Nature", FrameHeight);
                // Pivot bingkai ada di tengah sisi belakang. Cari sisi depan dari bounds, lalu hadapkan ke dalam ruangan (+X).
                Bounds b = WorldBounds(go);
                Vector3 front = new Vector3(0f, 0f, b.center.z >= go.transform.position.z ? 1f : -1f);
                go.transform.rotation = Quaternion.Euler(0f, Vector3.SignedAngle(front, Vector3.right, Vector3.up), 0f);
                go.transform.position = FramePos;
                MarkStatic(go);
                placed++;
            }

            if (cup != null)
            {
                foreach (var (slotName, handleDir) in CupSlots)
                {
                    Transform slot = props.Find(slotName);
                    if (slot == null) continue;
                    for (int i = slot.childCount - 1; i >= 0; i--)
                        Object.DestroyImmediate(slot.GetChild(i).gameObject); // primitive lama / model lama
                    var go = Spawn(cup, slot, "CoffeeCup", CupHeight);
                    Vector3 h = DetectHandleDir(go);
                    go.transform.localRotation = Quaternion.Euler(0f, Vector3.SignedAngle(h, handleDir.normalized, Vector3.up), 0f);
                    placed++;
                }
            }

            if (pot != null)
            {
                foreach (var (name, x, yaw) in PotSlots)
                {
                    RemoveChild(props, name);
                    var go = Spawn(pot, props, name, PotHeight);
                    go.transform.position = new Vector3(x, SillTopY, SillZ);
                    go.transform.rotation = Quaternion.Euler(0f, yaw, 0f); // flag Static sudah ada di PF_FlowerPot
                    placed++;
                }
            }

            if (placed + flagged > 0) EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"[CoffeeCorner] Model Blender terpasang di {SceneManager.GetActiveScene().name}: {placed} objek" +
                      (flagged > 0 ? $", {flagged} objek static ditambah flag Reflection Probe." : "."));
            return placed + flagged > 0;
        }

        // ================================================================ import

        /// <summary>
        /// Buat Prefab Variant dari model FBX (sekali saja; prefab yang sudah ada tidak ditimpa karena
        /// mungkin sudah diedit). Menyimpan instance dari model prefab sebagai asset = Prefab Variant.
        /// </summary>
        private static GameObject EnsureVariant(GameObject model, string path, StaticEditorFlags flags)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null || model == null) return existing;

            MaterialFactory.EnsureFolder(PrefabsFolder);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                inst.name = Path.GetFileNameWithoutExtension(path);
                if (flags != 0)
                    foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                        GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
                var prefab = PrefabUtility.SaveAsPrefabAsset(inst, path);
                Debug.Log($"[CoffeeCorner] Prefab Variant dibuat: {path}");
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        private static GameObject PrepareModel(string path, (string fbx, string project)[] remaps)
        {
            if (!(AssetImporter.GetAtPath(path) is ModelImporter mi))
            {
                Debug.LogWarning($"[CoffeeCorner] Model tidak ditemukan: {path}");
                return null;
            }

            bool changed = false;
            if (!mi.generateSecondaryUV) { mi.generateSecondaryUV = true; changed = true; } // UV2 untuk bake lightmap
            if (mi.importNormals != ModelImporterNormals.Import) { mi.importNormals = ModelImporterNormals.Import; changed = true; }

            var map = mi.GetExternalObjectMap();
            foreach (var (fbxName, projectName) in remaps)
            {
                var mat = ProjectMaterial(projectName);
                if (mat == null) continue;
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), fbxName);
                if (!map.TryGetValue(id, out var current) || current != mat)
                {
                    mi.AddRemap(id, mat);
                    changed = true;
                }
            }
            if (changed) mi.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static void ConfigureTextures()
        {
            // Palet warna bunga: tiap warna 1 kotak, jadi tanpa filter & mipmap supaya warna tidak bercampur.
            if (AssetImporter.GetAtPath(PaletteTex) is TextureImporter pal &&
                (pal.filterMode != FilterMode.Point || pal.mipmapEnabled || pal.wrapMode != TextureWrapMode.Clamp))
            {
                pal.filterMode = FilterMode.Point;
                pal.mipmapEnabled = false;
                pal.wrapMode = TextureWrapMode.Clamp;
                pal.SaveAndReimport();
            }
            // Foto & latte art: sering terlihat miring, anisotropic supaya tetap tajam.
            foreach (string p in new[] { PhotoTex, LatteTex })
            {
                if (AssetImporter.GetAtPath(p) is TextureImporter ti && (ti.anisoLevel < 4 || ti.wrapMode != TextureWrapMode.Clamp))
                {
                    ti.anisoLevel = 4;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.SaveAndReimport();
                }
            }
        }

        private static Material ProjectMaterial(string name)
        {
            switch (name)
            {
                case "M_FramePaper":    return EnsureMaterial(name, null, new Color(0.95f, 0.93f, 0.88f), 0.10f);
                case "M_FramePhoto":    return EnsureMaterial(name, PhotoTex, Color.white, 0.35f);
                case "M_CoffeeLatte":   return EnsureMaterial(name, LatteTex, Color.white, 0.65f);
                case "M_FlowerPalette": return EnsureMaterial(name, PaletteTex, Color.white, 0.30f);
                case "M_DarkIron":      return EnsureMaterial(name, null, new Color(0.16f, 0.16f, 0.17f), 0.45f, 1f);
                default:                return MaterialFactory.Get(name); // M_Wood, M_Door, M_Ceramic
            }
        }

        /// <summary>Buat material URP Lit jika belum ada. Yang sudah ada tidak ditimpa (mungkin sedang dipakai eksperimen).</summary>
        private static Material EnsureMaterial(string name, string texPath, Color color, float smoothness, float metallic = 0f)
        {
            string path = $"{MaterialFactory.MaterialsFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            MaterialFactory.EnsureFolder(MaterialFactory.MaterialsFolder);
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            if (texPath != null)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                if (tex != null) mat.SetTexture("_BaseMap", tex);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // ================================================================ helpers

        /// <summary>Instance model di bawah parent (posisi lokal 0, tanpa rotasi). Skala dikoreksi jika hasil import tidak sesuai ukuran Blender.</summary>
        private static GameObject Spawn(GameObject model, Transform parent, string name, float expectedHeight)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;

            float h = WorldBounds(go).size.y;
            if (h > 1e-5f && Mathf.Abs(h / expectedHeight - 1f) > 0.03f)
            {
                go.transform.localScale *= expectedHeight / h;
                Debug.LogWarning($"[CoffeeCorner] Skala {name} dikoreksi: tinggi import {h:0.###} m -> {expectedHeight:0.###} m.");
            }
            return go;
        }

        /// <summary>Arah pegangan cangkir (ruang lokal): titik terjauh dari sumbu, di atas tatakan.</summary>
        private static Vector3 DetectHandleDir(GameObject go)
        {
            Vector3 best = new Vector3(-1f, 0f, 0f); // perkiraan: +X Blender jadi -X Unity
            float bestR = 0f;
            float minY = WorldBounds(go).size.y * 0.3f;
            try
            {
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null) continue;
                    foreach (var v in mf.sharedMesh.vertices)
                    {
                        Vector3 p = go.transform.InverseTransformPoint(mf.transform.TransformPoint(v));
                        if (p.y < minY / Mathf.Max(go.transform.lossyScale.y, 1e-5f)) continue;
                        float r = p.x * p.x + p.z * p.z;
                        if (r > bestR) { bestR = r; best = new Vector3(p.x, 0f, p.z).normalized; }
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[CoffeeCorner] Tidak bisa membaca mesh cangkir ({e.Message}), pakai arah perkiraan.");
            }
            return best;
        }

        /// <summary>Tambah ReflectionProbeStatic ke objek yang sudah Contribute GI (flag lain tidak diubah).</summary>
        private static int EnsureReflectionProbeStatic(GameObject root)
        {
            int n = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                var f = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
                if ((f & StaticEditorFlags.ContributeGI) == 0 || (f & StaticEditorFlags.ReflectionProbeStatic) != 0) continue;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, f | StaticEditorFlags.ReflectionProbeStatic);
                n++;
            }
            return n;
        }

        private static void RemoveChild(Transform parent, string name)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                if (parent.GetChild(i).name == name) Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }

        private static void MarkStatic(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, PropFlags);
        }

        private static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
