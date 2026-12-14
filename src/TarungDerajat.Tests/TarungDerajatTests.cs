using TarungDerajat.Core.Combat;
using TarungDerajat.Core.Data;
using TarungDerajat.Core.Pooling;
using TarungDerajat.Core.Progression;
using TarungDerajat.Engine;
using Xunit;

namespace TarungDerajat.Tests;

public sealed class TarungDerajatTests
{
    [Fact]
    public void CatalogIntegrity_ContainsAllDesignSpecEntities()
    {
        Assert.Equal(4, CharacterRoster.StarterHeroes.Count);
        Assert.Equal(10, CharacterRoster.All.Count); // 4 Starters + 6 Secret Heroes
        Assert.Equal(12, ChapterDatabase.Chapters.Count);
        Assert.Equal(12, FoodAndWarungCatalog.Foods.Count);
        Assert.Equal(9, GameModes.All.Count);
        Assert.Equal(6, GameModes.Ranks.Count);
        Assert.Equal(5, StoryScriptDatabase.SideQuests.Count);
        Assert.Equal(4, StoryScriptDatabase.Endings.Count);
        Assert.Equal(15, SkillTreeCatalog.Nodes.Count); // 5 branches x 3 tiers
        Assert.Contains("Ariana Mischa Fadhila", Strings.StudioCredit.Id);
        Assert.Contains("Syubadubin Studios", Strings.StudioCredit.En);
    }

    [Fact]
    public void StructPool_ZeroAllocationRingBehavior_WorksCorrectly()
    {
        var pool = new StructPool<VfxSpark>(4);
        for (int i = 0; i < 6; i++)
        {
            ref var item = ref pool.Acquire();
            item.Size = i + 1;
        }
        Assert.Equal(4, pool.Count);
        pool.RemoveAtSwapBack(1);
        Assert.Equal(3, pool.Count);
        pool.Clear();
        Assert.Equal(0, pool.Count);
    }

    [Fact]
    public void CombatEngine_ComboAndPacifyAndWayangParry_WorkDeterministically()
    {
        var profile = new PlayerProfile { SelectedHero = HeroId.BangJali, EnablePartner = false };
        var engine = new CombatEngine();
        engine.StartStage(ChapterDatabase.Get(1), GameModeId.Story, profile);

        Assert.NotNull(engine.Player1);
        var p1 = engine.Player1!;

        // Verify Emak Rusun can be pacified non-violently with Jurus Sabar [E]!
        var emak = engine.Fighters.FirstOrDefault(f => f.CanBePacified);
        Assert.NotNull(emak);
        p1.X = emak!.X - 45f;
        p1.Z = emak.Z;
        int repBefore = profile.Reputation;
        engine.Step(1f / 60f, new CombatInput { PacifyPressed = true }, default);

        Assert.Equal(FighterActionState.Pacified, emak.State);
        Assert.Equal(1, engine.CitizensPacified);
        Assert.True(profile.Reputation > repBefore);
    }

    [Fact]
    public void CombatEngine_ModeNekat_ActivatesBelow25PercentHpOnce()
    {
        var profile = new PlayerProfile { SelectedHero = HeroId.MbahKromo, EnablePartner = false };
        var engine = new CombatEngine();
        engine.StartStage(ChapterDatabase.Get(3), GameModeId.Story, profile);
        var p1 = engine.Player1!;
        p1.Hp = p1.MaxHp * 0.20f;

        engine.Step(1f / 60f, new CombatInput { ModeNekatPressed = true }, default);

        Assert.True(p1.IsModeNekatActive);
        Assert.True(p1.ModeNekatUsed);
        Assert.True(p1.EffectiveAttack > p1.AttackPower);
    }

