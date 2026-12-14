# Coffee Corner — Final Project Grafika Komputer (Progress Pekan 13)

Kafe kecil satu ruangan (±8 × 6 × 3 m) yang bisa dijelajahi first-person, dalam dua suasana pencahayaan:
**Scene_Day** (matahari masuk lewat jendela) dan **Scene_Night** (lampu gantung hangat, neon "OPEN", cahaya bulan).
Unity 6000.6.11f1 · URP 17.6 · New Input System · TextMeshPro.

## Cara build scene

1. Buka project di Unity, tunggu compile.
2. **Tools → Coffee Corner → Build Day Scene**, lalu **Build Night Scene**.
3. Buka `Scenes/Scene_Day.unity` atau `Scene_Night.unity` → **Play**.

Langkah manual (import model, texture, bake, screenshot): `Docs/MANUAL_STEPS.md`.

## Kontrol

| Tombol | Aksi |
|--------|------|
| WASD / panah | Jalan |
| Mouse | Lihat |
| Shift | Lari |
| E | Interaksi (pintu, saklar lampu, papan menu, neon) |
| 1 – 4 | Kamera showcase (Wide, Bar, Cangkir DoF, Jendela) |
| 0 | Kembali ke kamera player |
| P | Post-processing ON/OFF |
| L | Ganti suasana siang ↔ malam |
| Tab | Sembunyikan/tampilkan petunjuk |
| Esc / klik kiri | Lepas / kunci cursor |

## Struktur

```
_Project/
  Scenes/      Scene_Day, Scene_Night
  Scripts/     Player/ Interaction/ UI/ Utility/ Editor/   (namespace CoffeeCorner)
  Materials/   12 material URP/Lit (M_Wood, M_Brick, M_Metal, M_Ceramic, M_Emissive*, ...)
  Prefabs/     PF_Table, PF_BarStool, PF_PendantLamp, PF_Plant, PF_CoffeeCup & PF_FlowerPot (Prefab Variant model Blender)
  Settings/    VP_Day, VP_Night, VP_CupDoF (Volume Profile), LS_Day, LS_Night (Lighting Settings)
  Models/      Blender/ (buatan kelompok), External/ (7 model CC0 Poly Haven, otomatis dipakai builder)
  Textures/    texture PBR CC0 (Wood, Brick, Plaster, FloorTile, Door — base color + normal)
  Docs/        MANUAL_STEPS, EXPERIMENTS, ASSET_CREDITS
```

## Pemenuhan requirement

**1. Aset & scene** — tema kafe; layout pintu → tengah → meja bar → meja jendela; Hierarchy dikelompokkan
(`--- Environment ---`, `--- Lighting ---`, `--- Interactables ---`, `--- Player ---`, `--- Cameras ---`, `--- UI ---`, `--- Volume ---`);
prefab untuk objek berulang; checklist import di `MANUAL_STEPS.md` §5; kredit di `ASSET_CREDITS.md`.

**2. Material** — semua URP/Lit; karakter berbeda: kayu (kasar), bata (sangat kasar), logam (metallic 1, smooth 0.75),
keramik (halus), kaca (transparan); emission pada bohlam, neon, dan papan menu, masing-masing didampingi Point Light
(papan menu memakai `BakedEmissive`). Texture PBR otomatis di-assign dari `Textures/` (`T_<Nama>_BaseColor/_Normal`).

**3. Lighting** — Directional (Mixed, soft shadow) + environment (skybox / ambient warna) + Point (lampu gantung, neon) + Spot (mesin kopi);
Day & Night sebagai scene terpisah yang bisa diganti saat runtime dengan tombol **L** (`DayNightSwitcher` memuat scene pasangan + lightmap-nya, posisi player dibawa); lampu bar **Realtime** (bisa di-toggle), lampu meja Night **Baked** (eksperimen bake),
Lighting Mode Shadowmask. Pengamatan baked vs realtime: `MANUAL_STEPS.md` §7.

**4. Post-processing & kamera** — Global Volume (Tonemapping ACES, Color Adjustments, Bloom, Vignette), SSAO renderer feature,
Depth of Field lewat Local Volume khusus kamera cangkir; 4 kamera showcase; tombol **P** untuk ON/OFF dari sudut yang sama.

**5. Interaksi** — first-person CharacterController (tidak tembus dinding/meja); interaksi: lampu bar, lampu meja, pintu, papan menu, neon;
prompt "[E] …" + crosshair + perubahan objek (cahaya, emission, rotasi pintu, panel info); petunjuk kontrol di layar.

