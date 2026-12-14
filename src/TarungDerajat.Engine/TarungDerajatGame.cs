using Blitz.Net;
using Blitz.Net.Input;
using Blitz.Net.Mathematics;
using TarungDerajat.Core.Combat;
using TarungDerajat.Core.Data;
using TarungDerajat.Core.Progression;

namespace TarungDerajat.Engine;

public enum EngineScreenState
{
    OpeningCutscene,
    MenuBackdrop,
    ChapterCutscene,
    Playing,
    Paused,
    BossMoralChoice,
    StageSummary,
    SideScrollingCredits
}

/// <summary>
/// Main Blitz.Net Game class for Tarung Derajat: Legenda Jagoan Nusantara.
/// Hosted inside Avalonia via BlitzView (60 FPS locked fixed-step combat + live animations).
/// </summary>
public sealed class TarungDerajatGame : Game
{
    public const int LogicalWidth = 960;
    public const int LogicalHeight = 540;

    private readonly AssetRegistry _assets = new();
    private readonly NusantaraAudioEngine _audio = new();
    private readonly StageAndCombatRenderer _renderer = new();
    private readonly CutsceneDirector _cutscene = new();
    private readonly SideScrollingCredits _credits = new();
    private readonly bool _headlessMode;

    private bool _bossMusicTriggered;
    private bool _bossPhase2MusicTriggered;
    private int _pendingChapterNumber = 1;
    private GameModeId _pendingMode = GameModeId.Story;
    private bool _inCanvasHud;

    public CombatEngine Combat { get; } = new();
    public PlayerProfile Profile { get; private set; }
    public AssetRegistry SpriteAssets => _assets;
    public CutsceneDirector Cutscene => _cutscene;
    public EngineScreenState ScreenState { get; private set; } = EngineScreenState.OpeningCutscene;

    public bool DrawInCanvasOverlays
    {
        get => _inCanvasHud;
        set => _inCanvasHud = value;
    }

    public event Action<EngineScreenState>? ScreenStateChanged;

    public TarungDerajatGame(PlayerProfile? profile = null, bool headless = false)
        : base(new GameSettings
        {
            Title = "Tarung Derajat: Legenda Jagoan Nusantara — Syubadubin Studios",
            Width = LogicalWidth,
            Height = LogicalHeight,
            FixedUpdateHz = 60,
            ClearColor = Color.FromHex("#0D0B0E"),
            IntegerScaling = false
        })
    {
        Profile = profile ?? PlayerProfile.LoadOrCreate();
        Strings.CurrentLanguage = Profile.Language;
        _headlessMode = headless;
        _inCanvasHud = headless;
    }

    protected override void Initialize()
    {
        base.Initialize();
        _assets.LoadAll();
        _audio.Initialize(_headlessMode);
        _audio.ApplyVolumes(Profile.MasterVolume, Profile.MusicVolume, Profile.SfxVolume);

        // Start with the animated Opening Story ("GEGER JAGAT")!
        PlayOpeningCutscene();
    }

    public void PlayOpeningCutscene()
    {
        _cutscene.Play(StoryScriptDatabase.OpeningStory);
        SetScreenState(EngineScreenState.OpeningCutscene);
        _audio.PlayTheme("menu");
    }

    public void EnterMenuBackdrop()
    {
        _cutscene.SkipAll();
        Profile.HasSeenOpening = true;
        SetScreenState(EngineScreenState.MenuBackdrop);
        _audio.PlayTheme("menu");
    }

    public void LaunchChapter(int chapterNumber, GameModeId mode, bool playStoryIntro = true)
    {
        _pendingChapterNumber = Math.Clamp(chapterNumber, 1, 12);
        _pendingMode = mode;
        _bossMusicTriggered = false;
        _bossPhase2MusicTriggered = false;

        if (playStoryIntro && mode is GameModeId.Story or GameModeId.CoopStory)
        {
            _cutscene.Play(StoryScriptDatabase.GetChapterIntro(_pendingChapterNumber, Profile.SelectedHero));
            SetScreenState(EngineScreenState.ChapterCutscene);
            _audio.PlayTheme("menu");
        }
        else
        {
            BeginActiveCombat();
        }
    }

    public void BeginActiveCombat()
    {
        var chapter = ChapterDatabase.Get(_pendingChapterNumber);
        Combat.StartStage(chapter, _pendingMode, Profile);
        SetScreenState(EngineScreenState.Playing);
        _audio.PlayChapterTheme(chapter.Music, _pendingMode == GameModeId.BossRush, false);
    }

    public void StartSideScrollingCredits()
    {
        _credits.Reset();
        SetScreenState(EngineScreenState.SideScrollingCredits);
        _audio.PlayTheme("credits");
    }

    public void TogglePause()
    {
        if (ScreenState == EngineScreenState.Playing)
            SetScreenState(EngineScreenState.Paused);
        else if (ScreenState == EngineScreenState.Paused)
            SetScreenState(EngineScreenState.Playing);
    }

