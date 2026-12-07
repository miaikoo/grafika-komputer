using UnityEditor;
using UnityEngine;

namespace CoffeeCorner.EditorTools
{
    /// <summary>
    /// Memasang Shader Graph buatan kelompok ke material yang sudah dipakai di kedua scene
    /// (jadi scene tidak perlu diubah):
    /// - M_EmissiveNeon → SG_NeonPulse   : neon "OPEN" berdenyut; tetap bisa dinyalakan/dimatikan dengan E
    ///                                      (LampToggle mengatur _EmissionColor yang juga dipakai shader ini).
    /// - M_CoffeeLatte  → SG_CoffeeSwirl : latte art di permukaan kopi berputar pelan & bergoyang seperti diaduk.
    /// Nilai lama material (warna, emission, texture, smoothness, flag GI) dipertahankan.
    /// Menu: Tools > Coffee Corner > Pasang Shader Graph (Neon & Kopi). Dipanggil juga di akhir Build scene.
    /// </summary>
    public static class ShaderGraphInstaller
    {
        public const string ShaderFolder = "Assets/_Project/Shaders";
        public const string NeonShaderPath = ShaderFolder + "/SG_NeonPulse.shadergraph";
        public const string CoffeeShaderPath = ShaderFolder + "/SG_CoffeeSwirl.shadergraph";

        [MenuItem("Tools/Coffee Corner/Pasang Shader Graph (Neon & Kopi)", priority = 42)]
        public static void ApplyMenu()
        {
            int changed = Apply();
            EditorUtility.DisplayDialog("Coffee Corner",
                changed > 0
                    ? $"Shader Graph terpasang di {changed} material.\n\n" +
                      "- M_EmissiveNeon → SG_NeonPulse (neon berdenyut, E tetap menyalakan/mematikan)\n" +
                      "- M_CoffeeLatte → SG_CoffeeSwirl (latte art berputar)\n\n" +
                      "Tekan Play untuk melihat animasinya. Tidak perlu bake ulang."
                    : "Material sudah memakai Shader Graph (atau shader/material tidak ditemukan, lihat Console).",
                "OK");
        }

        /// <summary>Ganti shader material ke Shader Graph. Return jumlah material yang berubah.</summary>
        public static int Apply()
        {
            int n = 0;
            if (Swap($"{MaterialFactory.MaterialsFolder}/M_EmissiveNeon.mat", NeonShaderPath)) n++;
            if (Swap($"{MaterialFactory.MaterialsFolder}/M_CoffeeLatte.mat", CoffeeShaderPath)) n++;
            if (n > 0) AssetDatabase.SaveAssets();
            return n;
        }

        private static bool Swap(string materialPath, string shaderPath)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
            if (mat == null || shader == null)
            {
                Debug.LogWarning($"[CoffeeCorner] Lewati: {(mat == null ? materialPath : shaderPath)} tidak ditemukan.");
                return false;
            }
            if (mat.shader == shader) return false;

            // Simpan nilai lama (nama properti Shader Graph dibuat sama dengan URP Lit).
            Color baseColor = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
            Color emission = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : Color.black;
            Texture baseMap = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null;
            float smoothness = mat.HasProperty("_Smoothness") ? mat.GetFloat("_Smoothness") : 0.5f;
            var gi = mat.globalIlluminationFlags;

            mat.shader = shader;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission);
            if (mat.HasProperty("_BaseMap") && baseMap != null) mat.SetTexture("_BaseMap", baseMap);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            mat.globalIlluminationFlags = gi;
            EditorUtility.SetDirty(mat);
            Debug.Log($"[CoffeeCorner] {mat.name}: shader → {shader.name}");
            return true;
        }
    }
}
