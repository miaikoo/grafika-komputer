# Demo Tugas Blender: Sudut Bengkel

Scene 3D lengkap untuk Demo Tugas Blender (Selasa, 10 November 2026): Sci-Fi Crate dan Vintage Video Camera ditempatkan di sudut bengkel bersama model lain, lalu dirender dengan Cycles.

![Render final](renders/render_final.png)

## Identitas

- Kelompok: `Tim Unrendered` (Kelompok 9) — Kelas `Grafika Komputer (B)`
- Anggota:
  - `Randi Palguna Artayasa` — `5025231020`
  - `Hikmia Sofia Nur Izzati` — `5025231147`

## Isi folder

```
demo-tugas-blender/
├── Demo_Kelompok9_SceneBengkel.blend   file utama
├── models/      texture tiap model (+ file .blend asal asset)
├── textures/    texture lantai, dinding, dan crate
└── renders/     render_final.png
```

## Isi scene

- **Model kelompok:** `SciFi_Crate` (P9–P10) dan `VintageVideoCamera` (tugas tambahan P10).
- **Model Poly Haven (CC0):** 13 model, yaitu barrel, tool chest, pipe lamp, welding cart, spacecraft instrument, oil can, steel shelves, tyre, cardboard box, plastic chair, wall lamp, power box, dan tool cart.
- **Ruangan:** lantai beton dan dinding seng (texture Poly Haven).
- **Lighting:** three-point lighting, yaitu Key (Area 400 W), Fill (Area 50 W), dan Rim (Spot 300 W), ditambah lampu emission. Rim light memakai light linking supaya hanya menyinari crate dan kamera video, sehingga tidak muncul bayangan ganda.
- **Kamera:** 50 mm, depth of field F-Stop 1.0 dengan fokus ke crate.
- **Render:** Cycles, maksimal 256 sample dengan denoise, AgX Medium High Contrast, 1920×1080.

## Cara membuka

1. Pakai **Blender 5.2 atau lebih baru**.
2. Buka `Demo_Kelompok9_SceneBengkel.blend`. Semua texture memakai path relatif, jadi jangan pisahkan file `.blend` dari folder `models/` dan `textures/`.
3. Tekan **F12** untuk render. Scene diatur ke GPU. Kalau GPU belum diatur di Preferences, Blender otomatis memakai CPU (lebih lambat).
