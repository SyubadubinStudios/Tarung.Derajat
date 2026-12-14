# PLAN.md — Tarung Derajat: Legenda Jagoan Nusantara (2D)

> **Satu Nusantara, Seribu Jagoan, Sejuta Jurus!**  
> *Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios*  
> *Created by Ariana Mischa Fadhila of Syubadubin Studios*

---

## 1. Visi Proyek & Standar Teknis / Project Vision & Technical Standards

**Tarung Derajat: Legenda Jagoan Nusantara** adalah game **2D HD Pixel-Art Side-Scrolling Beat 'Em Up / Action-Adventure / Fighting RPG** dengan arena 2.5D yang dibangun di atas **.NET 10 + Avalonia UI + Blitz.Net**.

### Pilar Arsitektur / Architecture Pillars
- **Engine & Rendering:** `Blitz.Net 1.0.0` (60 FPS fixed-timestep simulation, 2.5D depth-sorted sprite batching, multi-layer parallax, 2D dynamic lighting, bloom & vignette post-processing) di-host secara native di dalam `Avalonia UI 11.3` melalui `BlitzView` (`Blitz.Net.Avalonia 1.0.0`).
- **Audio Adaptif:** `Blitz.Net.Audio` + `Blitz.Net.Audio.OpenAL` dengan *procedural Nusantara StepSequencer* (skala Slendro/Pelog Gamelan, Kendang, Synthwave & Hip-Hop beat) yang bertransisi dinamis saat Fase 2 Bos, serta `SfxSynth` untuk pukulan, parry, bantingan, dan jurus pamungkas.
- **Performa & Efisiensi Memori:** Zero-allocation hot loop (`Span<T>`, `struct` state/hitbox/particle buffers, object pooling untuk VFX, proyektil, afterimage, dan popup damage), `System.Text.Json` Source Generator untuk save/load yang ramah Native AOT.
- **UI/UX Standar Agensi:** Palet *Nusantara Obsidian & Wayang Gold* (`#0D0B0E`, `#17141A`, `#E8AA3D`, `#D63E3A`, `#2FB588`), arsitektur kartu *Double-Bezel*, layout *Editorial Split*, *button-in-button pill CTAs*, animasi *cubic-bezier*, serta *side-scrolling credits* interaktif.
- **Pipeline Aset AI + Keyframe:** Generasi 2D art via **Rodin MCP (`GenerateImageWithGptImageFlare`)** dan ekstraksi/pembuatan keyframe animasi (*cutout*, *slice-sheet*, *breathe*, *shadow*) menggunakan **`sprite-gen`**.

---

## 2. Inovasi Kreatif Tambahan / Creative Design Expansions

Di luar spesifikasi inti pada `solution-design.md`, proyek ini menambahkan mekanik khas Nusantara berikut:

1. **Jurus Resonansi Nusantara (Tag-Team Synergy Finisher):** Saat 2 jagoan bertarung bersama (Local Co-op 2P atau AI Partner) dengan *Semangat Petarung* ≥ 60%, memicu serangan kombinasi menghasilkan jurus gabungan sinematik (mis. *Angin Ribut Tanah Abang* = Bang Jali + Mbak Sekar; *Guntur Skripsi* = Ujang + Mbah Kromo).
2. **Tarik Napas — Wayang Perfect Parry:** Menangkis (`LB` / `K`) tepat dalam jendela 160ms sebelum serangan musuh memicu efek *Wayang Silhouette Freeze-Frame* (hit-stop dramatis + gelombang emas + tabuhan kendang), memulihkan +25% Semangat Petarung, dan membuka *Counter Window* dengan +40% damage.
3. **Jurus Sabar (Non-Violent Pacify):** Warga yang terpengaruh Geger Jagat (seperti *Emak Rusun Galak* dan *Tukang Ojek Kesurupan*) dapat ditenangkan secara damai menggunakan tombol Hormat/Sabar (`E` / `R3`) untuk bonus Reputasi besar dan diskon Warung Hub.
4. **Modifikator Arena & Cuaca Nusantara:** Hujan deras di Bandung memperpanjang slide dodge & menambah efek kejut drone Ujang; ombak Parangtritis menarik petarung berkala; abu Merapi mempercepat pengisian Semangat; kabut Danau Toba memunculkan indikator sergapan gaib.
5. **Animasi Cerita Pembuka & In-Game Cutscene:** Animasi pembuka penuh 4 babak tentang fenomena *Geger Jagat*, pencurian 12 Pusaka oleh *Lingkar Hitam*, serta pertemuan 4 Jagoan; ditambah cutscene pra-bos, pilihan moral pasca-bos (Maafkan & Rekrut / Serahkan Warga / Biarkan Pergi), 4 Ending, dan *Side-Scrolling Credits*.

