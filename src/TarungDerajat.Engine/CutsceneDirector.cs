using System.Numerics;
using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;
using TarungDerajat.Core.Data;

namespace TarungDerajat.Engine;

/// <summary>
/// Renders animated Opening Story ("GEGER JAGAT") and In-Game Chapter/Boss Story Cutscenes
/// with Ken Burns camera pans, lightning flashes, floating Merapi embers, character portrait entrance,
/// and smooth typewriter subtitle reveal.
/// </summary>
public sealed class CutsceneDirector
{
    private IReadOnlyList<CutsceneBeat> _beats = [];
    private int _beatIndex;
    private float _beatTime;
    private float _totalTime;
    private bool _finished = true;

    public bool IsActive => !_finished && _beats.Count > 0;
    public int CurrentBeatIndex => _beatIndex;
    public int TotalBeats => _beats.Count;
    public CutsceneBeat? CurrentBeat => IsActive && _beatIndex < _beats.Count ? _beats[_beatIndex] : null;

    public float CurrentBeatProgress =>
        CurrentBeat is { } b && b.DurationSeconds > 0f ? Math.Clamp(_beatTime / b.DurationSeconds, 0f, 1f) : 1f;

    public string VisibleNarrationText
    {
        get
        {
            if (CurrentBeat is not { } b) return "";
            string full = Strings.T(b.Narration);
            int chars = (int)Math.Clamp(_beatTime * 46f, 0, full.Length);
            return full[..chars];
        }
    }

    public void Play(IReadOnlyList<CutsceneBeat> beats)
    {
        _beats = beats;
        _beatIndex = 0;
        _beatTime = 0f;
        _totalTime = 0f;
        _finished = beats.Count == 0;
    }

    public void AdvanceOrSkipBeat()
    {
        if (!IsActive) return;
        if (_beatIndex + 1 < _beats.Count)
        {
            _beatIndex++;
            _beatTime = 0f;
        }
        else
        {
            _finished = true;
        }
    }

    public void SkipAll() => _finished = true;

    public void Update(float dt)
    {
        if (!IsActive) return;
        _totalTime += dt;
        _beatTime += dt;
        if (CurrentBeat is { } b && _beatTime >= b.DurationSeconds)
        {
            AdvanceOrSkipBeat();
        }
    }

