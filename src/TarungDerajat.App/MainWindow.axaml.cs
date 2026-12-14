using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using TarungDerajat.Core.Combat;
using TarungDerajat.Core.Data;
using TarungDerajat.Core.Progression;
using TarungDerajat.Engine;

namespace TarungDerajat.App;

public partial class MainWindow : Window
{
    private readonly TarungDerajatGame _game;
    private string _activeMenuTab = "home";
    private int _selectedChapter = 1;
    private GameModeId _selectedMode = GameModeId.Story;
    private string _warungTab = "food";
    private int _hudFrameCounter;

    public TarungDerajatGame EngineGame => _game;

    public MainWindow()
    {
        InitializeComponent();

        _game = new TarungDerajatGame();
        _game.DrawInCanvasOverlays = false; // Avalonia renders our agency-grade UI/HUD cleanly on top!
        _game.ScreenStateChanged += OnEngineScreenStateChanged;

        GameViewport.Game = _game;
        GameViewport.Ticked += OnGameTicked;
        GameViewport.ExitRequested += Close;

        SyncSettingsControlsFromProfile();
        RefreshAllUiTextAndData();
        ApplyVisibleLayer();

        Closed += (_, _) =>
        {
            _game.Profile.Save();
            _game.Dispose();
        };
    }

    private void OnEngineScreenStateChanged(EngineScreenState state)
    {
        ApplyVisibleLayer();
        if (state == EngineScreenState.BossMoralChoice)
            PopulateMoralChoices();
        else if (state == EngineScreenState.StageSummary)
            PopulateStageSummary();
        else if (state == EngineScreenState.MenuBackdrop)
            RefreshAllUiTextAndData();
    }

    private void OnGameTicked(Blitz.Net.Game _)
    {
        // Update HUD / Cutscene smoothly at ~20Hz to keep UI thread crisp and allocation-light
        if (++_hudFrameCounter % 3 != 0) return;

        switch (_game.ScreenState)
        {
            case EngineScreenState.OpeningCutscene:
            case EngineScreenState.ChapterCutscene:
                UpdateCutsceneOverlay();
                break;

            case EngineScreenState.Playing:
                UpdateLiveCombatHud();
                break;
        }
    }

    private void ApplyVisibleLayer()
    {
        var state = _game.ScreenState;
        bool inMenu = state == EngineScreenState.MenuBackdrop;

        CutsceneOverlay.IsVisible = state is EngineScreenState.OpeningCutscene or EngineScreenState.ChapterCutscene;
        TopIslandNav.IsVisible = inMenu;
        TitleOverlay.IsVisible = inMenu && _activeMenuTab == "home";
        MapOverlay.IsVisible = inMenu && _activeMenuTab == "map";
        RosterOverlay.IsVisible = inMenu && _activeMenuTab == "roster";
        WarungOverlay.IsVisible = inMenu && _activeMenuTab == "warung";
        SkillOverlay.IsVisible = inMenu && _activeMenuTab == "skill";
        EncycOverlay.IsVisible = inMenu && _activeMenuTab == "encyc";
        SettingsOverlay.IsVisible = inMenu && _activeMenuTab == "settings";

        CombatHudOverlay.IsVisible = state is EngineScreenState.Playing or EngineScreenState.Paused;
        PauseOverlay.IsVisible = state == EngineScreenState.Paused;
        MoralChoiceOverlay.IsVisible = state == EngineScreenState.BossMoralChoice;
        SummaryOverlay.IsVisible = state == EngineScreenState.StageSummary;
        CreditsBackBtn.IsVisible = state == EngineScreenState.SideScrollingCredits;

        UpdateNavPillStyles();

        if (state is EngineScreenState.Playing or EngineScreenState.OpeningCutscene or EngineScreenState.ChapterCutscene or EngineScreenState.SideScrollingCredits)
            GameViewport.Focus();
    }

    private void UpdateNavPillStyles()
    {
        SetActive(NavHomeBtn, _activeMenuTab == "home");
        SetActive(NavMapBtn, _activeMenuTab == "map");
        SetActive(NavRosterBtn, _activeMenuTab == "roster");
        SetActive(NavWarungBtn, _activeMenuTab == "warung");
        SetActive(NavSkillBtn, _activeMenuTab == "skill");
        SetActive(NavEncycBtn, _activeMenuTab == "encyc");
        SetActive(NavSettingsBtn, _activeMenuTab == "settings");
        SetActive(NavCreditsBtn, _game.ScreenState == EngineScreenState.SideScrollingCredits);
    }

    private static void SetActive(Button btn, bool active)
    {
        btn.Classes.Set("active", active);
    }

    private void UpdateCutsceneOverlay()
    {
        var beat = _game.Cutscene.CurrentBeat;
        if (beat == null) return;

        int idx = _game.Cutscene.CurrentBeatIndex + 1;
        int total = Math.Max(1, _game.Cutscene.TotalBeats);
        CutsceneActBadge.Text = _game.ScreenState == EngineScreenState.OpeningCutscene
            ? Strings.T($"ANIMASI CERITA PEMBUKA • BABAK {idx} / {total}", $"OPENING STORY CINEMATIC • ACT {idx} / {total}")
            : Strings.T($"CERITA CHAPTER {_selectedChapter} • ADEGAN {idx} / {total}", $"CHAPTER {_selectedChapter} STORY • SCENE {idx} / {total}");

        CutsceneSpeakerText.Text = string.IsNullOrEmpty(beat.SpeakerName)
            ? Strings.T("NARATOR NUSANTARA", "NUSANTARA NARRATOR")
            : beat.SpeakerName.ToUpperInvariant();
        CutsceneHeadlineText.Text = Strings.T(beat.Headline);
        CutsceneNarrationText.Text = _game.Cutscene.VisibleNarrationText;
        CutsceneProgressFill.Width = Math.Max(12, 820.0 * _game.Cutscene.CurrentBeatProgress);
    }

