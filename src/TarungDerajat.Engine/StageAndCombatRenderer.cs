using System.Numerics;
using Blitz.Net.Graphics;
using Blitz.Net.Graphics.Lighting;
using Blitz.Net.Graphics.PostProcessing;
using Blitz.Net.Mathematics;
using TarungDerajat.Core.Combat;
using TarungDerajat.Core.Data;

namespace TarungDerajat.Engine;

/// <summary>
/// High-performance 2.5D depth-sorted Beat-'Em-Up renderer built on Blitz.Net.
/// Combines Rodin MCP stage backdrops, sprite-gen keyframe animations, zero-alloc depth sorting,
/// pooled VFX particles, 2D dynamic lighting, and bloom/vignette post-processing.
/// </summary>
public sealed class StageAndCombatRenderer
{
    private readonly int[] _sortIndices = new int[64];
    private readonly LightingSystem _lighting = new();
    private readonly PostProcessor _post = new();
    private readonly PointLight2D _lanternLeft;
    private readonly PointLight2D _lanternRight;
    private readonly PointLight2D _heroAuraLight;
    private float _clock;

    public StageAndCombatRenderer()
    {
        _lighting.Ambient = Color.FromHex("#DDD2C6");
        _lighting.AmbientIntensity = 0.84f;
        _lighting.Downscale = 4;

        _lanternLeft = new PointLight2D { Color = Color.FromHex("#FFB74D"), Intensity = 0.95f, Radius = 280f, Falloff = 1.6f, Flicker = 0.06f };
        _lanternRight = new PointLight2D { Color = Color.FromHex("#FF7043"), Intensity = 0.90f, Radius = 280f, Falloff = 1.6f, Flicker = 0.08f };
        _heroAuraLight = new PointLight2D { Color = Color.FromHex("#E8AA3D"), Intensity = 0.70f, Radius = 190f, Falloff = 1.8f, Flicker = 0.04f };
        _lighting.Lights.Add(_lanternLeft);
        _lighting.Lights.Add(_lanternRight);
        _lighting.Lights.Add(_heroAuraLight);

        _post.Add(new VignetteEffect { Enabled = true, Strength = 0.32f, Radius = 0.82f });
        _post.Add(new BloomEffect { Enabled = true, Threshold = 0.82f, Intensity = 0.22f, Radius = 2, Passes = 1 });
    }

    public void Update(float dt)
    {
        _clock += dt;
        _lighting.Update(dt);
    }

    public void DrawCombatScene(
        SpriteBatch batch,
        Texture2D framebuffer,
        Camera2D camera,
        CombatEngine engine,
        AssetRegistry assets,
        int width,
        int height,
        bool drawInCanvasHud)
    {
        // Screen shake offset
        float shakeX = 0f, shakeY = 0f;
        if (engine.ScreenShakeStrength > 0.2f)
        {
            shakeX = MathF.Sin(_clock * 64f) * engine.ScreenShakeStrength;
            shakeY = MathF.Cos(_clock * 53f) * engine.ScreenShakeStrength * 0.6f;
        }

        // 1. Scrolling multi-pass Nusantara stage background
        DrawScrollingBackdrop(batch, engine, assets, width, height, shakeX, shakeY);

        // 2. Interactive street props & Nusantara food items on the 2.5D floor
        DrawStageProps(batch, engine, shakeX, shakeY);

        // 3. Afterimage ghosts (Dodge / Special / Teleport trails)
        DrawAfterimages(batch, engine, assets, shakeX, shakeY);

        // 4. Depth-sorted Fighters (insertion sort on preallocated index array — zero GC!)
        DrawFightersSorted(batch, engine, assets, shakeX, shakeY);

        // 5. Energy Projectiles (Ujang Drone Shock, Ally Assist, Boss Waves)
        DrawProjectiles(batch, engine, shakeX, shakeY);

        // 6. Pooled VFX Sparks, Shockwave Rings, Weather Rain/Embers
        DrawSparksAndWeather(batch, engine, width, height, shakeX, shakeY);

        // 7. Wayang Perfect Parry Gold Freeze Flash / Parangtritis Tide Veil / Toba Fog
        DrawAtmosphericOverlays(batch, engine, width, height);

        // 8. Floating Damage Numbers & Indonesian Comic Impact Callouts ("BUK!", "DAR!!", "TANGKIS WAYANG!")
        DrawPopups(batch, engine, shakeX, shakeY);

        // 9. Advance arrow ("MAJU! ->") & Chapter/Boss Dramatic Banners
        DrawStageCues(batch, engine, width, height);

        // 10. Optional In-Canvas Arcade HUD (used for standalone/screenshot showcase mode)
        if (drawInCanvasHud)
        {
            DrawArcadeHud(batch, engine, width, height);
        }

        batch.End();

        // 11. 2D Dynamic Lighting & Vignette/Bloom Post-Processing
        if (engine.Profile.DynamicLightingEnabled)
        {
            _lanternLeft.Position = new Vector2(220f - (engine.CameraX * 0.35f) % 400f, 175f);
            _lanternRight.Position = new Vector2(740f - (engine.CameraX * 0.35f) % 400f, 175f);
            if (engine.Player1 != null)
            {
                _heroAuraLight.Position = new Vector2(engine.Player1.X - engine.CameraX, engine.Player1.Z - engine.Player1.Y - 64f);
                _heroAuraLight.Color = engine.Player1.IsModeNekatActive
                    ? Color.FromHex("#FF4A4A")
                    : CutsceneDirector.ColorFromArgbHex(engine.Player1.AccentColorHex);
                _heroAuraLight.Intensity = engine.Player1.IsModeNekatActive ? 1.25f : 0.65f;
            }
            _lighting.Apply(framebuffer, camera);
        }
        _post.Apply(framebuffer);
    }

