using Blitz.Net.Graphics;

namespace TarungDerajat.Engine;

public sealed class FighterSpriteSet
{
    public Texture2D[] IdleFrames { get; init; } = [];
    public Texture2D[] WalkFrames { get; init; } = [];
    public Texture2D? AttackFrame { get; init; }
    public Texture2D? HeavyFrame { get; init; }
    public Texture2D? SpecialFrame { get; init; }
    public Texture2D? JumpFrame { get; init; }
    public Texture2D? BlockFrame { get; init; }
    public Texture2D? HurtFrame { get; init; }
    public Texture2D? ShadowFrame { get; init; }

    public Texture2D? GetIdleFrame(float animClock)
    {
        if (IdleFrames.Length == 0) return null;
        int idx = (int)(animClock * 7.5f) % IdleFrames.Length;
        return IdleFrames[idx < 0 ? 0 : idx];
    }

    public Texture2D? GetWalkFrame(float walkCycleClock)
    {
        if (WalkFrames.Length == 0) return GetIdleFrame(walkCycleClock);
        int idx = (int)MathF.Floor(walkCycleClock) % WalkFrames.Length;
        if (idx < 0) idx += WalkFrames.Length;
        return WalkFrames[idx];
    }
}

/// <summary>
/// Loads and caches Rodin MCP generated 2D art and sprite-gen processed keyframe animations:
/// - 6-frame smooth breathing idle cycles (sprite-gen breathe)
/// - 4-frame anatomical walk cycles (sprite-gen slice-sheet)
/// - Dedicated Light, Heavy, Special, Jump, Block/Parry, and Hurt reaction frames
/// - Seamlessly quilted multi-zone stage backgrounds (sprite-gen background-tile)
/// </summary>
public sealed class AssetRegistry
{
    private readonly Dictionary<string, Texture2D> _backgrounds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Texture2D> _cutscenes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, FighterSpriteSet> _fighters = new(StringComparer.OrdinalIgnoreCase);

    public string AssetsRoot { get; private set; } = "";
    public bool IsLoaded { get; private set; }

    public void LoadAll()
    {
        if (IsLoaded) return;
        AssetsRoot = ResolveAssetsRoot();

        LoadScaledImage(_cutscenes, "opening_geger_jagat", Path.Combine(AssetsRoot, "cutscenes", "opening_geger_jagat.png"), 960, 540);
        LoadScaledImage(_cutscenes, "opening_lingkar_hitam", Path.Combine(AssetsRoot, "cutscenes", "opening_lingkar_hitam.png"), 960, 540);
        LoadScaledImage(_cutscenes, "opening_heroes_assemble", Path.Combine(AssetsRoot, "cutscenes", "opening_heroes_assemble.png"), 960, 540);
        LoadScaledImage(_cutscenes, "title_backdrop", Path.Combine(AssetsRoot, "cutscenes", "title_backdrop.png"), 960, 540);

        string[] bgKeys =
        [
            "ch01_jakarta_alley",
            "ch01_jakarta_pasar_terminal",
            "ch01_jakarta_pelabuhan",
            "ch02_bandung_rain",
            "ch04_jogja_malioboro",
            "ch04_jogja_parangtritis",
            "ch12_pulau_terlarang"
        ];
        foreach (string key in bgKeys)
        {
            // Prefer sprite-gen background-tile quilted seamless version when present!
            string tiledPath = Path.Combine(AssetsRoot, "backgrounds", $"{key}_tiled.png");
            string rawPath = Path.Combine(AssetsRoot, "backgrounds", $"{key}.png");
            string chosen = File.Exists(tiledPath) ? tiledPath : rawPath;
            LoadScaledImage(_backgrounds, key, chosen, 960, 540);
        }

        string[] fighterKeys = ["jali", "sekar", "ujang", "kromo", "preman", "siluman", "mahajago"];
        foreach (string key in fighterKeys)
        {
            _fighters[key] = LoadFighterSet(key);
        }

        IsLoaded = true;
    }

    public Texture2D? GetBackground(string key) =>
        _backgrounds.TryGetValue(key, out var tex) ? tex : _backgrounds.Values.FirstOrDefault();

    public Texture2D? GetCutscene(string key) =>
        _cutscenes.TryGetValue(key, out var tex) ? tex : GetBackground(key);

    public FighterSpriteSet? GetFighter(string key) =>
        _fighters.TryGetValue(key, out var set) ? set : _fighters.Values.FirstOrDefault();

    public string ResolveFilePath(params string[] relativeParts)
    {
        if (string.IsNullOrEmpty(AssetsRoot)) AssetsRoot = ResolveAssetsRoot();
        var all = new string[relativeParts.Length + 1];
        all[0] = AssetsRoot;
        Array.Copy(relativeParts, 0, all, 1, relativeParts.Length);
        return Path.Combine(all);
    }