    public void AdvanceCutscene()
    {
        if (ScreenState is EngineScreenState.OpeningCutscene or EngineScreenState.ChapterCutscene)
        {
            _cutscene.AdvanceOrSkipBeat();
            CheckCutsceneCompletion();
        }
    }

    public void SkipCutscene()
    {
        if (ScreenState == EngineScreenState.OpeningCutscene)
            EnterMenuBackdrop();
        else if (ScreenState == EngineScreenState.ChapterCutscene)
            BeginActiveCombat();
    }

    public void ApplyMoralChoice(MoralChoiceOption option)
    {
        Profile.Reputation += option.ReputationDelta;
        Profile.MoralAlignmentScore += option.EndingAlignment;
        if (option.Id == "claim_turf") Profile.Rupiah += 40000;
        if (option.RecruitsAlly)
        {
            var ally = FoodAndWarungCatalog.Allies.FirstOrDefault(a => a.UnlockChapter <= Combat.Chapter.Number && !Profile.RecruitedAllyIds.Contains(a.Id));
            if (ally != null)
            {
                Profile.RecruitedAllyIds.Add(ally.Id);
                Profile.ActiveAllyId = ally.Id;
            }
            if (Combat.Chapter.Number == 1) Profile.UnlockedSecretHeroes.Add(HeroId.BangGuntur);
            if (Combat.Chapter.Number == 7) Profile.UnlockedSecretHeroes.Add(HeroId.SiUcok);
        }

        if (Combat.Chapter.Number == 12)
        {
            Profile.NewGamePlusUnlocked = true;
            var ending = Profile.ResolveEnding();
            if (ending.Code == "TRUE") Profile.UnlockedSecretHeroes.Add(HeroId.SangMahajago);
            if (ending.Code is "TRUE" or "A") Profile.UnlockedSecretHeroes.Add(HeroId.ProfesorGuntur);
        }

        Profile.Save();
        SetScreenState(EngineScreenState.StageSummary);
    }

    public void SyncAudioSettings()
    {
        Strings.CurrentLanguage = Profile.Language;
        _audio.ApplyVolumes(Profile.MasterVolume, Profile.MusicVolume, Profile.SfxVolume);
    }

    private void SetScreenState(EngineScreenState next)
    {
        if (ScreenState == next) return;
        ScreenState = next;
        ScreenStateChanged?.Invoke(next);
    }

    protected override void FixedUpdate(in GameTime time)
    {
        float dt = time.Delta;
        _renderer.Update(dt);

        switch (ScreenState)
        {
            case EngineScreenState.OpeningCutscene:
            case EngineScreenState.ChapterCutscene:
                if (Input.IsPressed(Keys.Space) || Input.IsPressed(Keys.Enter))
                    _cutscene.AdvanceOrSkipBeat();
                else if (Input.IsPressed(Keys.Escape))
                    SkipCutscene();
                _cutscene.Update(dt);
                CheckCutsceneCompletion();
                break;

            case EngineScreenState.SideScrollingCredits:
                _credits.Update(dt);
                if (Input.IsPressed(Keys.Escape))
                    EnterMenuBackdrop();
                break;

            case EngineScreenState.Playing:
                if (Input.IsPressed(Keys.Escape))
                {
                    TogglePause();
                    return;
                }

                var p1 = ReadPlayer1Input();
                var p2 = Profile.PartnerIsHumanPlayer2 ? ReadPlayer2Input() : default;
                Combat.Step(dt, p1, p2);

                // Drain audio SFX queue cleanly
                while (Combat.TryDequeueSfx(out var sfx))
                    _audio.PlaySfx(sfx);

                // Adaptive Boss Music Shift!
                if (!_bossMusicTriggered && Combat.ActiveBoss != null)
                {
                    _bossMusicTriggered = true;
                    _audio.PlayChapterTheme(Combat.Chapter.Music, true, false);
                }
                if (!_bossPhase2MusicTriggered && Combat.BossPhase2MusicActive)
                {
                    _bossPhase2MusicTriggered = true;
                    _audio.PlayChapterTheme(Combat.Chapter.Music, true, true);
                }

                // Transition to Moral Choice (Story/Co-op) or Stage Summary on clear/defeat
                if (Combat.Phase == StagePhase.StageCleared)
                {
                    if (_pendingMode is GameModeId.Story or GameModeId.CoopStory)
                        SetScreenState(EngineScreenState.BossMoralChoice);
                    else
                        SetScreenState(EngineScreenState.StageSummary);
                }
                else if (Combat.Phase == StagePhase.Defeated)
                {
                    SetScreenState(EngineScreenState.StageSummary);
                }
                break;

            case EngineScreenState.Paused:
                if (Input.IsPressed(Keys.Escape))
                    TogglePause();
                break;
        }
    }