    public void DrawLiveMenuBackdrop(SpriteBatch batch, Texture2D framebuffer, Camera2D camera, AssetRegistry assets, int width, int height, HeroId showcaseHero)
    {
        var bg = assets.GetCutscene("title_backdrop") ?? assets.GetCutscene("opening_heroes_assemble") ?? assets.GetBackground("ch01_jakarta_alley");
        float driftX = MathF.Sin(_clock * 0.28f) * 18f;
        if (bg != null)
        {
            batch.Draw(new TextureRegion(bg), new Rect(-22f + driftX, -12f, width + 44f, height + 24f), Color.White, 0.05f);
        }
        else
        {
            batch.FillRect(new Rect(0, 0, width, height), Color.FromHex("#0D0B0E"), 0.05f);
        }

        // Smooth multi-band editorial obsidian gradient on left (no hard seam!) so title typography pops effortlessly
        for (int s = 0; s < 12; s++)
        {
            float x0 = width * (s * 0.055f);
            float bw = width * 0.056f;
            float t = s / 11f;
            int alpha = (int)(215 * (1f - t * 0.72f));
            batch.FillRect(new Rect(x0, 0, bw, height), new Color(11, 9, 13, alpha), 0.15f);
        }

        // Animated floating golden Wayang embers across the Jakarta night street
        Color gold = Color.FromHex("#E8AA3D");
        Color crimson = Color.FromHex("#D63E3A");
        for (int i = 0; i < 28; i++)
        {
            float s = i * 31.7f;
            float x = ((s * 23f + _clock * (18f + (i % 4) * 7f)) % (width + 40)) - 20f;
            float y = height - ((s * 17f + _clock * (28f + (i % 5) * 9f)) % height);
            float rad = 1.4f + (i % 3) * 0.9f;
            batch.FillCircle(new Vector2(x, y), rad, (i % 3 == 0 ? crimson : gold).WithAlpha((byte)175), 0.25f);
        }

        batch.End();
        _post.Apply(framebuffer);
    }

