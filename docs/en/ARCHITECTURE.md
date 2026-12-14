# Architecture & Performance Guide (English)

> **Tarung Derajat: Legenda Jagoan Nusantara (2D)**  
> *Created by Ariana Mischa Fadhila of Syubadubin Studios*

---

## 1. Layered Solution Architecture

The solution is cleanly split into four `.NET 10` projects to keep gameplay simulation deterministic, testable, and decoupled from desktop presentation:

```
TarungDerajat.slnx
├── src/TarungDerajat.Core/      # Pure 2.5D combat simulation, AI, 12 chapters, RPG data, zero-alloc pools
├── src/TarungDerajat.Engine/    # Blitz.Net 1.0 renderer, 2D lighting, post-FX, cutscenes, OpenAL adaptive audio
├── src/TarungDerajat.App/       # Avalonia 11.3 desktop host (<BlitzView>) + Obsidian & Gold Double-Bezel UI
└── src/TarungDerajat.Tests/     # xUnit automated test suite (combat, pooling, save/load, headless Blitz.Net)
```

### Design Responsibilities
- **`TarungDerajat.Core`** holds zero UI or graphics dependencies. Every combat frame runs deterministically at a fixed `60 Hz` step (`CombatEngine.Step`), enabling headless automated tests, deterministic replay/rollback readiness, and high-throughput performance.
- **`TarungDerajat.Engine`** bridges `CombatEngine` into **Blitz.Net 1.0**:
  - `AssetRegistry`: Loads Rodin MCP 2D artwork and `sprite-gen` keyframe animations once at startup, pre-scaling large backgrounds to `960×540` with bilinear filtering into premultiplied RGBA `Texture2D` buffers.
  - `StageAndCombatRenderer`: Depth-sorts active fighters by ground lane `Z` using an allocation-free insertion sort over a pre-allocated index array, renders projected ground shadows, `sprite-gen` 6-frame breathing idle cycles, action smears, dynamic 2D `PointLight2D` lighting (`Downscale = 4`), and `BloomEffect` + `VignetteEffect` post-processing.
  - `CutsceneDirector`: Orchestrates the 4-act **Opening Story Animation** (*Geger Jagat*) and in-game chapter intros with Ken Burns pans, procedural lightning streaks, floating volcanic embers, and typewriter narration.
  - `SideScrollingCredits`: Renders a live animated 4-champion Nusantara street parade with smooth horizontally scrolling Double-Bezel credit plaques featuring *Ariana Mischa Fadhila — Syubadubin Studios*.
  - `NusantaraAudioEngine`: Powered by `Blitz.Net.Audio` + `Blitz.Net.Audio.OpenAL`, synthesizes Slendro/Pelog gamelan + kendang + synthwave/hip-hop loops via `StepSequencer` with real-time crossfade to Phase 2 boss themes, plus pre-baked `SfxSynth` combat foley.
- **`TarungDerajat.App`** embeds `<blitz:BlitzView>` full-bleed inside Avalonia UI `11.3` with a custom **Nusantara Obsidian & Wayang Gold** design system (machined Double-Bezel frames, Fluid Floating Island navigation bar, button-in-button pill CTAs, live 20 Hz throttled combat HUD, 12-Chapter Nusantara Map, Character Roster, Warung Hub, 5-Branch Skill Tree, Jagoan Encyclopedia, Moral Choice modal, and Bilingual `ID / EN` switcher).

---

## 2. Performance & Memory Optimization Practices

| Area | Optimization Technique | Benefit |
|---|---|---|
| **Hot-Path VFX & Popups** | Fixed-capacity `StructPool<T>` ring buffers (`VfxSpark`, `DamagePopup`, `AfterimageGhost`, `EnergyProjectile`) | Zero heap allocations / zero Gen0 GC pauses during frantic combos |
| **2.5D Depth Sorting** | Pre-allocated `int[64]` index buffer + inline insertion sort | Zero LINQ/delegate allocations per frame |
| **Texture Pipeline** | Pre-scaled premultiplied RGBA `Texture2D` cache (`960×540` stages, `210×210` sprites) matching Avalonia's premultiplied framebuffer layout | Direct memory blit into `BlitzView`, locked 60 FPS on CPU software rasterizer |
| **2D Dynamic Lighting** | `LightingSystem.Downscale = 4` quarter-res lightmap | Atmospheric neon lanterns & fighter auras at a fraction of pixel cost |
| **UI Synchronization** | Avalonia HUD throttled to `20 Hz` on `BlitzView.Ticked` | Prevents redundant Avalonia layout passes while keeping meters razor responsive |
| **Save/Load Serialization** | `System.Text.Json` Source Generation (`TarungJsonContext`) | Native AOT compatible, zero reflection overhead |
| **Audio Rendering** | Pre-rendered `AudioClip` cache for all 14 combat SFX & 5 adaptive BGM tracks | Zero runtime synthesis stutter during multi-enemy hits |

---

## 3. Running & Building

```bash
# Restore and build full solution
dotnet build TarungDerajat.slnx

# Run the desktop game (.NET 10 + Avalonia + Blitz.Net)
dotnet run --project src/TarungDerajat.App/TarungDerajat.App.csproj

# Run automated unit & headless engine tests
dotnet test TarungDerajat.slnx

# Regenerate official gameplay & UI screenshots
dotnet run --project src/TarungDerajat.App/TarungDerajat.App.csproj -- --screenshots docs/screenshots
dotnet run --project src/TarungDerajat.App/TarungDerajat.App.csproj -- --ui-screenshots docs/screenshots
```
