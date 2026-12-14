# Pipeline Aset 2D & Keyframe Animasi (Bahasa Indonesia)

> **Tarung Derajat: Legenda Jagoan Nusantara (2D)**  
> *Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios*

---

## Ringkasan

Seluruh ilustrasi cerita pembuka, latar jalanan Nusantara, lembar karakter, dan keyframe animasi diproduksi melalui pipeline dua tahap yang terukur dan dapat direproduksi:

1. **Generasi 2D HD Pixel-Art — Rodin MCP (`GenerateImageWithGptImageFlare`)**
2. **Pemotongan Keyframe, Pembersihan Alpha, Loop Napas Idle & Proyeksi Bayangan — `sprite-gen`**

---

## Tahap 1: Rodin MCP (GPT Image Flare)

- **Panel Cerita Pembuka (`assets/cutscenes/`):** Ilustrasi widescreen `1536×1024` (`opening_geger_jagat.png`, `opening_lingkar_hitam.png`, `opening_heroes_assemble.png`).
- **Latar Arena Daerah (`assets/backgrounds/`):** Latar side-scrolling 2.5D ortografis `1536×1024` (`ch01_jakarta_alley.png`, `ch02_bandung_rain.png`, `ch04_jogja_malioboro.png`, `ch12_pulau_terlarang.png`).
- **Lembar Sprite Aksi 4-Frame (`assets/raw/`):** Strip horizontal 4×1 berlatar transparan (`idle`, `walk`, `attack`, `special`) untuk Bang Jali, Mbak Sekar, Ujang, Mbah Kromo, Preman, Siluman Gaib, dan Bos Sang Mahajago.

---

## Tahap 2: Ekstraksi Keyframe Animasi dengan `sprite-gen`

Setiap lembar 4-frame diproses secara otomatis menggunakan CLI lokal `sprite-gen`:

```powershell
# 1. Potong strip 4x1 menjadi keyframe 256x256 bersih, bebas kabut alpha, dan sejajar garis kaki
sprite-gen slice-sheet `
  --sheet assets\raw\hero_jali_sheet.png `
  --out-dir assets\sprites\jali `
  --chroma-key none `
  --grid 4x1 `
  --names "idle,walk,attack,special" `
  --cell-width 256 --cell-height 256 `
  --baseline-y 244 --target-height 190 `
  --scale sheet --fit contain --alpha-floor 48

# 2. Hasilkan loop animasi napas idle 6-frame halus dari idle.png
sprite-gen breathe --mode smooth --depth 0.016 --depth-x 0.028 _seed_idle assets\sprites\jali\idle_loop

# 3. Proyeksikan bayangan siluet di permukaan tanah
sprite-gen shadow --source assets\sprites\jali\idle.png --out-dir assets\sprites\jali\shadow `
  --squash 0.25 --shear 0.35 --opacity 0.45 --blur 3 --color "#0A070B"
```

### Output Terverifikasi per Petarung (`assets/sprites/<id>/`)
- `idle_loop/frame_00.png` … `frame_05.png` — Loop animasi napas idle 6-frame (`sprite-gen breathe --mode smooth`)
- `walk_loop/walk_00.png` … `walk_03.png` — Siklus jalan anatomis 4-frame sejajar garis kaki (`sprite-gen slice-sheet`, alpha haze `0.00%`) untuk seluruh 4 hero utama + Preman + Siluman Gaib + Bos Sang Mahajago
- `combat/heavy.png`, `jump.png`, `block.png`, `hurt.png` + `attack.png`, `special.png` — Keyframe tempur & reaksi lengkap
- `shadow/shadow.png`, `slice-sheet.json`, `breathe.json` — Metadata & aset bayangan tanah
- `assets/backgrounds/*_tiled.png` — Latar 3-zona per chapter yang di-*quilt* mulus secara horizontal dengan `sprite-gen background-tile` untuk stage panjang ala *Double Dragon* (`6600px–7800px`)