    private void DrawScrollingBackdrop(SpriteBatch batch, CombatEngine engine, AssetRegistry assets, int width, int height, float shakeX, float shakeY)
    {
        // Multi-zone Double Dragon extended stage: smoothly crossfades across Zone 1 -> Zone 2 -> Zone 3!
        float progress = engine.StageProgressNormalized;
        string primaryKey;
        string? blendKey = null;
        float blendAlpha = 0f;

        if (progress < 0.30f)
        {
            primaryKey = engine.Chapter.BackgroundAssetKey;
        }
        else if (progress < 0.38f)
        {
            primaryKey = engine.Chapter.BackgroundAssetKey;
            blendKey = engine.Chapter.Zone2BackgroundKey;
            blendAlpha = (progress - 0.30f) / 0.08f;
        }
        else if (progress < 0.64f)
        {
            primaryKey = engine.Chapter.Zone2BackgroundKey;
        }
        else if (progress < 0.72f)
        {
            primaryKey = engine.Chapter.Zone2BackgroundKey;
            blendKey = engine.Chapter.Zone3BackgroundKey;
            blendAlpha = (progress - 0.64f) / 0.08f;
        }
        else
        {
            primaryKey = engine.Chapter.Zone3BackgroundKey;
        }

        // Seamless quilted background-tile parallax scrolling across the full 6600-7800px stage
        float parallaxX = (engine.CameraX * 0.78f) % width;
        if (parallaxX < 0f) parallaxX += width;

        var bg1 = assets.GetBackground(primaryKey);
        if (bg1 != null)
        {
            batch.Draw(new TextureRegion(bg1), new Rect(-parallaxX + shakeX, shakeY, width, height), Color.White, 0.04f);
            batch.Draw(new TextureRegion(bg1), new Rect(width - parallaxX + shakeX, shakeY, width, height), Color.White, 0.04f);
        }
        else
        {
            batch.FillRect(new Rect(0, 0, width, height), Color.FromHex("#141118"), 0.04f);
        }

        if (blendKey != null && blendAlpha > 0.01f)
        {
            var bg2 = assets.GetBackground(blendKey);
            if (bg2 != null)
            {
                Color c2 = Color.White.WithAlpha((byte)(Math.Clamp(blendAlpha, 0f, 1f) * 255));
                batch.Draw(new TextureRegion(bg2), new Rect(-parallaxX + shakeX, shakeY, width, height), c2, 0.055f);
                batch.Draw(new TextureRegion(bg2), new Rect(width - parallaxX + shakeX, shakeY, width, height), c2, 0.055f);
            }
        }

        // Subtle regional tint veil on upper skyline so every chapter feels distinct
        Color tint = CutsceneDirector.ColorFromArgbHex(engine.Chapter.ThemeTintHex).WithAlpha((byte)22);
        batch.FillRect(new Rect(0, 0, width, height * 0.65f), tint, 0.08f);

        // Foreground street distance markers & glowing lantern posts scrolling at 1.0x world speed for rich 2.5D parallax
        Color gold = Color.FromHex("#E8AA3D");
        int firstPost = Math.Max(1, (int)(engine.CameraX / 520f));
        for (int post = firstPost; post <= firstPost + 3; post++)
        {
            float worldX = post * 520f;
            float sx = worldX - engine.CameraX + shakeX;
            if (sx < -40f || sx > width + 40f) continue;

            // Curb milestone lantern pole at back edge of walkable road
            batch.FillRect(new Rect(sx - 2f, CombatEngine.ArenaMinZ - 98f, 4f, 76f), new Color(28, 24, 34, 215), 0.11f);
            batch.FillCircle(new Vector2(sx, CombatEngine.ArenaMinZ - 102f), 7f, gold.WithAlpha((byte)185), 0.12f);
            batch.FillCircle(new Vector2(sx, CombatEngine.ArenaMinZ - 102f), 15f, gold.WithAlpha((byte)40), 0.115f);
        }

        // Subtle walkable depth lane curb highlight
        batch.FillRect(new Rect(0, CombatEngine.ArenaMinZ - 26f, width, 2), gold.WithAlpha((byte)42), 0.10f);
    }

    private void DrawStageProps(SpriteBatch batch, CombatEngine engine, float shakeX, float shakeY)
    {
        var props = engine.Props;
        for (int i = 0; i < props.Count; i++)
        {
            var p = props[i];
            if (!p.Active) continue;
            float sx = p.X - engine.CameraX + shakeX;
            if (sx < -60f || sx > 1020f) continue;

            float bob = MathF.Sin(_clock * 4.5f + p.Id) * 3.5f;
            float sy = p.Z - 14f + bob + shakeY;
            Color c = p.IsFood ? Color.FromHex("#2FB588") : Color.FromHex("#E8AA3D");

            batch.FillCircle(new Vector2(sx, p.Z + 4f + shakeY), 16f, new Color(8, 6, 10, 120), 0.14f);
            batch.FillRect(new Rect(sx - 16f, sy - 16f, 32f, 22f), new Color(24, 20, 28, 230), 0.16f);
            batch.DrawRect(new Rect(sx - 16f, sy - 16f, 32f, 22f), c, 1.8f, 0.17f);
            batch.DrawStringShadowed(BitmapFont.Default, p.IsFood ? "WARUNG" : "PROP", new Vector2(sx - 18f, sy - 28f), c, 1.0f, Color.FromHex("#0A080C"));
        }
    }

