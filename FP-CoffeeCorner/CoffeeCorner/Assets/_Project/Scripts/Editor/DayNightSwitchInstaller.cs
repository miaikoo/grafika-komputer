using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoffeeCorner.EditorTools
{
    /// <summary>
    /// Memasang pergantian suasana Siang ↔ Malam (tombol L) ke Scene_Day dan Scene_Night:
    /// - objek "DayNightSwitcher" di bawah "--- Lighting ---" (target scene pasangan + referensi player/kamera/PP),
    /// - baris "L : Ganti siang / malam" di petunjuk kontrol,
    /// - Build Settings: Scene_Day urutan pertama, Scene_Night kedua (SampleScene template dikeluarkan).
    /// Tidak mengubah objek static, jadi lightmap tidak perlu di-bake ulang. Aman dijalankan berulang.
    /// Menu: Tools > Coffee Corner > Pasang Ganti Siang-Malam (Day & Night). Dipanggil juga di akhir Build scene.
    /// </summary>
    public static class DayNightSwitchInstaller
    {
        private const string SwitcherName = "DayNightSwitcher";
        private const string HintKeyLine = "<b>L</b><pos=36%>Ganti siang / malam\n";
        private static readonly Vector2 HintPanelSize = new Vector2(440f, 360f);

        [MenuItem("Tools/Coffee Corner/Pasang Ganti Siang-Malam (Day & Night)", priority = 41)]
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
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (InstallInOpenScene(path == CoffeeCornerSceneBuilder.NightScenePath))
                {
                    EditorSceneManager.SaveScene(scene);
                    done.Add(scene.name);
                }
            }
            EnsureBuildScenes();

            if (!string.IsNullOrEmpty(startScene) && SceneManager.GetActiveScene().path != startScene &&
                AssetDatabase.LoadAssetAtPath<SceneAsset>(startScene) != null)
                EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);

            EditorUtility.DisplayDialog("Coffee Corner",
                done.Count > 0
                    ? $"Ganti suasana terpasang di: {string.Join(", ", done)}.\n\n" +
                      "Saat Play, tekan L untuk berganti siang ↔ malam.\n" +
                      "Build Settings: Scene_Day (pertama), Scene_Night.\n\nTidak perlu bake ulang."
                    : "Tidak ada scene yang diubah. Lihat pesan di Console.",
                "OK");
        }

        /// <summary>Pasang di scene yang sedang terbuka. night = scene ini suasana malam (target = Scene_Day).</summary>
        public static bool InstallInOpenScene(bool night)
        {
            var lightingRoot = GameObject.Find("--- Lighting ---");
            if (lightingRoot == null)
            {
                Debug.LogError("[CoffeeCorner] '--- Lighting ---' tidak ditemukan di scene ini.");
                return false;
            }

            // Objek switcher (dibuat sekali, nilai Inspector yang sudah diubah tidak ditimpa kecuali referensi).
            Transform t = lightingRoot.transform.Find(SwitcherName);
            if (t == null)
            {
                t = new GameObject(SwitcherName).transform;
                t.SetParent(lightingRoot.transform, false);
            }
            var switcher = t.GetComponent<DayNightSwitcher>();
            if (switcher == null) switcher = t.gameObject.AddComponent<DayNightSwitcher>(); // "fake null" Unity: jangan pakai ??

            var so = new SerializedObject(switcher);
            so.FindProperty("targetScene").stringValue =
                System.IO.Path.GetFileNameWithoutExtension(night ? CoffeeCornerSceneBuilder.DayScenePath : CoffeeCornerSceneBuilder.NightScenePath);
            so.FindProperty("player").objectReferenceValue = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
            so.FindProperty("cameraSwitcher").objectReferenceValue = Object.FindAnyObjectByType<ShowcaseCameraSwitcher>(FindObjectsInactive.Include);
            so.FindProperty("postProcess").objectReferenceValue = Object.FindAnyObjectByType<PostProcessToggle>(FindObjectsInactive.Include);
            so.ApplyModifiedPropertiesWithoutUndo();

            AddHintLine();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"[CoffeeCorner] Ganti suasana (tombol L) terpasang di {SceneManager.GetActiveScene().name} → {so.FindProperty("targetScene").stringValue}.");
            return true;
        }

        /// <summary>Tambah baris tombol L di petunjuk kontrol (sebelum baris Tab) dan perbesar panelnya.</summary>
        private static void AddHintLine()
        {
            var hintUI = Object.FindAnyObjectByType<ControlsHintUI>(FindObjectsInactive.Include);
            if (hintUI == null) return;

            var so = new SerializedObject(hintUI);
            var hint = so.FindProperty("hint");
            if (!hint.stringValue.Contains("Ganti siang"))
            {
                int tab = hint.stringValue.IndexOf("<b>Tab</b>", System.StringComparison.Ordinal);
                hint.stringValue = tab >= 0 ? hint.stringValue.Insert(tab, HintKeyLine) : hint.stringValue + "\n" + HintKeyLine.TrimEnd('\n');
            }
            var panel = so.FindProperty("panel").objectReferenceValue as GameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            if (panel != null && panel.transform is RectTransform rt && rt.sizeDelta != HintPanelSize)
            {
                Undo.RecordObject(rt, "Resize hint panel");
                rt.sizeDelta = HintPanelSize;
            }
        }

        /// <summary>Scene_Day pertama (dibuka saat aplikasi build dijalankan), lalu Scene_Night. SampleScene dikeluarkan.</summary>
        internal static void EnsureBuildScenes()
        {
            var wanted = new[] { CoffeeCornerSceneBuilder.DayScenePath, CoffeeCornerSceneBuilder.NightScenePath }
                .Where(p => AssetDatabase.LoadAssetAtPath<SceneAsset>(p) != null)
                .Select(p => new EditorBuildSettingsScene(p, true));
            var others = EditorBuildSettings.scenes.Where(s =>
                s.path != CoffeeCornerSceneBuilder.DayScenePath && s.path != CoffeeCornerSceneBuilder.NightScenePath &&
                !s.path.EndsWith("/SampleScene.unity"));
            EditorBuildSettings.scenes = wanted.Concat(others).ToArray();
        }
    }
}