    private void UpdateLiveCombatHud()
    {
        var c = _game.Combat;
        if (c.Player1 is { } p1)
        {
            HudP1Name.Text = p1.Name.ToUpperInvariant();
            HudNekatBadge.IsVisible = p1.IsModeNekatActive;
            HudP1Lives.Text = Strings.T($"NYAWA ×{c.LivesRemaining}", $"LIVES ×{c.LivesRemaining}");

            double hpRatio = Math.Clamp(p1.Hp / MathF.Max(1f, p1.MaxHp), 0f, 1f);
            HudP1HpFill.Width = Math.Max(2, 324.0 * hpRatio);
            HudP1HpFill.Background = Brush.Parse(hpRatio < 0.25 ? "#D63E3A" : "#E8AA3D");
            HudP1HpText.Text = $"{(int)MathF.Ceiling(p1.Hp)} / {(int)p1.MaxHp}";

            double spRatio = Math.Clamp(p1.Spirit / 100f, 0f, 1f);
            HudP1SpiritFill.Width = Math.Max(2, 198.0 * spRatio);
            HudP1SpiritLabel.Text = p1.Spirit >= 100f
                ? Strings.T("ULTIMATE SIAP [O]!", "ULTIMATE READY [O]!")
                : Strings.T($"SEMANGAT {(int)p1.Spirit}%", $"SPIRIT {(int)p1.Spirit}%");

            double asRatio = Math.Clamp(p1.AssistMeter / 100f, 0f, 1f);
            HudP1AssistFill.Width = Math.Max(2, 114.0 * asRatio);
            HudP1AssistLabel.Text = p1.AssistMeter >= 100f ? "ASSIST SIAP [Q]!" : $"ASSIST {(int)p1.AssistMeter}%";

            int foodCount = _game.Profile.FoodInventory.Values.Sum();
            string wpn = string.IsNullOrEmpty(p1.EquippedWeaponName)
                ? Strings.T("Tangan Kosong", "Bare Fists")
                : $"{p1.EquippedWeaponName} ({p1.EquippedWeaponDurability})";
            HudP1StatusNote.Text = Strings.T($"Bekal [F]: {foodCount}  •  Senjata: {wpn}", $"Food [F]: {foodCount}  •  Weapon: {wpn}");
        }

        if (c.Player2 is { } p2)
        {
            HudP2Box.IsVisible = true;
            string ctrl = p2.IsPlayerControlled ? "P2" : "AI";
            HudP2Name.Text = $"{p2.Name.ToUpperInvariant()} ({ctrl})";
            HudP2SpiritText.Text = $"SP {(int)p2.Spirit}%";
            HudP2HpFill.Width = Math.Max(2, 224.0 * Math.Clamp(p2.Hp / MathF.Max(1f, p2.MaxHp), 0f, 1f));
        }
        else
        {
            HudP2Box.IsVisible = false;
        }

        HudZoneLabel.Text = c.CurrentZoneName;
        HudWaveLabel.Text = c.IsBossWaveActive ? "BOSS!" : $"WAVE {c.CurrentWaveNumber}/{c.TotalWaves}";
        HudStageProgressFill.Width = Math.Max(8, 304.0 * c.StageProgressNormalized);

        HudChapterTag.Text = $"CH.{c.Chapter.Number:D2} • {c.Chapter.RegionName.ToUpperInvariant()} • {c.Mode.ToString().ToUpperInvariant()}";
        HudScoreText.Text = c.Score.ToString("N0");

        if (c.DynamicEventTimer > 0f && !string.IsNullOrEmpty(c.DynamicEventText))
        {
            HudEventToast.IsVisible = true;
            HudEventToast.Text = c.DynamicEventText;
        }
        else
        {
            HudEventToast.IsVisible = false;
        }

        if (c.ComboCount >= 2)
        {
            HudComboBox.IsVisible = true;
            HudComboNumber.Text = $"{c.ComboCount} HITS!";
            HudComboRank.Text = string.IsNullOrEmpty(c.ComboTitle) ? "COMBO!" : c.ComboTitle;
        }
        else
        {
            HudComboBox.IsVisible = false;
        }

        if (c.ActiveBoss is { IsAlive: true } boss)
        {
            HudBossBox.IsVisible = true;
            HudBossName.Text = boss.Name.ToUpperInvariant();
            HudBossPhase.Text = Strings.T($"FASE {boss.BossPhase} / {boss.MaxBossPhases}", $"PHASE {boss.BossPhase} / {boss.MaxBossPhases}");
            HudBossHpFill.Width = Math.Max(2, 520.0 * Math.Clamp(boss.Hp / MathF.Max(1f, boss.MaxHp), 0f, 1f));
        }
        else
        {
            HudBossBox.IsVisible = false;
        }
    }