    private void DrawAfterimages(SpriteBatch batch, CombatEngine engine, AssetRegistry assets, float shakeX, float shakeY)
    {
        var ghosts = engine.Afterimages;
        for (int i = 0; i < ghosts.Length; i++)
        {
            ref readonly var g = ref ghosts[i];
            var set = assets.GetFighter(g.SpriteKey);
            var tex = SelectPoseTexture(set, g.Pose, _clock, _clock * 7f);
            if (tex == null) continue;

            float sx = g.X - engine.CameraX + shakeX;
            float sy = g.Z - g.Y + shakeY;
            Color tint = CutsceneDirector.ColorFromArgbHex(g.TintHex).WithAlpha((byte)(Math.Clamp(g.Alpha, 0f, 1f) * 180));
            SpriteEffects fx = g.FacingRight ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            batch.Draw(new TextureRegion(tex), new Vector2(sx, sy), tint, 0f, new Vector2(tex.Width * 0.5f, tex.Height - 10f), Vector2.One * 0.88f, fx, 0.22f);
        }
    }

    private void DrawFightersSorted(SpriteBatch batch, CombatEngine engine, AssetRegistry assets, float shakeX, float shakeY)
    {
        var fighters = engine.Fighters;
        int count = Math.Min(fighters.Count, _sortIndices.Length);
        for (int i = 0; i < count; i++) _sortIndices[i] = i;

        // Allocation-free insertion sort by 2.5D ground Z depth
        for (int i = 1; i < count; i++)
        {
            int key = _sortIndices[i];
            float keyZ = fighters[key].Z;
            int j = i - 1;
            while (j >= 0 && fighters[_sortIndices[j]].Z > keyZ)
            {
                _sortIndices[j + 1] = _sortIndices[j];
                j--;
            }
            _sortIndices[j + 1] = key;
        }

        for (int idx = 0; idx < count; idx++)
        {
            var f = fighters[_sortIndices[idx]];
            if (f.State is FighterActionState.Defeated or FighterActionState.Pacified) continue;

            float sx = f.X - engine.CameraX + shakeX;
            float groundY = f.Z + shakeY;
            float bodyY = f.Z - f.Y + shakeY;
            float depth = 0.25f + (f.Z - CombatEngine.ArenaMinZ) / 400f * 0.35f;

            // Ground shadow (scales inversely with jump height Y)
            float shadowScale = Math.Clamp(1f - f.Y / 280f, 0.38f, 1f);
            float shadowW = (f.IsBoss ? 46f : 34f) * shadowScale;
            batch.FillCircle(new Vector2(sx, groundY - 2f), shadowW * 0.62f, new Color(8, 6, 10, 145), depth - 0.02f);

            // Mode Nekat Crimson Flame Ring OR Mbah Mengamuk Golden Chi Ring
            if (f.IsModeNekatActive || f.UltimateEmpowerTimer > 0f)
            {
                Color aura = f.IsModeNekatActive ? Color.FromHex("#D63E3A") : Color.FromHex("#F2C14E");
                float pulse = 1f + MathF.Sin(_clock * 14f) * 0.14f;
                batch.DrawCircle(new Vector2(sx, groundY - 4f), 38f * pulse, aura.WithAlpha((byte)210), 2.5f, depth - 0.01f);
                batch.DrawCircle(new Vector2(sx, bodyY - 68f), 52f * pulse, aura.WithAlpha((byte)95), 2.0f, depth - 0.01f);
            }

            // Player 1 / Player 2 clean ground ring marker
            if (f.Team == FighterTeam.Player)
            {
                Color ringC = f.PlayerSlot == 0 ? Color.FromHex("#E8AA3D") : Color.FromHex("#2FB588");
                batch.DrawCircle(new Vector2(sx, groundY - 2f), 28f, ringC.WithAlpha((byte)145), 1.8f, depth - 0.015f);
            }

            // Select sprite-gen processed keyframe texture!
            var set = assets.GetFighter(f.SpriteKey);
            var tex = SelectPoseTexture(set, f.State, f.AnimClock, f.WalkCycleClock);

            if (tex != null)
            {
                float baseScale = f.IsBoss ? 1.06f : 0.88f;
                // Subtle weight & kinetic squash/stretch layered cleanly on top of true multi-frame sprite-gen cycles
                float scaleX = baseScale;
                float scaleY = baseScale;
                float rot = 0f;
                float bobY = 0f;

                if (f.State is FighterActionState.Walk or FighterActionState.Run)
                {
                    // Gentle 2px vertical cadence synced to 4-frame stride passing poses
                    bobY = -MathF.Abs(MathF.Sin(f.WalkCycleClock * MathF.PI * 0.5f)) * 2.5f;
                }
                else if (f.IsAttacking)
                {
                    float progress = 1f - Math.Clamp(f.StateTimer / MathF.Max(0.05f, f.StateDuration), 0f, 1f);
                    float snap = MathF.Sin(progress * MathF.PI);
                    scaleX = baseScale * (1f + snap * 0.06f);
                    scaleY = baseScale * (1f - snap * 0.03f);
                }
                else if (f.State == FighterActionState.Hurt)
                {
                    rot = f.FacingRight ? -0.07f : 0.07f;
                }
                else if (f.State == FighterActionState.Knockdown)
                {
                    rot = f.FacingRight ? -0.62f : 0.62f;
                }
                else if (f.State == FighterActionState.Block || f.State == FighterActionState.ParryFlash)
                {
                    scaleX = baseScale * 0.97f;
                    scaleY = baseScale * 1.02f;
                }

                Color tint = f.HitFlashTimer > 0f
                    ? Color.FromHex("#FFF7E0")
                    : f.State == FighterActionState.ParryFlash
                        ? Color.FromHex("#FFE082")
                        : f.InvulnerableTimer > 0f && ((int)(_clock * 20f) % 2 == 0)
                            ? Color.White.WithAlpha((byte)160)
                            : Color.White.WithAlpha((byte)(f.Opacity * 255));

                SpriteEffects fx = f.FacingRight ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
                Vector2 origin = new(tex.Width * 0.5f, tex.Height - 10f);
                batch.Draw(new TextureRegion(tex), new Vector2(sx, bodyY + bobY), tint, rot, origin, new Vector2(scaleX, scaleY), fx, depth);

                // Attack motion smear arc for high-impact arcade feel!
                if (f.IsAttacking && f.StateTimer > f.StateDuration * 0.35f)
                {
                    float dir = f.FacingRight ? 1f : -1f;
                    Color smear = CutsceneDirector.ColorFromArgbHex(f.AccentColorHex).WithAlpha((byte)195);
                    Vector2 a = new(sx + dir * 24f, bodyY - 96f);
                    Vector2 b = new(sx + dir * (f.State == FighterActionState.Special ? 92f : 66f), bodyY - 76f);
                    Vector2 c = new(sx + dir * 28f, bodyY - 54f);
                    batch.FillTriangle(a, b, c, smear, depth + 0.01f);
                }

                // Block / Wayang Parry shield glyph
                if (f.State is FighterActionState.Block or FighterActionState.ParryFlash)
                {
                    float dir = f.FacingRight ? 1f : -1f;
                    Color shieldC = f.State == FighterActionState.ParryFlash ? Color.FromHex("#E8AA3D") : Color.FromHex("#2FB588");
                    batch.DrawCircle(new Vector2(sx + dir * 28f, bodyY - 72f), 26f, shieldC.WithAlpha((byte)210), 3.0f, depth + 0.02f);
                }
            }

            // Overhead micro HP bar for regular enemies + Pacify cue on Emak Rusun
            if (f.Team == FighterTeam.Enemy && !f.IsBoss)
            {
                float barW = 54f;
                float bx = sx - barW * 0.5f;
                float by = bodyY - 152f;
                batch.FillRect(new Rect(bx - 1, by - 1, barW + 2, 7), new Color(10, 8, 12, 210), depth + 0.03f);
                float ratio = Math.Clamp(f.Hp / MathF.Max(1f, f.MaxHp), 0f, 1f);
                batch.FillRect(new Rect(bx, by, barW * ratio, 5), f.CanBePacified ? Color.FromHex("#F59E0B") : Color.FromHex("#D63E3A"), depth + 0.031f);

                if (f.CanBePacified)
                {
                    batch.DrawStringShadowed(BitmapFont.Default, "[E] SABAR!", new Vector2(bx - 6, by - 14), Color.FromHex("#2FB588"), 1.0f, Color.FromHex("#0A080C"));
                }
            }
        }
    }

