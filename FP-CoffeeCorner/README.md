# Final Project: Coffee Corner (Unity URP)

Final Project EAS Grafika Komputer: sebuah kafe kecil satu ruangan (±8 × 6 × 3 m) yang bisa dijelajahi secara first-person, dengan dua suasana pencahayaan:

- **Scene_Day**: matahari masuk lewat jendela depan.
- **Scene_Night**: lampu gantung hangat, neon "OPEN", dan cahaya bulan.

## Identitas

- Kelompok: `Tim Unrendered` (Kelompok 9), Kelas `Grafika Komputer (B)`
- Anggota:
  - `Randi Palguna Artayasa`, `5025231020`
  - `Hikmia Sofia Nur Izzati`, `5025231147`

### Pembagian kontribusi

| Anggota | Kontribusi |
| --- | --- |
| Hikmia Sofia Nur Izzati | Setup project URP; kontrol player dan interaksi; scene builder dan material; texture PBR dan model eksternal; scene Day dan Night; optimasi performa; dokumentasi |
| Randi Palguna Artayasa | Model Blender; penempatan props dan penyesuaian lighting; pergantian siang dan malam saat runtime; Shader Graph (neon dan kopi); VFX uap dan semburan; kamera cangkir |

## Teknologi

- Unity **6000.6.11f1**, Universal Render Pipeline (URP) 17.6, Forward+
- New Input System, TextMeshPro, uGUI
- Blender (model buatan kelompok), aset & texture CC0 dari [Poly Haven](https://polyhaven.com)

## Cara membuka

1. Buka **Unity Hub → Add → Add project from disk**, lalu pilih folder `FP-CoffeeCorner/CoffeeCorner`.
2. Pakai editor versi **6000.6.11f1**. Pembukaan pertama agak lama karena Unity membuat ulang folder `Library/`.
3. Buka `Assets/_Project/Scenes/Scene_Day.unity` atau `Scene_Night.unity`, lalu tekan **Play** (Ctrl+P).

Jika scene belum ada, buat lewat menu **Tools → Coffee Corner → Build Day Scene** dan **Build Night Scene**.

## Kontrol

| Tombol | Aksi |
| --- | --- |
| WASD / panah | Jalan |
| Mouse | Melihat sekeliling |
| Shift | Lari |
| E | Interaksi: pintu, saklar lampu bar, saklar lampu meja, papan menu, neon, mesin kopi (seduh → semburan uap) |
| 1 – 4 | Kamera showcase: Wide, Bar, Cangkir (DoF), Jendela |
| 0 | Kembali ke kamera player |
| P | Post-processing ON/OFF (termasuk SSAO) |
| L | Ganti suasana siang ↔ malam (posisi & arah pandang tetap) |
| Tab | Sembunyikan/tampilkan petunjuk kontrol |
| Esc / klik kiri | Lepas / kunci cursor |

## Fitur

- **Scene & aset:** ruangan kafe dengan pintu, dua jendela, meja bar, kursi bar, meja pelanggan, rak, tanaman, mesin kopi, papan menu, dan neon "OPEN". Objek berulang memakai prefab (`PF_Table`, `PF_BarStool`, `PF_PendantLamp`, `PF_Plant`, serta Prefab Variant model Blender `PF_CoffeeCup` dan `PF_FlowerPot`).
- **Material:** URP Lit dengan texture PBR (base color + normal map) untuk kayu, bata, plester, ubin lantai, dan pintu. Logam (metallic), keramik (halus), dan kaca (transparan) dibedakan lewat parameter material. Emission dipakai untuk bohlam, neon, dan papan menu.
- **Lighting:** Directional Light (Mixed, soft shadow), lampu gantung (Point), spot light di area bar, neon, dan reflection probe. Lampu bar memakai mode **Realtime** dan lampu meja di Night memakai mode **Baked**, untuk membandingkan baked vs realtime. Lighting Mode: Shadowmask. Suasana siang ↔ malam bisa diganti **saat aplikasi berjalan** dengan tombol **L** (`DayNightSwitcher`): scene pasangan beserta lightmap-nya dimuat dengan transisi fade, posisi & arah pandang player tetap.
- **Shader Graph (buatan kelompok, `Assets/_Project/Shaders`):** `SG_NeonPulse` membuat neon "OPEN" berdenyut (Pulse Speed, Min Glow; tetap dinyalakan/dimatikan dengan **E** karena memakai `_EmissionColor` yang sama dengan saklar), dan `SG_CoffeeSwirl` membuat latte art di permukaan kopi berputar pelan dan bergoyang seperti diaduk (Rotate + Twirl berbasis Time; Spin Speed, Swirl Strength, Swirl Speed).
- **VFX partikel (`Assets/_Project/VFX`):** uap kopi mengepul terus dari setiap cangkir (efek *ambient*, dipasang di prefab `PF_CoffeeCup`) dan semburan uap dari steam wand saat mesin kopi ditekan **E** → "Seduh kopi" (efek *burst*, `CoffeeMachineBrew`).
- **Post-processing:** Global Volume (Tonemapping ACES, Color Adjustments, Bloom, Vignette), SSAO, dan Depth of Field lewat Local Volume khusus untuk kamera cangkir.
- **Interaksi:** first-person CharacterController yang tidak bisa menembus dinding dan meja, raycast interaction dengan prompt `[E] ...`, crosshair, panel info menu, dan petunjuk kontrol di layar.
- **Eksperimen Inspector:** semua parameter penting bisa diubah di Inspector (`[SerializeField]` + tooltip).

## Struktur

```
FP-CoffeeCorner/
├── README.md                      dokumen ini
└── CoffeeCorner/                  project Unity
    ├── Assets/
    │   ├── _Project/
    │   │   ├── Scenes/            Scene_Day, Scene_Night
    │   │   ├── Scripts/           Player/ Interaction/ UI/ Utility/ Editor/ (namespace CoffeeCorner)
    │   │   ├── Materials/         material URP Lit (M_Wood, M_Brick, M_Metal, ...)
    │   │   ├── Prefabs/           PF_Table, PF_BarStool, PF_PendantLamp, PF_Plant, PF_CoffeeCup, PF_FlowerPot
    │   │   ├── Settings/          Volume Profile (VP_*) dan Lighting Settings (LS_*)
    │   │   ├── Models/            Blender/ (buatan kelompok), External/ (CC0 Poly Haven)
    │   │   ├── Textures/          texture PBR
    │   │   ├── Docs/              MANUAL_STEPS, EXPERIMENTS, ASSET_CREDITS
    │   │   └── README.md          detail teknis & pemenuhan requirement
    │   ├── Settings/              URP Asset & Renderer (PC_RPAsset, PC_Renderer)
    │   └── TextMesh Pro/          font & shader TMP
    ├── Packages/
    └── ProjectSettings/
```

Folder `Library/`, `Temp/`, `Logs/`, `UserSettings/`, dan file `.csproj`/`.slnx` tidak di-commit (lihat `.gitignore`). Unity membuatnya ulang otomatis.

## Dokumen lain

- [Detail teknis & pemenuhan requirement](CoffeeCorner/Assets/_Project/README.md)
- [Langkah manual di Unity Editor](CoffeeCorner/Assets/_Project/Docs/MANUAL_STEPS.md): import model, texture, bake, screenshot
- [Eksperimen parameter](CoffeeCorner/Assets/_Project/Docs/EXPERIMENTS.md)
- [Kredit aset](CoffeeCorner/Assets/_Project/Docs/ASSET_CREDITS.md)

## Screenshot

### Scene (kamera Wide)

| Siang | Malam |
| --- | --- |
| ![Scene siang dari kamera Wide](CoffeeCorner/Assets/_Project/Docs/Screenshots/scene_day_cam1.png) | ![Scene malam dari kamera Wide](CoffeeCorner/Assets/_Project/Docs/Screenshots/scene_night_cam1.png) |

### Shader Graph

**SG_NeonPulse**: neon "OPEN" berdenyut.

![Shader Graph SG_NeonPulse](CoffeeCorner/Assets/_Project/Docs/Screenshots/shadergraph_neon_pulse.png)

**SG_CoffeeSwirl**: latte art berputar di permukaan kopi.

![Shader Graph SG_CoffeeSwirl](CoffeeCorner/Assets/_Project/Docs/Screenshots/shadergraph_coffee_swirl.png)

### Profiling

| Sebelum optimasi | Sesudah optimasi |
| --- | --- |
| ![Profiler sebelum optimasi](CoffeeCorner/Assets/_Project/Docs/Screenshots/profiler_before.png) | ![Profiler sesudah optimasi](CoffeeCorner/Assets/_Project/Docs/Screenshots/profiler_after.png) |

Angka lengkap sebelum dan sesudah optimasi ada di [Optimasi performa](CoffeeCorner/Assets/_Project/README.md#optimasi-performa).

## Lisensi

Dibuat untuk keperluan pendidikan sebagai tugas mata kuliah Grafika Komputer. Aset eksternal berlisensi CC0, rinciannya ada di [ASSET_CREDITS.md](CoffeeCorner/Assets/_Project/Docs/ASSET_CREDITS.md).
