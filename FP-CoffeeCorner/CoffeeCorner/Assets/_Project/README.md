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
- Tekstur tanaman dikompresi; desktop dibatasi 1K dan Android 512 px.
- Material opaque mengaktifkan GPU instancing. Tanaman berulang tidak memakai static batching agar dapat di-instancing.
- Bayangan realtime dibatasi ke Directional Light. Bayangan lampu lokal realtime dinonaktifkan, sementara bayangan baked dipertahankan. Jarak bayangan PC menjadi 20 m (2 cascade), dan Mobile 15 m (1 cascade).

Optimasi scene dapat diterapkan tanpa membangun ulang scene. Jika model tanaman diimpor ulang, bake ulang pencahayaan agar lightmap sesuai dengan model terbaru.

## Urutan demo

1. Tunjukkan folder project, Hierarchy, prefab, model Blender kelompok vs aset eksternal.
2. Play **Scene_Day** → jalan dari pintu, tunjukkan tidak tembus dinding.
3. E di pintu (buka/tutup), E di saklar bar (lampu nyala), E di papan menu (info).
4. Tombol 1–4 kamera showcase; tombol P post-processing ON/OFF.
5. Play **Scene_Night** → neon + bloom + lampu lokal; matikan lampu bar (realtime → padam) vs lampu meja (baked → cahaya tetap) → jelaskan.
6. Demo 4 eksperimen parameter.