    public void Draw(SpriteBatch batch, AssetRegistry assets, int width, int height, bool drawInCanvasCaption)
    {
        if (CurrentBeat is not { } beat) return;

        // Smooth Ken Burns slow zoom & horizontal pan over Rodin MCP artwork
        float t = CurrentBeatProgress;
        float smoothT = t * t * (3f - 2f * t);
        var bg = assets.GetCutscene(beat.BackgroundKey);

        if (bg != null)
        {
            float zoom = 1.02f + smoothT * 0.08f;
            float drawW = width * zoom;
            float drawH = height * zoom;
            float panX = -((drawW - width) * smoothT);
            float panY = -((drawH - height) * 0.45f);
            batch.Draw(new TextureRegion(bg), new Rect(panX, panY, drawW, drawH), Color.White, 0.05f);
        }
        else
        {
            batch.FillRect(new Rect(0, 0, width, height), Color.FromHex("#0D0B0E"), 0.05f);
        }

        // Cinematic letterbox bars
        batch.FillRect(new Rect(0, 0, width, 42), new Color(10, 8, 12, 228), 0.55f);
        batch.FillRect(new Rect(0, height - 118, width, 118), new Color(10, 8, 12, 232), 0.55f);
        Color accent = ColorFromArgbHex(beat.AccentColorHex);
        batch.FillRect(new Rect(0, height - 118, width, 2), accent.WithAlpha((byte)180), 0.56f);

        // Speaking character animated sprite entrance on right flank
        if (!string.IsNullOrEmpty(beat.SpeakerSpriteKey))
        {
            var fighterSet = assets.GetFighter(beat.SpeakerSpriteKey);
            var frame = fighterSet?.GetIdleFrame(_totalTime);
            if (frame != null)
            {
                float slide = 1f - MathF.Pow(1f - Math.Clamp(_beatTime * 2.8f, 0f, 1f), 3f);
                float sx = width - 260f + (1f - slide) * 120f;
                float sy = height - 295f;
                batch.Draw(new TextureRegion(frame), new Rect(sx, sy, 230, 230),
                    Color.White.WithAlpha((byte)(slide * 255)), 0.52f);
            }
        }

        // Geger Jagat procedural lightning streaks
        if (beat.LightningFlash)
        {
            float cycle = _totalTime % 2.4f;
            if (cycle < 0.16f)
            {
                byte flashA = (byte)(95 * (1f - cycle / 0.16f));
                batch.FillRect(new Rect(0, 0, width, height), accent.WithAlpha(flashA), 0.65f);
                Vector2 p0 = new(width * 0.62f, 40f);
                Vector2 p1 = new(width * 0.57f, 155f);
                Vector2 p2 = new(width * 0.64f, 240f);
                Vector2 p3 = new(width * 0.54f, 390f);
                batch.DrawLine(p0, p1, Color.White, 3.5f, 0.66f);
                batch.DrawLine(p1, p2, accent, 3.0f, 0.66f);
                batch.DrawLine(p2, p3, Color.White, 2.5f, 0.66f);
            }
        }

        // Floating volcanic embers
        if (beat.EmberParticles)
        {
            for (int i = 0; i < 24; i++)
            {
                float seed = i * 47.3f;
                float ex = ((seed * 19f + _totalTime * (28f + (i % 5) * 9f)) % (width + 40)) - 20f;
                float ey = height - (((seed * 13f + _totalTime * (42f + (i % 4) * 14f)) % height));
                float r = 1.6f + (i % 3) * 1.0f;
                batch.FillCircle(new Vector2(ex, ey), r, accent.WithAlpha((byte)190), 0.50f);
            }
        }

        // Optional in-canvas caption (for standalone / headless screenshot mode)
        if (drawInCanvasCaption)
        {
            string headline = StageAndCombatRenderer.SanitizeBitmapAscii(Strings.T(beat.Headline));
            batch.DrawStringShadowed(BitmapFont.Default, headline, new Vector2(36, height - 102), accent, 2.0f, Color.FromHex("#0A080C"));

            string text = StageAndCombatRenderer.SanitizeBitmapAscii(VisibleNarrationText);
            DrawWrappedText(batch, text, 36, height - 70, 74, Color.FromHex("#F3ECE1"), 1.35f);

            // Beat progress bar
            float barW = (width - 72f) * CurrentBeatProgress;
            batch.FillRect(new Rect(36, height - 18, width - 72, 4), new Color(255, 255, 255, 35), 0.7f);
            batch.FillRect(new Rect(36, height - 18, barW, 4), accent, 0.71f);
        }

        // Fade-in between acts
        if (_beatTime < 0.45f)
        {
            int fadeA = (int)(255 * (1f - _beatTime / 0.45f));
            batch.FillRect(new Rect(0, 0, width, height), new Color(10, 8, 12, fadeA), 0.90f);
        }
    }

    private static void DrawWrappedText(SpriteBatch batch, string text, float x, float y, int maxCharsPerLine, Color color, float scale)
    {
        if (string.IsNullOrEmpty(text)) return;
        int start = 0;
        float cy = y;
        while (start < text.Length)
        {
            int len = Math.Min(maxCharsPerLine, text.Length - start);
            if (start + len < text.Length)
            {
                int lastSpace = text.LastIndexOf(' ', start + len, len);
                if (lastSpace > start) len = lastSpace - start;
            }
            batch.DrawStringShadowed(BitmapFont.Default, text.AsSpan(start, len), new Vector2(x, cy), color, scale, Color.FromHex("#0A080C"));
            start += len;
            while (start < text.Length && text[start] == ' ') start++;
            cy += 17f;
        }
    }

    public static Color ColorFromArgbHex(uint hex) =>
        new((byte)((hex >> 16) & 0xFF), (byte)((hex >> 8) & 0xFF), (byte)(hex & 0xFF), (byte)((hex >> 24) & 0xFF));
}