    private void DrawProjectiles(SpriteBatch batch, CombatEngine engine, float shakeX, float shakeY)
    {
        var projs = engine.Projectiles;
        for (int i = 0; i < projs.Length; i++)
        {
            ref readonly var p = ref projs[i];
            float sx = p.X - engine.CameraX + shakeX;
            float sy = p.Z - p.Y + shakeY;
            Color c = CutsceneDirector.ColorFromArgbHex(p.ColorHex);
            batch.FillCircle(new Vector2(sx, sy), p.Radius * 0.45f, c.WithAlpha((byte)140), 0.62f);
            batch.FillCircle(new Vector2(sx, sy), p.Radius * 0.24f, Color.White, 0.63f);
            batch.DrawCircle(new Vector2(sx, sy), p.Radius * 0.62f, c, 2.2f, 0.63f);
        }
    }

    private void DrawSparksAndWeather(SpriteBatch batch, CombatEngine engine, int width, int height, float shakeX, float shakeY)
    {
        var sparks = engine.Sparks;
        for (int i = 0; i < sparks.Length; i++)
        {
            ref readonly var s = ref sparks[i];
            float alpha = Math.Clamp(s.Life / MathF.Max(0.01f, s.MaxLife), 0f, 1f);
            float sx = s.X - engine.CameraX + shakeX;
            float sy = (s.Kind == 3 ? height - s.Y : s.Z - s.Y) + shakeY;
            Color c = CutsceneDirector.ColorFromArgbHex(s.ColorHex).WithAlpha((byte)(alpha * 255));

            if (s.Kind == 3) // Bandung rain streak
            {
                batch.DrawLine(new Vector2(sx, sy), new Vector2(sx + 6f, sy - 18f), c, 1.3f, 0.68f);
            }
            else if (s.Kind == 1) // Shockwave ring
            {
                float radius = s.Size * (1.8f - alpha);
                batch.DrawCircle(new Vector2(sx, sy), radius, c, 2.2f, 0.66f);
            }
            else
            {
                batch.FillCircle(new Vector2(sx, sy), s.Size * alpha, c, 0.67f);
            }
        }
    }