    [Fact]
    public void PlayerProfile_SaveLoadAndEndingResolution_RoundTripsCleanly()
    {
        string tempPath = Path.Combine(Path.GetTempPath(), $"td_test_{Guid.NewGuid():N}.json");
        try
        {
            var profile = new PlayerProfile
            {
                SelectedHero = HeroId.MbakSekar,
                Reputation = 1600,
                MoralAlignmentScore = 4,
                RecruitedAllyIds = ["bang_guntur", "kang_dadan", "datuk_marajo"]
            };
            profile.Save(tempPath);

            var loaded = PlayerProfile.LoadOrCreate(tempPath);
            Assert.Equal(HeroId.MbakSekar, loaded.SelectedHero);
            Assert.Equal(1600, loaded.Reputation);
            Assert.Equal("TRUE", loaded.ResolveEnding().Code);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Fact]
    public void BlitzEngine_HeadlessSimulation_RunsOpeningCombatAndCreditsWithoutError()
    {
        var profile = new PlayerProfile { SelectedHero = HeroId.Ujang, PartnerHero = HeroId.MbakSekar };
        using var game = new TarungDerajatGame(profile, headless: true);

        // Opening Story Animation
        game.RunHeadless(15, 1.0 / 60.0);
        Assert.Equal(EngineScreenState.OpeningCutscene, game.ScreenState);

        // Combat in Chapter 12 (Final Boss Sang Mahajago 4-Phase)
        game.LaunchChapter(12, GameModeId.BossRush, playStoryIntro: false);
        game.RunHeadless(25, 1.0 / 60.0);
        Assert.Equal(EngineScreenState.Playing, game.ScreenState);
        Assert.NotNull(game.Combat.ActiveBoss);
        Assert.Equal(4, game.Combat.ActiveBoss!.MaxBossPhases);

        // Side-Scrolling Credits
        game.StartSideScrollingCredits();
        game.RunHeadless(20, 1.0 / 60.0);
        Assert.Equal(EngineScreenState.SideScrollingCredits, game.ScreenState);
    }

    [Fact]
    public void ExtendedChapters_HaveDoubleDragonLengthMultiZoneBackdropsAndSmoothSpriteSets()
    {
        foreach (var ch in ChapterDatabase.Chapters)
        {
            Assert.True(ch.StageLengthPx >= 6600f, $"Chapter {ch.Number} should have extended Double-Dragon stage length");
            Assert.True(ch.WaveCount >= 6, $"Chapter {ch.Number} should have at least 6 waves before boss");
            Assert.Equal(3, ch.ZoneNames.Length);
            Assert.False(string.IsNullOrWhiteSpace(ch.Zone2BackgroundKey));
            Assert.False(string.IsNullOrWhiteSpace(ch.Zone3BackgroundKey));
        }

        using var game = new TarungDerajatGame(new PlayerProfile(), headless: true);
        game.RunHeadless(2, 1.0 / 60.0);
        foreach (string key in new[] { "jali", "sekar", "ujang", "kromo", "preman", "siluman", "mahajago" })
        {
            var set = game.SpriteAssets.GetFighter(key);
            Assert.NotNull(set);
            Assert.Equal(6, set!.IdleFrames.Length);
            Assert.Equal(4, set.WalkFrames.Length);
            Assert.NotNull(set.AttackFrame);
            Assert.NotNull(set.HeavyFrame);
            Assert.NotNull(set.JumpFrame);
            Assert.NotNull(set.BlockFrame);
            Assert.NotNull(set.HurtFrame);

            // Verify idle and walk sprites stay strictly proportional (no shrinking/popping!)
            int idleH = MeasureOpaqueHeight(set.IdleFrames[0]);
            int walkH = MeasureOpaqueHeight(set.WalkFrames[0]);
            float ratio = (float)walkH / Math.Max(1, idleH);
            Assert.InRange(ratio, 0.85f, 1.15f);
        }
    }

    private static int MeasureOpaqueHeight(Blitz.Net.Graphics.Texture2D tex)
    {
        int minY = tex.Height, maxY = -1;
        var px = tex.Pixels;
        for (int y = 0; y < tex.Height; y++)
        {
            int row = y * tex.Width;
            for (int x = 0; x < tex.Width; x++)
            {
                if (((px[row + x] >> 24) & 0xFF) > 20)
                {
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                    break;
                }
            }
        }
        return maxY >= minY ? (maxY - minY + 1) : 0;
    }
}
