# Coffee Corner — Langkah Manual di Unity Editor

Panduan untuk hal-hal yang harus diklik langsung di Unity (tidak bisa dari kode).
Kerjakan berurutan. Unity: **6000.6.11f1**, URP 17.6.

> **Catatan Input:** project memakai **New Input System** (Active Input Handling = Input System Package).
> Semua script sudah ditulis untuk New Input System, jadi **tidak perlu** mengubah Project Settings.

---

## 1. TextMeshPro Essentials

Sudah ter-import (`Assets/TextMesh Pro/`). Kalau muncul jendela *TMP Importer*, klik **Import TMP Essentials**.
Warning kuning `LiberationSans.ttf.meta ... below the supported minimum` berasal dari file bawaan paket TMP dan aman diabaikan.

## 2. Generate scene

1. Menu **Tools → Coffee Corner → Build Day Scene** → tunggu, scene `Scene_Day` terbuka otomatis.
2. Menu **Tools → Coffee Corner → Build Night Scene**.
3. Hasilnya:
   - `Assets/_Project/Scenes/Scene_Day.unity`, `Scene_Night.unity` (otomatis masuk Build Settings)
   - Material di `Materials/`, prefab di `Prefabs/`, Volume Profile & Lighting Settings di `Settings/`
4. Tekan **Play** → coba jalan, E di pintu / saklar / papan menu, tombol 1–4, 0, P, Tab.

> ⚠️ **Build ulang = scene ditimpa** (ada dialog konfirmasi). Material, prefab, dan profile **tidak** ditimpa.
> Jadi: **build kedua scene sekali dulu**, baru lakukan perubahan manual. Setelah ada perubahan manual,
> jangan build ulang kecuali memang ingin reset.
> Tips: ganti model lewat **prefab** (`PF_Table`, `PF_BarStool`, `PF_PendantLamp`, `PF_Plant`) — perubahan
> otomatis berlaku di Day & Night, dan tetap aman walau scene di-build ulang.

### Ganti siang ↔ malam saat aplikasi berjalan (tombol L)

Scene lama dipasangi lewat **Tools → Coffee Corner → Pasang Ganti Siang-Malam (Day & Night)** (scene hasil Build
sudah otomatis). Menu ini menambah `--- Lighting --- / DayNightSwitcher`, baris **L** di petunjuk kontrol, dan
mengatur Build Settings (Scene_Day pertama, Scene_Night kedua). Tidak perlu bake ulang.

Cara kerja: tekan **L** → layar fade → scene pasangan dimuat **beserta lightmap-nya** → posisi & arah pandang player,
kamera showcase aktif, dan status post-processing dikembalikan → layar terang lagi.
Alasan memuat scene pasangan (bukan menyalakan/mematikan lampu di scene yang sama): cahaya **Baked** tersimpan di
lightmap, jadi mengubah lampu saat runtime tidak mengubahnya (lihat langkah 7: saklar lampu meja).
Parameter di Inspector (`DayNightSwitcher`): tombol, scene tujuan, lama & warna fade.

### Shader Graph (`Assets/_Project/Shaders/`)

Pasang lewat **Tools → Coffee Corner → Pasang Shader Graph (Neon & Kopi)** (juga otomatis saat Build scene).
Menu ini hanya mengganti shader material, jadi scene tidak berubah dan tidak perlu bake ulang.

| Shader | Material | Efek | Parameter (Inspector material) |
|---|---|---|---|
| `SG_NeonPulse` | `M_EmissiveNeon` (neon "OPEN") | Emission berdenyut: `Emission = Emission Color × lerp(Min Glow, 1, sin(Time × Pulse Speed) → 0..1)` | Base Color, Emission Color (HDR), Pulse Speed, Min Glow |
| `SG_CoffeeSwirl` | `M_CoffeeLatte` (permukaan kopi) | UV diputar (`Rotate`, Time × Spin Speed) lalu dipelintir (`Twirl`, sin(Time × Swirl Speed) × Swirl Strength) sebelum sampling latte art | Latte Texture, Spin Speed, Swirl Strength, Swirl Speed, Smoothness |