    public void RefreshAllUiTextAndData()
    {
        Strings.CurrentLanguage = _game.Profile.Language;

        // Nav Labels
        NavHomeBtn.Content = Strings.T("BERANDA", "HOME");
        NavMapBtn.Content = Strings.T("PETA 12 CHAPTER", "12-CHAPTER MAP");
        NavRosterBtn.Content = Strings.T("JAGOAN", "CHAMPIONS");
        NavWarungBtn.Content = Strings.T("WARUNG HUB", "WARUNG HUB");
        NavSkillBtn.Content = Strings.T("SKILL TREE", "SKILL TREE");
        NavEncycBtn.Content = Strings.T("ENSIKLOPEDIA", "ENCYCLOPEDIA");
        NavSettingsBtn.Content = Strings.T("PENGATURAN", "SETTINGS");
        NavCreditsBtn.Content = Strings.T("KREDIT", "CREDITS");
        LangToggleBtn.Content = _game.Profile.Language == GameLanguage.Indonesian ? "ID ⇄ EN" : "EN ⇄ ID";
        NavExitBtn.Content = Strings.T("KELUAR", "EXIT");

        // Home telemetry
        var rank = _game.Profile.CurrentRank;
        HomeRankText.Text = $"{(Strings.CurrentLanguage == GameLanguage.English ? rank.TitleEn : rank.TitleId)} ({_game.Profile.Reputation})";
        HomeRupiahText.Text = $"Rp {_game.Profile.Rupiah:N0}";
        HomeChaptersText.Text = $"{_game.Profile.ClearedChapters.Count} / 12";
        BtnStartStoryLabel.Text = Strings.T("MULAI PETUALANGAN", "START ADVENTURE");
        BtnReplayOpening.Content = Strings.T("TONTON OPENING", "WATCH OPENING");
        BtnExitGame.Content = Strings.T("KELUAR", "EXIT");
        PauseEyebrow.Text = Strings.T("PERMAINAN DIJEDA", "GAME PAUSED");
        PauseHeading.Text = Strings.T("TARIK NAPAS SEJENAK", "TAKE A BREATHER");
        BtnPauseResume.Content = Strings.T("LANJUTKAN PERTARUNGAN", "RESUME FIGHT");
        BtnPauseRestart.Content = Strings.T("ULANGI CHAPTER", "RESTART CHAPTER");
        BtnPauseWarung.Content = Strings.T("BUKA WARUNG HUB", "OPEN WARUNG HUB");
        BtnPauseHome.Content = Strings.T("KEMBALI KE BERANDA", "RETURN TO HOME");
        BtnPauseExit.Content = Strings.T("KELUAR GIM", "EXIT GAME");
        HomeCreditLine.Text = Strings.T(Strings.StudioCredit);
        TitleTaglineText.Text = Strings.T(
            "Satu Nusantara, Seribu Jagoan, Sejuta Jurus! Hadapi fenomena Geger Jagat dan Lingkar Hitam lintas 12 wilayah Indonesia bersama 4 jagoan ikonik.",
            "One Archipelago, A Thousand Champions, A Million Techniques! Confront the Geger Jagat and Lingkar Hitam across 12 Indonesian regions with 4 iconic heroes.");

        var activeHero = CharacterRoster.Get(_game.Profile.SelectedHero);
        HomeHeroName.Text = $"{activeHero.DisplayName} — {activeHero.Title}";
        HomeHeroQuote.Text = activeHero.Catchphrase;

        BuildMapAndModes();
        BuildHeroRoster();
        BuildWarungHub();
        BuildSkillTree();
        BuildEncyclopedia();
    }

    private void BuildMapAndModes()
    {
        ModePillsPanel.Children.Clear();
        foreach (var mode in GameModes.All)
        {
            var btn = new Button
            {
                Content = $"{Strings.T(mode.Name)} [{mode.Badge}]",
                Classes = { "nav-pill" }
            };
            btn.Classes.Set("active", mode.Id == _selectedMode);
            var captured = mode.Id;
            btn.Click += (_, _) =>
            {
                _selectedMode = captured;
                BuildMapAndModes();
            };
            ModePillsPanel.Children.Add(btn);
        }

        ChapterCardsPanel.Children.Clear();
        foreach (var ch in ChapterDatabase.Chapters)
        {
            bool cleared = _game.Profile.ClearedChapters.Contains(ch.Number);
            var sp = new StackPanel { Spacing = 3, Width = 185 };
            sp.Children.Add(new TextBlock
            {
                Text = $"CH.{ch.Number:D2} • {ch.RegionName.ToUpperInvariant()}" + (cleared ? " ✓" : ""),
                FontSize = 10,
                FontWeight = FontWeight.Bold,
                Foreground = Brush.Parse(cleared ? "#2FB588" : "#E8AA3D")
            });
            sp.Children.Add(new TextBlock
            {
                Text = Strings.T(ch.Title),
                FontSize = 13.5,
                FontWeight = FontWeight.Bold,
                Foreground = Brush.Parse("#F3ECE1"),
                TextWrapping = TextWrapping.Wrap
            });
            sp.Children.Add(new TextBlock
            {
                Text = ch.RegionalJurusReward,
                FontSize = 11,
                Foreground = Brush.Parse("#A89E92")
            });

            var card = new Button
            {
                Content = sp,
                Margin = new Thickness(0, 0, 10, 10),
                Classes = { "card-tile" }
            };
            card.Classes.Set("selected", ch.Number == _selectedChapter);
            int num = ch.Number;
            card.Click += (_, _) =>
            {
                _selectedChapter = num;
                BuildMapAndModes();
            };
            ChapterCardsPanel.Children.Add(card);
        }

        var sel = ChapterDatabase.Get(_selectedChapter);
        SelChapterBadge.Text = $"CHAPTER {sel.Number:D2} • {sel.RegionName.ToUpperInvariant()}";
        SelChapterTitle.Text = Strings.T(sel.Title);
        SelChapterLocations.Text = sel.LocationsSummary;
        SelChapterStory.Text = Strings.T(sel.StoryBeat);
        SelChapterMechanic.Text = Strings.T(sel.SpecialMechanicNote);
        SelChapterHumanBoss.Text = sel.HumanBossName;
        SelChapterGaibBoss.Text = sel.SupernaturalBossName;
        SelChapterJurus.Text = sel.RegionalJurusReward;
        SelChapterVehicle.Text = sel.HasVehicleStage ? sel.VehicleType : Strings.T("Arena Darat", "Street Arena");

        var modeDef = GameModes.All.First(m => m.Id == _selectedMode);
        SelModeDescText.Text = $"{Strings.T(modeDef.Name)}: {Strings.T(modeDef.Description)}";
        BtnLaunchChapterLabel.Text = Strings.T($"MAIN CH.{sel.Number:D2} ({modeDef.Badge})", $"PLAY CH.{sel.Number:D2} ({modeDef.Badge})");
    }