    private static void DrawAtmosphericOverlays(SpriteBatch batch, CombatEngine engine, int width, int height)
    {
        if (engine.WayangFreezeFlash > 0.01f)
        {
            byte a = (byte)(engine.WayangFreezeFlash * 95);
            batch.FillRect(new Rect(0, 0, width, height), Color.FromHex("#E8AA3D").WithAlpha(a), 0.72f);
        }

        if (engine.TideSurgeIntensity > 0.05f)
        {
            byte a = (byte)(engine.TideSurgeIntensity * 75);
            batch.FillRect(new Rect(0, CombatEngine.ArenaMinZ - 20f, width, height - CombatEngine.ArenaMinZ + 20f),
                Color.FromHex("#2FB588").WithAlpha(a), 0.70f);
        }

        if (engine.Chapter.Hazard == ArenaWeatherHazard.TobaDenseFog)
        {
            batch.FillRect(new Rect(0, 0, width, height), new Color(185, 205, 225, 42), 0.71f);
        }
    }

    private void DrawPopups(SpriteBatch batch, CombatEngine engine, float shakeX, float shakeY)
    {
        var popups = engine.Popups;
        for (int i = 0; i < popups.Length; i++)
        {
            ref readonly var p = ref popups[i];
            float alpha = Math.Clamp(p.Life / MathF.Max(0.01f, p.MaxLife), 0f, 1f);
            float sx = p.X - engine.CameraX + shakeX;
            float sy = p.Z - p.Y + shakeY;
            Color c = CutsceneDirector.ColorFromArgbHex(p.ColorHex).WithAlpha((byte)(alpha * 255));
            float scale = p.Scale * (p.IsComicCallout ? 1.55f : 1.25f);
            batch.DrawStringShadowed(BitmapFont.Default, p.Text, new Vector2(sx - p.Text.Length * 4f, sy), c, scale, Color.FromHex("#0A080C"));
        }
    }