Hubungan dengan interaksi: `SG_NeonPulse` memakai `_EmissionColor` yang sama dengan `LampToggle`, jadi **E** pada neon
tetap menyalakan/mematikan neon; denyutnya hanya terlihat saat menyala. Buka graph dengan double-click file `.shadergraph`.

### VFX partikel (`Assets/_Project/VFX/`)

Pasang lewat **Tools → Coffee Corner → Pasang VFX Uap (Cangkir & Mesin Kopi)** (juga otomatis saat Build scene).
Tidak perlu bake ulang (partikel tidak static).

| Efek | Jenis | Letak | Pemicu |
|---|---|---|---|
| `Steam` | ambient / continuous (loop, 7 partikel/detik) | child di prefab `PF_CoffeeCup` → semua cangkir | otomatis saat Play |
| `SteamBurst` | event / burst (45 partikel sekali semprot) | `Props/CoffeeMachine/SteamBurst` (ujung steam wand) | **E** di mesin kopi → "Seduh kopi" (`CoffeeMachineBrew`) |

Keduanya Particle System bawaan + material `M_Steam` (URP Particles/Unlit, transparan) dengan texture asap
prosedural `T_Steam`. Modul: Shape (cone ke atas), Size/Color over Lifetime (membesar & memudar), Rotation, Noise
(bergoyang); burst memakai Limit Velocity agar semburan cepat lalu melambat. Parameter Inspector `CoffeeMachineBrew`:
Burst Count, Cooldown.

## 3. Cek URP Asset & Renderer

Sudah sesuai dari template URP, cukup diverifikasi:
- **Edit → Project Settings → Quality**: level aktif **PC** (memakai `Assets/Settings/PC_RPAsset`).
- `PC_RPAsset` → **Depth Texture ON** (dibutuhkan DoF & SSAO), **Opaque Texture ON**, **HDR ON**.
- Semua kamera: **Post Processing ON** (sudah di-set builder; juga dipaksa ON oleh `ShowcaseCameraSwitcher`).

## 4. SSAO (Ambient Occlusion)

Renderer Feature **Screen Space Ambient Occlusion sudah ada & aktif** di `Assets/Settings/PC_Renderer`.
Pilih `PC_Renderer` → bagian *Renderer Features* → *Screen Space Ambient Occlusion*, sesuaikan:
- Intensity **1** (default template 0.4), Radius **0.3**, Direct Lighting Strength **0.25**.

Tombol **P** saat Play ikut mematikan SSAO untuk perbandingan, dan mengembalikannya saat keluar Play Mode.

## 5. Import model Blender & aset eksternal

Simpan file di `Models/Blender/` (buatan kelompok) dan `Models/External/` (aset luar). Catat di `ASSET_CREDITS.md`.

> ✅ **Aset eksternal sudah terpasang otomatis.** `Models/External/` berisi 7 model CC0 dari Poly Haven
> (meja bundar, kursi kayu, rak pajangan, tanaman pot, mesin kasir, croissant, jam dinding). Builder otomatis
> memakai model ini (skala & posisi disesuaikan, Generate Lightmap UVs dinyalakan, collider kotak ditambahkan).
> Kalau folder model dihapus, builder kembali memakai primitive.
> Yang **masih bisa dibuat kelompok di Blender**: meja bar, kursi bar, papan menu, neon "OPEN"
> (dan mesin kopi, karena tidak ada versi CC0-nya).

> ✅ **Model Blender kelompok** (`Models/Blender/`): bingkai foto pemandangan (`WallFrame_Nature`),
> cangkir kopi + latte art (`CoffeeCup`), dan pot bunga tong kayu (`FlowerPot_Barrel`).
> Sumber: `FP-CoffeeCorner/Blender/Kelompok9_CafeProps.blend`.
> Pasang ke kedua scene lewat **Tools → Coffee Corner → Pasang Model Blender (Day & Night)**
> (juga otomatis saat Build scene). Menu ini mengatur import (Generate Lightmap UVs, remap material ke
> `M_Wood`, `M_Door`, `M_Ceramic`, `M_FramePhoto`, `M_FlowerPalette`, dst.), mengganti isi `Cup_01..03`,
> menaruh bingkai di dinding kiri, dan pot di ambang kedua jendela. Jalankan **sebelum bake lighting**.
> Cangkir & pot dipasang dari **Prefab Variant** `Prefabs/PF_CoffeeCup` dan `Prefabs/PF_FlowerPot`
> (dibuat otomatis dari FBX; export ulang dari Blender tetap ikut). Edit sekali di prefab → semua salinan berubah.

