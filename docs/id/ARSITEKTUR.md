# Panduan Arsitektur & Performa (Bahasa Indonesia)

> **Tarung Derajat: Legenda Jagoan Nusantara (2D)**  
> *Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios*

---

## 1. Arsitektur Solusi Berlapis

Solusi ini dipisahkan secara bersih menjadi empat proyek `.NET 10` agar simulasi pertarungan bersifat deterministik, mudah diuji, dan terpisah dari lapisan tampilan desktop:

```
TarungDerajat.slnx
├── src/TarungDerajat.Core/      # Simulasi combat 2.5D, AI adaptif, 12 chapter, katalog RPG, object pool
├── src/TarungDerajat.Engine/    # Renderer Blitz.Net 1.0, Lighting 2D, Post-FX, Cutscene, Audio OpenAL
├── src/TarungDerajat.App/       # Host desktop Avalonia 11.3 (<BlitzView>) + UI Double-Bezel Obsidian & Emas
└── src/TarungDerajat.Tests/     # Pengujian otomatis xUnit (combat, pool, save/load, headless Blitz.Net)
```

### Pembagian Tanggung Jawab
- **`TarungDerajat.Core`** bebas dari ketergantungan UI maupun grafis. Setiap langkah simulasi berjalan deterministik pada `60 Hz` (`CombatEngine.Step`), memungkinkan unit test cepat dan siap untuk ekstensi rollback netcode.
- **`TarungDerajat.Engine`** menghubungkan `CombatEngine` ke **Blitz.Net 1.0**:
  - `AssetRegistry`: Memuat seluruh 2D art buatan Rodin MCP dan keyframe animasi hasil `sprite-gen` satu kali saat startup, dengan downscale bilinear ke `960×540` premultiplied RGBA agar proses *blitting* super cepat.
  - `StageAndCombatRenderer`: Mengurutkan kedalaman petarung (sumbu `Z` 2.5D) memakai *insertion sort* tanpa alokasi memori, merender bayangan tanah dinamis, animasi napas 6-frame `sprite-gen breathe`, *attack smear*, pencahayaan `PointLight2D` (`Downscale = 4`), serta efek `BloomEffect` dan `VignetteEffect`.
  - `CutsceneDirector`: Menjalankan **Animasi Cerita Pembuka** 4 babak (*Geger Jagat*) dan intro setiap chapter dengan kamera Ken Burns, kilatan petir, bara Merapi, dan teks narator bergaya *typewriter*.
  - `SideScrollingCredits`: Menampilkan parade animasi 4 jagoan Nusantara berjalan di jalan malam disertai plakat kredit bergulir horizontal menampilkan **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**.
  - `NusantaraAudioEngine`: Memanfaatkan `Blitz.Net.Audio` + `Blitz.Net.Audio.OpenAL` untuk mensintesis musik Nusantara berbasis tangga nada Slendro/Pelog, tabuhan kendang, dan bass synthwave/hip-hop dengan transisi *crossfade* dinamis saat Fase 2 Bos.
- **`TarungDerajat.App`** menyematkan `<blitz:BlitzView>` penuh layar di dalam Avalonia UI `11.3` dengan sistem desain **Nusantara Obsidian & Wayang Gold** (bingkai *Double-Bezel*, navigasi *Fluid Island*, tombol *pill* bertingkat, HUD tempur real-time, Peta 12 Chapter, Warung Hub, Skill Tree 5 Cabang, Ensiklopedia Jagoan, Pilihan Moral, dan pengalih bahasa instan `ID / EN`).

---

## 2. Optimasi Performa & Efisiensi Memori

| Aspek | Teknik Optimasi | Manfaat |
|---|---|---|
| **VFX & Popup Hot-Path** | `StructPool<T>` berkapasitas tetap (`VfxSpark`, `DamagePopup`, `AfterimageGhost`, `EnergyProjectile`) | Nol alokasi heap & nol jeda GC saat combo ramai |
| **Depth Sorting 2.5D** | Array indeks pre-alokasi `int[64]` + *insertion sort* inline | Bebas alokasi LINQ/delegate per frame |
| **Pipeline Tekstur** | Cache `Texture2D` premultiplied RGBA (`960×540` stage, `210×210` sprite) selaras format Avalonia | Salinan memori langsung ke `BlitzView`, stabil 60 FPS |
| **Pencahayaan 2D** | `LightingSystem.Downscale = 4` (peta cahaya seperempat resolusi) | Lentera jalan & aura jagoan tetap hidup tanpa membebani CPU |
| **Sinkronisasi HUD** | Pembaruan HUD Avalonia di-throttle `20 Hz` pada `BlitzView.Ticked` | Menghindari *layout pass* berlebihan namun meter tetap responsif |
| **Save / Load** | `System.Text.Json` Source Generator (`TarungJsonContext`) | Ramah Native AOT, tanpa overhead refleksi |
| **Audio DSP** | Pre-render seluruh 14 SFX tempur & 5 lagu adaptif saat inisialisasi | Bebas *stutter* audio ketika banyak pukulan terjadi bersamaan |

---

## 3. Cara Menjalankan & Membangun

```bash
# Restore dan build seluruh solusi
dotnet build TarungDerajat.slnx

# Jalankan aplikasi desktop (.NET 10 + Avalonia + Blitz.Net)
dotnet run --project src/TarungDerajat.App/TarungDerajat.App.csproj

# Jalankan seluruh automated test
dotnet test TarungDerajat.slnx

# Generate ulang screenshot gameplay & UI resmi
dotnet run --project src/TarungDerajat.App/TarungDerajat.App.csproj -- --screenshots docs/screenshots
dotnet run --project src/TarungDerajat.App/TarungDerajat.App.csproj -- --ui-screenshots docs/screenshots
```