    private void DrawStageCues(SpriteBatch batch, CombatEngine engine, int width, int height)
    {
        // Classic arcade "MAJU! ->" flashing cue when wave is cleared
        if (engine.Phase == StagePhase.AdvancePrompt && ((int)(_clock * 4f) % 2 == 0))
        {
            float bx = width - 175f;
            float by = 112f;
            batch.FillRect(new Rect(bx, by, 146, 38), new Color(22, 18, 26, 225), 0.80f);
            batch.DrawRect(new Rect(bx, by, 146, 38), Color.FromHex("#E8AA3D"), 2f, 0.81f);
            batch.DrawStringShadowed(BitmapFont.Default, Strings.T("MAJU! >>>", "GO! >>>"), new Vector2(bx + 20, by + 11), Color.FromHex("#E8AA3D"), 2.0f, Color.FromHex("#0A080C"));
        }

        // Dramatic Chapter / Boss / Ultimate Banner
        if (engine.ActiveBannerTimer > 0f && !string.IsNullOrEmpty(engine.ActiveBannerText))
        {
            string cleanBanner = SanitizeBitmapAscii(engine.ActiveBannerText);
            float alpha = Math.Clamp(engine.ActiveBannerTimer * 2f, 0f, 1f);
            float by = 82f;
            batch.FillRect(new Rect(0, by, width, 42), new Color(13, 11, 14, (int)(215 * alpha)), 0.84f);
            batch.FillRect(new Rect(0, by, width, 2), Color.FromHex("#E8AA3D").WithAlpha((byte)(220 * alpha)), 0.85f);
            batch.FillRect(new Rect(0, by + 40, width, 2), Color.FromHex("#E8AA3D").WithAlpha((byte)(220 * alpha)), 0.85f);
            float textW = cleanBanner.Length * 10.5f;
            batch.DrawStringShadowed(BitmapFont.Default, cleanBanner,
                new Vector2(MathF.Max(20f, (width - textW) * 0.5f), by + 12f),
                Color.FromHex("#F3ECE1").WithAlpha((byte)(255 * alpha)), 1.65f, Color.FromHex("#0A080C"));
        }
    }

    private static void DrawArcadeHud(SpriteBatch batch, CombatEngine engine, int width, int height)
    {
        if (engine.Player1 is { } p1)
        {
            // Double-Bezel P1 Frame (Top Left)
            batch.FillRect(new Rect(14, 12, 290, 62), new Color(34, 29, 38, 225), 0.86f);
            batch.DrawRect(new Rect(14, 12, 290, 62), Color.FromHex("#E8AA3D").WithAlpha((byte)150), 1.5f, 0.87f);
            batch.FillRect(new Rect(19, 17, 280, 52), new Color(17, 14, 20, 238), 0.87f);

            batch.DrawStringShadowed(BitmapFont.Default, $"{p1.Name.ToUpperInvariant()}  x{engine.LivesRemaining}", new Vector2(28, 22), Color.FromHex("#F3ECE1"), 1.35f, Color.FromHex("#0A080C"));

            // HP Bar
            float hpPct = Math.Clamp(p1.Hp / MathF.Max(1f, p1.MaxHp), 0f, 1f);
            batch.FillRect(new Rect(28, 39, 256, 10), new Color(45, 36, 46, 255), 0.88f);
            batch.FillRect(new Rect(28, 39, 256 * hpPct, 10), hpPct < 0.25f ? Color.FromHex("#D63E3A") : Color.FromHex("#E8AA3D"), 0.89f);

            // Semangat Petarung Bar
            float spPct = Math.Clamp(p1.Spirit / 100f, 0f, 1f);
            batch.FillRect(new Rect(28, 54, 190, 7), new Color(35, 32, 42, 255), 0.88f);
            batch.FillRect(new Rect(28, 54, 190 * spPct, 7), Color.FromHex("#2FB588"), 0.89f);
            batch.DrawStringShadowed(BitmapFont.Default, $"SP {(int)p1.Spirit}%", new Vector2(224, 52), Color.FromHex("#2FB588"), 1.0f, Color.FromHex("#0A080C"));
        }

        // Top-Center Double-Dragon Multi-Zone Stage Progress Bar
        float trackW = 240f;
        float trackX = (width - trackW) * 0.5f;
        batch.FillRect(new Rect(trackX - 10, 12, trackW + 20, 38), new Color(18, 15, 22, 222), 0.86f);
        batch.DrawRect(new Rect(trackX - 10, 12, trackW + 20, 38), Color.FromHex("#E8AA3D").WithAlpha((byte)120), 1.2f, 0.87f);
        batch.DrawStringShadowed(BitmapFont.Default,
            SanitizeBitmapAscii($"ZONA {engine.CurrentZoneIndex + 1}/3 | WAVE {engine.CurrentWaveNumber}/{engine.TotalWaves}"),
            new Vector2(trackX + 18, 18), Color.FromHex("#E8AA3D"), 1.05f, Color.FromHex("#0A080C"));
        batch.FillRect(new Rect(trackX, 34, trackW, 6), new Color(42, 36, 48, 255), 0.88f);
        batch.FillRect(new Rect(trackX, 34, trackW * engine.StageProgressNormalized, 6), Color.FromHex("#2FB588"), 0.89f);
        batch.FillCircle(new Vector2(trackX + trackW * 0.5f, 37), 4f, Color.FromHex("#E8AA3D"), 0.90f); // Mini-Boss node
        batch.FillCircle(new Vector2(trackX + trackW, 37), 4.5f, Color.FromHex("#D63E3A"), 0.90f); // Boss node

        // Top-Right Score & Combo Counter
        batch.FillRect(new Rect(width - 224, 12, 210, 54), new Color(20, 17, 23, 225), 0.86f);
        batch.DrawRect(new Rect(width - 224, 12, 210, 54), Color.FromHex("#E8AA3D").WithAlpha((byte)120), 1.2f, 0.87f);
        batch.DrawStringShadowed(BitmapFont.Default, $"SCORE {engine.Score:N0}", new Vector2(width - 210, 20), Color.FromHex("#F3ECE1"), 1.45f, Color.FromHex("#0A080C"));
        batch.DrawStringShadowed(BitmapFont.Default, $"CH.{engine.Chapter.Number} {engine.Chapter.RegionName.ToUpperInvariant()}", new Vector2(width - 210, 42), Color.FromHex("#A89E92"), 1.15f, Color.FromHex("#0A080C"));

        if (engine.ComboCount >= 2)
        {
            float comboY = engine.ActiveBannerTimer > 0f ? 136f : 86f;
            batch.DrawStringShadowed(BitmapFont.Default, $"{engine.ComboCount} HITS!", new Vector2(width - 195, comboY), Color.FromHex("#E8AA3D"), 2.3f, Color.FromHex("#0A080C"));
            if (!string.IsNullOrEmpty(engine.ComboTitle))
                batch.DrawStringShadowed(BitmapFont.Default, engine.ComboTitle, new Vector2(width - 195, comboY + 28f), Color.FromHex("#D63E3A"), 1.2f, Color.FromHex("#0A080C"));
        }

        // Boss Bar (Bottom Center)
        if (engine.ActiveBoss is { IsAlive: true } boss)
        {
            float bw = 460f;
            float bx = (width - bw) * 0.5f;
            float by = height - 48f;
            batch.FillRect(new Rect(bx - 8, by - 18, bw + 16, 40), new Color(16, 13, 20, 235), 0.88f);
            batch.DrawRect(new Rect(bx - 8, by - 18, bw + 16, 40), Color.FromHex("#D63E3A"), 1.5f, 0.89f);
            batch.DrawStringShadowed(BitmapFont.Default, SanitizeBitmapAscii($"{boss.Name.ToUpperInvariant()}  [FASE {boss.BossPhase}/{boss.MaxBossPhases}]"),
                new Vector2(bx, by - 13), Color.FromHex("#F3ECE1"), 1.2f, Color.FromHex("#0A080C"));
            float pct = Math.Clamp(boss.Hp / MathF.Max(1f, boss.MaxHp), 0f, 1f);
            batch.FillRect(new Rect(bx, by + 4, bw, 11), new Color(45, 25, 30, 255), 0.89f);
            batch.FillRect(new Rect(bx, by + 4, bw * pct, 11), Color.FromHex("#D63E3A"), 0.90f);
        }
    }