**Checklist di Blender (sebelum export):**
- [ ] Satuan meter (Scene Properties → Units → Metric, Unit Scale 1)
- [ ] **Apply All Transforms** (Ctrl+A → All Transforms)
- [ ] Pivot/origin di **bawah tengah** objek (pintu: di **engsel**)
- [ ] Normal benar: Edit Mode → Mesh → Normals → **Recalculate Outside** (Shift+N)
- [ ] UV unwrap rapi (tidak overlap untuk objek yang di-texture)
- [ ] Export **FBX**: Apply Scalings = **FBX All**, Forward = **-Z Forward**, Up = **Y Up**, centang **Apply Transform**

**Checklist di Unity (Inspector model, tab Model):**
- [ ] Scale Factor **1**, cek ukuran (meja 0.75 m, meja bar 1.05 m, kursi 0.45 m, pintu 1 × 2.1 m)
- [ ] Centang **Bake Axis Conversion** jika model rebah / menghadap salah
- [ ] Saat ditaruh dengan rotasi (0,0,0) objek harus tegak
- [ ] Normals = **Import**
- [ ] **Generate Lightmap UVs = ON** untuk objek static → Apply
- [ ] Tab Materials: extract / remap ke material `M_*` yang sudah ada

**Cara mengganti placeholder:**
1. Objek berulang → buka prefab (`Prefabs/PF_*.prefab`, double-click), drag model sebagai child, hapus primitive lama.
2. Objek tunggal (meja bar, mesin kopi, cangkir, papan menu, neon) → di Hierarchy scene, drag model ke parent yang sama
   (mis. `BarCounter`), sesuaikan posisi, hapus primitive child lama. Lakukan di **kedua** scene.
3. Pastikan tetap ada **collider** (Box Collider atau Mesh Collider) untuk objek yang tidak boleh ditembus.
4. Objek lingkungan tetap **Static** (centang Static di kanan atas Inspector).
5. Papan menu: collider harus ada di bawah `MenuBoard` agar interaksi tetap jalan.
   Neon: bohlam/huruf baru harus memakai `M_EmissiveNeon` lalu masukkan renderer-nya ke `LampToggle → Bulb Renderers`.

## 6. Texture PBR

> ✅ **Sudah dikerjakan:** 5 set texture CC0 (Wood, Brick, Plaster, FloorTile, Door — base color + normal map)
> sudah ada di `Textures/` dan otomatis terpasang saat Build scene / Create Materials.
> Lantai, dinding, plafon, meja bar, dan pintu memakai **UV per meter** dari builder (1 ulangan texture =
> 3 m ubin, 1.5 m bata, 2 m plester, 1 m kayu), jadi pola tidak melar dan menyambung antar segmen dinding.
> Tiling di material tetap bisa dipakai sebagai pengali (mis. tiling 2 = pola 2× lebih kecil).
> Langkah di bawah hanya kalau ingin mengganti/menambah texture.

1. Download dari Poly Haven / ambientCG (resolusi 1K–2K cukup).
2. Rename & taruh di `Assets/_Project/Textures/`:
   `T_Wood_BaseColor`, `T_Wood_Normal`, `T_Brick_BaseColor`, `T_Brick_Normal`, `T_FloorTile_BaseColor`, `T_FloorTile_Normal`, dst.
   (kunci nama: Wood, Brick, Plaster, FloorTile, Metal, Ceramic, Door, Plant)
3. Jalankan **Tools → Coffee Corner → Create Materials** → texture otomatis di-assign ke slot kosong
   (normal map otomatis di-set tipe *Normal Map*). Atau drag manual ke slot Base Map / Normal Map.
4. Periksa ukuran pola dari kamera player, bukan dari jauh. Untuk objek berskala besar ukuran sudah diatur builder;
   untuk objek kecil (kursi, rak) atur **Tiling** di material bila perlu.