    private void BuildHeroRoster()
    {
        HeroCardsPanel.Children.Clear();
        foreach (var hero in CharacterRoster.All)
        {
            bool unlocked = !hero.IsSecret || _game.Profile.UnlockedSecretHeroes.Contains(hero.Id);
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            var left = new StackPanel { Spacing = 2 };
            left.Children.Add(new TextBlock
            {
                Text = $"{hero.DisplayName} — {hero.Title}" + (hero.IsSecret ? (unlocked ? " [RAHASIA]" : " [TERKUNCI]") : ""),
                FontSize = 14,
                FontWeight = FontWeight.Bold,
                Foreground = Brush.Parse(unlocked ? "#F3ECE1" : "#7D746B")
            });
            left.Children.Add(new TextBlock
            {
                Text = unlocked ? $"{hero.Origin} • {Strings.T(hero.FightingStyle)}" : hero.UnlockCondition,
                FontSize = 11.5,
                Foreground = Brush.Parse("#A89E92"),
                TextWrapping = TextWrapping.Wrap
            });
            row.Children.Add(left);

            var tag = new Border
            {
                Background = Brush.Parse(hero.Id == _game.Profile.SelectedHero ? "#E8AA3D" : "#26F3ECE1"),
                CornerRadius = new CornerRadius(999),
                Padding = new Thickness(10, 4),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = hero.Id == _game.Profile.SelectedHero ? "P1" : (hero.Id == _game.Profile.PartnerHero ? "PARTNER" : hero.Origin.ToUpperInvariant()),
                    FontSize = 10,
                    FontWeight = FontWeight.Bold,
                    Foreground = Brush.Parse(hero.Id == _game.Profile.SelectedHero ? "#141118" : "#F3ECE1")
                }
            };
            Grid.SetColumn(tag, 1);
            row.Children.Add(tag);

            var btn = new Button { Content = row, Classes = { "card-tile" }, IsEnabled = unlocked, HorizontalAlignment = HorizontalAlignment.Stretch };
            btn.Classes.Set("selected", hero.Id == _game.Profile.SelectedHero);
            var hId = hero.Id;
            btn.Click += (_, _) =>
            {
                _game.Profile.SelectedHero = hId;
                _game.Profile.Save();
                RefreshAllUiTextAndData();
            };
            HeroCardsPanel.Children.Add(btn);
        }

        // Selected hero dossier
        var sel = CharacterRoster.Get(_game.Profile.SelectedHero);
        HeroOriginBadge.Text = $"{sel.Origin.ToUpperInvariant()} • {sel.Age} " + Strings.T("TAHUN", "YRS");
        HeroDetailName.Text = sel.DisplayName;
        HeroDetailSubtitle.Text = $"{sel.FullName} — {sel.Title}";
        HeroDetailQuote.Text = sel.Catchphrase;
        HeroDetailBio.Text = Strings.T(sel.Bio);
        HeroUltimateName.Text = sel.UltimateName;
        HeroUltimateDesc.Text = Strings.T(sel.UltimateDesc);

        HeroStatsPanel.Children.Clear();
        AddStatBar(HeroStatsPanel, "HP", sel.MaxHp, 290f, "#E8AA3D");
        AddStatBar(HeroStatsPanel, "ATTACK", sel.BaseAttack, 36f, "#D63E3A");
        AddStatBar(HeroStatsPanel, "DEFENSE", sel.BaseDefense, 24f, "#2FB588");
        AddStatBar(HeroStatsPanel, "SPEED", sel.MoveSpeed, 300f, "#38BDF8");