    public static string SanitizeBitmapAscii(string text) =>
        text.Replace('—', '-').Replace('–', '-').Replace('•', '|').Replace('×', 'x').Replace('©', 'c').Replace('→', '>');

    private static Texture2D? SelectPoseTexture(FighterSpriteSet? set, FighterActionState state, float animClock, float walkCycleClock)
    {
        if (set == null) return null;
        return state switch
        {
            FighterActionState.Walk or FighterActionState.Run => set.GetWalkFrame(walkCycleClock),
            FighterActionState.Light1 or FighterActionState.Light2 or FighterActionState.Grab => set.AttackFrame ?? set.GetIdleFrame(animClock),
            FighterActionState.Light3 or FighterActionState.Heavy => set.HeavyFrame ?? set.AttackFrame ?? set.GetIdleFrame(animClock),
            FighterActionState.Special or FighterActionState.Ultimate or FighterActionState.SynergyFinisher => set.SpecialFrame ?? set.HeavyFrame ?? set.AttackFrame,
            FighterActionState.Jump or FighterActionState.AirAttack => set.JumpFrame ?? set.SpecialFrame ?? set.GetIdleFrame(animClock),
            FighterActionState.Block or FighterActionState.ParryFlash => set.BlockFrame ?? set.GetIdleFrame(animClock),
            FighterActionState.Hurt or FighterActionState.Knockdown => set.HurtFrame ?? set.GetIdleFrame(animClock),
            _ => set.GetIdleFrame(animClock)
        };
    }
}
