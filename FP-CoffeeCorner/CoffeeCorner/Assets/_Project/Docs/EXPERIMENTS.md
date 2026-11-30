# Coffee Corner — Eksperimen Parameter (Inspector)

Aturan:
- Ubah **satu parameter** pada satu waktu, bandingkan minimal **dua nilai**.
- Kondisi pengamatan **sama**: scene, kamera showcase (tombol 1–4) atau posisi player, dan status lampu yang sama.
- Ambil screenshot tiap nilai dari sudut yang sama.

> ⚠️ **Perhatian Play Mode**
> - Perubahan **komponen di scene** (PlayerController, Light, dll.) saat Play Mode akan **kembali** setelah Stop →
>   catat nilainya, lalu terapkan lagi di **Edit Mode**.
> - Perubahan pada **aset** (material `M_*`, Volume Profile `VP_*`) **tetap tersimpan** walau di Play Mode →
>   kembalikan ke nilai akhir setelah eksperimen.

## Ringkasan saran eksperimen

| # | Kategori | Parameter | Nilai A | Nilai B | Hal yang diamati |
|---|----------|-----------|---------|---------|------------------|
| 1 | Script | `PlayerController.moveSpeed` (Player) | 3 | 6 | kenyamanan jalan di ruangan kecil |
| 2 | Material | `M_Metal` Smoothness | 0.2 | 0.8 | ketajaman pantulan mesin kopi |
| 3 | Lighting | `PendantLamp_*` → PointLight Intensity / Range | 1.5 / 3.5 | 2.5 / 10 | keterbacaan ruangan di malam hari |
| 4 | Post-processing | Bloom Intensity (`VP_Night`) | 0.3 | 2 | glow neon vs keterbacaan teks "OPEN" |
| 5 (cadangan) | Script | `Interactor.interactDistance` | 1.5 | 4 | kemudahan memicu interaksi |
| 6 (cadangan) | Lighting | `SpotLight_Bar` Spot Angle | 30 | 70 | luas area sorot |
| 7 (cadangan) | Post-processing | Color Adjustments Post Exposure | -0.5 | 0.5 | detail area gelap/terang |

Kamera yang disarankan: Eksp. 2 → tombol **2** (Bar), Eksp. 3 → tombol **1** (Wide) di Scene_Night,
Eksp. 4 → tombol **4** (Window) di Scene_Night, Eksp. 6 → tombol **2**, Eksp. 7 → tombol **1**.

---

## Eksperimen 1 — Script: `PlayerController.moveSpeed`
- Objek/Komponen   : Player → PlayerController → Move Speed
- Kondisi pengamatan: Scene_Day, jalan dari pintu ke meja bar (lurus), tanpa Shift
- Nilai A          : 3            Screenshot / waktu tempuh:
- Nilai B          : 6            Screenshot / waktu tempuh:
- Efek yang terlihat:
- Nilai akhir & alasan:

## Eksperimen 2 — Material: `M_Metal` Smoothness
- Objek/Komponen   : Assets/_Project/Materials/M_Metal → Smoothness (dipakai mesin kopi, kaki kursi)
- Kondisi pengamatan: Scene_Night, kamera 2 (ShowcaseCam_Bar), lampu bar menyala
- Nilai A          : 0.2          Screenshot:
- Nilai B          : 0.8          Screenshot:
- Efek yang terlihat:
- Nilai akhir & alasan:

## Eksperimen 3 — Lighting: Intensity & Range lampu gantung
- Objek/Komponen   : PendantLamp_Bar_01..03 & PendantLamp_Table_01..02 → PointLight → Intensity, Range
- Kondisi pengamatan: Scene_Night, kamera 1 (ShowcaseCam_Wide)
- Nilai A          : Intensity 1.5 (meja 1.0), Range 3.5 (meja 3)     Screenshot:
- Nilai B          : Intensity 2.5, Range 10                          Screenshot:
- Efek yang terlihat: A: cahaya hanya mengenai meja bar, lantai & sudut ruangan gelap.
                      B: seluruh ruangan terbaca, meja pelanggan ikut terang. (lengkapi dari pengamatan)
- Nilai akhir & alasan: B (2.5 / 10). Ruangan 8 × 6 m, jadi Range 10 membuat cahaya merata.
- Catatan ikut diubah: Ambient Color #0E1220 → #3A3236, SpotLight_Bar 3 → 5, Directional (bulan) 0.2 → 0.4,
  Reflection Intensity 0.5 → 1, lalu bake (Night: 11,14 detik).

## Eksperimen 4 — Post-processing: Bloom Intensity
- Objek/Komponen   : Assets/_Project/Settings/VP_Night → Bloom → Intensity
- Kondisi pengamatan: Scene_Night, kamera 4 (ShowcaseCam_Window), neon menyala
- Nilai A          : 0.3          Screenshot:
- Nilai B          : 2            Screenshot:
- Efek yang terlihat:
- Nilai akhir & alasan:

## Eksperimen 5 (cadangan) — Script: `Interactor.interactDistance`
- Objek/Komponen   : Player → Interactor → Interact Distance
- Kondisi pengamatan: Scene_Day, berdiri di depan meja bar menghadap papan menu
- Nilai A          : 1.5          Screenshot:
- Nilai B          : 4            Screenshot:
- Efek yang terlihat:
- Nilai akhir & alasan:

## Eksperimen 6 (cadangan) — Lighting: `SpotLight_Bar` Spot Angle
- Objek/Komponen   : Lamps/SpotLight_Bar → Spot Angle (Outer)
- Kondisi pengamatan: Scene_Night, kamera 2 (ShowcaseCam_Bar)
- Nilai A          : 30           Screenshot:
- Nilai B          : 70           Screenshot:
- Efek yang terlihat:
- Nilai akhir & alasan:

## Eksperimen 7 (cadangan) — Post-processing: Post Exposure
- Objek/Komponen   : VP_Day atau VP_Night → Color Adjustments → Post Exposure
- Kondisi pengamatan: kamera 1 (ShowcaseCam_Wide)
- Nilai A          : -0.5         Screenshot:
- Nilai B          : 0.5          Screenshot:
- Efek yang terlihat:
- Nilai akhir & alasan:

---

## Nilai default (untuk mengembalikan)

| Parameter | Default |
|-----------|---------|
| moveSpeed / sprintMultiplier / mouseSensitivity | 3.5 / 1.6 / 2 |
| jumpHeight | 0 (lompat mati) |
| interactDistance | 2.5 |
| M_Metal Metallic / Smoothness | 1 / 0.75 |
| PendantLamp_Bar & _Table Intensity / Range | 2.5 / 10 (awal: 1.5 / 3.5 bar, 1.0 / 3 meja) |
| SpotLight_Bar Intensity / Angle / Inner | 5 / 50 / 30 (awal intensity 3) |
| Night: Directional (bulan) / Ambient Color / Reflection Intensity | 0.4 / #3A3236 / 1 (awal 0.2 / #0E1220 / 0.5) |
| VP_Night Bloom Threshold / Intensity / Scatter | 0.9 / 0.7 / 0.7 |
| VP_Day Bloom Threshold / Intensity / Scatter | 1.1 / 0.4 / 0.6 |
| VP_Night Post Exposure / Contrast / Saturation | 0.3 / 15 / -5 |
| VP_Day Post Exposure / Contrast / Saturation | 0 / 5 / 10 |