        HeroMovesPanel.Children.Clear();
        foreach (var mv in sel.Moves)
        {
            int mastery = _game.Profile.GetMasteryLevel(mv.Id);
            var box = new Border
            {
                Background = Brush.Parse("#18FFFFFF"),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 8),
                Child = new StackPanel
                {
                    Spacing = 2,
                    Children =
                    {
                        new TextBlock { Text = $"{mv.Name}  (Mastery Lv.{mastery}/5 • Spirit {mv.SpiritCost:0})", FontWeight = FontWeight.Bold, FontSize = 12.5, Foreground = Brush.Parse("#E8AA3D") },
                        new TextBlock { Text = Strings.T(mv.Description), FontSize = 11.5, Foreground = Brush.Parse("#D6CEC4"), TextWrapping = TextWrapping.Wrap },
                        new TextBlock { Text = $"Lv1: {mv.MasteryLv1Desc}  |  Lv5: {mv.MasteryLv5Desc}", FontSize = 10.5, Foreground = Brush.Parse("#8F867C"), TextWrapping = TextWrapping.Wrap }
                    }
                }
            };
            HeroMovesPanel.Children.Add(box);
        }

        var syn = CharacterRoster.FindSynergy(_game.Profile.SelectedHero, _game.Profile.PartnerHero);
        var partner = CharacterRoster.Get(_game.Profile.PartnerHero);
        SynergyPreviewText.Text = $"{syn.Name} ({sel.DisplayName} + {partner.DisplayName})";
        BtnToggleP2Mode.Content = _game.Profile.PartnerIsHumanPlayer2
            ? Strings.T("MODE: 2P LOKAL (ARROWS)", "MODE: 2P LOCAL (ARROWS)")
            : (_game.Profile.EnablePartner ? Strings.T("MODE: AI PARTNER", "MODE: AI PARTNER") : Strings.T("MODE: SOLO 1P", "MODE: SOLO 1P"));
    }

    private static void AddStatBar(StackPanel parent, string label, float value, float max, string colorHex)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("76,*,46") };
        grid.Children.Add(new TextBlock { Text = label, FontSize = 11, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#A89E92"), VerticalAlignment = VerticalAlignment.Center });

        var track = new Border { Height = 8, CornerRadius = new CornerRadius(4), Background = Brush.Parse("#26F3ECE1"), VerticalAlignment = VerticalAlignment.Center };
        track.Child = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            Width = Math.Clamp(value / max, 0.1f, 1f) * 240.0,
            Height = 8,
            CornerRadius = new CornerRadius(4),
            Background = Brush.Parse(colorHex)
        };
        Grid.SetColumn(track, 1);
        grid.Children.Add(track);

        var valTxt = new TextBlock { Text = $"{value:0}", FontSize = 11.5, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(valTxt, 2);
        grid.Children.Add(valTxt);
        parent.Children.Add(grid);
    }

    private void BuildWarungHub()
    {
        WarungRupiahText.Text = $"Rp {_game.Profile.Rupiah:N0}";
        WarungDiscountText.Text = Strings.T(
            $"Diskon {_game.Profile.CurrentRank.TitleId}: {(int)(_game.Profile.CurrentRank.WarungDiscountPercent * 100)}%",
            $"{_game.Profile.CurrentRank.TitleEn} Discount: {(int)(_game.Profile.CurrentRank.WarungDiscountPercent * 100)}%");

        SetActive(TabFoodBtn, _warungTab == "food");
        SetActive(TabCostumeBtn, _warungTab == "costume");
        SetActive(TabQuestBtn, _warungTab == "quest");
        SetActive(TabAllyBtn, _warungTab == "ally");

        WarungItemsPanel.Children.Clear();

        if (_warungTab == "food")
        {
            foreach (var food in FoodAndWarungCatalog.Foods)
            {
                int owned = _game.Profile.FoodInventory.GetValueOrDefault(food.Id);
                int price = _game.Profile.GetDiscountedPrice(food.PriceRupiah);
                var sp = new StackPanel { Spacing = 4, Width = 358 };
                sp.Children.Add(new TextBlock { Text = $"{food.Origin.ToUpperInvariant()}  •  STOK: {owned}", FontSize = 10, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#2FB588") });
                sp.Children.Add(new TextBlock { Text = food.Name, FontSize = 15, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#F3ECE1") });
                sp.Children.Add(new TextBlock { Text = Strings.T(food.EffectLabel), FontSize = 12.5, FontWeight = FontWeight.SemiBold, Foreground = Brush.Parse("#E8AA3D") });
                sp.Children.Add(new TextBlock { Text = Strings.T(food.FlavorNote), FontSize = 11.5, Foreground = Brush.Parse("#A89E92"), TextWrapping = TextWrapping.Wrap });
                sp.Children.Add(new TextBlock { Text = Strings.T($"BELI — Rp {price:N0}", $"BUY — Rp {price:N0}"), FontSize = 12, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#F3ECE1"), Margin = new Thickness(0, 6, 0, 0) });

                var card = new Button { Content = sp, Margin = new Thickness(0, 0, 12, 12), Classes = { "card-tile" } };
                var f = food;
                card.Click += (_, _) =>
                {
                    if (_game.Profile.TryBuyFood(f))
                    {
                        _game.Profile.Save();
                        RefreshAllUiTextAndData();
                    }
                };
                WarungItemsPanel.Children.Add(card);
            }
        }
        else if (_warungTab == "costume")
        {
            foreach (var cos in FoodAndWarungCatalog.Costumes)
            {
                bool owned = _game.Profile.OwnedCostumeIds.Contains(cos.Id);
                bool eq = _game.Profile.EquippedCostumeId == cos.Id;
                int price = _game.Profile.GetDiscountedPrice(cos.PriceRupiah);
                var sp = new StackPanel { Spacing = 4, Width = 290 };
                sp.Children.Add(new TextBlock { Text = eq ? "DIPAKAI" : (owned ? "DIMILIKI" : $"Rp {price:N0}"), FontSize = 10.5, FontWeight = FontWeight.Bold, Foreground = Brush.Parse(eq ? "#2FB588" : "#E8AA3D") });
                sp.Children.Add(new TextBlock { Text = cos.Name, FontSize = 15, FontWeight = FontWeight.Bold });
                sp.Children.Add(new TextBlock { Text = Strings.T(cos.Description), FontSize = 12, Foreground = Brush.Parse("#A89E92"), TextWrapping = TextWrapping.Wrap });

                var card = new Button { Content = sp, Margin = new Thickness(0, 0, 12, 12), Classes = { "card-tile" } };
                card.Classes.Set("selected", eq);
                var c = cos;
                card.Click += (_, _) =>
                {
                    if (_game.Profile.TryBuyOrEquipCostume(c))
                    {
                        _game.Profile.Save();
                        RefreshAllUiTextAndData();
                    }
                };
                WarungItemsPanel.Children.Add(card);
            }
        }
        else if (_warungTab == "quest")
        {
            foreach (var sq in StoryScriptDatabase.SideQuests)
            {
                bool done = _game.Profile.CompletedSideQuestIds.Contains(sq.Id);
                var sp = new StackPanel { Spacing = 4, Width = 360 };
                sp.Children.Add(new TextBlock { Text = $"CHAPTER {sq.ChapterNumber} • {sq.Location}" + (done ? " [SELESAI ✓]" : ""), FontSize = 10.5, FontWeight = FontWeight.Bold, Foreground = Brush.Parse(done ? "#2FB588" : "#E8AA3D") });
                sp.Children.Add(new TextBlock { Text = Strings.T(sq.Title), FontSize = 15.5, FontWeight = FontWeight.Bold });
                sp.Children.Add(new TextBlock { Text = Strings.T(sq.Description), FontSize = 12, Foreground = Brush.Parse("#C9BFB3"), TextWrapping = TextWrapping.Wrap });
                sp.Children.Add(new TextBlock { Text = Strings.T($"Hadiah: {sq.RewardLabel.Id} (+{sq.ReputationReward} Rep)", $"Reward: {sq.RewardLabel.En} (+{sq.ReputationReward} Rep)"), FontSize = 11.5, Foreground = Brush.Parse("#2FB588") });

                var card = new Button { Content = sp, Margin = new Thickness(0, 0, 12, 12), Classes = { "card-tile" } };
                var q = sq;
                card.Click += (_, _) =>
                {
                    if (!_game.Profile.CompletedSideQuestIds.Contains(q.Id))
                    {
                        _game.Profile.CompletedSideQuestIds.Add(q.Id);
                        _game.Profile.Reputation += q.ReputationReward;
                        _game.Profile.Rupiah += q.RupiahReward;
                        if (_game.Profile.CompletedSideQuestIds.Count >= 3)
                            _game.Profile.UnlockedSecretHeroes.Add(HeroId.PakRt);
                        _game.Profile.Save();
                    }
                    _selectedChapter = q.ChapterNumber;
                    _game.LaunchChapter(q.ChapterNumber, GameModeId.Story, playStoryIntro: false);
                };
                WarungItemsPanel.Children.Add(card);
            }
        }
        else if (_warungTab == "ally")
        {
            foreach (var ally in FoodAndWarungCatalog.Allies)
            {
                bool recruited = _game.Profile.RecruitedAllyIds.Contains(ally.Id);
                bool active = _game.Profile.ActiveAllyId == ally.Id;
                var sp = new StackPanel { Spacing = 4, Width = 300 };
                sp.Children.Add(new TextBlock { Text = $"{ally.Region.ToUpperInvariant()} • " + (active ? "ASSIST AKTIF" : recruited ? "SIAP DIPANGGIL" : $"BUKA CH.{ally.UnlockChapter}"), FontSize = 10.5, FontWeight = FontWeight.Bold, Foreground = Brush.Parse(active ? "#2FB588" : "#E8AA3D") });
                sp.Children.Add(new TextBlock { Text = $"{ally.Name} — {ally.AssistMoveName}", FontSize = 15, FontWeight = FontWeight.Bold });
                sp.Children.Add(new TextBlock { Text = Strings.T(ally.Callout), FontSize = 12, Foreground = Brush.Parse("#A89E92"), TextWrapping = TextWrapping.Wrap });

                var card = new Button { Content = sp, Margin = new Thickness(0, 0, 12, 12), Classes = { "card-tile" }, IsEnabled = recruited };
                card.Classes.Set("selected", active);
                var a = ally;
                card.Click += (_, _) =>
                {
                    _game.Profile.ActiveAllyId = a.Id;
                    _game.Profile.Save();
                    BuildWarungHub();
                };
                WarungItemsPanel.Children.Add(card);
            }
        }
    }

    private void BuildSkillTree()
    {
        SkillPointsBadge.Text = Strings.T($"POIN SKILL TERSEDIA: {_game.Profile.SkillPoints}", $"SKILL POINTS AVAILABLE: {_game.Profile.SkillPoints}");
        SkillBranchesPanel.Children.Clear();

        foreach (SkillBranch branch in Enum.GetValues<SkillBranch>())
        {
            var rowPanel = new StackPanel { Spacing = 8 };
            rowPanel.Children.Add(new TextBlock
            {
                Text = Strings.T(SkillTreeCatalog.GetBranchLabel(branch)).ToUpperInvariant(),
                Classes = { "eyebrow" }
            });

            var tiers = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
            foreach (var node in SkillTreeCatalog.Nodes.Where(n => n.Branch == branch))
            {
                bool unlocked = _game.Profile.UnlockedSkillIds.Contains(node.Id);
                var sp = new StackPanel { Spacing = 4, Width = 335 };
                sp.Children.Add(new TextBlock
                {
                    Text = $"TIER {node.Tier}  •  " + (unlocked ? Strings.T("TERBUKA ✓", "UNLOCKED ✓") : $"{node.CostPoints} SP"),
                    FontSize = 10.5,
                    FontWeight = FontWeight.Bold,
                    Foreground = Brush.Parse(unlocked ? "#2FB588" : "#E8AA3D")
                });
                sp.Children.Add(new TextBlock { Text = node.Name, FontSize = 14.5, FontWeight = FontWeight.Bold });
                sp.Children.Add(new TextBlock { Text = Strings.T(node.Description), FontSize = 12, Foreground = Brush.Parse("#B8AEA2"), TextWrapping = TextWrapping.Wrap });

                var card = new Button { Content = sp, Classes = { "card-tile" } };
                card.Classes.Set("selected", unlocked);
                var captured = node;
                card.Click += (_, _) =>
                {
                    if (_game.Profile.TryUnlockSkill(captured))
                    {
                        _game.Profile.Save();
                        BuildSkillTree();
                    }
                };
                tiers.Children.Add(card);
            }

            rowPanel.Children.Add(tiers);
            SkillBranchesPanel.Children.Add(rowPanel);
        }
    }

    private void BuildEncyclopedia()
    {
        EncycItemsPanel.Children.Clear();
        foreach (var entry in EncyclopediaDatabase.Entries)
        {
            var box = new Border
            {
                Background = Brush.Parse("#D41A1620"),
                BorderBrush = Brush.Parse("#34E8AA3D"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(18, 14),
                Child = new StackPanel
                {
                    Spacing = 6,
                    Children =
                    {
                        new TextBlock { Text = entry.Category.ToString().ToUpperInvariant(), Classes = { "eyebrow" } },
                        new TextBlock { Text = entry.Title, FontSize = 18, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#F3ECE1") },
                        new TextBlock { Text = Strings.T(entry.CulturalFact), FontSize = 13, Foreground = Brush.Parse("#E3F9EF"), TextWrapping = TextWrapping.Wrap },
                        new TextBlock { Text = Strings.T(entry.GameFiction), FontSize = 12.5, Foreground = Brush.Parse("#C7BEB2"), TextWrapping = TextWrapping.Wrap }
                    }
                }
            };
            EncycItemsPanel.Children.Add(box);
        }
    }

    private void PopulateMoralChoices()
    {
        var ch = _game.Combat.Chapter;
        MoralChoiceTitle.Text = Strings.T($"Bos {ch.HumanBossName} Terkalahkan!", $"Boss {ch.HumanBossName} Defeated!");
        MoralChoicesPanel.Children.Clear();

        foreach (var opt in StoryScriptDatabase.PostBossChoices)
        {
            var sp = new StackPanel { Spacing = 3 };
            sp.Children.Add(new TextBlock { Text = Strings.T(opt.Label), FontSize = 16, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#E8AA3D") });
            sp.Children.Add(new TextBlock { Text = Strings.T(opt.Consequence), FontSize = 12.5, Foreground = Brush.Parse("#D6CEC4"), TextWrapping = TextWrapping.Wrap });

            var btn = new Button { Content = sp, Classes = { "card-tile" } };
            var captured = opt;
            btn.Click += (_, _) => _game.ApplyMoralChoice(captured);
            MoralChoicesPanel.Children.Add(btn);
        }
    }

    private void PopulateStageSummary()
    {
        var c = _game.Combat;
        bool won = c.Phase == StagePhase.StageCleared;
        SummaryEyebrow.Text = won ? Strings.T("CHAPTER SELESAI", "CHAPTER CLEARED") : Strings.T("ARENA GAGAL", "STAGE FAILED");
        SummaryTitle.Text = won
            ? Strings.T($"KEMENANGAN DI {c.Chapter.RegionName.ToUpperInvariant()}!", $"VICTORY IN {c.Chapter.RegionName.ToUpperInvariant()}!")
            : Strings.T("BANGKIT LAGI, JAGOAN!", "RISE AGAIN, CHAMPION!");

        SummaryStatsText.Text = Strings.T(
            $"Skor Akhir         : {c.Score:N0}\nCombo Tertinggi    : {c.MaxComboReached} HITS\nWayang Parry       : {c.PerfectParries}\nWarga Ditenangkan  : {c.CitizensPacified}\nJurus Daerah Baru  : {(won ? c.Chapter.RegionalJurusReward : "-")}\nReputasi Sekarang  : {_game.Profile.Reputation} ({_game.Profile.CurrentRank.TitleId})",
            $"Final Score        : {c.Score:N0}\nMax Combo          : {c.MaxComboReached} HITS\nWayang Parries     : {c.PerfectParries}\nCitizens Calmed    : {c.CitizensPacified}\nUnlocked Jurus     : {(won ? c.Chapter.RegionalJurusReward : "-")}\nReputation Rank    : {_game.Profile.Reputation} ({_game.Profile.CurrentRank.TitleEn})");

        if (won && c.Chapter.Number == 12)
        {
            var ending = _game.Profile.ResolveEnding();
            SummaryEndingCard.IsVisible = true;
            SummaryEndingTitle.Text = Strings.T(ending.Title);
            SummaryEndingBody.Text = $"{Strings.T(ending.Epilogue)}\n\n{Strings.T(ending.UnlockSummary)}";
            BtnNextChapter.Content = Strings.T("TONTON KREDIT →", "WATCH CREDITS →");
        }
        else
        {
            SummaryEndingCard.IsVisible = false;
            BtnNextChapter.Content = won
                ? Strings.T($"CHAPTER {Math.Min(12, c.Chapter.Number + 1)} →", $"CHAPTER {Math.Min(12, c.Chapter.Number + 1)} →")
                : Strings.T("COBA LAGI →", "RETRY STAGE →");
        }
    }

    private void SyncSettingsControlsFromProfile()
    {
        VolMasterSlider.Value = _game.Profile.MasterVolume * 100.0;
        VolMusicSlider.Value = _game.Profile.MusicVolume * 100.0;
        VolSfxSlider.Value = _game.Profile.SfxVolume * 100.0;
        ChkScreenShake.IsChecked = _game.Profile.ScreenShakeEnabled;
        ChkDynamicLight.IsChecked = _game.Profile.DynamicLightingEnabled;
        ChkDamageNumbers.IsChecked = _game.Profile.ShowDamageNumbers;
    }

    // === EVENT HANDLERS ===
    private void OnNavHomeClick(object? s, RoutedEventArgs e) { _activeMenuTab = "home"; _game.EnterMenuBackdrop(); ApplyVisibleLayer(); }
    private void OnNavMapClick(object? s, RoutedEventArgs e) { _activeMenuTab = "map"; _game.EnterMenuBackdrop(); ApplyVisibleLayer(); }
    private void OnNavRosterClick(object? s, RoutedEventArgs e) { _activeMenuTab = "roster"; _game.EnterMenuBackdrop(); ApplyVisibleLayer(); }
    private void OnNavWarungClick(object? s, RoutedEventArgs e) { _activeMenuTab = "warung"; _game.EnterMenuBackdrop(); ApplyVisibleLayer(); }
    private void OnNavSkillClick(object? s, RoutedEventArgs e) { _activeMenuTab = "skill"; _game.EnterMenuBackdrop(); ApplyVisibleLayer(); }
    private void OnNavEncycClick(object? s, RoutedEventArgs e) { _activeMenuTab = "encyc"; _game.EnterMenuBackdrop(); ApplyVisibleLayer(); }
    private void OnNavSettingsClick(object? s, RoutedEventArgs e) { _activeMenuTab = "settings"; _game.EnterMenuBackdrop(); ApplyVisibleLayer(); }
    private void OnNavCreditsClick(object? s, RoutedEventArgs e) { _game.StartSideScrollingCredits(); ApplyVisibleLayer(); }

    private void OnToggleLanguageClick(object? s, RoutedEventArgs e)
    {
        _game.Profile.Language = _game.Profile.Language == GameLanguage.Indonesian ? GameLanguage.English : GameLanguage.Indonesian;
        _game.SyncAudioSettings();
        _game.Profile.Save();
        RefreshAllUiTextAndData();
    }

    private void OnSetIndonesianClick(object? s, RoutedEventArgs e)
    {
        _game.Profile.Language = GameLanguage.Indonesian;
        _game.SyncAudioSettings();
        _game.Profile.Save();
        RefreshAllUiTextAndData();
    }

    private void OnSetEnglishClick(object? s, RoutedEventArgs e)
    {
        _game.Profile.Language = GameLanguage.English;
        _game.SyncAudioSettings();
        _game.Profile.Save();
        RefreshAllUiTextAndData();
    }

    private void OnAdvanceCutsceneClick(object? s, RoutedEventArgs e) => _game.AdvanceCutscene();
    private void OnSkipCutsceneClick(object? s, RoutedEventArgs e) => _game.SkipCutscene();
    private void OnReplayOpeningClick(object? s, RoutedEventArgs e) => _game.PlayOpeningCutscene();
    private void OnQuickStartStoryClick(object? s, RoutedEventArgs e) => _game.LaunchChapter(_selectedChapter, GameModeId.Story, playStoryIntro: true);

    private void OnQuickCoopClick(object? s, RoutedEventArgs e)
    {
        _game.Profile.EnablePartner = true;
        _game.LaunchChapter(_selectedChapter, GameModeId.CoopStory, playStoryIntro: false);
    }

    private void OnLaunchSelectedChapterClick(object? s, RoutedEventArgs e) =>
        _game.LaunchChapter(_selectedChapter, _selectedMode, playStoryIntro: _selectedMode is GameModeId.Story or GameModeId.CoopStory);

    private void OnCyclePartnerClick(object? s, RoutedEventArgs e)
    {
        var starters = CharacterRoster.StarterHeroes;
        int idx = 0;
        for (int i = 0; i < starters.Count; i++)
            if (starters[i].Id == _game.Profile.PartnerHero) idx = i;
        var next = starters[(idx + 1) % starters.Count];
        if (next.Id == _game.Profile.SelectedHero)
            next = starters[(idx + 2) % starters.Count];
        _game.Profile.PartnerHero = next.Id;
        _game.Profile.Save();
        BuildHeroRoster();
    }

    private void OnToggleP2HumanClick(object? s, RoutedEventArgs e)
    {
        if (!_game.Profile.EnablePartner)
        {
            _game.Profile.EnablePartner = true;
            _game.Profile.PartnerIsHumanPlayer2 = false;
        }
        else if (!_game.Profile.PartnerIsHumanPlayer2)
        {
            _game.Profile.PartnerIsHumanPlayer2 = true;
        }
        else
        {
            _game.Profile.EnablePartner = false;
            _game.Profile.PartnerIsHumanPlayer2 = false;
        }
        _game.Profile.Save();
        BuildHeroRoster();
    }

    private void OnWarungTabFood(object? s, RoutedEventArgs e) { _warungTab = "food"; BuildWarungHub(); }
    private void OnWarungTabCostume(object? s, RoutedEventArgs e) { _warungTab = "costume"; BuildWarungHub(); }
    private void OnWarungTabQuest(object? s, RoutedEventArgs e) { _warungTab = "quest"; BuildWarungHub(); }
    private void OnWarungTabAlly(object? s, RoutedEventArgs e) { _warungTab = "ally"; BuildWarungHub(); }

    private void OnAudioSliderChanged(object? s, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (_game == null) return;
        _game.Profile.MasterVolume = (float)(VolMasterSlider.Value / 100.0);
        _game.Profile.MusicVolume = (float)(VolMusicSlider.Value / 100.0);
        _game.Profile.SfxVolume = (float)(VolSfxSlider.Value / 100.0);
        VolMasterLabel.Text = $"Master Volume: {VolMasterSlider.Value:0}%";
        VolMusicLabel.Text = $"Musik Nusantara (Gamelan / Synthwave): {VolMusicSlider.Value:0}%";
        VolSfxLabel.Text = $"Efek Pukulan & Jurus (SFX): {VolSfxSlider.Value:0}%";
        _game.SyncAudioSettings();
    }

    private void OnVisualToggleChanged(object? s, RoutedEventArgs e)
    {
        if (_game == null) return;
        _game.Profile.ScreenShakeEnabled = ChkScreenShake.IsChecked == true;
        _game.Profile.DynamicLightingEnabled = ChkDynamicLight.IsChecked == true;
        _game.Profile.ShowDamageNumbers = ChkDamageNumbers.IsChecked == true;
        _game.Profile.Save();
    }

    private void OnResumeClick(object? s, RoutedEventArgs e) => _game.TogglePause();
    private void OnRestartStageClick(object? s, RoutedEventArgs e) => _game.BeginActiveCombat();
    private void OnReturnHomeClick(object? s, RoutedEventArgs e) { _activeMenuTab = "home"; _game.EnterMenuBackdrop(); ApplyVisibleLayer(); }
    private void OnPauseToWarungClick(object? s, RoutedEventArgs e) { _activeMenuTab = "warung"; _game.EnterMenuBackdrop(); ApplyVisibleLayer(); }

    private void OnExitGameClick(object? s, RoutedEventArgs e)
    {
        _game.Profile.Save();
        _game.Exit();
        Close();
    }

    private void OnNextChapterClick(object? s, RoutedEventArgs e)
    {
        if (_game.Combat.Phase == StagePhase.StageCleared)
        {
            if (_game.Combat.Chapter.Number >= 12)
            {
                _game.StartSideScrollingCredits();
                return;
            }
            _selectedChapter = Math.Min(12, _game.Combat.Chapter.Number + 1);
            _game.LaunchChapter(_selectedChapter, _selectedMode, playStoryIntro: true);
        }
        else
        {
            _game.BeginActiveCombat();
        }
    }

    /// <summary>
    /// Helper for automated documentation screenshot suite (switches overlay tab deterministically).
    /// </summary>
    public void SwitchMenuTabForCapture(string tab)
    {
        _activeMenuTab = tab;
        _game.EnterMenuBackdrop();
        RefreshAllUiTextAndData();
        ApplyVisibleLayer();
    }

    public async Task CaptureAvaloniaUiScreenshotsAsync(string outDir)
    {
        Directory.CreateDirectory(outDir);
        await Task.Delay(500);

        string[][] targets =
        [
            ["home", "07_ui_title_screen.png"],
            ["map", "08_ui_nusantara_12_chapters.png"],
            ["roster", "09_ui_character_roster.png"],
            ["warung", "10_ui_warung_hub.png"]
        ];

        foreach (var pair in targets)
        {
            SwitchMenuTabForCapture(pair[0]);
            _game.Tick(1.0 / 60.0);
            await Task.Delay(220);

            int pw = Math.Max(960, (int)Math.Round(Bounds.Width));
            int ph = Math.Max(540, (int)Math.Round(Bounds.Height));
            using var rtb = new RenderTargetBitmap(new PixelSize(pw, ph), new Vector(96, 96));
            rtb.Render(RootGrid);
            rtb.Save(Path.Combine(outDir, pair[1]));
        }

        Close();
    }
}
