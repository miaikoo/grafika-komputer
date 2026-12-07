using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CoffeeCorner.EditorTools
{
    public static class CoffeeCornerPerformanceOptimizer
    {
        internal const string PlantModelPath =
            "Assets/_Project/Models/External/potted_plant_02/potted_plant_02.fbx";
        private const string PlantTexturesPath =
            "Assets/_Project/Models/External/potted_plant_02/textures";
        private const string PlantPrefabPath = "Assets/_Project/Prefabs/PF_Plant.prefab";
        private const string MaterialsPath = "Assets/_Project/Materials";
        private const string PlantAssetPath = "Assets/_Project/Models/External/potted_plant_02";
        private const string OptimizedMeshesPath = "Assets/_Project/Models/Optimized/Plant";

        [MenuItem("Tools/Coffee Corner/Apply Performance Optimizations %#&o", priority = 30)]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Coffee Corner",
                    "Keluar dari Play Mode sebelum menerapkan optimasi.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ConfigurePlantLodPrefab();
            ConfigurePlantTextures();
            ConfigureInstancingMaterials();
            ConfigureRenderPipelineAssets();
            ConfigureScenes();
            AssetDatabase.SaveAssets();

            Debug.Log("[Coffee Corner] Optimasi diterapkan: LOD tanaman, kompresi tekstur, " +
                      "GPU instancing tanaman, dan pengurangan bayangan realtime.");
        }

        private static void ConfigurePlantLodPrefab()
        {
            if (!(AssetImporter.GetAtPath(PlantModelPath) is ModelImporter importer))
            {
                Debug.LogError($"[Coffee Corner] Model tanaman tidak ditemukan: {PlantModelPath}");
                return;
            }

            bool wasReadable = importer.isReadable;
            if (!wasReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }

            try
            {
                CreatePlantLodPrefab();
            }
            finally
            {
                if (!wasReadable && AssetImporter.GetAtPath(PlantModelPath) is ModelImporter updatedImporter)
                {
                    updatedImporter.isReadable = false;
                    updatedImporter.SaveAndReimport();
                }
            }
        }

        private static void CreatePlantLodPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlantPrefabPath) == null)
            {
                Debug.LogError($"[Coffee Corner] Prefab tanaman tidak ditemukan: {PlantPrefabPath}");
                return;
            }

            GameObject prefab = PrefabUtility.LoadPrefabContents(PlantPrefabPath);
            try
            {
                Transform source = prefab.transform.Find("Plant");
                if (source == null)
                {
                    Debug.LogError("[Coffee Corner] Child 'Plant' tidak ditemukan pada PF_Plant.");
                    return;
                }

                RemoveGeneratedLod(source.parent, "Plant_LOD1");
                RemoveGeneratedLod(source.parent, "Plant_LOD2");

                MeshFilter[] sourceFilters = source.GetComponentsInChildren<MeshFilter>(true);
                if (sourceFilters.Length == 0)
                {
                    Debug.LogError("[Coffee Corner] Tidak ada MeshFilter pada model tanaman.");
                    return;
                }

                MaterialFactory.EnsureFolder(OptimizedMeshesPath);
                var lod1Meshes = CreateLodMeshes(sourceFilters, 0.5f, "LOD1");
                var lod2Meshes = CreateLodMeshes(sourceFilters, 0.25f, "LOD2");
                if (lod1Meshes.Count == 0 || lod2Meshes.Count == 0)
                {
                    Debug.LogError("[Coffee Corner] Mesh LOD tanaman gagal dibuat.");
                    return;
                }

                Transform lod1Root = CreateLodCopy(source, "Plant_LOD1", lod1Meshes);
                Transform lod2Root = CreateLodCopy(source, "Plant_LOD2", lod2Meshes);
                var lodGroup = prefab.GetComponent<LODGroup>();
                if (lodGroup == null) lodGroup = prefab.AddComponent<LODGroup>();

                lodGroup.fadeMode = LODFadeMode.CrossFade;
                lodGroup.animateCrossFading = true;
                LOD lod0 = new LOD(0.25f, source.GetComponentsInChildren<Renderer>(true))
                    { fadeTransitionWidth = 0.1f };
                LOD lod1 = new LOD(0.125f, lod1Root.GetComponentsInChildren<Renderer>(true))
                    { fadeTransitionWidth = 0.1f };
                LOD lod2 = new LOD(0.03f, lod2Root.GetComponentsInChildren<Renderer>(true))
                    { fadeTransitionWidth = 0.05f };
                lodGroup.SetLODs(new[] { lod0, lod1, lod2 });
                lodGroup.RecalculateBounds();

                RemoveStaticBatching(prefab);
                PrefabUtility.SaveAsPrefabAsset(prefab, PlantPrefabPath);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefab);
            }
        }

        private static void RemoveGeneratedLod(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
        }

        private static Dictionary<Mesh, Mesh> CreateLodMeshes(MeshFilter[] filters, float targetRatio, string lodName)
        {
            var result = new Dictionary<Mesh, Mesh>();
            var meshIndices = new Dictionary<Mesh, int>();
            foreach (MeshFilter filter in filters)
            {
                Mesh sourceMesh = filter.sharedMesh;
                if (sourceMesh == null || result.ContainsKey(sourceMesh)) continue;

                int index = meshIndices.Count;
                meshIndices.Add(sourceMesh, index);
                Mesh lodMesh = SimplifyMesh(sourceMesh, targetRatio);
                if (lodMesh == null) continue;

                string fileName = $"{SanitizeFileName(sourceMesh.name)}_{index}_{lodName}.asset";
                string assetPath = $"{OptimizedMeshesPath}/{fileName}";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
                if (existing == null)
                {
                    AssetDatabase.CreateAsset(lodMesh, assetPath);
                    existing = lodMesh;
                }
                else
                {
                    EditorUtility.CopySerialized(lodMesh, existing);
                    EditorUtility.SetDirty(existing);
                    Object.DestroyImmediate(lodMesh);
                }

                result.Add(sourceMesh, existing);
                Debug.Log($"[Coffee Corner] {sourceMesh.name} {lodName}: " +
                          $"{GetTriangleCount(sourceMesh)} -> {GetTriangleCount(existing)} triangles.");
            }

            return result;
        }

        private static Transform CreateLodCopy(Transform source, string name, Dictionary<Mesh, Mesh> lodMeshes)
        {
            GameObject copy = Object.Instantiate(source.gameObject, source.parent, false);
            copy.name = name;
            foreach (MeshFilter filter in copy.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && lodMeshes.TryGetValue(filter.sharedMesh, out Mesh lodMesh))
                    filter.sharedMesh = lodMesh;
            return copy.transform;
        }

        private static Mesh SimplifyMesh(Mesh source, float targetRatio)
        {
            int sourceTriangleCount = GetTriangleCount(source);
            if (sourceTriangleCount < 16) return source;

            float diagonal = Mathf.Max(source.bounds.size.magnitude, 0.0001f);
            float minimumCell = diagonal / 4096f;
            float maximumCell = diagonal;
            int targetTriangles = Mathf.Max(1, Mathf.RoundToInt(sourceTriangleCount * targetRatio));
            MeshCandidate best = null;

            for (int i = 0; i < 18; i++)
            {
                float cellSize = (minimumCell + maximumCell) * 0.5f;
                MeshCandidate candidate = BuildCandidate(source, cellSize);
                if (best == null ||
                    Mathf.Abs(candidate.TriangleCount - targetTriangles) <
                    Mathf.Abs(best.TriangleCount - targetTriangles))
                    best = candidate;

                if (candidate.TriangleCount > targetTriangles)
                    minimumCell = cellSize;
                else
                    maximumCell = cellSize;
            }

            if (best == null || best.TriangleCount >= sourceTriangleCount)
            {
                Debug.LogWarning($"[Coffee Corner] Tidak dapat mengurangi poligon mesh {source.name}.");
                return source;
            }

            var mesh = new Mesh { name = source.name + (targetRatio < 0.3f ? "_LOD2" : "_LOD1") };
            if (best.Vertices.Length > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = best.Vertices;
            if (best.Uv.Length == best.Vertices.Length) mesh.uv = best.Uv;
            if (best.Uv2.Length == best.Vertices.Length) mesh.uv2 = best.Uv2;
            if (best.Normals.Length == best.Vertices.Length) mesh.normals = best.Normals;
            if (best.Colors.Length == best.Vertices.Length) mesh.colors = best.Colors;
            mesh.subMeshCount = best.SubmeshTriangles.Length;
            for (int i = 0; i < best.SubmeshTriangles.Length; i++)
                mesh.SetTriangles(best.SubmeshTriangles[i], i, false);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static MeshCandidate BuildCandidate(Mesh source, float cellSize)
        {
            Vector3[] sourceVertices = source.vertices;
            Vector2[] sourceUv = source.uv;
            Vector2[] sourceUv2 = source.uv2;
            Vector3[] sourceNormals = source.normals;
            Color[] sourceColors = source.colors;
            Vector3 min = source.bounds.min;

            var clusterMap = new Dictionary<VertexKey, int>();
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var uv2 = new List<Vector2>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var remapped = new int[sourceVertices.Length];

            for (int i = 0; i < sourceVertices.Length; i++)
            {
                Vector3 vertex = sourceVertices[i];
                Vector2 textureUv = sourceUv.Length == sourceVertices.Length ? sourceUv[i] : Vector2.zero;
                var key = new VertexKey(
                    Mathf.FloorToInt((vertex.x - min.x) / cellSize),
                    Mathf.FloorToInt((vertex.y - min.y) / cellSize),
                    Mathf.FloorToInt((vertex.z - min.z) / cellSize),
                    Mathf.RoundToInt(textureUv.x * 16f),
                    Mathf.RoundToInt(textureUv.y * 16f));

                if (!clusterMap.TryGetValue(key, out int clusterIndex))
                {
                    clusterIndex = vertices.Count;
                    clusterMap.Add(key, clusterIndex);
                    vertices.Add(vertex);
                    if (sourceUv.Length == sourceVertices.Length) uv.Add(sourceUv[i]);
                    if (sourceUv2.Length == sourceVertices.Length) uv2.Add(sourceUv2[i]);
                    if (sourceNormals.Length == sourceVertices.Length) normals.Add(sourceNormals[i]);
                    if (sourceColors.Length == sourceVertices.Length) colors.Add(sourceColors[i]);
                }
                remapped[i] = clusterIndex;
            }

            var submeshTriangles = new int[source.subMeshCount][];
            int triangleCount = 0;
            for (int submesh = 0; submesh < source.subMeshCount; submesh++)
            {
                int[] original = source.GetTriangles(submesh);
                var triangles = new List<int>(original.Length);
                for (int i = 0; i + 2 < original.Length; i += 3)
                {
                    int a = remapped[original[i]];
                    int b = remapped[original[i + 1]];
                    int c = remapped[original[i + 2]];
                    if (a == b || b == c || c == a) continue;
                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(c);
                }

                submeshTriangles[submesh] = triangles.ToArray();
                triangleCount += triangles.Count / 3;
            }

            return new MeshCandidate
            {
                Vertices = vertices.ToArray(),
                Uv = uv.ToArray(),
                Uv2 = uv2.ToArray(),
                Normals = normals.ToArray(),
                Colors = colors.ToArray(),
                SubmeshTriangles = submeshTriangles,
                TriangleCount = triangleCount
            };
        }

        private static int GetTriangleCount(Mesh mesh)
        {
            int count = 0;
            for (int i = 0; i < mesh.subMeshCount; i++)
                count += (int)(mesh.GetIndexCount(i) / 3);
            return count;
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char invalid in Path.GetInvalidFileNameChars())
                name = name.Replace(invalid, '_');
            return name.Replace(' ', '_');
        }

        private sealed class MeshCandidate
        {
            public Vector3[] Vertices;
            public Vector2[] Uv;
            public Vector2[] Uv2;
            public Vector3[] Normals;
            public Color[] Colors;
            public int[][] SubmeshTriangles;
            public int TriangleCount;
        }

        private readonly struct VertexKey : System.IEquatable<VertexKey>
        {
            private readonly int _x;
            private readonly int _y;
            private readonly int _z;
            private readonly int _u;
            private readonly int _v;

            public VertexKey(int x, int y, int z, int u, int v)
            {
                _x = x;
                _y = y;
                _z = z;
                _u = u;
                _v = v;
            }

            public bool Equals(VertexKey other) =>
                _x == other._x && _y == other._y && _z == other._z && _u == other._u && _v == other._v;

            public override bool Equals(object obj) => obj is VertexKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = _x;
                    hash = hash * 397 ^ _y;
                    hash = hash * 397 ^ _z;
                    hash = hash * 397 ^ _u;
                    return hash * 397 ^ _v;
                }
            }
        }

        private static void ConfigurePlantTextures()
        {
            string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { PlantTexturesPath });
            int changedCount = 0;
            foreach (string guid in textureGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;

                bool changed = false;
                if (importer.maxTextureSize > 1024)
                {
                    importer.maxTextureSize = 1024;
                    changed = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Compressed)
                {
                    importer.textureCompression = TextureImporterCompression.Compressed;
                    changed = true;
                }

                changed |= ConfigureTexturePlatform(importer, "Standalone", 1024);
                changed |= ConfigureTexturePlatform(importer, "Android", 512);

                if (changed)
                {
                    importer.SaveAndReimport();
                    changedCount++;
                }
            }

            Debug.Log($"[Coffee Corner] Tekstur tanaman dikompresi; Android dibatasi 512 px " +
                      $"dan desktop 1024 px. Diimpor ulang: {changedCount}.");
        }

        private static bool ConfigureTexturePlatform(TextureImporter importer, string platform, int maxSize)
        {
            var settings = importer.GetPlatformTextureSettings(platform);
            bool changed = !settings.overridden || settings.maxTextureSize > maxSize ||
                           settings.textureCompression != TextureImporterCompression.Compressed;
            if (!changed) return false;

            settings.name = platform;
            settings.overridden = true;
            settings.maxTextureSize = maxSize;
            settings.textureCompression = TextureImporterCompression.Compressed;
            settings.crunchedCompression = false;
            importer.SetPlatformTextureSettings(settings);
            return true;
        }

        private static void ConfigureInstancingMaterials()
        {
            var searchFolders = new[] { MaterialsPath, PlantAssetPath };
            string[] materialGuids = AssetDatabase.FindAssets("t:Material", searchFolders);
            int changedCount = 0;
            foreach (string guid in materialGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null ||
                    (material.GetTag("RenderType", true) != "Opaque" &&
                     material.GetTag("RenderType", true) != "TransparentCutout") ||
                    material.enableInstancing)
                    continue;

                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                changedCount++;
            }

            Debug.Log($"[Coffee Corner] GPU instancing diaktifkan untuk material opaque/cutout: {changedCount}.");
        }

        private static void ConfigureRenderPipelineAssets()
        {
            ConfigureRenderPipelineAsset("Assets/Settings/PC_RPAsset.asset", 20f, 2);
            ConfigureRenderPipelineAsset("Assets/Settings/Mobile_RPAsset.asset", 15f, 1);
        }

        private static void ConfigureRenderPipelineAsset(string path, float shadowDistance, int cascadeCount)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null)
            {
                Debug.LogError($"[Coffee Corner] URP Asset tidak ditemukan: {path}");
                return;
            }

            var serialized = new SerializedObject(asset);
            var additionalShadows = serialized.FindProperty("m_AdditionalLightShadowsSupported");
            var distance = serialized.FindProperty("m_ShadowDistance");
            var cascades = serialized.FindProperty("m_ShadowCascadeCount");
            if (additionalShadows == null || distance == null || cascades == null)
            {
                Debug.LogError($"[Coffee Corner] Pengaturan bayangan tidak ditemukan pada {path}.");
                return;
            }

            bool changed = additionalShadows.boolValue ||
                           !Mathf.Approximately(distance.floatValue, shadowDistance) ||
                           cascades.intValue != cascadeCount;
            if (!changed) return;

            additionalShadows.boolValue = false;
            distance.floatValue = shadowDistance;
            cascades.intValue = cascadeCount;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void ConfigureScenes()
        {
            string activePath = SceneManager.GetActiveScene().path;
            foreach (string path in new[]
                     {
                         CoffeeCornerSceneBuilder.DayScenePath,
                         CoffeeCornerSceneBuilder.NightScenePath
                     })
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                {
                    Debug.LogWarning($"[Coffee Corner] Scene dilewati karena tidak ditemukan: {path}");
                    continue;
                }

                Scene scene = SceneManager.GetSceneByPath(path);
                bool openedHere = !scene.isLoaded;
                if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

                ConfigureScene(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);

                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }

            if (!string.IsNullOrEmpty(activePath))
            {
                Scene active = SceneManager.GetSceneByPath(activePath);
                if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
            }
        }

        private static void ConfigureScene(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Light light in root.GetComponentsInChildren<Light>(true))
                {
                    if (light.type == LightType.Directional || light.lightmapBakeType == LightmapBakeType.Baked)
                        continue;
                    light.shadows = LightShadows.None;
                }

                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    if (child.name == "Plant_01" || child.name == "Plant_02")
                        RemoveStaticBatching(child.gameObject);
            }
        }

        private static void RemoveStaticBatching(GameObject root)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(child.gameObject);
                if ((flags & StaticEditorFlags.BatchingStatic) != 0)
                    GameObjectUtility.SetStaticEditorFlags(child.gameObject,
                        flags & ~StaticEditorFlags.BatchingStatic);
            }
        }
    }
}
