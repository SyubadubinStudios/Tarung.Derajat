# Progress.md — Tarung Derajat: Legenda Jagoan Nusantara

> Tracker progres pengembangan lengkap / Complete development progress tracker.  
> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**

## Ringkasan Status Akhir / Final Status Summary

| Komponen / Component | Status | Bukti Verifikasi / Verification |
|---|---|---|
| Arsitektur Solusi & `PLAN.md` | ✅ Done | `TarungDerajat.slnx` di `C:\experiment\syubadubin\Tarung.Derajat` (.NET 10, 4 proyek: `Core`, `Engine`, `App`, `Tests`) |
| Aset 2D (Rodin MCP — GPT Image Flare) | ✅ Done | 3 Opening Cutscenes, 7 Stage Backdrops (multi-zona), 19 Raw Sprite Sheets (`1536×1024`), 4 Social Media Marketing Posters |
| Keyframe Animasi (`sprite-gen`) | ✅ Done | Semua 7 petarung: 6-frame `breathe` idle loop + 4-frame anatomis `walk_loop` + `combat` (`heavy/jump/block/hurt`) + `shadow` + `background-tile` seamless quilting |
| `TarungDerajat.Core` (Combat, AI, 12 Chapter Panjang) | ✅ Done | 12 Chapter panjang ala *Double Dragon* (`6600–7800px`, 3 Zona, 6–8 Wave, Mini-Bos + Bos Wilayah), 4 Hero + 6 Rahasia, 9 Mode, 12 Makanan, 5-Branch Skill Tree, 5 Side Quest, 4 Ending |
| `TarungDerajat.Engine` (Blitz.Net + VFX + Audio) | ✅ Done | 60 FPS 2.5D depth renderer, transisi lintas-zona halus + paralaks lampu jalan, Lighting 2D, Bloom/Vignette, Opening & Chapter Cutscenes, OpenAL Adaptive Audio, Side-Scrolling Credits |
| `TarungDerajat.App` (Avalonia UI/UX + Credits) | ✅ Done | Double-Bezel Obsidian & Wayang Gold UI, Fluid Island Nav, HUD + Stage Progress Track (`ZONA 1/3 • WAVE 1/6`), Map, Roster, Warung Hub, Skill Tree, Encyclopedia, Bilingual `ID ⇄ EN` |
| Konten Marketing Sosial Media | ✅ Done | `marketing/SOCIAL_MEDIA_KIT.md` + 4 Poster (16:9, 1:1, 9:16, Squad Spotlight) + 11 In-Game Screenshots dengan keterangan ID & EN |
| Release Installers Lintas Platform | ✅ Done | `release/`: Windows `.msi` (WiX v5) & `.zip`, Linux `.deb` & `.tar.gz` (`install.sh`), macOS `arm64` & `x64` `.app` bundles + `SHA256SUMS.txt` |
| Testing & Dokumentasi Bilingual | ✅ Done | `dotnet build`: 0 errors, 0 warnings • `dotnet test`: 7/7 passed • `README.md`, `docs/en/*`, `docs/id/*`, `marketing/*`, `release/README.md` |

---

## Log Pengembangan / Development Log

### 2026-12-14 (Iterasi 3 — Normalisasi Proporsi Sprite & Tombol Exit Game)
- ✅ **Normalisasi Proporsi Keseluruhan 7 Karakter (`sprite-gen`):** Menyelaraskan skala seluruh pose (`idle_loop`, `walk_loop`, `attack`, `heavy`, `block`, `hurt`, `jump`, `special`) pada `jali`, `sekar`, `ujang`, `kromo`, `preman`, `siluman`, dan `mahajago` agar tidak mengecil saat idle atau membesar saat berjalan/menyerang; diperkuat dengan unit test otomatis rasio tinggi `idle` vs `walk`.
- ✅ **Tombol Exit Game (Bilingual ID/EN):** Menambahkan tombol `KELUAR` / `EXIT GAME` (dengan auto-save profil) pada Top Floating Island Nav Bar, Title Screen, dan Pause Menu (`MainWindow.axaml` & `MainWindow.axaml.cs`).
- ✅ **Rebuild Lengkap & Refresh Release Installers:** Build bersih (`0 warning, 0 error`), **7/7 test lulus**, 11 screenshot terbaru diperbarui, serta seluruh 6 installer rilis (Windows `.msi`/`.zip`, Linux `.deb`/`.tar.gz`, macOS `arm64`/`x64`) & `SHA256SUMS.txt` dibangun ulang di `release/`.

### 2026-12-14 (Iterasi 2 — Animasi Halus `sprite-gen`, Stage Panjang Multi-Zona, Marketing Kit & Cross-Platform Installers)
- ✅ **Animasi Jalan & Tempur Multi-Frame via `sprite-gen`:** Menghasilkan lembar 4-frame *walk cycle* anatomis (`walk_00..03`) untuk seluruh 4 jagoan utama + Preman + Siluman Gaib + Bos Sang Mahajago, serta lembar aksi/reaksi (`heavy`, `jump`, `block`, `hurt`), dipotong presisi dengan `sprite-gen slice-sheet` (alpha haze `0.00%`, sejajar garis kaki) dengan sinkronisasi *velocity-coupled walk clock* & debu langkah kaki.
- ✅ **Chapter Panjang Multi-Zona ala Double Dragon:** Memperpanjang seluruh 12 chapter menjadi `6600px–7800px` lintas **3 zona latar mulus** (*seamless quilted* memakai `sprite-gen background-tile` + latar baru *Pasar Tanah Abang Terminal*, *Pelabuhan Sunda Kelapa*, dan *Pantai Parangtritis*), **6–8 gelombang musuh**, pertarungan **Mini-Bos** tengah stage (*Bang Boneng, Asep Knalpot, Mas Bagus*, dll.), indikator progres stage di HUD (`ZONA 1/3 | WAVE 1/6`), serta 10+ prop jalanan & makanan Warung.
- ✅ **Social Media Marketing Kit:** Membuat 4 karya visual promosi beresolusi tinggi via Rodin MCP (`16:9` YouTube/X Banner, `1:1` Instagram/Facebook Poster, `9:16` TikTok/Reels Story Poster, `16:9` Character Spotlight) beserta `marketing/SOCIAL_MEDIA_KIT.md` lengkap dengan 11 in-game screenshot dan keterangan bilingual.
- ✅ **Migrasi Repo & Release Installers:** Memindahkan solusi lengkap ke `C:\experiment\syubadubin\Tarung.Derajat` dan membangun installer self-contained `.NET 10` untuk Windows (`Setup.msi` + `portable.zip`), Linux (`.deb` + `.tar.gz`), serta macOS (`arm64` & `x64` `.app` bundles) di folder `release/`.
- ✅ **Verifikasi Penuh:** `dotnet build` bersih (0 warning, 0 error) dan `dotnet test` **7/7 lulus**.

### 2026-12-14 (Iterasi 1 — Fondasi, Engine Blitz.Net, UI Avalonia & Dokumentasi Awal)
- ✅ Scaffolding 4 proyek `.NET 10`, implementasi lengkap `TarungDerajat.Core`, `TarungDerajat.Engine`, `TarungDerajat.App`, aset awal Rodin MCP + `sprite-gen breathe`/`shadow`, HUD Double-Bezel, Opening Story 4 babak, Side-Scrolling Credits (*Ariana Mischa Fadhila — Syubadubin Studios*), serta dokumentasi bilingual.
