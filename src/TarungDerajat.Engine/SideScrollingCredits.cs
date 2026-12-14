using System.Numerics;
using Blitz.Net.Graphics;
using Blitz.Net.Mathematics;
using TarungDerajat.Core.Data;

namespace TarungDerajat.Engine;

/// <summary>
/// Cinematic Side-Scrolling Credits sequence featuring a live animated Nusantara street parade
/// of the 4 champions and smoothly scrolling horizontal plaques crediting:
/// "Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios".
/// </summary>
public sealed class SideScrollingCredits
{
    private readonly record struct CreditCard(string RoleId, string RoleEn, string MainLine, string SubLine, uint AccentHex);

    private static readonly CreditCard[] Cards =
    [
        new("KREATOR & SUTRADARA", "CREATOR & DIRECTOR",
            "Ariana Mischa Fadhila",
            "Syubadubin Studios",
            0xFFE8AA3D),

        new("DIPERSEMBAHKAN OLEH", "PRESENTED BY",
            "SYUBADUBIN STUDIOS",
            "Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios",
            0xFFD63E3A),

        new("EMPAT JAGOAN NUSANTARA", "THE FOUR CHAMPIONS",
            "Bang Jali • Mbak Sekar • Ujang • Mbah Kromo",
            "Satu Nusantara, Seribu Jagoan, Sejuta Jurus!",
            0xFF2FB588),

        new("12 WILAYAH PETUALANGAN", "12 ARCHIPELAGO CHAPTERS",
            "Jakarta → Pasundan → Merapi → Jogja → Bali → Papua → Pulau Terlarang",
            "Dari Gang Sempit Sampai Ujung Nusantara!",
            0xFFE8AA3D),

        new("TEKNOLOGI & ENGINE", "TECHNOLOGY & ENGINE",
            ".NET 10 + Avalonia UI + Blitz.Net 1.0",
            "Rodin MCP (GPT Image Flare) • sprite-gen Keyframe Pipeline • OpenAL",
            0xFF38BDF8),

        new("TERIMA KASIH TELAH BERMAIN!", "THANK YOU FOR PLAYING!",
            "TARUNG DERAJAT: LEGENDA JAGOAN NUSANTARA",
            "Copyright © 2026 Syubadubin Studios — Ariana Mischa Fadhila",
            0xFFE8AA3D)
    ];

    private float _elapsed;

    public float Elapsed => _elapsed;

    public void Reset() => _elapsed = 0f;

    public void Update(float dt) => _elapsed += dt;

