using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CoffeeCorner.EditorTools
{
    /// <summary>
    /// Kamera showcase 3 (ShowcaseCam_CupDoF) dibuat lebih tinggi & menunduk (±47°) supaya permukaan kopi
    /// terlihat: latte art SG_CoffeeSwirl yang berputar/bergoyang + uap. Local Volume DoF ikut dipindah
    /// (kotak 30 cm di posisi kamera) dan jarak fokus VP_CupDoF disamakan dengan jarak kamera → kopi.
    /// Menu: Tools > Coffee Corner > Atur Kamera Cangkir (Tombol 3). Nilai yang sama dipakai builder.
    /// </summary>
    public static class CupCameraInstaller
    {
        /// <summary>Tinggi permukaan kopi dari pivot bawah cangkir (tatakan 4,5 mm + kopi 62 mm).</summary>
        public const float CoffeeSurfaceY = 0.0665f;
        /// <summary>Posisi kamera relatif permukaan kopi: sedikit ke kanan, 30 cm di atas, 26 cm di depan.</summary>
        public static readonly Vector3 CameraOffset = new Vector3(0.10f, 0.30f, -0.26f);
        public const float FieldOfView = 32f;

        public static Vector3 Target(Vector3 cupPos) => cupPos + new Vector3(0f, CoffeeSurfaceY, 0f);

        [MenuItem("Tools/Coffee Corner/Atur Kamera Cangkir (Tombol 3)", priority = 44)]
        public static void ApplyBothScenes()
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
                if (ApplyInOpenScene())
                {
                    EditorSceneManager.SaveScene(scene);
                    done.Add(scene.name);
                }
            }
            float focus = SetFocusDistance();
            if (!string.IsNullOrEmpty(startScene) && SceneManager.GetActiveScene().path != startScene &&
                AssetDatabase.LoadAssetAtPath<SceneAsset>(startScene) != null)
                EditorSceneManager.OpenScene(startScene, OpenSceneMode.Single);

            EditorUtility.DisplayDialog("Coffee Corner",
                done.Count > 0
                    ? $"Kamera 3 diatur ulang di: {string.Join(", ", done)}.\nJarak fokus DoF: {focus:0.00} m.\n\n" +
                      "Play → tekan 3 untuk melihat latte art berputar + uap."
                    : "Tidak ada scene yang diubah. Lihat pesan di Console.",
                "OK");
        }

        /// <summary>Pindahkan kamera 3 + Local Volume DoF di scene yang sedang terbuka.</summary>
        public static bool ApplyInOpenScene()
        {
            var camGo = GameObject.Find("ShowcaseCam_CupDoF");
            var cup = GameObject.Find("Cup_01");
            if (camGo == null || cup == null)
            {
                Debug.LogError("[CoffeeCorner] ShowcaseCam_CupDoF atau Cup_01 tidak ditemukan.");
                return false;
            }
            Vector3 target = Target(cup.transform.position);
            camGo.transform.position = target + CameraOffset;
            camGo.transform.LookAt(target);
            camGo.GetComponent<Camera>().fieldOfView = FieldOfView;

            var volume = GameObject.Find("LocalVolume_CupDoF");
            if (volume != null) volume.transform.position = camGo.transform.position;

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"[CoffeeCorner] Kamera 3 → pos {camGo.transform.position}, rot {camGo.transform.eulerAngles}, FOV {FieldOfView}.");
            return true;
        }

        /// <summary>Jarak fokus DoF (VP_CupDoF) = jarak kamera ke permukaan kopi.</summary>
        public static float SetFocusDistance()
        {
            float distance = CameraOffset.magnitude;
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfileFactory.CupDoFPath);
            if (profile != null && profile.TryGet(out DepthOfField dof))
            {
                dof.focusDistance.Override(distance);
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
            }
            return distance;
        }
    }
}