**6. Eksperimen Inspector** — semua parameter penting `[SerializeField]` + Tooltip; template 4 eksperimen + cadangan di `EXPERIMENTS.md`.

## Optimasi performa

Setelah membuka project, jalankan **Tools → Coffee Corner → Apply Performance Optimizations** (atau `Ctrl+Alt+Shift+O`) di Unity Editor:

- FBX tanaman eksternal memakai dua level mesh LOD pada batas layar 25% dan 12.5%.
- Tekstur tanaman dibatasi 512 px di Android. Di desktop batasnya 1K, sama dengan ukuran file aslinya.
- Material opaque mengaktifkan GPU instancing. Tanaman berulang tidak memakai static batching agar dapat di-instancing.
- Bayangan realtime dibatasi ke Directional Light. Bayangan lampu lokal realtime dinonaktifkan, sementara bayangan baked dipertahankan. Jarak bayangan PC menjadi 20 m (2 cascade), dan Mobile 15 m (1 cascade).

Optimasi scene dapat diterapkan tanpa membangun ulang scene. Jika model tanaman diimpor ulang, bake ulang pencahayaan agar lightmap sesuai dengan model terbaru.

### Target

- Perangkat: laptop Lenovo (82Y9), AMD Ryzen 7 7840HS, NVIDIA GeForce RTX 4050 Laptop 6 GB, RAM 16 GB, Windows 11
- Resolusi: ±979 × 551 (Game view Editor, rasio 16:9 Aspect), sama untuk kondisi sebelum dan sesudah
- Target frame rate: **60 FPS** (frame time ≤ 16,7 ms)

### Perubahan yang dilakukan

| # | Tindakan | Sebelum | Sesudah |
| --- | --- | --- | --- |
| 1 | LOD tanaman (`PF_Plant`) | 1 mesh penuh di semua jarak | LOD0 → LOD1 (50% segitiga) di 25% layar → LOD2 (25%) di 12,5%, cull di 3% |
| 2 | Batas ukuran tekstur tanaman | 2048 di semua platform | Android 512; desktop 1024 (tidak berdampak karena file aslinya 1024 px) |
| 3 | GPU instancing material opaque | Nonaktif | Aktif di 17 material `M_*` |
| 4 | Bayangan realtime lampu lokal | Aktif | Nonaktif, hanya Directional Light (bayangan baked tetap ada) |
| 5 | Jarak & cascade bayangan | 50 m, 4 cascade | 20 m, 2 cascade (Mobile 15 m, 1 cascade) |

### Hasil pengukuran

Kedua kondisi diukur di perangkat, scene, dan posisi kamera showcase yang sama.
Kondisi "sebelum" = commit `4eaa43b`; kondisi "sesudah" = commit `0c26ba3`.
Angka diambil dari satu kali pembacaan jendela **Statistics** (Game view), dengan **Profiler** sebagai bukti pendukung.

| Posisi kamera | Metrik | Sebelum | Sesudah | Selisih |
| --- | --- | --- | --- | --- |
| Kamera 1 (Wide) | FPS | 208,7 | 244,1 | +35,4 (+17,0%) |
| | Frame time total (ms) | 4,8 | 4,1 | −0,7 (−14,6%) |
| | Frame time GPU (ms) | 1,6 | 1,2 | −0,4 (−25,0%) |
| | Draw calls | 739 | 462 | −277 (−37,5%) |
| | SetPass calls | 95 | 110 | +15 (+15,8%) |
| | Tris | 2,6 jt | 1,4 jt | −1,2 jt (−46%) |
| | Verts | 2,3 jt | 1,2 jt | −1,1 jt (−48%) |
| Kamera 2 (Bar) | FPS | 192,2 | 253,9 | +61,7 (+32,1%) |
| | Frame time total (ms) | 5,2 | 3,9 | −1,3 (−25,0%) |
| | Frame time GPU (ms) | 1,3 | 1,0 | −0,3 (−23,1%) |
| | Draw calls | 430 | 246 | −184 (−42,8%) |
| | SetPass calls | 71 | 59 | −12 (−16,9%) |
| | Tris | 512,5 rb | 307,3 rb | −205,2 rb (−40,0%) |
| | Verts | 454,9 rb | 275,3 rb | −179,6 rb (−39,5%) |

Scene: Night, post-processing ON. Memori tekstur kamera 1 (Statistics → "Total Texture Memory"): 73,8 MB → 75,6 MB.

