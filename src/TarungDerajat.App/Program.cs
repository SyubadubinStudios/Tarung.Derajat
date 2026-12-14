using Avalonia;
using TarungDerajat.Core.Combat;
using TarungDerajat.Core.Data;
using TarungDerajat.Core.Progression;
using TarungDerajat.Engine;

namespace TarungDerajat.App;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Automated headless gameplay & cutscene screenshot generator for README & docs!
        if (args.Length >= 1 && args[0].Equals("--screenshots", StringComparison.OrdinalIgnoreCase))
        {
            string outDir = args.Length >= 2 ? args[1] : Path.Combine(Environment.CurrentDirectory, "docs", "screenshots");
            CaptureHeadlessShowcaseScreenshots(outDir);
            return 0;
        }

        if (args.Length >= 1 && args[0].Equals("--ui-screenshots", StringComparison.OrdinalIgnoreCase))
        {
            App.UiScreenshotOutputDir = args.Length >= 2 ? args[1] : Path.Combine(Environment.CurrentDirectory, "docs", "screenshots");
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(Array.Empty<string>());
            return 0;
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        return 0;
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();

    /// <summary>
    /// Runs the genuine Blitz.Net engine headlessly to capture crisp 960x540 PNG screenshots
    /// of the Opening Story Animation, Jakarta Street Combat, Bandung Rain Combat,
    /// Pulau Terlarang Sang Mahajago Boss Fight, and Side-Scrolling Credits!
    /// </summary>
    private static void CaptureHeadlessShowcaseScreenshots(string outDir)
    {
        Directory.CreateDirectory(outDir);
        var profile = new PlayerProfile
        {
            SelectedHero = HeroId.BangJali,
            PartnerHero = HeroId.MbakSekar,
            EnablePartner = true,
            Language = GameLanguage.Indonesian,
            DynamicLightingEnabled = true,
            ShowDamageNumbers = true
        };

        using var game = new TarungDerajatGame(profile, headless: true);
        game.DrawInCanvasOverlays = true;

        // 1. Opening Story Animation — Act I (Geger Jagat) & Act III (Four Champions)
        game.RunHeadless(90, 1.0 / 60.0);
        game.SaveScreenshot(Path.Combine(outDir, "01_opening_story_geger_jagat.png"));

        game.AdvanceCutscene();
        game.AdvanceCutscene();
        game.RunHeadless(100, 1.0 / 60.0);
        game.SaveScreenshot(Path.Combine(outDir, "02_opening_four_champions.png"));

        // 2. Chapter 1: Jakarta Street Beat-'Em-Up Action (live combos + VFX + HUD!)
        game.LaunchChapter(1, GameModeId.CoopStory, playStoryIntro: false);
        for (int f = 0; f < 130; f++)
        {
            game.Input.SetKey(Blitz.Net.Input.Keys.D, f < 75);
            game.Input.SetKey(Blitz.Net.Input.Keys.J, f is 80 or 92 or 104);
            game.Input.SetKey(Blitz.Net.Input.Keys.U, f == 114);
            game.Tick(1.0 / 60.0);
        }
        game.Input.ReleaseAll();
        // Trigger an extra juicy spark & callout for peak action frame
        if (game.Combat.Player1 is { } p1)
        {
            game.Combat.SpawnBurst(p1.X + 74f, 74f, p1.Z, 22, 0xFFE8AA3D, 1);
            game.Combat.SpawnPopup(p1.X + 82f, 128f, p1.Z, "BUK!! RANTAI BOGEM!", 0xFFE8AA3D, 1.25f, true);
        }
        game.Tick(1.0 / 60.0);
        game.SaveScreenshot(Path.Combine(outDir, "03_gameplay_jakarta_combat.png"));

        // 3. Chapter 2: Bandung Rain — Ujang Drone Shock Action
        profile.SelectedHero = HeroId.Ujang;
        profile.PartnerHero = HeroId.MbahKromo;
        game.LaunchChapter(2, GameModeId.Story, playStoryIntro: false);
        for (int f = 0; f < 110; f++)
        {
            game.Input.SetKey(Blitz.Net.Input.Keys.D, f < 60);
            game.Input.SetKey(Blitz.Net.Input.Keys.U, f == 88);
            game.Tick(1.0 / 60.0);
        }
        game.Input.ReleaseAll();
        game.SaveScreenshot(Path.Combine(outDir, "04_gameplay_bandung_rain.png"));

        // 3b. Chapter 4: Yogyakarta Parangtritis Coast — Mbak Sekar Heavy & Walk Stride
        profile.SelectedHero = HeroId.MbakSekar;
        profile.PartnerHero = HeroId.BangJali;
        game.LaunchChapter(4, GameModeId.CoopStory, playStoryIntro: false);
        for (int f = 0; f < 105; f++)
        {
            game.Input.SetKey(Blitz.Net.Input.Keys.D, f < 70);
            game.Input.SetKey(Blitz.Net.Input.Keys.K, f == 88);
            game.Tick(1.0 / 60.0);
        }
        game.Input.ReleaseAll();
        if (game.Combat.Player1 is { } sekar)
            game.Combat.SpawnPopup(sekar.X + 65f, 128f, sekar.Z, "SELENDANG ANGIN!", 0xFFE8AA3D, 1.2f, true);
        game.Tick(1.0 / 60.0);
        game.SaveScreenshot(Path.Combine(outDir, "11_gameplay_jogja_malioboro_sekar.png"));

        // 4. Chapter 12: Pulau Terlarang — Final Boss Sang Mahajago (Boss Rush)
        profile.SelectedHero = HeroId.MbahKromo;
        profile.PartnerHero = HeroId.BangJali;
        game.LaunchChapter(12, GameModeId.BossRush, playStoryIntro: false);
        for (int f = 0; f < 145; f++)
        {
            game.Input.SetKey(Blitz.Net.Input.Keys.D, f < 65);
            game.Input.SetKey(Blitz.Net.Input.Keys.K, f == 110);
            game.Input.SetKey(Blitz.Net.Input.Keys.U, f == 132);
            game.Tick(1.0 / 60.0);
        }
        game.Input.ReleaseAll();
        game.SaveScreenshot(Path.Combine(outDir, "05_boss_sang_mahajago.png"));

        // 5. Side-Scrolling Credits ("Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios")
        game.StartSideScrollingCredits();
        game.RunHeadless(320, 1.0 / 60.0);
        game.SaveScreenshot(Path.Combine(outDir, "06_side_scrolling_credits.png"));

        Console.WriteLine($"Captured 7 engine screenshots into: {outDir}");
    }
}