    public void Draw(SpriteBatch batch, AssetRegistry assets, int width, int height)
    {
        // Continuously side-scrolling Nusantara night skyline panorama
        var bg = assets.GetBackground("ch01_jakarta_alley") ?? assets.GetBackground("ch04_jogja_malioboro");
        float scroll = (_elapsed * 68f) % width;
        if (bg != null)
        {
            batch.Draw(new TextureRegion(bg), new Rect(-scroll, 0, width, height), Color.White, 0.05f);
            batch.Draw(new TextureRegion(bg), new Rect(width - scroll, 0, width, height), Color.White, 0.05f);
        }
        else
        {
            batch.FillRect(new Rect(0, 0, width, height), Color.FromHex("#0D0B0E"), 0.05f);
        }

        // Warm obsidian cinema grade veil
        batch.FillRect(new Rect(0, 0, width, height), new Color(13, 11, 14, 155), 0.12f);

        // Top & bottom subtle gold framing hairlines
        batch.FillRect(new Rect(0, 0, width, 44), new Color(11, 9, 13, 225), 0.25f);
        batch.FillRect(new Rect(0, 44, width, 2), Color.FromHex("#E8AA3D").WithAlpha((byte)140), 0.26f);
        batch.DrawStringShadowed(BitmapFont.Default,
            StageAndCombatRenderer.SanitizeBitmapAscii(Strings.T("KREDIT - TARUNG DERAJAT: LEGENDA JAGOAN NUSANTARA", "CREDITS - TARUNG DERAJAT: LEGEND OF THE ARCHIPELAGO CHAMPIONS")),
            new Vector2(28, 16), Color.FromHex("#E8AA3D"), 1.6f, Color.FromHex("#0A080C"));

        // Side-scrolling horizontal Double-Bezel credit plaques across upper-middle band!
        float cardWidth = 520f;
        float spacing = 590f;
        float totalTrack = Cards.Length * spacing + width;
        float trackOffset = (_elapsed * 118f) % totalTrack;

        for (int i = 0; i < Cards.Length; i++)
        {
            float cx = width + i * spacing - trackOffset;
            if (cx + cardWidth < -40f || cx > width + 40f) continue;

            var card = Cards[i];
            Color accent = CutsceneDirector.ColorFromArgbHex(card.AccentHex);

            // Outer bezel shell (Double-Bezel architecture)
            batch.FillRect(new Rect(cx, 92, cardWidth, 148), new Color(34, 29, 38, 225), 0.35f);
            batch.DrawRect(new Rect(cx, 92, cardWidth, 148), accent.WithAlpha((byte)140), 1.5f, 0.36f);

            // Inner machined core
            batch.FillRect(new Rect(cx + 8, 100, cardWidth - 16, 132), new Color(20, 17, 23, 240), 0.37f);
            batch.FillRect(new Rect(cx + 8, 100, cardWidth - 16, 3), accent, 0.38f);

            string role = StageAndCombatRenderer.SanitizeBitmapAscii(Strings.T(card.RoleId, card.RoleEn));
            batch.DrawStringShadowed(BitmapFont.Default, role, new Vector2(cx + 24, 118), accent, 1.35f, Color.FromHex("#0A080C"));
            batch.DrawStringShadowed(BitmapFont.Default, StageAndCombatRenderer.SanitizeBitmapAscii(card.MainLine), new Vector2(cx + 24, 148), Color.FromHex("#F3ECE1"), 2.15f, Color.FromHex("#0A080C"));
            batch.DrawStringShadowed(BitmapFont.Default, StageAndCombatRenderer.SanitizeBitmapAscii(card.SubLine), new Vector2(cx + 24, 194), Color.FromHex("#B8AEA2"), 1.3f, Color.FromHex("#0A080C"));
        }

        // Animated parade of the 4 Heroes walking/posing along the lower Nusantara street!
        string[] parade = ["jali", "sekar", "ujang", "kromo"];
        string[] labels = ["BANG JALI", "MBAK SEKAR", "UJANG", "MBAH KROMO"];

        for (int i = 0; i < parade.Length; i++)
        {
            var set = assets.GetFighter(parade[i]);
            var tex = set?.GetWalkFrame(_elapsed * 7.5f + i * 1.15f);
            float hx = 132f + i * 215f;
            float bob = MathF.Abs(MathF.Sin((_elapsed * 7.5f + i * 1.15f) * MathF.PI * 0.5f)) * 2.5f;
            float hy = 294f - bob;

            // Ground shadow
            batch.FillCircle(new Vector2(hx + 78, 462), 32, new Color(8, 6, 10, 130), 0.40f);
            if (tex != null)
            {
                batch.Draw(new TextureRegion(tex), new Rect(hx, hy, 165, 165), Color.White, 0.45f);
            }
            batch.DrawStringShadowed(BitmapFont.Default, labels[i], new Vector2(hx + 34, 474), Color.FromHex("#E8AA3D"), 1.25f, Color.FromHex("#0A080C"));
        }

        // Persistent studio credit ribbon at very bottom
        batch.FillRect(new Rect(0, height - 32, width, 32), new Color(11, 9, 13, 238), 0.60f);
        batch.DrawStringShadowed(BitmapFont.Default,
            StageAndCombatRenderer.SanitizeBitmapAscii(Strings.T(Strings.StudioCredit) + "   |   [ESC] " + Strings.T("Kembali ke Menu", "Return to Menu")),
            new Vector2(28, height - 22), Color.FromHex("#F3ECE1"), 1.25f, Color.FromHex("#0A080C"));
    }
}