**Kesimpulan:** target 60 FPS tercapai sebelum dan sesudah optimasi. Draw calls dan jumlah segitiga turun sekitar 37–46% di kedua kamera.

**Yang tidak membaik:** SetPass calls di kamera 1 naik 95 → 110, seiring draw call yang tidak lewat SRP Batcher naik 18 → 41. Memori tekstur desktop tidak turun karena tekstur tanaman memang sudah 1024 px.

**Catatan pengukuran:** pada kondisi "sebelum", satu varian shader bayangan (URP Lit, ShadowCaster, alpha test) gagal dikompilasi karena memori laptop penuh. Bayangan objek alpha test seperti daun bisa tidak tergambar benar di kondisi itu.

**Dampak visual:** dari kamera Wide, tampilan keseluruhan hampir tidak berubah: pencahayaan, material, dan komposisi tetap sama. Perbedaan yang terlihat ada di tanaman sudut ruangan: beberapa daun dan bagian bawah potnya sedikit lebih gelap setelah memakai LOD.

| Sebelum | Sesudah |
| --- | --- |
| ![Scene malam kamera Wide sebelum optimasi](Docs/Screenshots/scene_night_cam1_before.png) | ![Scene malam kamera Wide sesudah optimasi](Docs/Screenshots/scene_night_cam1.png) |

**Bukti pengukuran** (`Docs/Screenshots/`)

| | Sebelum | Sesudah |
| --- | --- | --- |
| Statistics kamera 1 | ![Statistics kamera 1 sebelum optimasi](Docs/Screenshots/stats_before.png) | ![Statistics kamera 1 sesudah optimasi](Docs/Screenshots/stats_after.png) |
| Statistics kamera 2 | ![Statistics kamera 2 sebelum optimasi](Docs/Screenshots/stats_before_cam2.png) | ![Statistics kamera 2 sesudah optimasi](Docs/Screenshots/stats_after_cam2.png) |
| Profiler (CPU Usage) | ![Profiler sebelum optimasi](Docs/Screenshots/profiler_before.png) | ![Profiler sesudah optimasi](Docs/Screenshots/profiler_after.png) |

**Cara mengukur kondisi "sebelum" tanpa merusak project:**

```bash
git worktree add CoffeeCorner_before 4eaa43b
```

Jalankan dari root repository. Buka folder `CoffeeCorner_before/FP-CoffeeCorner/CoffeeCorner` di Unity Hub, ukur, lalu hapus dengan `git worktree remove --force CoffeeCorner_before`.

## Urutan demo (±4–5 menit)

1. **Project (20 dtk)** — folder `_Project`, model Blender kelompok (`Models/Blender`) vs aset eksternal CC0 (`Models/External`), prefab, Shader Graph di `Shaders/`.
2. **Eksplorasi (40 dtk)** — Play **Scene_Day**, jalan dari pintu, tunjukkan player tidak tembus dinding/meja; tunjukkan crosshair, prompt `[E]`, dan petunjuk kontrol (Tab).
3. **Interaksi (50 dtk)** — E di pintu (buka/tutup), saklar lampu bar, papan menu (panel info), mesin kopi → **VFX burst** semburan uap.
4. **Material & VFX ambient (20 dtk)** — dekati cangkir: uap kopi terus mengepul (**VFX ambient**), latte berputar (**SG_CoffeeSwirl**); tunjukkan kayu, logam, kaca, bata.
5. **Kamera & post-processing (30 dtk)** — tombol 1–4 kamera showcase (3 = cangkir + Depth of Field), tombol P untuk PP ON/OFF, lalu 0 kembali.
6. **Ganti lighting (40 dtk)** — tekan **L** → malam (posisi tetap). Tunjukkan neon "OPEN" berdenyut (**SG_NeonPulse**) + bloom, E di neon untuk ON/OFF.
7. **Baked vs realtime (30 dtk)** — matikan lampu bar (Realtime → padam) vs lampu meja (Baked → cahaya di lightmap tetap). Jelaskan: lightmap tidak ikut berubah saat lampu realtime diubah, makanya siang/malam memakai lightmap masing-masing.
8. **Optimasi (40 dtk)** — tampilkan Stats/Profiler di posisi kamera yang sama, lalu tabel sebelum–sesudah di atas; tunjukkan LOD tanaman berganti saat menjauh (Scene view).
9. **Penutup (10 dtk)** — nama & NRP anggota, link GitHub/build.
