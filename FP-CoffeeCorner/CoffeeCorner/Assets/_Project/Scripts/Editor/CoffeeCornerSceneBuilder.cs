using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CoffeeCorner.EditorTools
{
    /// <summary>
    /// Generate scene greybox "Coffee Corner" (Day / Night) lengkap:
    /// ruangan, furnitur (prefab), props, lighting, player, kamera showcase, UI, volume,
    /// dan semua referensi script terisi otomatis.
    /// Menu: Tools > Coffee Corner > Build Day Scene / Build Night Scene.
    /// </summary>
    public static class CoffeeCornerSceneBuilder
    {
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string PrefabsFolder = "Assets/_Project/Prefabs";
        public const string DayScenePath = ScenesFolder + "/Scene_Day.unity";
        public const string NightScenePath = ScenesFolder + "/Scene_Night.unity";

        // Dimensi ruangan (m). Origin di tengah lantai.
        // internal: dipakai juga oleh BlenderPropsInstaller untuk menaruh model Blender.
        internal const float HalfX = 4f, HalfZ = 3f, RoomH = 3f, WallT = 0.2f;
        private const float DoorHalfW = 0.5f, DoorH = 2.1f;
        internal const float WinX = 2.6f, WinHalfW = 0.8f, WinBottom = 0.9f, WinTop = 2.2f;
        internal const float FrontZ = -HalfZ - WallT * 0.5f;   // pusat tebal dinding depan
        private const float BarZ = 1.2f, BarTopY = 1.05f;
        private static readonly Vector3 CupPos = new Vector3(0.3f, BarTopY, 1.05f);

        // ReflectionProbeStatic: tanpa flag ini Reflection Probe (baked) tidak "melihat" ruangan dan logam memantulkan warna latar.
        private const StaticEditorFlags EnvFlags = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                                                   StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic |
                                                   StaticEditorFlags.ReflectionProbeStatic;

        private static bool _night;
        private static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();

        // Ukuran 1x ulang texture (meter) untuk box di scene. UV dihitung per meter supaya pola bata/ubin
        // tidak melar di dinding panjang dan menyambung antar segmen dinding.
        private static readonly Dictionary<string, float> WorldUvMeters = new Dictionary<string, float>
        {
            { "M_FloorTile", 3f }, { "M_Brick", 1.5f }, { "M_Plaster", 2f }, { "M_Wood", 1f }, { "M_Door", 2.2f },
        };
        private static bool _buildingPrefab; // mesh di prefab harus berupa asset, jadi UV per-meter dilewati

        // Referensi yang dikumpulkan selama build.
        private static readonly List<Light> BarLights = new List<Light>();
        private static readonly List<Renderer> BarBulbs = new List<Renderer>();
        private static readonly List<Light> TableLights = new List<Light>();
        private static readonly List<Renderer> TableBulbs = new List<Renderer>();
        private static Light _neonLight;
        private static Transform _player;
        private static Camera _playerCam;
        private static Interactor _interactor;
        private static PlayerController _playerController;

        private struct UIRefs
        {
            public InteractionPromptUI Prompt;
            public GameObject Crosshair, InfoPanel;
            public TMP_Text InfoTitle, InfoBody, PPLabel;
        }

        // ================================================================ menu

        [MenuItem("Tools/Coffee Corner/Build Day Scene", priority = 20)]
        public static void BuildDayScene() => Build(false);

        [MenuItem("Tools/Coffee Corner/Build Night Scene", priority = 21)]
        public static void BuildNightScene() => Build(true);

        public static void Build(bool night)
        {
            string scenePath = night ? NightScenePath : DayScenePath;

            if (!EnsureTmpEssentials()) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null &&
                !EditorUtility.DisplayDialog("Coffee Corner",
                    $"{scenePath} sudah ada.\nTimpa dengan scene baru hasil generate?\n\nPerubahan manual di scene tersebut akan hilang " +
                    "(prefab, material, dan profile TIDAK ikut tertimpa).", "Timpa", "Batal"))
                return;

            _night = night;
            MatCache.Clear();
            BarLights.Clear(); BarBulbs.Clear(); TableLights.Clear(); TableBulbs.Clear();
            _neonLight = null;

            MaterialFactory.EnsureFolder(ScenesFolder);
            MaterialFactory.EnsureFolder(PrefabsFolder);
            MaterialFactory.CreateAll();
            VolumeProfileFactory.CreateAll();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var envRoot = Group("--- Environment ---", null);
            BuildRoom(envRoot);
            BuildFurniture(envRoot);
            var props = BuildProps(envRoot);

            var lightRoot = Group("--- Lighting ---", null);
            var sun = BuildLighting(lightRoot);

            var interactRoot = Group("--- Interactables ---", null);

            var playerRoot = Group("--- Player ---", null);
            BuildPlayer(playerRoot);

            var camRoot = Group("--- Cameras ---", null);
            var showcase = BuildShowcaseCameras(camRoot);

            var uiRoot = Group("--- UI ---", null);
            var ui = BuildUI(uiRoot);

            var volRoot = Group("--- Volume ---", null);
            var volumes = BuildVolumes(volRoot, showcase[2]);

            BuildInteractables(interactRoot, props, ui);
            WireSystems(camRoot, showcase, ui, volumes);
            ApplyEnvironmentSettings(sun);

            // Model Blender kelompok (bingkai foto, cangkir, pot bunga) menggantikan/menambah props primitive.
            BlenderPropsInstaller.InstallInOpenScene();
            // Tombol L: ganti suasana siang/malam saat aplikasi berjalan (memuat scene pasangan).
            DayNightSwitchInstaller.InstallInOpenScene(night);
            // Shader Graph kelompok: neon berdenyut & latte art berputar (mengganti shader material).
            ShaderGraphInstaller.Apply();
            // VFX: uap kopi di cangkir (prefab) + semburan uap mesin kopi saat E.
            VfxInstaller.InstallInOpenScene();

            Lightmapping.lightingSettings = VolumeProfileFactory.GetLightingSettings(night);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, scenePath);
            AddScenesToBuildSettings();
            LogSummary(scenePath);
        }

        // ================================================================ environment

        private static void BuildRoom(Transform envRoot)
        {
            var room = Group("Room", envRoot);
            float fullX = HalfX * 2f + WallT * 2f, fullZ = HalfZ * 2f + WallT * 2f;

            Box("Floor", room, new Vector3(0f, -0.1f, 0f), new Vector3(fullX, 0.2f, fullZ), "M_FloorTile");
            Box("Ceiling", room, new Vector3(0f, RoomH + 0.1f, 0f), new Vector3(fullX, 0.2f, fullZ), "M_Plaster");
            Box("Wall_Back", room, new Vector3(0f, RoomH / 2f, HalfZ + WallT / 2f), new Vector3(fullX, RoomH, WallT), "M_Brick");
            Box("Wall_Left", room, new Vector3(-HalfX - WallT / 2f, RoomH / 2f, 0f), new Vector3(WallT, RoomH, HalfZ * 2f), "M_Plaster");
            Box("Wall_Right", room, new Vector3(HalfX + WallT / 2f, RoomH / 2f, 0f), new Vector3(WallT, RoomH, HalfZ * 2f), "M_Plaster");

            // Dinding depan dipotong untuk pintu (tengah) dan 2 jendela.
            float outer = HalfX + WallT, wl0 = -WinX - WinHalfW, wl1 = -WinX + WinHalfW;
            FrontSeg("Wall_Front_L_Outer", room, -outer, wl0, 0f, RoomH);
            FrontSeg("Wall_Front_WinL_Bottom", room, wl0, wl1, 0f, WinBottom);
            FrontSeg("Wall_Front_WinL_Top", room, wl0, wl1, WinTop, RoomH);
            FrontSeg("Wall_Front_L", room, wl1, -DoorHalfW, 0f, RoomH);
            FrontSeg("Wall_Front_Top", room, -DoorHalfW, DoorHalfW, DoorH, RoomH);
            FrontSeg("Wall_Front_R", room, DoorHalfW, -wl1, 0f, RoomH);
            FrontSeg("Wall_Front_WinR_Bottom", room, -wl1, -wl0, 0f, WinBottom);
            FrontSeg("Wall_Front_WinR_Top", room, -wl1, -wl0, WinTop, RoomH);
            FrontSeg("Wall_Front_R_Outer", room, -wl0, outer, 0f, RoomH);

            Window("Window_L", room, -WinX);
            Window("Window_R", room, WinX);

            MarkStatic(room.gameObject);

            // Area luar (trotoar) + batas tak terlihat supaya player tidak jatuh saat keluar pintu.
            var outdoor = Group("Outdoor", envRoot);
            Box("Sidewalk", outdoor, new Vector3(0f, -0.1f, -HalfZ - WallT - 2f), new Vector3(10f, 0.2f, 4f), "M_FloorTile");
            MarkStatic(outdoor.gameObject);
            InvisibleWall("Bound_Front", outdoor, new Vector3(0f, 1.5f, -HalfZ - WallT - 4.1f), new Vector3(10f, 3f, 0.2f));
            InvisibleWall("Bound_Left", outdoor, new Vector3(-5.1f, 1.5f, -HalfZ - WallT - 2f), new Vector3(0.2f, 3f, 4f));
            InvisibleWall("Bound_Right", outdoor, new Vector3(5.1f, 1.5f, -HalfZ - WallT - 2f), new Vector3(0.2f, 3f, 4f));
        }

        private static void FrontSeg(string name, Transform parent, float x0, float x1, float y0, float y1)
        {
            Box(name, parent, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, FrontZ),
                new Vector3(x1 - x0, y1 - y0, WallT), "M_Plaster");
        }

        private static void Window(string name, Transform parent, float x)
        {
            var glass = Box(name, parent, new Vector3(x, (WinBottom + WinTop) / 2f, FrontZ),
                new Vector3(WinHalfW * 2f, WinTop - WinBottom, 0.04f), "M_Glass");
            // Kaca tidak boleh memblokir cahaya matahari/bulan.
            glass.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            // Kusen bawah (ambang jendela) di sisi dalam.
            Box(name + "_Sill", parent, new Vector3(x, WinBottom - 0.02f, FrontZ + WallT / 2f + 0.06f),
                new Vector3(WinHalfW * 2f + 0.1f, 0.04f, 0.14f), "M_Wood");
        }

        private static void BuildFurniture(Transform envRoot)
        {
            var furniture = Group("Furniture", envRoot);

            // Meja bar (sejajar sumbu X, panjang 4 m, tinggi 1.05 m).
            var bar = Group("BarCounter", furniture, new Vector3(0f, 0f, BarZ));
            Box("Body", bar, new Vector3(0f, 0.5f, 0f), new Vector3(4f, 1f, 0.6f), "M_Wood");
            Box("Top", bar, new Vector3(0f, BarTopY - 0.025f, 0f), new Vector3(4.1f, 0.05f, 0.7f), "M_Wood");
            NoCollider(Box("KickPlate", bar, new Vector3(0f, 0.06f, -0.305f), new Vector3(4f, 0.12f, 0.02f), "M_Metal"));
            MarkStatic(bar.gameObject);

            // Satu kursi barista di belakang meja bar (sisi pelanggan dibiarkan lega).
            var stoolPrefab = GetOrCreatePrefab("PF_BarStool", BuildStoolPrefab);
            Place(stoolPrefab, furniture, "BarStool_01", new Vector3(0f, 0f, BarZ + 0.65f), 0f);

            var tablePrefab = GetOrCreatePrefab("PF_Table", BuildTablePrefab);
            Place(tablePrefab, furniture, "Table_01", new Vector3(-2.8f, 0f, -0.4f), 0f);
            Place(tablePrefab, furniture, "Table_02", new Vector3(2.8f, 0f, -0.4f), 0f);
            Place(tablePrefab, furniture, "Table_03", new Vector3(-2.8f, 0f, -2.0f), 0f);
            Place(tablePrefab, furniture, "Table_04", new Vector3(2.8f, 0f, -2.0f), 0f);

            BuildShelf(furniture, "Shelf_01", new Vector3(-2.5f, 0f, HalfZ - 0.16f));
            BuildShelf(furniture, "Shelf_02", new Vector3(2.5f, 0f, HalfZ - 0.16f));
        }

        private static void BuildShelf(Transform parent, string name, Vector3 pos)
        {
            // Aset eksternal (Poly Haven) jika sudah ada di Models/External, selain itu rak primitive.
            var model = PlaceModel(ExtShelf, parent, name, pos - new Vector3(0f, 0f, 0.05f), 0f,
                new Vector3(1.25f, 1.9f, 0.4f), uniform: false);
            if (model != null)
            {
                MarkStatic(model);
                return;
            }

            var shelf = Group(name, parent, pos);
            Box("Side_L", shelf, new Vector3(-0.62f, 1.75f, 0f), new Vector3(0.04f, 1.1f, 0.3f), "M_Wood");
            Box("Side_R", shelf, new Vector3(0.62f, 1.75f, 0f), new Vector3(0.04f, 1.1f, 0.3f), "M_Wood");
            float[] levels = { 1.22f, 1.62f, 2.02f, 2.30f };
            foreach (float y in levels)
                Box($"Plank_{y:0.00}", shelf, new Vector3(0f, y, 0f), new Vector3(1.28f, 0.04f, 0.3f), "M_Wood");

            // Isi rak: toples & cangkir sederhana (tanpa collider).
            for (int row = 0; row < 3; row++)
            {
                for (int i = 0; i < 4; i++)
                {
                    bool jar = (i + row) % 2 == 0;
                    float x = -0.42f + i * 0.28f;
                    float h = jar ? 0.2f : 0.1f;
                    NoCollider(Cyl(jar ? $"Jar_{row}{i}" : $"Cup_{row}{i}", shelf,
                        new Vector3(x, levels[row] + 0.02f + h / 2f, 0f), jar ? 0.12f : 0.08f, h,
                        jar ? "M_Glass" : "M_Ceramic"));
                }
            }
            MarkStatic(shelf.gameObject);
        }

        private static Dictionary<string, Transform> BuildProps(Transform envRoot)
        {
            var props = Group("Props", envRoot);
            var result = new Dictionary<string, Transform> { ["Props"] = props };

            // Mesin kopi di atas meja bar.
            var machine = Group("CoffeeMachine", props, new Vector3(-1.0f, BarTopY, BarZ + 0.1f));
            Box("Body", machine, new Vector3(0f, 0.225f, 0f), new Vector3(0.5f, 0.45f, 0.4f), "M_Metal");
            NoCollider(Box("DripTray", machine, new Vector3(0f, 0.015f, -0.26f), new Vector3(0.4f, 0.03f, 0.14f), "M_Metal"));
            NoCollider(Cyl("GroupHead", machine, new Vector3(0f, 0.25f, -0.22f), 0.08f, 0.06f, "M_Metal"));
            NoCollider(Box("PortafilterHandle", machine, new Vector3(0f, 0.2f, -0.32f), new Vector3(0.03f, 0.03f, 0.16f), "M_Door"));
            NoCollider(Cyl("SteamWand", machine, new Vector3(0.18f, 0.2f, -0.22f), 0.015f, 0.18f, "M_Metal"));
            NoCollider(Box("CupWarmer", machine, new Vector3(0f, 0.455f, 0f), new Vector3(0.46f, 0.01f, 0.36f), "M_Metal"));
            MarkStatic(machine.gameObject);

            // Cangkir (tidak static).
            BuildCup(props, "Cup_01", CupPos);
            BuildCup(props, "Cup_02", new Vector3(-2.65f, 0.75f, -2.0f));
            BuildCup(props, "Cup_03", new Vector3(-0.45f, BarTopY, BarZ + 0.05f));

            var plantPrefab = GetOrCreatePrefab("PF_Plant", BuildPlantPrefab);
            Place(plantPrefab, props, "Plant_01", new Vector3(HalfX - 0.35f, 0f, 0.5f), 0f);
            Place(plantPrefab, props, "Plant_02", new Vector3(-HalfX + 0.35f, 0f, 0.5f), 90f);

            // Dekorasi tambahan dari aset eksternal (dilewati jika model belum ada).
            var register = PlaceModel(ExtRegister, props, "CashRegister", new Vector3(1.45f, BarTopY, BarZ + 0.05f),
                RegisterYaw, new Vector3(0f, 0.3f, 0f), uniform: true);
            if (register != null) MarkStatic(register);
            var croissant = PlaceModel(ExtCroissant, props, "Croissant", new Vector3(-0.15f, BarTopY + 0.012f, BarZ - 0.05f),
                20f, new Vector3(0.14f, 0f, 0f), uniform: true, collider: false);
            if (croissant != null)
                NoCollider(Cyl("Plate", props, new Vector3(-0.15f, BarTopY + 0.006f, BarZ - 0.05f), 0.2f, 0.012f, "M_Ceramic"));
            var clock = PlaceModel(ExtClock, props, "WallClock", new Vector3(HalfX - 0.03f, 2.25f, 1.6f), -90f,
                new Vector3(0f, 0.4f, 0f), uniform: true, collider: false, pivotBottom: false);
            if (clock != null) MarkStatic(clock);

            result["Neon"] = BuildNeonSign(props);
            return result;
        }

        private static void BuildCup(Transform parent, string name, Vector3 pos)
        {
            var cup = Group(name, parent, pos);
            NoCollider(Cyl("Saucer", cup, new Vector3(0f, 0.005f, 0f), 0.14f, 0.01f, "M_Ceramic"));
            NoCollider(Cyl("Body", cup, new Vector3(0f, 0.055f, 0f), 0.08f, 0.09f, "M_Ceramic"));
            NoCollider(Cyl("Coffee", cup, new Vector3(0f, 0.098f, 0f), 0.07f, 0.004f, "M_Door"));
            NoCollider(Box("Handle", cup, new Vector3(0.048f, 0.055f, 0f), new Vector3(0.016f, 0.05f, 0.025f), "M_Ceramic"));
        }

        /// <summary>Neon "OPEN" dari segmen kubus emissive, di atas Window_L (sisi dalam).</summary>
        private static Transform BuildNeonSign(Transform parent)
        {
            var neon = Group("NeonSign_OPEN", parent, new Vector3(-WinX, 2.58f, -HalfZ + 0.03f));
            // Rotasi 180 agar huruf terbaca benar dari dalam ruangan (player menghadap -Z).
            neon.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var back = NoCollider(Box("Backplate", neon, new Vector3(0f, 0f, 0.015f), new Vector3(1.25f, 0.5f, 0.012f), "M_Door"));
            back.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            const float w = 0.22f, h = 0.32f, gap = 0.07f;
            float x0 = -(4f * w + 3f * gap) / 2f;
            float b = -h / 2f, t = h / 2f;
            var letters = new (string name, Vector2[] segs)[]
            {
                ("O", new[] { V(0, b), V(w, b), V(0, t), V(w, t), V(0, b), V(0, t), V(w, b), V(w, t) }),
                ("P", new[] { V(0, b), V(0, t), V(0, t), V(w, t), V(0, 0), V(w, 0), V(w, 0), V(w, t) }),
                ("E", new[] { V(0, b), V(0, t), V(0, t), V(w, t), V(0, 0), V(w - 0.05f, 0), V(0, b), V(w, b) }),
                ("N", new[] { V(0, b), V(0, t), V(w, b), V(w, t), V(0, t), V(w, b) }),
            };
            for (int i = 0; i < letters.Length; i++)
            {
                var letter = Group("Letter_" + letters[i].name, neon, new Vector3(x0 + i * (w + gap), 0f, 0f));
                var s = letters[i].segs;
                for (int k = 0; k < s.Length; k += 2)
                    NeonSegment(letter, s[k], s[k + 1]);
            }

            var col = neon.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(1.25f, 0.5f, 0.06f);
            return neon;
        }

        private static Vector2 V(float x, float y) => new Vector2(x, y);

        private static void NeonSegment(Transform parent, Vector2 a, Vector2 b)
        {
            const float tube = 0.03f;
            Vector2 d = b - a;
            var seg = NoCollider(Box("Tube", parent, (Vector3)((a + b) / 2f), new Vector3(d.magnitude + tube, tube, tube), "M_EmissiveNeon"));
            seg.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            seg.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // ================================================================ prefabs

        private static GameObject BuildStoolPrefab()
        {
            var root = new GameObject("PF_BarStool").transform;
            Cyl("Seat", root, new Vector3(0f, 0.75f, 0f), 0.36f, 0.05f, "M_Wood");
            Cyl("Pole", root, new Vector3(0f, 0.37f, 0f), 0.05f, 0.72f, "M_Metal");
            NoCollider(Cyl("FootRing", root, new Vector3(0f, 0.3f, 0f), 0.3f, 0.015f, "M_Metal"));
            NoCollider(Cyl("Base", root, new Vector3(0f, 0.01f, 0f), 0.34f, 0.02f, "M_Metal"));
            MarkStatic(root.gameObject);
            return root.gameObject;
        }

        private static GameObject BuildTablePrefab()
        {
            var root = new GameObject("PF_Table").transform;
            if (PlaceModel(ExtTable, root, "Table", Vector3.zero, 0f, new Vector3(0.85f, 0.75f, 0.85f), uniform: false) == null)
            {
                Box("Top", root, new Vector3(0f, 0.73f, 0f), new Vector3(0.8f, 0.04f, 0.8f), "M_Wood");
                Cyl("Leg", root, new Vector3(0f, 0.355f, 0f), 0.08f, 0.71f, "M_Metal");
                NoCollider(Cyl("Base", root, new Vector3(0f, 0.01f, 0f), 0.45f, 0.02f, "M_Metal"));
            }
            BuildChair(root, "Chair_L", new Vector3(-0.62f, 0f, 0f), 90f);
            BuildChair(root, "Chair_R", new Vector3(0.62f, 0f, 0f), -90f);
            MarkStatic(root.gameObject);
            return root.gameObject;
        }

        private static void BuildChair(Transform parent, string name, Vector3 pos, float yRot)
        {
            if (PlaceModel(ExtChair, parent, name, pos, yRot + ChairYaw, new Vector3(0f, 0.9f, 0f), uniform: true) != null)
                return;
            var chair = Group(name, parent, pos);
            chair.localRotation = Quaternion.Euler(0f, yRot, 0f); // menghadap meja (+Z lokal)
            Box("Seat", chair, new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.04f, 0.42f), "M_Wood");
            Box("Back", chair, new Vector3(0f, 0.69f, -0.19f), new Vector3(0.42f, 0.45f, 0.04f), "M_Wood");
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * 0.18f, z = (i < 2 ? -1f : 1f) * 0.18f;
                NoCollider(Box($"Leg_{i}", chair, new Vector3(x, 0.215f, z), new Vector3(0.035f, 0.43f, 0.035f), "M_Metal"));
            }
        }

        private static GameObject BuildPlantPrefab()
        {
            var root = new GameObject("PF_Plant").transform;
            var plant = PlaceModel(ExtPlant, root, "Plant", Vector3.zero, 0f, new Vector3(0f, 1.0f, 0f), uniform: true);
            if (plant != null)
            {
                var leaves = PlantLeavesMaterial();
                foreach (var r in plant.GetComponentsInChildren<Renderer>())
                    if (leaves != null && r.sharedMaterial != null && r.sharedMaterial.name.Contains("leaves"))
                        r.sharedMaterial = leaves;
                MarkStatic(root.gameObject, false);
                return root.gameObject;
            }
            Cyl("Pot", root, new Vector3(0f, 0.19f, 0f), 0.32f, 0.38f, "M_Brick");
            NoCollider(Cyl("Soil", root, new Vector3(0f, 0.38f, 0f), 0.28f, 0.02f, "M_Door"));
            NoCollider(Sphere("Foliage_A", root, new Vector3(0f, 0.75f, 0f), 0.6f, "M_Plant"));
            NoCollider(Sphere("Foliage_B", root, new Vector3(0.12f, 1.02f, 0.05f), 0.4f, "M_Plant"));
            NoCollider(Sphere("Foliage_C", root, new Vector3(-0.1f, 0.95f, -0.08f), 0.35f, "M_Plant"));
            MarkStatic(root.gameObject);
            return root.gameObject;
        }

        /// <summary>Lampu gantung: root di plafon (y = 3). Child: kabel, kap, bohlam emissive, Point Light.</summary>
        private static GameObject BuildPendantPrefab()
        {
            var root = new GameObject("PF_PendantLamp").transform;
            NoCollider(Cyl("Canopy", root, new Vector3(0f, -0.01f, 0f), 0.1f, 0.02f, "M_Metal"));
            NoCollider(Cyl("Cord", root, new Vector3(0f, -0.36f, 0f), 0.012f, 0.7f, "M_Door"));
            NoCollider(Cyl("Shade", root, new Vector3(0f, -0.77f, 0f), 0.32f, 0.14f, "M_Metal"));
            var bulb = NoCollider(Sphere("Bulb", root, new Vector3(0f, -0.86f, 0f), 0.11f, "M_EmissiveBulb"));
            // Bohlam tidak boleh menghalangi cahaya dari Point Light di dalamnya.
            bulb.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var lightGo = new GameObject("PointLight");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.9f, 0f);
            var light = lightGo.AddComponent<Light>();
            ConfigLight(light, LightType.Point, MaterialFactory.Hex("#FFB366"), PendantIntensity, PendantRange, LightShadows.None, LightmapBakeType.Realtime);
            return root.gameObject;
        }

        // ================================================================ lighting

        // Nilai hasil penyesuaian di Scene_Night (sebelumnya 1.5 / 3.5 bar, 1.0 / 3 meja: ruangan terlalu gelap).
        private const float PendantIntensity = 2.5f, PendantRange = 10f;

        private static Light BuildLighting(Transform lightRoot)
        {
            var sunGo = new GameObject("Directional Light");
            sunGo.transform.SetParent(lightRoot, false);
            sunGo.transform.rotation = Quaternion.Euler(35f, -30f, 0f); // masuk lewat jendela depan
            var sun = sunGo.AddComponent<Light>();
            if (_night)
                ConfigLight(sun, LightType.Directional, MaterialFactory.Hex("#8FA8FF"), 0.4f, 0f, LightShadows.Soft, LightmapBakeType.Mixed);
            else
                ConfigLight(sun, LightType.Directional, MaterialFactory.Hex("#FFF1DC"), 1.5f, 0f, LightShadows.Soft, LightmapBakeType.Mixed);

            var lamps = Group("Lamps", lightRoot);
            var pendant = GetOrCreatePrefab("PF_PendantLamp", BuildPendantPrefab);

            // Lampu gantung bar: Realtime (karena di-toggle). Satu lampu ber-shadow.
            for (int i = 0; i < 3; i++)
            {
                var lamp = Place(pendant, lamps, $"PendantLamp_Bar_0{i + 1}", new Vector3(-1.3f + i * 1.3f, RoomH, BarZ), 0f);
                var l = lamp.GetComponentInChildren<Light>(true);
                if (l != null)
                {
                    ConfigLight(l, LightType.Point, MaterialFactory.Hex("#FFB366"), PendantIntensity, PendantRange,
                        LightShadows.None, LightmapBakeType.Realtime);
                    l.enabled = _night; // kondisi awal = startOn
                    BarLights.Add(l);
                }
                AddBulb(lamp, BarBulbs);
            }

            // Lampu gantung area meja: Night = Baked (contoh lampu statis untuk eksperimen bake).
            Vector3[] tablePos = { new Vector3(-2.8f, RoomH, -0.4f), new Vector3(2.8f, RoomH, -0.4f) };
            for (int i = 0; i < tablePos.Length; i++)
            {
                var lamp = Place(pendant, lamps, $"PendantLamp_Table_0{i + 1}", tablePos[i], 0f);
                var l = lamp.GetComponentInChildren<Light>(true);
                if (l != null)
                {
                    ConfigLight(l, LightType.Point, MaterialFactory.Hex("#FFC48A"), PendantIntensity, PendantRange,
                        _night ? LightShadows.Soft : LightShadows.None,
                        _night ? LightmapBakeType.Baked : LightmapBakeType.Realtime);
                    l.enabled = _night;
                    TableLights.Add(l);
                }
                AddBulb(lamp, TableBulbs);
            }

            // Spotlight plafon menyorot mesin kopi / meja bar (ikut saklar bar).
            var spotGo = new GameObject("SpotLight_Bar");
            spotGo.transform.SetParent(lamps, false);
            spotGo.transform.position = new Vector3(-1.0f, RoomH - 0.05f, BarZ - 0.7f);
            spotGo.transform.LookAt(new Vector3(-1.0f, BarTopY + 0.2f, BarZ + 0.1f));
            var spot = spotGo.AddComponent<Light>();
            ConfigLight(spot, LightType.Spot, MaterialFactory.Hex("#FFE0B0"), 5f, 5f, LightShadows.None, LightmapBakeType.Realtime);
            spot.spotAngle = 50f;
            spot.innerSpotAngle = 30f;
            spot.enabled = _night;
            BarLights.Add(spot);

            // Point light pendamping neon.
            var neonGo = new GameObject("NeonLight");
            neonGo.transform.SetParent(lamps, false);
            neonGo.transform.position = new Vector3(-WinX, 2.5f, -HalfZ + 0.3f);
            _neonLight = neonGo.AddComponent<Light>();
            ConfigLight(_neonLight, LightType.Point, MaterialFactory.Hex("#FF3366"), 1.2f, 2.5f, LightShadows.None, LightmapBakeType.Realtime);
            _neonLight.enabled = _night;

            // Reflection probe supaya logam/keramik memantulkan isi ruangan (ikut ter-bake).
            var probeGo = new GameObject("ReflectionProbe");
            probeGo.transform.SetParent(lightRoot, false);
            probeGo.transform.position = new Vector3(0f, 1.5f, 0f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.size = new Vector3(HalfX * 2f, RoomH, HalfZ * 2f);
            probe.boxProjection = true;
            if (_night)
            {
                // Night tanpa skybox: latar probe (terlihat lewat jendela) dibuat gelap, bukan biru bawaan Unity.
                probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
                probe.backgroundColor = MaterialFactory.Hex("#14100E");
            }

            // Day: Area Light (Baked) di tiap jendela meniru cahaya langit yang masuk. Tanpa ini, setelah bake ruangan
            // gelap karena GI menghitung langit terhalang dinding & plafon (sebelum bake, ambient Skybox tidak terhalang).
            if (!_night)
            {
                foreach (float x in new[] { -WinX, WinX })
                {
                    var winGo = new GameObject(x < 0f ? "WindowLight_L" : "WindowLight_R");
                    winGo.transform.SetParent(lightRoot, false);
                    winGo.transform.localPosition = new Vector3(x, (WinBottom + WinTop) / 2f, FrontZ + 0.04f); // menghadap +Z (ke dalam)
                    var area = winGo.AddComponent<Light>();
                    ConfigLight(area, LightType.Rectangle, MaterialFactory.Hex("#E6F0FF"), 20f, 0f, LightShadows.Soft, LightmapBakeType.Baked);
                    area.areaSize = new Vector2(WinHalfW * 2f, WinTop - WinBottom);
                }
            }

            return sun;
        }

        private static void AddBulb(GameObject lamp, List<Renderer> list)
        {
            var bulb = lamp.transform.Find("Bulb");
            Renderer r = bulb != null ? bulb.GetComponent<Renderer>() : null;
            if (r == null)
                r = lamp.GetComponentsInChildren<Renderer>(true)
                    .FirstOrDefault(x => x.sharedMaterial != null && x.sharedMaterial.name.StartsWith("M_Emissive"));
            if (r != null) list.Add(r);
        }

        private static void ConfigLight(Light l, LightType type, Color color, float intensity, float range,
            LightShadows shadows, LightmapBakeType mode)
        {
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            if (range > 0f) l.range = range;
            l.shadows = shadows;
            l.lightmapBakeType = mode;
        }

        private static void ApplyEnvironmentSettings(Light sun)
        {
            RenderSettings.sun = sun;
            if (_night)
            {
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = MaterialFactory.Hex("#3A3236"); // sebelumnya #0E1220 (terlalu gelap)
                RenderSettings.reflectionIntensity = 1f;
            }
            else
            {
                RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
                RenderSettings.ambientMode = AmbientMode.Skybox;
                RenderSettings.ambientIntensity = 1f;
                RenderSettings.reflectionIntensity = 1f;
            }
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            DynamicGI.UpdateEnvironment();
        }

        // ================================================================ player & cameras

        private static void BuildPlayer(Transform playerRoot)
        {
            var playerGo = new GameObject("Player");
            playerGo.transform.SetParent(playerRoot, false);
            playerGo.transform.position = new Vector3(0f, 0.05f, -HalfZ + 0.8f); // dekat pintu, menghadap Z+
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            var holder = new GameObject("CameraHolder").transform;
            holder.SetParent(playerGo.transform, false);
            holder.localPosition = new Vector3(0f, 1.6f, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(holder, false);
            _playerCam = camGo.AddComponent<Camera>();
            _playerCam.fieldOfView = 60f;
            _playerCam.nearClipPlane = 0.05f;
            _playerCam.farClipPlane = 60f;
            camGo.AddComponent<AudioListener>();
            SetupCameraData(_playerCam);

            _playerController = playerGo.AddComponent<PlayerController>();
            Set(_playerController, "cameraHolder", holder);

            _interactor = playerGo.AddComponent<Interactor>();
            Set(_interactor, "playerCamera", _playerCam);

            _player = playerGo.transform;
        }

        /// <summary>Return array kamera: [Wide, Bar, CupDoF, Window].</summary>
        private static Camera[] BuildShowcaseCameras(Transform camRoot)
        {
            // Kamera 3: menunduk ±47° ke permukaan kopi (latte art Shader Graph + uap), lihat CupCameraInstaller.
            var cupTarget = CupCameraInstaller.Target(CupPos);
            return new[]
            {
                ShowcaseCam("ShowcaseCam_Wide", camRoot, new Vector3(3.6f, 2.4f, -2.6f), new Vector3(-0.5f, 1.0f, 0.8f), 58f),
                ShowcaseCam("ShowcaseCam_Bar", camRoot, new Vector3(0f, 1.5f, -0.8f), new Vector3(-0.4f, 1.25f, BarZ + 0.1f), 55f),
                ShowcaseCam("ShowcaseCam_CupDoF", camRoot, cupTarget + CupCameraInstaller.CameraOffset, cupTarget,
                    CupCameraInstaller.FieldOfView),
                ShowcaseCam("ShowcaseCam_Window", camRoot, new Vector3(-3.3f, 1.45f, -0.8f), new Vector3(-WinX, 1.45f, -HalfZ), 60f),
            };
        }

        private static Camera ShowcaseCam(string name, Transform parent, Vector3 pos, Vector3 target, float fov)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.LookAt(target);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 60f;
            SetupCameraData(cam);
            cam.enabled = false; // diaktifkan oleh ShowcaseCameraSwitcher
            return cam;
        }

        private static void SetupCameraData(Camera cam)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            if (_night)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = MaterialFactory.Hex("#070A12");
            }
            else
            {
                cam.clearFlags = CameraClearFlags.Skybox;
            }
        }

        // ================================================================ volumes

        private static Volume[] BuildVolumes(Transform volRoot, Camera cupCam)
        {
            var globalGo = new GameObject("Global Volume");
            globalGo.transform.SetParent(volRoot, false);
            var global = globalGo.AddComponent<Volume>();
            global.isGlobal = true;
            global.priority = 0f;
            global.sharedProfile = VolumeProfileFactory.GetProfile(_night);

            // Local Volume DoF hanya di sekitar kamera cangkir (tidak terjangkau kamera player di y 1.6).
            var localGo = new GameObject("LocalVolume_CupDoF");
            localGo.transform.SetParent(volRoot, false);
            localGo.transform.position = cupCam.transform.position;
            var box = localGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.3f, 0.3f, 0.3f);
            var local = localGo.AddComponent<Volume>();
            local.isGlobal = false;
            local.priority = 10f;
            local.blendDistance = 0f;
            local.sharedProfile = VolumeProfileFactory.GetCupDoFProfile();

            return new[] { global, local };
        }

        // ================================================================ UI

        private static UIRefs BuildUI(Transform uiRoot)
        {
            var refs = new UIRefs();
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(uiRoot, false);
            canvasGo.layer = LayerMask.NameToLayer("UI");
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var c = canvasGo.transform;

            // Crosshair titik kecil.
            var cross = UIImage("Crosshair", c, new Color(1f, 1f, 1f, 0.85f));
            Anchor(cross.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));
            refs.Crosshair = cross.gameObject;

            // Prompt interaksi (tengah-bawah).
            var promptBg = UIImage("PromptRoot", c, new Color(0f, 0f, 0f, 0.6f));
            Anchor(promptBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 170f), new Vector2(640f, 56f));
            var promptText = UIText("PromptText", promptBg.transform, "[E] ...", 28f, TextAlignmentOptions.Center);
            refs.Prompt = canvasGo.AddComponent<InteractionPromptUI>();
            Set(refs.Prompt, "promptText", promptText);
            Set(refs.Prompt, "root", promptBg.gameObject);
            promptBg.gameObject.SetActive(false);

            // Petunjuk kontrol (kiri atas).
            var hintPanel = UIImage("ControlsHint", c, new Color(0f, 0f, 0f, 0.55f));
            Anchor(hintPanel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(440f, 360f), new Vector2(0f, 1f));
            var hintText = UIText("HintText", hintPanel.transform, "", 22f, TextAlignmentOptions.TopLeft, new Vector4(18f, 14f, 18f, 14f));
            var hintUI = canvasGo.AddComponent<ControlsHintUI>();
            Set(hintUI, "panel", hintPanel.gameObject);
            Set(hintUI, "hintText", hintText);
            const string p = "<pos=36%>";
            Set(hintUI, "hint",
                "<b><size=110%>KONTROL</size></b>\n" +
                $"<b>WASD</b>{p}Jalan\n" +
                $"<b>Mouse</b>{p}Lihat\n" +
                $"<b>Shift</b>{p}Lari\n" +
                $"<b>E</b>{p}Interaksi\n" +
                $"<b>1 - 4</b>{p}Kamera showcase\n" +
                $"<b>0</b>{p}Kembali ke player\n" +
                $"<b>P</b>{p}Post-processing ON/OFF\n" +
                $"<b>L</b>{p}Ganti siang / malam\n" +
                $"<b>Tab</b>{p}Sembunyikan petunjuk\n" +
                $"<b>Esc</b>{p}Lepas cursor");

            // Panel info (tengah), default tersembunyi.
            var info = UIImage("InfoPanel", c, new Color(0.08f, 0.05f, 0.03f, 0.88f));
            Anchor(info.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 440f));
            var title = UIText("Title", info.transform, "Menu Hari Ini", 40f, TextAlignmentOptions.Top, new Vector4(30f, 24f, 30f, 0f));
            title.fontStyle = FontStyles.Bold;
            title.color = MaterialFactory.Hex("#FFD79A");
            var body = UIText("Body", info.transform, "", 28f, TextAlignmentOptions.TopLeft, new Vector4(40f, 95f, 40f, 60f));
            UIText("Footer", info.transform, "[E] Tutup", 22f, TextAlignmentOptions.Bottom, new Vector4(20f, 0f, 20f, 18f))
                .color = new Color(1f, 1f, 1f, 0.6f);
            refs.InfoPanel = info.gameObject;
            refs.InfoTitle = title;
            refs.InfoBody = body;
            info.gameObject.SetActive(false);

            // Label status post-processing (kanan atas).
            var pp = UIText("PPLabel", c, "Post-processing: ON", 28f, TextAlignmentOptions.TopRight);
            Anchor(pp.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -20f), new Vector2(480f, 50f), new Vector2(1f, 1f));
            pp.fontStyle = FontStyles.Bold;
            refs.PPLabel = pp;
            pp.gameObject.SetActive(false);

            Set(_interactor, "promptUI", refs.Prompt);
            return refs;
        }

        private static Image UIImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Teks TMP yang meregang memenuhi parent (dengan margin opsional: kiri, atas, kanan, bawah).</summary>
        private static TextMeshProUGUI UIText(string name, Transform parent, string text, float size,
            TextAlignmentOptions align, Vector4 margin = default)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            var rt = tmp.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(margin.x, margin.w);
            rt.offsetMax = new Vector2(-margin.z, -margin.y);
            return tmp;
        }

        private static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        /// <summary>Teks 3D (TextMeshPro world space) dengan auto-size di dalam kotak w x h meter.</summary>
        private static TextMeshPro WorldText(string name, Transform parent, Vector3 localPos, Vector2 boxSize,
            string text, Color color, float yRot = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yRot, 0f);
            var tmp = go.AddComponent<TextMeshPro>();
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.1f;
            tmp.fontSizeMax = 3f;
            tmp.rectTransform.sizeDelta = boxSize;
            var r = go.GetComponent<MeshRenderer>();
            if (r != null) r.shadowCastingMode = ShadowCastingMode.Off;
            return tmp;
        }

        // ================================================================ interactables & wiring

        private static void BuildInteractables(Transform root, Dictionary<string, Transform> props, UIRefs ui)
        {
            // --- Pintu: parent di engsel (x = -0.5), mesh di-offset setengah lebar. Membuka ke luar.
            var door = Group("Door", root, new Vector3(-DoorHalfW, 0f, FrontZ));
            Box("DoorPanel", door, new Vector3(DoorHalfW, DoorH / 2f - 0.01f, 0f), new Vector3(DoorHalfW * 2f - 0.02f, DoorH - 0.02f, 0.05f), "M_Door");
            NoCollider(Box("Handle_In", door, new Vector3(DoorHalfW * 2f - 0.15f, 1.0f, 0.045f), new Vector3(0.12f, 0.025f, 0.025f), "M_Metal"));
            NoCollider(Box("Handle_Out", door, new Vector3(DoorHalfW * 2f - 0.15f, 1.0f, -0.045f), new Vector3(0.12f, 0.025f, 0.025f), "M_Metal"));
            var doorToggle = door.gameObject.AddComponent<DoorToggle>();
            Set(doorToggle, "openAngle", 90f);

            // --- Saklar lampu bar (depan meja bar).
            var sw = Group("LampSwitch", root, new Vector3(1.7f, 0.9f, BarZ - 0.3f - 0.012f));
            Box("Plate", sw, Vector3.zero, new Vector3(0.14f, 0.2f, 0.02f), "M_Ceramic");
            NoCollider(Box("Toggle", sw, new Vector3(0f, 0.02f, -0.015f), new Vector3(0.03f, 0.06f, 0.02f), "M_Metal"));
            WorldText("Label", sw, new Vector3(0f, -0.16f, -0.012f), new Vector2(0.35f, 0.1f), "Saklar Lampu Bar", new Color(1f, 0.93f, 0.8f));
            var barToggle = sw.gameObject.AddComponent<LampToggle>();
            SetArray(barToggle, "lights", BarLights);
            SetArray(barToggle, "bulbRenderers", BarBulbs);
            Set(barToggle, "emissionColor", MaterialFactory.Hex("#FFB366"));
            Set(barToggle, "emissionIntensity", 3f);
            Set(barToggle, "startOn", _night);

            // --- Saklar lampu meja (dinding depan, dekat pintu). Night: lampu Baked -> bahan pengamatan.
            var swT = Group("LampSwitch_Table", root, new Vector3(-1.1f, 1.3f, -HalfZ + 0.012f));
            Box("Plate", swT, Vector3.zero, new Vector3(0.14f, 0.2f, 0.02f), "M_Ceramic");
            NoCollider(Box("Toggle", swT, new Vector3(0f, 0.02f, 0.015f), new Vector3(0.03f, 0.06f, 0.02f), "M_Metal"));
            WorldText("Label", swT, new Vector3(0f, 0.16f, 0.012f), new Vector2(0.35f, 0.1f), "Saklar Lampu Meja", new Color(0.25f, 0.18f, 0.12f), 180f);
            var tableToggle = swT.gameObject.AddComponent<LampToggle>();
            SetArray(tableToggle, "lights", TableLights);
            SetArray(tableToggle, "bulbRenderers", TableBulbs);
            Set(tableToggle, "emissionColor", MaterialFactory.Hex("#FFC48A"));
            Set(tableToggle, "emissionIntensity", 3f);
            Set(tableToggle, "startOn", _night);

            // --- Papan menu (InfoBoard) di dinding belakang. Static: tidak bergerak, emission ikut bake.
            var menu = Group("MenuBoard", root, new Vector3(0f, 1.85f, HalfZ - 0.03f));
            Box("Board", menu, Vector3.zero, new Vector3(1.4f, 0.8f, 0.04f), "M_EmissiveMenu");
            NoCollider(Box("Frame_Top", menu, new Vector3(0f, 0.42f, 0f), new Vector3(1.48f, 0.04f, 0.06f), "M_Wood"));
            NoCollider(Box("Frame_Bottom", menu, new Vector3(0f, -0.42f, 0f), new Vector3(1.48f, 0.04f, 0.06f), "M_Wood"));
            NoCollider(Box("Frame_L", menu, new Vector3(-0.72f, 0f, 0f), new Vector3(0.04f, 0.88f, 0.06f), "M_Wood"));
            NoCollider(Box("Frame_R", menu, new Vector3(0.72f, 0f, 0f), new Vector3(0.04f, 0.88f, 0.06f), "M_Wood"));
            MarkStatic(menu.gameObject);
            WorldText("MenuText", menu, new Vector3(0f, 0f, -0.025f), new Vector2(1.25f, 0.68f),
                "<b>MENU</b>\n<size=55%>Espresso  •  Americano  •  Cappuccino\nLatte  •  Kopi Susu Aren  •  Croissant</size>",
                MaterialFactory.Hex("#2B1B10"));
            var board = menu.gameObject.AddComponent<InfoBoard>();
            Set(board, "infoPanel", ui.InfoPanel);
            Set(board, "titleText", ui.InfoTitle);
            Set(board, "bodyText", ui.InfoBody);
            Set(board, "player", _player);
            Set(board, "autoCloseDistance", 2.5f + 1f);
            const string tab = "<pos=74%>";
            Set(board, "body",
                $"Espresso{tab}18K\n" +
                $"Americano{tab}22K\n" +
                $"Cappuccino{tab}28K\n" +
                $"Caffe Latte{tab}28K\n" +
                $"Kopi Susu Gula Aren{tab}25K\n" +
                $"Matcha Latte{tab}30K\n" +
                $"Croissant{tab}20K");

            // --- Neon OPEN: bisa di-toggle juga. Day = redup tanpa light, Night = terang + NeonLight.
            if (props.TryGetValue("Neon", out var neon))
            {
                var neonToggle = neon.gameObject.AddComponent<LampToggle>();
                var tubes = neon.GetComponentsInChildren<Renderer>(true)
                    .Where(r => r.sharedMaterial != null && r.sharedMaterial.name == "M_EmissiveNeon").ToList();
                SetArray(neonToggle, "bulbRenderers", tubes);
                SetArray(neonToggle, "lights", _night ? new List<Light> { _neonLight } : new List<Light>());
                Set(neonToggle, "emissionColor", MaterialFactory.Hex("#FF3366"));
                Set(neonToggle, "emissionIntensity", _night ? 4f : 1f);
                Set(neonToggle, "startOn", true);
            }
        }

        private static void WireSystems(Transform camRoot, Camera[] showcase, UIRefs ui, Volume[] volumes)
        {
            var switcher = camRoot.gameObject.AddComponent<ShowcaseCameraSwitcher>();
            Set(switcher, "playerCamera", _playerCam);
            SetArray(switcher, "showcaseCameras", showcase);
            SetArray(switcher, "disableInShowcase", new Behaviour[] { _playerController, _interactor });
            SetArray(switcher, "hideInShowcase", new[] { ui.Crosshair });

            var ppToggle = volumes[0].gameObject.AddComponent<PostProcessToggle>();
            SetArray(ppToggle, "volumes", volumes);
            SetArray(ppToggle, "rendererFeatures", VolumeProfileFactory.FindSSAOFeatures());
            Set(ppToggle, "statusLabel", ui.PPLabel);
        }

        // ================================================================ external models

        // Model CC0 dari Poly Haven, disimpan di Models/External/<id>/<id>.fbx. Kalau file tidak ada,
        // builder memakai primitive seperti biasa.
        private const string ExternalFolder = "Assets/_Project/Models/External";
        private const string ExtTable = "round_wooden_table_01", ExtChair = "WoodenChair_01",
            ExtShelf = "wooden_display_shelves_01", ExtPlant = "potted_plant_02", ExtRegister = "CashRegister_01",
            ExtCroissant = "croissant", ExtClock = "wall_clock";
        private const float ChairYaw = 0f;    // koreksi arah hadap bawaan model kursi
        private const float RegisterYaw = 0f; // koreksi arah hadap mesin kasir (layar ke pelanggan)

        private static GameObject LoadExternal(string id)
        {
            string path = $"{ExternalFolder}/{id}/{id}.fbx";
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) return null;
            if (!importer.generateSecondaryUV)
            {
                importer.generateSecondaryUV = true; // perlu untuk bake lightmap
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        /// <summary>
        /// Taruh model eksternal di <paramref name="pos"/> (titik bawah-tengah), diskalakan agar muat di
        /// <paramref name="fit"/> (meter). uniform = skala sama di semua sumbu, dari komponen fit pertama yang > 0 (y, x, z).
        /// Hierarki: holder (posisi, rotasi Y, collider) → Fit (skala) → instance model.
        /// </summary>
        private static GameObject PlaceModel(string id, Transform parent, string name, Vector3 pos, float yRot,
            Vector3 fit, bool uniform, bool collider = true, bool pivotBottom = true)
        {
            var model = LoadExternal(id);
            if (model == null) return null;

            var holder = Group(name, parent, pos);
            var fitT = Group("Fit", holder);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, fitT);
            inst.transform.localPosition = Vector3.zero;

            Bounds b = WorldBounds(inst);
            Vector3 scale;
            if (uniform)
            {
                float k = fit.y > 0f ? fit.y / b.size.y : fit.x > 0f ? fit.x / b.size.x : fit.z / b.size.z;
                scale = Vector3.one * k;
            }
            else
            {
                scale = new Vector3(fit.x / b.size.x, fit.y / b.size.y, fit.z / b.size.z);
            }
            fitT.localScale = scale;

            b = WorldBounds(inst);
            Vector3 anchor = holder.position;
            fitT.localPosition = -new Vector3(b.center.x - anchor.x,
                (pivotBottom ? b.min.y : b.center.y) - anchor.y, b.center.z - anchor.z);

            if (collider)
            {
                var box = holder.gameObject.AddComponent<BoxCollider>();
                box.size = b.size;
                box.center = new Vector3(0f, pivotBottom ? b.size.y / 2f : 0f, 0f);
            }
            holder.localRotation = Quaternion.Euler(0f, yRot, 0f);
            return holder.gameObject;
        }

        private static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Daun tanaman butuh alpha clip + dua sisi; material bawaan FBX tidak bisa diubah, jadi dibuat sendiri.</summary>
        private static Material PlantLeavesMaterial()
        {
            const string path = MaterialFactory.MaterialsFolder + "/M_Ext_PlantLeaves.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            string tex = $"{ExternalFolder}/{ExtPlant}/textures/{ExtPlant}_leaves_";
            var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(tex + "diffalpha_1k.png");
            if (baseMap == null) return null;
            if (AssetImporter.GetAtPath(tex + "nor_gl_1k.png") is TextureImporter ni && ni.textureType != TextureImporterType.NormalMap)
            {
                ni.textureType = TextureImporterType.NormalMap;
                ni.SaveAndReimport();
            }
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_Ext_PlantLeaves" };
            mat.SetTexture("_BaseMap", baseMap);
            mat.SetColor("_BaseColor", Color.white);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(tex + "nor_gl_1k.png");
            if (normal != null) mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_Smoothness", 0.3f);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.5f);
            mat.SetFloat("_Cull", 0f); // dua sisi
            BaseShaderGUI.SetupMaterialBlendMode(mat);
            BaseShaderGUI.SetMaterialKeywords(mat);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // ================================================================ primitives & helpers

        private static Transform Group(string name, Transform parent, Vector3? localPos = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos ?? Vector3.zero;
            return go.transform;
        }

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, string mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var m = Mat(mat);
            if (m != null) go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }

        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, string mat)
        {
            var go = Primitive(PrimitiveType.Cube, name, parent, pos, size, mat);
            if (!_buildingPrefab && mat != null && WorldUvMeters.TryGetValue(mat, out float meters))
                ApplyWorldUV(go, meters);
            return go;
        }

        /// <summary>
        /// Ganti UV cube dengan proyeksi per sisi dalam satuan meter (ruang parent), jadi 1 ulangan texture =
        /// <paramref name="meters"/> m berapa pun ukuran box. UV2 (lightmap) bawaan primitive tetap dipakai.
        /// Mesh hasil disimpan di dalam file scene.
        /// </summary>
        private static void ApplyWorldUV(GameObject go, float meters)
        {
            var mf = go.GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(mf.sharedMesh);
            mesh.name = go.name + "_UV";
            var verts = mesh.vertices;
            var normals = mesh.normals;
            var uv = new Vector2[verts.Length];
            Vector3 s = go.transform.localScale, p = go.transform.localPosition;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 w = Vector3.Scale(verts[i], s) + p, n = normals[i];
                if (Mathf.Abs(n.x) > 0.5f) uv[i] = new Vector2(-Mathf.Sign(n.x) * w.z, w.y);
                else if (Mathf.Abs(n.y) > 0.5f) uv[i] = new Vector2(w.x, Mathf.Sign(n.y) * w.z);
                else uv[i] = new Vector2(Mathf.Sign(n.z) * w.x, w.y);
                uv[i] /= meters;
            }
            mesh.uv = uv;
            mf.sharedMesh = mesh;
        }

        /// <summary>Silinder dengan diameter & tinggi dalam meter (primitive Unity tingginya 2).</summary>
        private static GameObject Cyl(string name, Transform parent, Vector3 pos, float diameter, float height, string mat) =>
            Primitive(PrimitiveType.Cylinder, name, parent, pos, new Vector3(diameter, height / 2f, diameter), mat);

        private static GameObject Sphere(string name, Transform parent, Vector3 pos, float diameter, string mat) =>
            Primitive(PrimitiveType.Sphere, name, parent, pos, Vector3.one * diameter, mat);

        private static GameObject NoCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            return go;
        }

        private static void InvisibleWall(string name, Transform parent, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<BoxCollider>().size = size;
        }

        private static Material Mat(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (!MatCache.TryGetValue(name, out var m))
            {
                m = MaterialFactory.Get(name);
                MatCache[name] = m;
            }
            return m;
        }

        /// <summary>Tandai static (GI, batching, occlusion). Teks TMP & kaca dikecualikan sebagian.</summary>
        private static void MarkStatic(GameObject root, bool batchingStatic = true)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponent<TMP_Text>() != null) continue; // mesh TMP dinamis, jangan di-batch
                var r = t.GetComponent<Renderer>();
                bool glass = r != null && r.sharedMaterial != null && r.sharedMaterial.name == "M_Glass";
                StaticEditorFlags flags = glass
                    ? StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic
                    : EnvFlags;
                if (!batchingStatic) flags &= ~StaticEditorFlags.BatchingStatic;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
            }
        }

        private static GameObject GetOrCreatePrefab(string name, System.Func<GameObject> build)
        {
            string path = $"{PrefabsFolder}/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null) return prefab; // jangan timpa prefab (mungkin sudah diganti model asli)

            _buildingPrefab = true;
            GameObject go;
            try { go = build(); }
            finally { _buildingPrefab = false; }
            go.name = name;
            prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            Debug.Log($"[CoffeeCorner] Prefab dibuat: {path}");
            return prefab;
        }

        private static GameObject Place(GameObject prefab, Transform parent, string name, Vector3 localPos, float yRot)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yRot, 0f);
            return go;
        }

        // --- SerializedObject helpers (field private [SerializeField]).

        private static SerializedProperty Prop(SerializedObject so, string prop)
        {
            var p = so.FindProperty(prop);
            if (p == null) Debug.LogError($"[CoffeeCorner] Field '{prop}' tidak ditemukan di {so.targetObject.GetType().Name}.");
            return p;
        }

        private static void Set(Object target, string prop, object value)
        {
            var so = new SerializedObject(target);
            var p = Prop(so, prop);
            if (p == null) return;
            switch (value)
            {
                case null: p.objectReferenceValue = null; break;
                case Object o: p.objectReferenceValue = o; break;
                case float f: p.floatValue = f; break;
                case bool b: p.boolValue = b; break;
                case string s: p.stringValue = s; break;
                case Color c: p.colorValue = c; break;
                default: Debug.LogError($"[CoffeeCorner] Tipe {value.GetType()} belum didukung."); break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray<T>(Object target, string prop, IList<T> items) where T : Object
        {
            var so = new SerializedObject(target);
            var p = Prop(so, prop);
            if (p == null) return;
            p.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
                p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // --- Misc.

        private static bool EnsureTmpEssentials()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) return true;

            const string pkg = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
            UnityEditor.AssetPackage.Package.Import(pkg, false);
            EditorUtility.DisplayDialog("Coffee Corner",
                "TMP Essential Resources belum ada dan sedang di-import.\n\nTunggu import selesai, lalu jalankan menu Build lagi.", "OK");
            Debug.LogWarning("[CoffeeCorner] TMP Essentials di-import. Jalankan ulang Build setelah selesai.");
            return false;
        }

        // Scene_Day pertama (scene awal aplikasi build), Scene_Night kedua; SampleScene template dikeluarkan.
        private static void AddScenesToBuildSettings() => DayNightSwitchInstaller.EnsureBuildScenes();

        private static void LogSummary(string scenePath)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"[CoffeeCorner] Scene {(_night ? "NIGHT" : "DAY")} selesai dibuat: {scenePath}");
            sb.AppendLine($"  Lampu bar (realtime, saklar 'LampSwitch'): {BarLights.Count} light, {BarBulbs.Count} bohlam, startOn={_night}");
            sb.AppendLine($"  Lampu meja ({(_night ? "BAKED" : "realtime")}, saklar 'LampSwitch_Table'): {TableLights.Count} light");
            sb.AppendLine($"  SSAO renderer feature ditemukan: {VolumeProfileFactory.FindSSAOFeatures().Count}");
            sb.AppendLine("  Kontrol: WASD/Mouse/Shift, E interaksi, 1-4 kamera showcase, 0 player, P post-processing, L ganti siang/malam, Tab petunjuk.");
            if (_night) sb.AppendLine("  Catatan: lampu meja (Baked) baru terlihat setelah Generate Lighting (Window > Rendering > Lighting).");
            Debug.Log(sb.ToString());
        }
    }
}
