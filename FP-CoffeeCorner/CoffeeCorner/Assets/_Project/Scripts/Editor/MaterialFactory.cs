using System.IO;
using UnityEditor;
using UnityEngine;

namespace CoffeeCorner.EditorTools
{
    /// <summary>
    /// Membuat material URP/Lit untuk Coffee Corner di Assets/_Project/Materials.
    /// Material yang sudah ada TIDAK ditimpa; hanya slot texture kosong yang diisi
    /// jika file texture dengan nama konvensi ditemukan di Assets/_Project/Textures
    /// (mis. T_Wood_BaseColor.png, T_Wood_Normal.png).
    /// </summary>
    public static class MaterialFactory
    {
        public const string MaterialsFolder = "Assets/_Project/Materials";
        public const string TexturesFolder = "Assets/_Project/Textures";
        private const string LitShaderName = "Universal Render Pipeline/Lit";

        private struct Def
        {
            public string Name;        // nama material, mis. M_Wood
            public string TexKey;      // kunci texture, mis. Wood -> T_Wood_BaseColor
            public string BaseHex;
            public float Alpha;
            public float Metallic;
            public float Smoothness;
            public bool Transparent;
            public string EmissionHex; // null = tanpa emission
            public float EmissionIntensity;
            public Vector2 Tiling;
            public string TexTint;     // warna pengali saat texture terpasang (null = putih)
        }

        private static readonly Def[] Defs =
        {
            D("M_Wood",        "Wood",      "#8B5A2B", 0f, 0.30f),
            D("M_Brick",       "Brick",     "#9C4A3A", 0f, 0.10f),
            D("M_Plaster",     "Plaster",   "#E8E2D6", 0f, 0.20f, texTint: "#F6EEDF"),
            D("M_FloorTile",   "FloorTile", "#6E6A64", 0f, 0.45f),
            D("M_Metal",       "Metal",     "#B8B8B8", 1f, 0.75f),
            D("M_Ceramic",     "Ceramic",   "#F5F5F0", 0f, 0.85f),
            D("M_Glass",       "Glass",     "#CFE8F0", 0f, 0.95f, alpha: 0.25f, transparent: true),
            D("M_Door",        "Door",      "#5A3A22", 0f, 0.35f),
            D("M_Plant",       "Plant",     "#3F7A3A", 0f, 0.25f),
            D("M_EmissiveBulb","Bulb",      "#FFFFFF", 0f, 0.50f, emission: "#FFB366", emissionIntensity: 3f),
            D("M_EmissiveNeon","Neon",      "#FF3366", 0f, 0.50f, emission: "#FF3366", emissionIntensity: 4f),
            D("M_EmissiveMenu","Menu",      "#202020", 0f, 0.40f, emission: "#FFFFFF", emissionIntensity: 1f),
        };

        private static Def D(string name, string texKey, string baseHex, float metallic, float smoothness,
            float alpha = 1f, bool transparent = false, string emission = null, float emissionIntensity = 0f,
            Vector2? tiling = null, string texTint = null)
        {
            return new Def
            {
                Name = name, TexKey = texKey, BaseHex = baseHex, Alpha = alpha, Metallic = metallic,
                Smoothness = smoothness, Transparent = transparent, EmissionHex = emission,
                EmissionIntensity = emissionIntensity, Tiling = tiling ?? Vector2.one, TexTint = texTint
            };
        }

        [MenuItem("Tools/Coffee Corner/Create Materials", priority = 1)]
        public static void CreateMaterialsMenu()
        {
            int created = CreateAll();
            Debug.Log($"[CoffeeCorner] Create Materials selesai. Baru dibuat: {created}, total definisi: {Defs.Length}.");
        }