    private void CheckCutsceneCompletion()
    {
        if (_cutscene.IsActive) return;
        if (ScreenState == EngineScreenState.OpeningCutscene)
            EnterMenuBackdrop();
        else if (ScreenState == EngineScreenState.ChapterCutscene)
            BeginActiveCombat();
    }

    private CombatInput ReadPlayer1Input()
    {
        float mx = 0f, mz = 0f;
        if (Input.IsDown(Keys.A) || (!Profile.PartnerIsHumanPlayer2 && Input.IsDown(Keys.Left))) mx -= 1f;
        if (Input.IsDown(Keys.D) || (!Profile.PartnerIsHumanPlayer2 && Input.IsDown(Keys.Right))) mx += 1f;
        if (Input.IsDown(Keys.W) || (!Profile.PartnerIsHumanPlayer2 && Input.IsDown(Keys.Up))) mz -= 1f;
        if (Input.IsDown(Keys.S) || (!Profile.PartnerIsHumanPlayer2 && Input.IsDown(Keys.Down))) mz += 1f;

        if (Input.LeftStick.LengthSquared() > 0.04f)
        {
            mx = Input.LeftStick.X;
            mz = Input.LeftStick.Y;
        }

        return new CombatInput
        {
            MoveX = mx,
            MoveZ = mz,
            LightPressed = Input.IsPressed(Keys.J) || Input.IsPressed(Keys.Z) || Input.IsPressed(GamepadButton.X),
            HeavyPressed = Input.IsPressed(Keys.K) || Input.IsPressed(Keys.X) || Input.IsPressed(GamepadButton.Y),
            JumpPressed = Input.IsPressed(Keys.Space) || Input.IsPressed(GamepadButton.A),
            DodgePressed = Input.IsPressed(Keys.LeftShift) || Input.IsPressed(Keys.L) || Input.IsPressed(GamepadButton.B),
            GrabPressed = Input.IsPressed(Keys.G) || Input.IsPressed(GamepadButton.RightShoulder),
            BlockHeld = Input.IsDown(Keys.I) || Input.IsDown(Keys.C) || Input.IsDown(GamepadButton.LeftShoulder),
            BlockJustPressed = Input.IsPressed(Keys.I) || Input.IsPressed(Keys.C) || Input.IsPressed(GamepadButton.LeftShoulder),
            SpecialPressed = Input.IsPressed(Keys.U),
            UltimatePressed = Input.IsPressed(Keys.O),
            ModeNekatPressed = Input.IsPressed(Keys.R),
            AssistPressed = Input.IsPressed(Keys.Q),
            PacifyPressed = Input.IsPressed(Keys.E),
            UseFoodPressed = Input.IsPressed(Keys.F)
        };
    }

    private CombatInput ReadPlayer2Input()
    {
        float mx = 0f, mz = 0f;
        if (Input.IsDown(Keys.Left)) mx -= 1f;
        if (Input.IsDown(Keys.Right)) mx += 1f;
        if (Input.IsDown(Keys.Up)) mz -= 1f;
        if (Input.IsDown(Keys.Down)) mz += 1f;

        return new CombatInput
        {
            MoveX = mx,
            MoveZ = mz,
            LightPressed = Input.IsPressed(Keys.NumPad1),
            HeavyPressed = Input.IsPressed(Keys.NumPad2),
            JumpPressed = Input.IsPressed(Keys.NumPad0),
            DodgePressed = Input.IsPressed(Keys.NumPad3),
            GrabPressed = Input.IsPressed(Keys.NumPad6),
            BlockHeld = Input.IsDown(Keys.NumPad5),
            BlockJustPressed = Input.IsPressed(Keys.NumPad5),
            SpecialPressed = Input.IsPressed(Keys.NumPad4),
            UltimatePressed = Input.IsPressed(Keys.NumPad7),
            ModeNekatPressed = Input.IsPressed(Keys.NumPad8),
            AssistPressed = Input.IsPressed(Keys.NumPad9),
            PacifyPressed = Input.IsPressed(Keys.Enter),
            UseFoodPressed = Input.IsPressed(Keys.RightShift)
        };
    }

    protected override void Draw(in GameTime time)
    {
        base.Draw(time);
        Batch.Begin(Framebuffer);

        switch (ScreenState)
        {
            case EngineScreenState.OpeningCutscene:
            case EngineScreenState.ChapterCutscene:
                _cutscene.Draw(Batch, _assets, Width, Height, _inCanvasHud);
                Batch.End();
                break;

            case EngineScreenState.MenuBackdrop:
                _renderer.DrawLiveMenuBackdrop(Batch, Framebuffer, Camera, _assets, Width, Height, Profile.SelectedHero);
                break;

            case EngineScreenState.SideScrollingCredits:
                _credits.Draw(Batch, _assets, Width, Height);
                Batch.End();
                break;

            default:
                _renderer.DrawCombatScene(Batch, Framebuffer, Camera, Combat, _assets, Width, Height, _inCanvasHud);
                break;
        }
    }

    public new void Dispose()
    {
        _audio.Dispose();
        base.Dispose();
    }
}
