# 2D Art & Keyframe Animation Pipeline (English)

> **Tarung Derajat: Legenda Jagoan Nusantara (2D)**  
> *Created by Ariana Mischa Fadhila of Syubadubin Studios*

---

## Overview

All in-game illustrations, Nusantara street backdrops, character sheets, and keyframe animations were produced via a reproducible two-stage pipeline:

1. **2D HD Pixel-Art Generation — Rodin MCP (`GenerateImageWithGptImageFlare`)**
2. **Keyframe Slicing, Alpha Decontamination, Idle Breathing Loops & Shadow Projection — `sprite-gen`**

---

## Stage 1: Rodin MCP (GPT Image Flare)

- **Opening Story Panels (`assets/cutscenes/`):** `1536×1024` opaque PNG widescreen illustrations (`opening_geger_jagat.png`, `opening_lingkar_hitam.png`, `opening_heroes_assemble.png`).
- **Regional Stage Backdrops (`assets/backgrounds/`):** `1536×1024` straight-on orthographic side-scrolling 2.5D stages (`ch01_jakarta_alley.png`, `ch02_bandung_rain.png`, `ch04_jogja_malioboro.png`, `ch12_pulau_terlarang.png`).
- **4-Frame Action Sprite Sheets (`assets/raw/`):** `1536×1024` transparent PNG horizontal 4×1 strips (`idle`, `walk`, `attack`, `special`) for Bang Jali, Mbak Sekar, Ujang, Mbah Kromo, Preman, Siluman Gaib, and Boss Sang Mahajago.

---

## Stage 2: Keyframe Animation Extraction via `sprite-gen`

Each raw 4-frame sheet is processed deterministically with the local `sprite-gen` CLI:

```powershell
# 1. Slice 4x1 row into clean, alpha-decontaminated, foot-aligned 256x256 keyframes
sprite-gen slice-sheet `
  --sheet assets\raw\hero_jali_sheet.png `
  --out-dir assets\sprites\jali `
  --chroma-key none `
  --grid 4x1 `
  --names "idle,walk,attack,special" `
  --cell-width 256 --cell-height 256 `
  --baseline-y 244 --target-height 190 `
  --scale sheet --fit contain --alpha-floor 48

# 2. Synthesize a 6-frame smooth breathing idle loop from idle.png
sprite-gen breathe --mode smooth --depth 0.016 --depth-x 0.028 _seed_idle assets\sprites\jali\idle_loop

# 3. Project grounded contact shadow silhouette
sprite-gen shadow --source assets\sprites\jali\idle.png --out-dir assets\sprites\jali\shadow `
  --squash 0.25 --shear 0.35 --opacity 0.45 --blur 3 --color "#0A070B"
```

### Verified Outputs per Fighter (`assets/sprites/<id>/`)
- `idle_loop/frame_00.png` … `frame_05.png` — 6-frame smooth breathing animation loop (`sprite-gen breathe --mode smooth`)
- `walk_loop/walk_00.png` … `walk_03.png` — 4-frame anatomical walk cycles (`sprite-gen slice-sheet`, 0.00% alpha haze, baseline-locked) for all 4 heroes + Preman + Siluman Gaib + Boss Sang Mahajago
- `combat/heavy.png`, `jump.png`, `block.png`, `hurt.png` + `attack.png`, `special.png` — Dedicated combat & reaction keyframes
- `shadow/shadow.png` + `slice-sheet.json` + `breathe.json` — Metadata & contact shadow assets
- `assets/backgrounds/*_tiled.png` — Seamlessly quilted horizontal backgrounds (`sprite-gen background-tile`) supporting 3-zone extended *Double Dragon*-style chapters (`6600px–7800px`)