        /// <summary>Buat semua material yang belum ada. Return jumlah material baru.</summary>
        public static int CreateAll()
        {
            EnsureFolder(MaterialsFolder);
            var shader = Shader.Find(LitShaderName);
            if (shader == null)
            {
                Debug.LogError("[CoffeeCorner] Shader 'Universal Render Pipeline/Lit' tidak ditemukan. Pastikan URP aktif.");
                return 0;
            }

            int created = 0;
            foreach (var def in Defs)
            {
                string path = $"{MaterialsFolder}/{def.Name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader) { name = def.Name };
                    Configure(mat, def);
                    AssetDatabase.CreateAsset(mat, path);
                    created++;
                }
                AssignTexturesIfEmpty(mat, def);
                if (!def.Transparent) mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
            return created;
        }

        /// <summary>Ambil material berdasarkan nama (mis. "M_Wood"). Dibuat dulu jika belum ada.</summary>
        public static Material Get(string name)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                CreateAll();
                mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            }
            if (mat == null) Debug.LogWarning($"[CoffeeCorner] Material {name} tidak ditemukan.");
            return mat;
        }

        private static void Configure(Material mat, Def def)
        {
            Color baseColor = Hex(def.BaseHex);
            baseColor.a = def.Alpha;
            mat.enableInstancing = !def.Transparent;
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", def.Metallic);
            mat.SetFloat("_Smoothness", def.Smoothness);
            mat.SetTextureScale("_BaseMap", def.Tiling);

            if (def.Transparent)
            {
                mat.SetFloat("_Surface", 1f); // Transparent
                mat.SetFloat("_Blend", 0f);   // Alpha
            }

            if (def.EmissionHex != null)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Hex(def.EmissionHex) * def.EmissionIntensity);
                // Emission ikut berkontribusi saat bake lighting.
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }

            // Sinkronkan keyword/blend state seperti saat diubah lewat Inspector.
            BaseShaderGUI.SetupMaterialBlendMode(mat);
            BaseShaderGUI.SetMaterialKeywords(mat);

            if (def.EmissionHex != null)
            {
                // SetMaterialKeywords bisa mengatur ulang flag GI; pastikan tetap BakedEmissive.
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
        }

        private static void AssignTexturesIfEmpty(Material mat, Def def)
        {
            if (!AssetDatabase.IsValidFolder(TexturesFolder)) return;

            if (mat.GetTexture("_BaseMap") == null)
            {
                var baseTex = FindTexture($"T_{def.TexKey}_BaseColor", false);
                if (baseTex != null)
                {
                    mat.SetTexture("_BaseMap", baseTex);
                    // Texture sudah membawa warna; set base color putih/tint (alpha dipertahankan).
                    var c = mat.GetColor("_BaseColor");
                    var tint = def.TexTint != null ? Hex(def.TexTint) : Color.white;
                    mat.SetColor("_BaseColor", new Color(tint.r, tint.g, tint.b, c.a));
                    // Skala texture objek besar (lantai/dinding) diatur lewat UV per-meter di scene builder.
                    mat.SetTextureScale("_BaseMap", def.Tiling);
                    Debug.Log($"[CoffeeCorner] {mat.name}: BaseMap = {baseTex.name}");
                }
            }

            if (mat.GetTexture("_BumpMap") == null)
            {
                var normalTex = FindTexture($"T_{def.TexKey}_Normal", true);
                if (normalTex != null)
                {
                    mat.SetTexture("_BumpMap", normalTex);
                    mat.EnableKeyword("_NORMALMAP");
                    Debug.Log($"[CoffeeCorner] {mat.name}: Normal Map = {normalTex.name}");
                }
            }
        }

        /// <summary>Cari texture berdasarkan awalan nama file di folder Textures (rekursif).</summary>
        private static Texture2D FindTexture(string baseName, bool isNormal)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(path);
                if (!file.Equals(baseName, System.StringComparison.OrdinalIgnoreCase)) continue;

                if (isNormal && AssetImporter.GetAtPath(path) is TextureImporter importer &&
                    importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            return null;
        }

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