---

## 3. Roadmap Pengembangan / Development Roadmap

| Fase / Phase | Ruang Lingkup / Scope | Target Output | Status |
|---|---|---|---|
| **Fase 1: Fondasi & Arsitektur** | Solusi .NET 10 multi-proyek (`Core`, `Engine`, `App`, `Tests`), konfigurasi NuGet Blitz.Net + Avalonia, `PLAN.md`, `Progress.md` | Build clean & modular solution | ✅ Done |
| **Fase 2: Pipeline Aset & Keyframe Animasi** | Generasi 2D Art (Opening Cutscene, Stage Parallax, 4 Hero Portraits & Sprite Sheets, Boss/Enemies) via Rodin MCP + keyframe animation processing via `sprite-gen` | Folder `assets/` siap pakai + animasi keyframe terverifikasi | ✅ Done |
| **Fase 3: Core Gameplay, 12 Chapter & RPG** | 4 Jagoan + 6 Karakter Rahasia, 12 Chapter lengkap (Jakarta → Pulau Terlarang), Combat 2.5D (combo, wall bounce, ground slam, parry, Mode Nekat, Semangat, Resonansi, Pacify), AI adaptif & 4-fase Sang Mahajago, 5-branch Skill Tree, Warung Hub (12 Makanan), Side Quests, 9 Game Modes, Reputasi 6 Rank, 4 Endings, Jagoan Encyclopedia, Save/Load | `TarungDerajat.Core` 100% teruji unit test | ✅ Done |
| **Fase 4: Engine Blitz.Net, VFX, Cutscene & Audio** | 2.5D depth renderer, multi-layer parallax + 2D lighting + bloom/vignette, pooled VFX & comic impact popups, Opening Story Animation + In-game Cutscenes, Procedural Gamelan/Synthwave Adaptive Audio (OpenAL), Side-Scrolling Credits | `TarungDerajat.Engine` 60 FPS halus & kaya VFX | ✅ Done |
| **Fase 5: Avalonia UI/UX Premium** | Double-Bezel design system, Title Screen, Character Roster (1P/2P Local Co-op/AI Partner), Peta Nusantara 12 Chapter, Warung Hub, Skill Tree, Encyclopedia, Live Combat HUD, Moral Choice Overlay, Settings (ID/EN), Side-Scrolling Credits | `TarungDerajat.App` tampil profesional & responsif | ✅ Done |
| **Fase 6: QA, Optimasi & Screenshot** | Unit & integration tests, headless + live rendering benchmark, capture screenshot resmi untuk semua layar kunci ke `docs/screenshots/` | Semua test hijau & screenshot terverifikasi | ✅ Done |
| **Fase 7: Dokumentasi Bilingual Lengkap** | `README.md` (EN + ID) dengan galeri screenshot & kredit Syubadubin Studios, `docs/en/*` dan `docs/id/*` (Arsitektur, Panduan Bermain, Pipeline Aset), finalisasi `Progress.md` | Dokumentasi lengkap & siap rilis | ✅ Done |

---

## 4. Kontributor & Kredit / Credits

- **Kreator & Sutradara / Creator & Director:** Ariana Mischa Fadhila
- **Studio:** Syubadubin Studios
- **Engine Stack:** .NET 10, Avalonia UI, Blitz.Net (Gravicode Studios)