    private FighterSpriteSet LoadFighterSet(string key)
    {
        string dir = Path.Combine(AssetsRoot, "sprites", key);

        // 1. 6-frame breathing idle loop (sprite-gen breathe)
        var idleList = LoadSequence(Path.Combine(dir, "idle_loop"), 210, 210);
        if (idleList.Count == 0)
        {
            var fallbackIdle = TryLoadScaled(Path.Combine(dir, "idle.png"), 210, 210);
            if (fallbackIdle != null) idleList.Add(fallbackIdle);
        }

        // 2. 4-frame anatomical walk cycle (sprite-gen slice-sheet walk_00..03)
        var walkList = LoadSequence(Path.Combine(dir, "walk_loop"), 210, 210);
        if (walkList.Count == 0)
        {
            var singleWalk = TryLoadScaled(Path.Combine(dir, "walk.png"), 210, 210);
            if (singleWalk != null) walkList.Add(singleWalk);
        }

        // 3. Dedicated combat & reaction frames (sprite-gen slice-sheet combat/)
        string combatDir = Path.Combine(dir, "combat");
        var attack = TryLoadScaled(Path.Combine(dir, "attack.png"), 210, 210);
        var special = TryLoadScaled(Path.Combine(dir, "special.png"), 210, 210);
        var heavy = TryLoadScaled(Path.Combine(combatDir, "heavy.png"), 210, 210) ?? attack;
        var jump = TryLoadScaled(Path.Combine(combatDir, "jump.png"), 210, 210) ?? special;
        var block = TryLoadScaled(Path.Combine(combatDir, "block.png"), 210, 210) ?? idleList.FirstOrDefault();
        // Preman & Siluman have their dedicated stagger recoil frame in special.png when combat/hurt.png is absent
        var hurt = TryLoadScaled(Path.Combine(combatDir, "hurt.png"), 210, 210)
                   ?? (key is "preman" or "siluman" ? special : idleList.FirstOrDefault());

        return new FighterSpriteSet
        {
            IdleFrames = idleList.ToArray(),
            WalkFrames = walkList.ToArray(),
            AttackFrame = attack,
            HeavyFrame = heavy,
            SpecialFrame = special,
            JumpFrame = jump,
            BlockFrame = block,
            HurtFrame = hurt,
            ShadowFrame = TryLoadScaled(Path.Combine(dir, "shadow", "shadow.png"), 170, 56)
        };
    }

    private static List<Texture2D> LoadSequence(string folder, int w, int h)
    {
        var list = new List<Texture2D>(8);
        if (!Directory.Exists(folder)) return list;
        var files = Directory.GetFiles(folder, "*.png");
        Array.Sort(files, StringComparer.OrdinalIgnoreCase);
        foreach (string file in files)
        {
            var tex = TryLoadScaled(file, w, h);
            if (tex != null) list.Add(tex);
        }
        return list;
    }

    private void LoadScaledImage(Dictionary<string, Texture2D> target, string key, string path, int w, int h)
    {
        var tex = TryLoadScaled(path, w, h);
        if (tex != null) target[key] = tex;
    }

    private static Texture2D? TryLoadScaled(string path, int maxW, int maxH)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var raw = Texture2D.LoadPng(path);
            if (raw.Width == maxW && raw.Height == maxH) return raw;
            return ResizeBilinear(raw, maxW, maxH);
        }
        catch
        {
            return null;
        }
    }

    private static Texture2D ResizeBilinear(Texture2D src, int dstW, int dstH)
    {
        var dst = new Texture2D(dstW, dstH) { Name = src.Name };
        var srcPx = src.Pixels;
        var dstPx = dst.Pixels;
        int sw = src.Width;
        int sh = src.Height;
        float xRatio = (float)(sw - 1) / Math.Max(1, dstW - 1);
        float yRatio = (float)(sh - 1) / Math.Max(1, dstH - 1);

        for (int y = 0; y < dstH; y++)
        {
            float sy = y * yRatio;
            int y0 = (int)sy;
            int y1 = Math.Min(y0 + 1, sh - 1);
            float fy = sy - y0;
            int row0 = y0 * sw;
            int row1 = y1 * sw;
            int dstRow = y * dstW;

            for (int x = 0; x < dstW; x++)
            {
                float sx = x * xRatio;
                int x0 = (int)sx;
                int x1 = Math.Min(x0 + 1, sw - 1);
                float fx = sx - x0;

                uint c00 = srcPx[row0 + x0];
                uint c10 = srcPx[row0 + x1];
                uint c01 = srcPx[row1 + x0];
                uint c11 = srcPx[row1 + x1];

                float w00 = (1f - fx) * (1f - fy);
                float w10 = fx * (1f - fy);
                float w01 = (1f - fx) * fy;
                float w11 = fx * fy;

                byte r = (byte)Math.Clamp((c00 & 0xFF) * w00 + (c10 & 0xFF) * w10 + (c01 & 0xFF) * w01 + (c11 & 0xFF) * w11, 0, 255);
                byte g = (byte)Math.Clamp(((c00 >> 8) & 0xFF) * w00 + ((c10 >> 8) & 0xFF) * w10 + ((c01 >> 8) & 0xFF) * w01 + ((c11 >> 8) & 0xFF) * w11, 0, 255);
                byte b = (byte)Math.Clamp(((c00 >> 16) & 0xFF) * w00 + ((c10 >> 16) & 0xFF) * w10 + ((c01 >> 16) & 0xFF) * w01 + ((c11 >> 16) & 0xFF) * w11, 0, 255);
                byte a = (byte)Math.Clamp(((c00 >> 24) & 0xFF) * w00 + ((c10 >> 24) & 0xFF) * w10 + ((c01 >> 24) & 0xFF) * w01 + ((c11 >> 24) & 0xFF) * w11, 0, 255);

                dstPx[dstRow + x] = (uint)(r | (g << 8) | (b << 16) | (a << 24));
            }
        }
        dst.MarkDirty();
        return dst;
    }

    private static string ResolveAssetsRoot()
    {
        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "assets"),
            Path.Combine(Environment.CurrentDirectory, "assets"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "assets")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "assets"))
        ];
        foreach (string c in candidates)
        {
            if (Directory.Exists(c)) return c;
        }
        return candidates[0];
    }
}