5. Jika pakai Metallic/Smoothness map: masukkan ke slot *Metallic Map* (Smoothness Source = Metallic Alpha).

## 7. Bake lighting (lakukan untuk **kedua** scene)

1. Buka scene → **Window → Rendering → Lighting**.
2. Lighting Settings Asset sudah terisi (`LS_Day` / `LS_Night`): Baked GI ON, **Shadowmask**,
   Progressive GPU, 20 texel/unit, max 1024. Jika GPU error → ganti Lightmapper ke **Progressive CPU**.
3. Klik **Generate Lighting**. Catat **waktu bake** (bawah jendela Lighting: *Total Bake Time*) untuk laporan.
   Hasil Night: **11,14 detik**; Day: **5,22 detik** (dengan Area Light jendela: **4,43 detik**).
   Keduanya 1 lightmap 512×512 (Shadowmask), GPU RTX 2050.
   Objek static harus bertanda **Reflection Probe Static** (sudah otomatis dari builder / menu Pasang Model Blender),
   kalau tidak, logam memantulkan warna latar probe (biru) karena probe tidak "melihat" ruangan.
4. Ambil screenshot **sebelum & sesudah** bake dari kamera yang sama.
5. Hal yang diamati:
   - Night: lampu meja (`PendantLamp_Table_*`, Mode **Baked**) **baru terlihat setelah bake**.
   - Saat Play, tekan E di **Saklar Lampu Meja** → bohlam padam, tapi **cahayanya tetap ada** (tersimpan di lightmap).
     Bandingkan dengan **Saklar Lampu Bar** (Realtime) → cahaya langsung hilang. Inilah bahan penjelasan baked vs realtime.
   - Directional Light Mode **Mixed**: bayangan objek static ter-bake ke shadowmask, objek dinamis tetap bayangan realtime.
   - Papan menu (static, emission `BakedEmissive`) ikut menerangi dinding sekitar setelah bake.
   - Reflection Probe ikut ter-bake → logam mesin kopi memantulkan isi ruangan.
   - Day: **sebelum bake** ruangan terang karena ambient Skybox diberikan ke semua permukaan tanpa memperhitungkan
     dinding/plafon. **Sesudah bake** ruangan gelap: GI menghitung cahaya langit hanya masuk lewat 2 jendela (lampu
     Day mati). Solusi: **Area Light (Baked)** `WindowLight_L/R` di tiap jendela (1,6 × 1,3 m, warna #E6F0FF,
     Intensity 20) meniru cahaya langit + **Indirect Intensity** `LS_Day` 1 → 1,5. Area Light hanya bekerja lewat bake.

## 8. Screenshot

Atur Game view ke **1920×1080** (dropdown resolusi di tab Game). Saat Play:
- Tombol **1** Wide, **2** Bar, **3** Cangkir (DoF), **4** Jendela, **0** kembali ke player.
- Ambil tiap kamera untuk **Day** dan **Night**.
- **PP ON/OFF**: di kamera yang sama tekan **P** → screenshot ON & OFF (label status muncul 1.5 detik di kanan atas,
  tunggu hilang dulu, atau Tab untuk sembunyikan petunjuk).
- Interaksi: screenshot sebelum/sesudah buka pintu, lampu nyala/mati, panel menu.

## 9. Eksperimen parameter

Ikuti `EXPERIMENTS.md`. Ubah **satu parameter** pada satu waktu, kondisi pengamatan sama (scene, kamera showcase sama).
Setelah eksperimen, terapkan nilai akhir di **Edit Mode** (komponen scene yang diubah saat Play akan kembali setelah Stop).

## 10. Checklist pengumpulan

- [ ] Kedua scene bisa di-Play tanpa error Console
- [ ] Model Blender kelompok + aset eksternal terpasang, `ASSET_CREDITS.md` terisi
- [ ] Texture PBR + normal map pada ≥3 material, tiling sesuai skala
- [ ] Lighting di-bake (Day & Night), catatan waktu bake + pengamatan baked vs realtime
- [ ] Screenshot: 4 showcase × Day/Night, PP ON/OFF, interaksi
- [ ] `EXPERIMENTS.md` terisi 4 eksperimen + screenshot
- [ ] Video/demo mengikuti urutan di `README.md`
