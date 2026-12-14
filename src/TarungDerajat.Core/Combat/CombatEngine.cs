using TarungDerajat.Core.Data;
using TarungDerajat.Core.Pooling;
using TarungDerajat.Core.Progression;

namespace TarungDerajat.Core.Combat;

public enum CombatSfxEvent : byte
{
    LightHit,
    HeavyHit,
    SpecialBurst,
    UltimateBoom,
    ParryWayang,
    DodgeWhoosh,
    Jump,
    KoSlam,
    PacifyChime,
    PickupFood,
    BossPhaseShift,
    Teleport,
    ModeNekatRoar,
    SynergyFlash
}

public enum StagePhase : byte
{
    ActiveCombat,
    AdvancePrompt,
    BossIntroBanner,
    StageCleared,
    Defeated
}

/// <summary>
/// High-performance 60Hz 2.5D Beat-'Em-Up simulation engine.
/// Allocation-free hot path using preallocated pools for VFX sparks, damage popups, afterimages, and projectiles.
/// </summary>
public sealed class CombatEngine
{
    public const float ArenaMinZ = 372f;
    public const float ArenaMaxZ = 516f;
    public const float Gravity = 1580f;
    public float StageLength => Chapter.StageLengthPx;

    private readonly List<FighterEntity> _fighters = new(48);
    private readonly List<StagePropItem> _props = new(32);
    private readonly StructPool<VfxSpark> _sparks = new(384);
    private readonly StructPool<DamagePopup> _popups = new(64);
    private readonly StructPool<AfterimageGhost> _afterimages = new(48);
    private readonly StructPool<EnergyProjectile> _projectiles = new(32);
    private readonly Queue<CombatSfxEvent> _sfxQueue = new(32);
    private readonly Random _rng = new(20261214);

    private int _nextEntityId = 1;
    private float _comboResetTimer;
    private float _weatherPulseTimer;
    private float _streetEventTimer = 14f;
    private int _waveIndex;
    private int _totalWaves = 6;
    private bool _miniBossSpawned;
    private bool _bossSpawned;
    private int _lastAnnouncedZone;

    public ChapterDefinition Chapter { get; private set; } = ChapterDatabase.Get(1);
    public GameModeId Mode { get; private set; } = GameModeId.Story;
    public PlayerProfile Profile { get; private set; } = new();

    public IReadOnlyList<FighterEntity> Fighters => _fighters;
    public IReadOnlyList<StagePropItem> Props => _props;
    public Span<VfxSpark> Sparks => _sparks.ActiveSpan;
    public Span<DamagePopup> Popups => _popups.ActiveSpan;
    public Span<AfterimageGhost> Afterimages => _afterimages.ActiveSpan;
    public Span<EnergyProjectile> Projectiles => _projectiles.ActiveSpan;

    public FighterEntity? Player1 { get; private set; }
    public FighterEntity? Player2 { get; private set; }
    public FighterEntity? ActiveBoss { get; private set; }

    public StagePhase Phase { get; private set; } = StagePhase.ActiveCombat;
    public float CameraX { get; private set; }
    public float CameraMinX { get; private set; }
    public float CameraMaxX { get; private set; } = 960f;
    public float HitStopTimer { get; private set; }
    public float ScreenShakeStrength { get; private set; }
    public float WayangFreezeFlash { get; private set; }
    public float SlowMoTimer { get; private set; }
    public float TideSurgeIntensity { get; private set; }

    public int Score { get; private set; }
    public int ComboCount { get; private set; }
    public int MaxComboReached { get; private set; }
    public string ComboTitle { get; private set; } = "";
    public int EnemiesDefeated { get; private set; }
    public int CitizensPacified { get; private set; }
    public int PerfectParries { get; private set; }
    public int LivesRemaining { get; private set; } = 3;
    public float StageElapsed { get; private set; }
    public string ActiveBannerText { get; private set; } = "";
    public float ActiveBannerTimer { get; private set; }
    public string DynamicEventText { get; private set; } = "";
    public float DynamicEventTimer { get; private set; }
    public bool BossPhase2MusicActive { get; private set; }
    public float KampungCartHp { get; private set; } = 100f;
    public int CurrentWaveNumber => Math.Min(_waveIndex + 1, _totalWaves);
    public int TotalWaves => _totalWaves;
    public bool IsBossWaveActive => _bossSpawned;
    public float StageProgressNormalized => Math.Clamp((CameraX + 480f) / MathF.Max(960f, StageLength), 0f, 1f);
    public int CurrentZoneIndex => StageProgressNormalized < 0.34f ? 0 : (StageProgressNormalized < 0.68f ? 1 : 2);
    public string CurrentZoneName => Chapter.ZoneNames[Math.Clamp(CurrentZoneIndex, 0, Chapter.ZoneNames.Length - 1)];

    public int ActiveEnemyCount
    {
        get
        {
            int c = 0;
            for (int i = 0; i < _fighters.Count; i++)
                if (_fighters[i].Team == FighterTeam.Enemy && _fighters[i].IsAlive) c++;
            return c;
        }
    }

    public bool TryDequeueSfx(out CombatSfxEvent evt) => _sfxQueue.TryDequeue(out evt);

    public void EmitSound(CombatSfxEvent evt)
    {
        if (_sfxQueue.Count < 32) _sfxQueue.Enqueue(evt);
    }

    public void StartStage(ChapterDefinition chapter, GameModeId mode, PlayerProfile profile)
    {
        Chapter = chapter;
        Mode = mode;
        Profile = profile;
        _fighters.Clear();
        _props.Clear();
        _sparks.Clear();
        _popups.Clear();
        _afterimages.Clear();
        _projectiles.Clear();
        _sfxQueue.Clear();

        _nextEntityId = 1;
        _waveIndex = 0;
        _totalWaves = mode switch
        {
            GameModeId.BossRush or GameModeId.Tournament or GameModeId.Versus => 1,
            GameModeId.Survival or GameModeId.EndlessNusantara => 99,
            _ => chapter.WaveCount
        };
        _miniBossSpawned = false;
        _bossSpawned = false;
        _lastAnnouncedZone = 0;
        ActiveBoss = null;
        Phase = StagePhase.ActiveCombat;

        CameraX = 0f;
        CameraMinX = 0f;
        CameraMaxX = mode is GameModeId.Tournament or GameModeId.Versus or GameModeId.BossRush ? 960f : 1120f;
        HitStopTimer = 0f;
        ScreenShakeStrength = 0f;
        WayangFreezeFlash = 0f;
        SlowMoTimer = 0f;
        Score = 0;
        ComboCount = 0;
        MaxComboReached = 0;
        ComboTitle = "";
        EnemiesDefeated = 0;
        CitizensPacified = 0;
        PerfectParries = 0;
        LivesRemaining = 3;
        StageElapsed = 0f;
        BossPhase2MusicActive = false;
        KampungCartHp = 100f;

        // Spawn Player 1
        Player1 = SpawnHero(profile.SelectedHero, 0, 210f, 445f, true);

        // Spawn Player 2 or AI Partner (unless 1v1 Tournament)
        if ((profile.EnablePartner || mode == GameModeId.CoopStory) && mode != GameModeId.Tournament && mode != GameModeId.Versus)
        {
            HeroId partnerId = profile.PartnerHero == profile.SelectedHero
                ? (profile.SelectedHero == HeroId.BangJali ? HeroId.MbakSekar : HeroId.BangJali)
                : profile.PartnerHero;
            Player2 = SpawnHero(partnerId, 1, 145f, 476f, profile.PartnerIsHumanPlayer2);
        }
        else
        {
            Player2 = null;
        }

        // Spawn interactive street props & Nusantara food crates
        SpawnStageProps();

        // Spawn initial wave or duel opponent
        if (mode == GameModeId.Versus || mode == GameModeId.Tournament)
        {
            HeroId rival = CharacterRoster.Get(profile.SelectedHero).RivalId ?? HeroId.MbakSekar;
            SpawnVersusOpponent(rival);
            ShowBanner(Strings.T($"DUEL JAWARA: {Player1.Name} VS {ActiveBoss?.Name}", $"CHAMPION DUEL: {Player1.Name} VS {ActiveBoss?.Name}"), 2.8f);
        }
        else if (mode == GameModeId.BossRush)
        {
            SpawnBossWave();
        }
        else
        {
            SpawnWave(0);
            ShowBanner(Strings.T($"CHAPTER {chapter.Number}: {chapter.Title.Id.ToUpperInvariant()}", $"CHAPTER {chapter.Number}: {chapter.Title.En.ToUpperInvariant()}"), 2.8f);
        }
    }

    private FighterEntity SpawnHero(HeroId heroId, int slot, float x, float z, bool humanControlled)
    {
        var def = CharacterRoster.Get(heroId);
        float hpBonus = Profile.GetSkillStatBonus("max_hp");
        float atkPct = Profile.GetSkillStatBonus("attack_pct");
        float spdPct = Profile.GetSkillStatBonus("speed_pct");
        float critPct = Profile.GetSkillStatBonus("crit_pct");

        var entity = new FighterEntity
        {
            Id = _nextEntityId++,
            Name = def.DisplayName,
            SpriteKey = def.SpriteKey,
            Team = FighterTeam.Player,
            HeroId = heroId,
            EnemyType = EnemyArchetype.None,
            IsPlayerControlled = humanControlled,
            PlayerSlot = slot,
            X = x,
            Z = z,
            FacingRight = true,
            MaxHp = def.MaxHp + hpBonus,
            Hp = def.MaxHp + hpBonus,
            Spirit = 40f,
            AssistMeter = 65f,
            AttackPower = def.BaseAttack * (1f + atkPct),
            Defense = def.BaseDefense,
            MoveSpeed = def.MoveSpeed * (1f + spdPct),
            ComboSpeed = def.ComboSpeed,
            CritChance = 0.09f + critPct,
            AccentColorHex = def.AccentColorHex
        };
        _fighters.Add(entity);
        return entity;
    }

    private void SpawnVersusOpponent(HeroId rivalId)
    {
        var def = CharacterRoster.Get(rivalId);
        var opp = new FighterEntity
        {
            Id = _nextEntityId++,
            Name = def.DisplayName,
            SpriteKey = def.SpriteKey,
            Team = FighterTeam.Enemy,
            HeroId = rivalId,
            EnemyType = EnemyArchetype.HumanBoss,
            IsBoss = true,
            BossPhase = 1,
            MaxBossPhases = 2,
            PlayerSlot = -1,
            X = 720f,
            Z = 445f,
            FacingRight = false,
            MaxHp = def.MaxHp * 1.45f,
            Hp = def.MaxHp * 1.45f,
            AttackPower = def.BaseAttack * 0.92f,
            Defense = def.BaseDefense,
            MoveSpeed = def.MoveSpeed * 0.88f,
            ComboSpeed = def.ComboSpeed,
            AccentColorHex = def.AccentColorHex
        };
        _fighters.Add(opp);
        ActiveBoss = opp;
        _bossSpawned = true;
    }

    private void SpawnStageProps()
    {
        var weapons = FoodAndWarungCatalog.Weapons;
        int propCount = Math.Max(8, (int)(StageLength / 680f));
        for (int i = 0; i < propCount; i++)
        {
            var w = weapons[(Chapter.Number + i * 2) % weapons.Count];
            _props.Add(new StagePropItem
            {
                Id = _nextEntityId++,
                X = 430f + i * 640f,
                Z = 402f + (i % 3) * 44f,
                IsFood = false,
                ItemId = w.Id,
                DisplayName = w.Name,
                BonusValue = w.BonusDamage,
                Durability = w.Durability,
                Active = true
            });
        }

        // Distributed Warung food pickups along the full Double-Dragon-length street journey
        float[] foodSpots = [1150f, 2450f, 3650f, 4950f, MathF.Max(5400f, StageLength - 900f)];
        for (int i = 0; i < foodSpots.Length; i++)
        {
            bool bigMeal = i % 2 == 1;
            _props.Add(new StagePropItem
            {
                Id = _nextEntityId++,
                X = foodSpots[i],
                Z = 428f + (i % 2) * 42f,
                IsFood = true,
                ItemId = bigMeal ? "nasi_padang" : "bakso",
                DisplayName = bigMeal ? "Nasi Padang" : "Bakso Urat",
                BonusValue = bigMeal ? 0.60f : 0.35f,
                Durability = 1,
                Active = true
            });
        }
    }

    private void SpawnWave(int waveIdx)
    {
        float anchorX = CameraMinX + 760f;
        int midWave = Math.Max(2, _totalWaves / 2);

        // Mid-chapter Mini-Boss Encounter (e.g. Bang Boneng / Asep Knalpot / Mas Bagus!)
        if (!_miniBossSpawned && waveIdx == midWave && Mode is GameModeId.Story or GameModeId.CoopStory or GameModeId.Arcade)
        {
            SpawnMiniBossWave(anchorX);
            return;
        }

        int count = Math.Min(6, 3 + (waveIdx / 2) + (waveIdx >= midWave ? 1 : 0));
        float scale = 1f + (Chapter.Number - 1) * 0.10f + waveIdx * 0.06f;

        for (int i = 0; i < count; i++)
        {
            EnemyArchetype archetype = (i, waveIdx, Chapter.HasNonViolentPacify) switch
            {
                (0, 0 or 3, true) => EnemyArchetype.EmakRusun,
                (_, >= 2, _) when i == count - 1 => EnemyArchetype.SilumanGaib,
                (_, >= 1, _) when i % 2 == 1 => EnemyArchetype.Pendekar,
                _ => EnemyArchetype.Preman
            };

            string sprite = archetype switch
            {
                EnemyArchetype.SilumanGaib => "siluman",
                EnemyArchetype.Pendekar => "mahajago",
                EnemyArchetype.EmakRusun => "sekar",
                _ => "preman"
            };

            string name = archetype switch
            {
                EnemyArchetype.EmakRusun => "Emak Rusun Galak",
                EnemyArchetype.SilumanGaib => Chapter.Number <= 2 ? "Tuyul / Siluman" : "Makhluk Gaib",
                EnemyArchetype.Pendekar => "Pendekar Lingkar Hitam",
                _ => i % 2 == 0 ? "Preman Parkiran" : "Tukang Palak"
            };

            float xSpawn = (i % 2 == 0) ? anchorX + i * 54f : Math.Max(CameraMinX + 36f, anchorX - 680f - i * 30f);
            float zSpawn = ArenaMinZ + 24f + (i * 32f) % (ArenaMaxZ - ArenaMinZ - 36f);

            var enemy = new FighterEntity
            {
                Id = _nextEntityId++,
                Name = name,
                SpriteKey = sprite,
                Team = FighterTeam.Enemy,
                EnemyType = archetype,
                PlayerSlot = -1,
                CanBePacified = archetype == EnemyArchetype.EmakRusun,
                X = xSpawn,
                Z = zSpawn,
                FacingRight = xSpawn < (Player1?.X ?? 300f),
                MaxHp = (archetype == EnemyArchetype.Pendekar ? 112f : 84f) * scale,
                Hp = (archetype == EnemyArchetype.Pendekar ? 112f : 84f) * scale,
                AttackPower = (archetype == EnemyArchetype.SilumanGaib ? 15.5f : 12.5f) * scale,
                Defense = archetype == EnemyArchetype.Pendekar ? 8f : 4f,
                MoveSpeed = archetype == EnemyArchetype.EmakRusun ? 172f : 148f,
                AccentColorHex = archetype switch
                {
                    EnemyArchetype.SilumanGaib => 0xFF2FB588,
                    EnemyArchetype.EmakRusun => 0xFFF59E0B,
                    _ => 0xFFD63E3A
                }
            };
            _fighters.Add(enemy);
        }
    }

    private void SpawnMiniBossWave(float anchorX)
    {
        _miniBossSpawned = true;
        float scale = 1f + (Chapter.Number - 1) * 0.12f;

        var miniBoss = new FighterEntity
        {
            Id = _nextEntityId++,
            Name = Chapter.MiniBossName,
            SpriteKey = Chapter.Number % 2 == 1 ? "preman" : "mahajago",
            Team = FighterTeam.Enemy,
            EnemyType = EnemyArchetype.MiniBoss,
            IsBoss = true,
            BossPhase = 1,
            MaxBossPhases = 1,
            PlayerSlot = -1,
            X = anchorX + 40f,
            Z = 446f,
            FacingRight = false,
            MaxHp = 210f * scale,
            Hp = 210f * scale,
            AttackPower = 17f * scale,
            Defense = 10f,
            MoveSpeed = 165f,
            ComboSpeed = 1.08f,
            AccentColorHex = 0xFFE8AA3D
        };
        _fighters.Add(miniBoss);
        ActiveBoss = miniBoss;

        // Mini-boss brings 2 henchmen!
        for (int i = 0; i < 2; i++)
        {
            _fighters.Add(new FighterEntity
            {
                Id = _nextEntityId++,
                Name = i == 0 ? "Anak Buah Pengawal" : "Pendekar Bayaran",
                SpriteKey = i == 0 ? "preman" : "siluman",
                Team = FighterTeam.Enemy,
                EnemyType = i == 0 ? EnemyArchetype.Preman : EnemyArchetype.SilumanGaib,
                PlayerSlot = -1,
                X = i == 0 ? anchorX + 90f : Math.Max(CameraMinX + 40f, anchorX - 640f),
                Z = i == 0 ? 405f : 488f,
                FacingRight = i == 1,
                MaxHp = 88f * scale,
                Hp = 88f * scale,
                AttackPower = 13f * scale,
                Defense = 5f,
                MoveSpeed = 148f,
                AccentColorHex = 0xFFD63E3A
            });
        }

        ShowBanner(Strings.T($"MINI-BOS: {Chapter.MiniBossName.ToUpperInvariant()}!", $"MINI-BOSS: {Chapter.MiniBossName.ToUpperInvariant()}!"), 2.8f);
        EmitSound(CombatSfxEvent.BossPhaseShift);
        TriggerShake(8.5f);
    }

    private void SpawnBossWave()
    {
        _bossSpawned = true;
        bool isFinal = Chapter.Number == 12;
        float hpBase = isFinal ? 520f : 280f + Chapter.Number * 28f;
        var boss = new FighterEntity
        {
            Id = _nextEntityId++,
            Name = isFinal ? "Arya Wisesa — Sang Mahajago" : Chapter.HumanBossName,
            SpriteKey = isFinal || Chapter.Number % 2 == 1 ? "mahajago" : "siluman",
            Team = FighterTeam.Enemy,
            EnemyType = isFinal ? EnemyArchetype.FinalBossMahajago : EnemyArchetype.HumanBoss,
            IsBoss = true,
            BossPhase = 1,
            MaxBossPhases = Chapter.BossPhases,
            PlayerSlot = -1,
            X = CameraMinX + 760f,
            Z = 448f,
            FacingRight = false,
            MaxHp = hpBase,
            Hp = hpBase,
            AttackPower = 19f + Chapter.Number * 1.4f,
            Defense = 12f,
            MoveSpeed = 175f,
            ComboSpeed = 1.15f,
            AccentColorHex = 0xFFD63E3A
        };
        _fighters.Add(boss);
        ActiveBoss = boss;
        Phase = StagePhase.BossIntroBanner;
        ShowBanner(Strings.T($"BOS WILAYAH: {boss.Name.ToUpperInvariant()}!", $"REGION BOSS: {boss.Name.ToUpperInvariant()}!"), 3.0f);
        EmitSound(CombatSfxEvent.BossPhaseShift);
        TriggerShake(11f);
    }

    public void ShowBanner(string text, float seconds)
    {
        ActiveBannerText = text;
        ActiveBannerTimer = seconds;
    }

    public void Step(float rawDt, CombatInput p1Input, CombatInput p2Input)
    {
        float dt = rawDt;
        StageElapsed += dt;

        if (ActiveBannerTimer > 0f) ActiveBannerTimer = MathF.Max(0f, ActiveBannerTimer - dt);
        if (DynamicEventTimer > 0f) DynamicEventTimer = MathF.Max(0f, DynamicEventTimer - dt);
        if (WayangFreezeFlash > 0f) WayangFreezeFlash = MathF.Max(0f, WayangFreezeFlash - dt * 2.6f);
        if (ScreenShakeStrength > 0f) ScreenShakeStrength = MathF.Max(0f, ScreenShakeStrength - dt * 28f);

        if (Phase == StagePhase.BossIntroBanner && ActiveBannerTimer <= 0.4f)
            Phase = StagePhase.ActiveCombat;

        if (SlowMoTimer > 0f)
        {
            SlowMoTimer = MathF.Max(0f, SlowMoTimer - dt);
            dt *= 0.42f;
        }

        // Hit-stop freeze frame for juicy arcade impact
        if (HitStopTimer > 0f)
        {
            HitStopTimer = MathF.Max(0f, HitStopTimer - rawDt);
            UpdateVisualPools(rawDt * 0.35f);
            return;
        }

        if (_comboResetTimer > 0f)
        {
            _comboResetTimer -= dt;
            if (_comboResetTimer <= 0f)
            {
                ComboCount = 0;
                ComboTitle = "";
            }
        }

        // Update environmental weather hazards & dynamic street events
        UpdateWeatherAndEvents(dt);

        // Update all fighters
        int enemySlot = 0;
        for (int i = 0; i < _fighters.Count; i++)
        {
            var f = _fighters[i];
            CombatInput input;
            if (f == Player1)
                input = p1Input;
            else if (f == Player2)
                input = f.IsPlayerControlled ? p2Input : EnemyAiController.ComputePartnerAi(f, this, dt);
            else
                input = EnemyAiController.ComputeEnemyAi(f, this, enemySlot++, dt);

            UpdateFighter(f, input, dt);
        }

        // Update energy projectiles
        UpdateProjectiles(dt);

        // Check prop & food pickups for players
        CheckPropPickups();

        // Update visual pools (sparks, popups, afterimages)
        UpdateVisualPools(dt);

        // Update camera scroll & wave progression
        UpdateCameraAndWaves();
    }

    private void UpdateWeatherAndEvents(float dt)
    {
        _weatherPulseTimer += dt;

        // Parangtritis tide surge drags grounded fighters periodically
        if (Chapter.Hazard == ArenaWeatherHazard.ParangtritisTideSurge)
        {
            float cycle = _weatherPulseTimer % 9f;
            TideSurgeIntensity = cycle > 6.5f ? MathF.Sin((cycle - 6.5f) / 2.5f * MathF.PI) : 0f;
            if (TideSurgeIntensity > 0.1f)
            {
                for (int i = 0; i < _fighters.Count; i++)
                {
                    var f = _fighters[i];
                    if (f.IsAlive && f.IsGrounded && f.State != FighterActionState.Block)
                        f.X = Math.Clamp(f.X - TideSurgeIntensity * 95f * dt, CameraMinX + 32f, CameraMaxX - 32f);
                }
            }
        }
        else
        {
            TideSurgeIntensity = 0f;
        }

        // Merapi volcanic ash accelerates player Semangat Petarung
        if (Chapter.Hazard == ArenaWeatherHazard.MerapiEmberAsh && Player1 is { IsAlive: true })
            Player1.Spirit = MathF.Min(100f, Player1.Spirit + 3.2f * dt);

        // Ambient weather particles (rain / embers / mist)
        if (Chapter.Hazard is ArenaWeatherHazard.BandungRainSlip or ArenaWeatherHazard.StormShipRoll && _rng.NextDouble() < 0.65)
        {
            ref var p = ref _sparks.Acquire();
            p.X = CameraX + (float)_rng.NextDouble() * 1020f;
            p.Y = 540f;
            p.Z = ArenaMinZ + (float)_rng.NextDouble() * 140f;
            p.Vx = -140f;
            p.Vy = -620f;
            p.Size = 2.2f;
            p.Life = 0.85f;
            p.MaxLife = 0.85f;
            p.ColorHex = 0xAA7DD3FC;
            p.Kind = 3;
        }
        else if (Chapter.Hazard is ArenaWeatherHazard.MerapiEmberAsh or ArenaWeatherHazard.BromoHeatWave or ArenaWeatherHazard.ForbiddenVolcanicStorm && _rng.NextDouble() < 0.35)
        {
            ref var p = ref _sparks.Acquire();
            p.X = CameraX + (float)_rng.NextDouble() * 980f;
            p.Y = 20f + (float)_rng.NextDouble() * 160f;
            p.Z = ArenaMinZ + (float)_rng.NextDouble() * 140f;
            p.Vx = -35f + (float)_rng.NextDouble() * 70f;
            p.Vy = 48f + (float)_rng.NextDouble() * 42f;
            p.Size = 3.2f;
            p.Life = 1.6f;
            p.MaxLife = 1.6f;
            p.ColorHex = 0xFFE8AA3D;
            p.Kind = 2;
        }

        // Dynamic Street Events
        _streetEventTimer -= dt;
        if (_streetEventTimer <= 0f && Phase == StagePhase.ActiveCombat)
        {
            _streetEventTimer = 20f;
            DynamicEventText = Chapter.Number switch
            {
                1 => Strings.T("EVENT KAMPUNG: Gerobak Bakso lewat! Bakso gratis jatuh di jalan!", "STREET EVENT: Bakso cart passes by! Free Bakso dropped!"),
                2 => Strings.T("EVENT HUJAN BANDUNG: Drone & Dodge mendapat bonus daya!", "BANDUNG RAIN EVENT: Drone shock & dodge slide boosted!"),
                4 => Strings.T("EVENT PANTAI: Gelombang Parangtritis datang—tahan dengan Block!", "TIDE EVENT: Parangtritis surge incoming—hold Block!"),
                _ => Strings.T("EVENT NUSANTARA: Warga bersorak! Semangat Petarung +20%!", "STREET EVENT: Locals cheer you on! Fighter Spirit +20%!")
            };
            DynamicEventTimer = 4.2f;
            if (Player1 != null)
            {
                Player1.Spirit = MathF.Min(100f, Player1.Spirit + 20f);
                _props.Add(new StagePropItem
                {
                    Id = _nextEntityId++,
                    X = Math.Clamp(Player1.X + 120f, CameraMinX + 60f, CameraMaxX - 60f),
                    Z = 450f,
                    IsFood = true,
                    ItemId = "bakso",
                    DisplayName = "Bakso Gratis",
                    BonusValue = 0.25f,
                    Durability = 1,
                    Active = true
                });
            }
        }
    }

    private void UpdateFighter(FighterEntity f, CombatInput input, float dt)
    {
        if (f.State is FighterActionState.Defeated or FighterActionState.Pacified)
            return;

        f.AnimClock += dt;
        if (f.HitFlashTimer > 0f) f.HitFlashTimer = MathF.Max(0f, f.HitFlashTimer - dt);
        if (f.InvulnerableTimer > 0f) f.InvulnerableTimer = MathF.Max(0f, f.InvulnerableTimer - dt);
        if (f.ParryWindowTimer > 0f) f.ParryWindowTimer = MathF.Max(0f, f.ParryWindowTimer - dt);
        if (f.CounterBuffTimer > 0f) f.CounterBuffTimer = MathF.Max(0f, f.CounterBuffTimer - dt);
        if (f.StunTimer > 0f) f.StunTimer = MathF.Max(0f, f.StunTimer - dt);
        if (f.ComboWindowTimer > 0f)
        {
            f.ComboWindowTimer -= dt;
            if (f.ComboWindowTimer <= 0f) f.ComboStep = 0;
        }
        if (f.ModeNekatTimer > 0f) f.ModeNekatTimer = MathF.Max(0f, f.ModeNekatTimer - dt);
        if (f.UltimateEmpowerTimer > 0f) f.UltimateEmpowerTimer = MathF.Max(0f, f.UltimateEmpowerTimer - dt);
        if (f.FoodAttackBuffTimer > 0f) f.FoodAttackBuffTimer = MathF.Max(0f, f.FoodAttackBuffTimer - dt);
        if (f.FoodDefenseBuffTimer > 0f) f.FoodDefenseBuffTimer = MathF.Max(0f, f.FoodDefenseBuffTimer - dt);
        if (f.FoodSpeedBuffTimer > 0f) f.FoodSpeedBuffTimer = MathF.Max(0f, f.FoodSpeedBuffTimer - dt);
        if (f.FoodRegenTimer > 0f)
        {
            f.FoodRegenTimer = MathF.Max(0f, f.FoodRegenTimer - dt);
            f.Hp = MathF.Min(f.MaxHp, f.Hp + 4.5f * dt);
        }

        // Player quick-heal from Warung food bag
        if (input.UseFoodPressed && f.Team == FighterTeam.Player)
            TryConsumeWarungFood(f);

        // Mode Nekat activation (< 25% HP, once per stage)
        if (input.ModeNekatPressed && f.Team == FighterTeam.Player && !f.ModeNekatUsed && f.Hp / f.MaxHp <= 0.28f)
        {
            f.ModeNekatUsed = true;
            f.ModeNekatTimer = 12f + (Profile.UnlockedSkillIds.Contains("spirit_2") ? 4f : 0f);
            f.InvulnerableTimer = 0.8f;
            EmitSound(CombatSfxEvent.ModeNekatRoar);
            TriggerShake(9f);
            SpawnBurst(f.X, f.Y + 55f, f.Z, 22, 0xFFD63E3A, 1);
            SpawnPopup(f.X, f.Y + 135f, f.Z, "MODE NEKAT!", 0xFFD63E3A, 1.35f, true);
        }

        // Recruitable Ally Assist summon
        if (input.AssistPressed && f.Team == FighterTeam.Player && f.AssistMeter >= 100f)
        {
            TriggerAllyAssist(f);
        }

        // Handle active timed states
        if (f.StateTimer > 0f)
        {
            f.StateTimer -= dt;

            // Mid-attack active hitbox trigger
            if (f.IsAttacking && !f.HitTriggeredInState && f.StateTimer <= f.StateDuration * 0.58f)
            {
                f.HitTriggeredInState = true;
                ExecuteAttackHitCheck(f);
            }

            // Emit dash / special afterimages
            if (f.State is FighterActionState.Dodge or FighterActionState.Special or FighterActionState.Ultimate or FighterActionState.SynergyFinisher
                && ((int)(f.AnimClock * 30f) % 2 == 0))
            {
                SpawnAfterimage(f, f.IsModeNekatActive ? 0xFFD63E3A : f.AccentColorHex);
            }

            if (f.StateTimer <= 0f)
            {
                f.State = f.IsGrounded ? FighterActionState.Idle : FighterActionState.Jump;
                f.HitTriggeredInState = false;
            }
        }

        // Accept fresh player/AI actions when able
        if (f.CanAct)
        {
            if (input.PacifyPressed && f.Team == FighterTeam.Player)
            {
                StartAction(f, FighterActionState.Pacify, 0.42f);
                ExecutePacifyWave(f);
            }
            else if (input.UltimatePressed && f.Team == FighterTeam.Player && f.Spirit >= 100f)
            {
                f.Spirit = 0f;
                // If Partner is alive & nearby and Partner has Spirit >= 60%, unleash JURUS RESONANSI NUSANTARA!
                var partner = f == Player1 ? Player2 : Player1;
                if (partner is { IsAlive: true } && partner.Spirit >= 60f && MathF.Abs(partner.X - f.X) < 320f)
                {
                    partner.Spirit -= 60f;
                    TriggerSynergyFinisher(f, partner);
                }
                else
                {
                    TriggerUltimate(f);
                }
            }
            else if (input.SpecialPressed && (f.Team == FighterTeam.Enemy || f.Spirit >= GetSpecialCost()))
            {
                if (f.Team == FighterTeam.Player) f.Spirit = MathF.Max(0f, f.Spirit - GetSpecialCost());
                StartAction(f, FighterActionState.Special, 0.44f / f.EffectiveComboSpeed);
                f.Vx = (f.FacingRight ? 1f : -1f) * 190f;
                EmitSound(CombatSfxEvent.SpecialBurst);
            }
            else if (input.DodgePressed)
            {
                float rainBonus = Chapter.Hazard == ArenaWeatherHazard.BandungRainSlip ? 1.32f : 1f;
                StartAction(f, FighterActionState.Dodge, 0.28f);
                f.InvulnerableTimer = 0.30f;
                float dir = MathF.Abs(input.MoveX) > 0.1f ? MathF.Sign(input.MoveX) : (f.FacingRight ? 1f : -1f);
                f.Vx = dir * 440f * rainBonus;
                f.Vz = input.MoveZ * 180f;
                EmitSound(CombatSfxEvent.DodgeWhoosh);
                SpawnAfterimage(f, f.AccentColorHex);
            }
            else if (input.GrabPressed)
            {
                StartAction(f, FighterActionState.Grab, 0.38f);
            }
            else if (input.BlockJustPressed || input.BlockHeld)
            {
                if (input.BlockJustPressed)
                {
                    f.ParryWindowTimer = 0.18f + Profile.GetSkillStatBonus("parry_window");
                }
                f.State = FighterActionState.Block;
                f.Vx *= 0.5f;
                f.Vz *= 0.5f;
            }
            else if (input.HeavyPressed)
            {
                StartAction(f, FighterActionState.Heavy, 0.38f / f.EffectiveComboSpeed);
                f.Vx = (f.FacingRight ? 1f : -1f) * 120f;
                f.ComboWindowTimer = 0.65f;
            }
            else if (input.LightPressed)
            {
                FighterActionState nextLight = f.ComboStep switch
                {
                    1 => FighterActionState.Light2,
                    >= 2 => FighterActionState.Light3,
                    _ => FighterActionState.Light1
                };
                f.ComboStep = (f.ComboStep + 1) % 3;
                f.ComboWindowTimer = 0.72f;
                StartAction(f, nextLight, 0.24f / f.EffectiveComboSpeed);
                f.Vx = (f.FacingRight ? 1f : -1f) * 75f;
            }
            else if (input.JumpPressed && f.IsGrounded)
            {
                f.Vy = 540f;
                f.State = FighterActionState.Jump;
                EmitSound(CombatSfxEvent.Jump);
                SpawnBurst(f.X, 4f, f.Z, 6, 0xFFE8AA3D, 0);
            }
            else
            {
                // Free 2.5D movement
                float mx = input.MoveX;
                float mz = input.MoveZ;
                if (MathF.Abs(mx) > 0.05f || MathF.Abs(mz) > 0.05f)
                {
                    if (mx > 0.05f) f.FacingRight = true;
                    else if (mx < -0.05f) f.FacingRight = false;
                    f.Vx = mx * f.EffectiveSpeed;
                    f.Vz = mz * (f.EffectiveSpeed * 0.62f);
                    if (f.IsGrounded)
                    {
                        f.State = FighterActionState.Walk;
                        float speedMag = MathF.Sqrt(f.Vx * f.Vx + f.Vz * f.Vz);
                        f.WalkCycleClock += MathF.Max(0.45f, speedMag / 160f) * dt * 6.8f;
                        int stepFrame = (int)f.WalkCycleClock % 4;
                        if (stepFrame != f.LastWalkStepIndex && (stepFrame == 0 || stepFrame == 2))
                        {
                            f.LastWalkStepIndex = stepFrame;
                            // Subtle grounded footstep dust puff synced exactly to heel-strike keyframes!
                            ref var dust = ref _sparks.Acquire();
                            dust.X = f.X + (f.FacingRight ? -10f : 10f);
                            dust.Y = 3f;
                            dust.Z = f.Z + 2f;
                            dust.Vx = f.FacingRight ? -24f : 24f;
                            dust.Vy = 18f;
                            dust.Size = 3.2f;
                            dust.Life = 0.24f;
                            dust.MaxLife = 0.24f;
                            dust.ColorHex = 0x77C7BEB2;
                            dust.Kind = 0;
                        }
                    }
                }
                else
                {
                    f.Vx *= 0.72f;
                    f.Vz *= 0.72f;
                    if (f.IsGrounded) f.State = FighterActionState.Idle;
                }
            }
        }
        else if (!f.IsGrounded && f.State == FighterActionState.Jump && (input.LightPressed || input.HeavyPressed || input.SpecialPressed))
        {
            // Air Combo attack!
            StartAction(f, FighterActionState.AirAttack, 0.30f);
            f.Vy = MathF.Max(f.Vy, 120f);
        }
        else if (f.State is FighterActionState.Hurt or FighterActionState.Knockdown)
        {
            f.Vx *= MathF.Pow(0.08f, dt);
            f.Vz *= 0.75f;
        }
        else
        {
            f.Vx *= MathF.Pow(0.04f, dt);
            f.Vz *= MathF.Pow(0.04f, dt);
        }

        // Integrate 2.5D physics
        f.X += f.Vx * dt;
        f.Z += f.Vz * dt;

        // Wall Bounce check when knocked back hard into arena boundary!
        if (f.State == FighterActionState.Knockdown && MathF.Abs(f.Vx) > 210f)
        {
            if (f.X <= CameraMinX + 34f || f.X >= CameraMaxX - 34f)
            {
                f.Vx = -f.Vx * 0.65f;
                f.Vy = 290f;
                float wallDmg = 14f * (1f + Profile.GetSkillStatBonus("heavy_pct"));
                f.Hp = MathF.Max(0f, f.Hp - wallDmg);
                HitStopTimer = 0.065f;
                TriggerShake(7.5f);
                SpawnPopup(f.X, f.Y + 95f, f.Z, "WALL BOUNCE!", 0xFFE8AA3D, 1.15f, true);
                SpawnBurst(f.X, f.Y + 55f, f.Z, 12, 0xFFE8AA3D, 0);
                EmitSound(CombatSfxEvent.HeavyHit);
            }
        }

        f.X = Math.Clamp(f.X, CameraMinX + 30f, CameraMaxX - 30f);
        f.Z = Math.Clamp(f.Z, ArenaMinZ, ArenaMaxZ);

        // Vertical jump / juggle gravity
        if (!f.IsGrounded || f.Vy > 0f)
        {
            f.Y += f.Vy * dt;
            f.Vy -= Gravity * dt;
            if (f.Y <= 0f)
            {
                bool hardLanding = f.Vy < -420f && f.State == FighterActionState.Knockdown;
                f.Y = 0f;
                f.Vy = 0f;
                if (hardLanding)
                {
                    // Ground Slam shockwave!
                    TriggerShake(6.5f);
                    SpawnBurst(f.X, 4f, f.Z, 10, 0xFFD63E3A, 1);
                    EmitSound(CombatSfxEvent.KoSlam);
                }
                if (f.State == FighterActionState.Jump) f.State = FighterActionState.Idle;
            }
        }
    }

    private float GetSpecialCost() => 22f * (1f - Profile.GetSkillStatBonus("spirit_cost_red"));

    private static void StartAction(FighterEntity f, FighterActionState state, float duration)
    {
        f.State = state;
        f.StateDuration = duration;
        f.StateTimer = duration;
        f.HitTriggeredInState = false;
    }

    private void TriggerUltimate(FighterEntity f)
    {
        var hero = CharacterRoster.Get(f.HeroId ?? HeroId.BangJali);
        StartAction(f, FighterActionState.Ultimate, 0.78f);
        f.InvulnerableTimer = 1.1f;
        SlowMoTimer = 0.65f;
        HitStopTimer = 0.12f;
        TriggerShake(14f);
        EmitSound(CombatSfxEvent.UltimateBoom);
        ShowBanner($"{hero.DisplayName.ToUpperInvariant()}: {hero.UltimateName.ToUpperInvariant()}!", 2.2f);
        SpawnBurst(f.X, f.Y + 60f, f.Z, 34, hero.AccentColorHex, 1);

        // Mbah Kromo "Mbah Mengamuk": 15s youthful power surge!
        if (f.HeroId == HeroId.MbahKromo)
        {
            f.UltimateEmpowerTimer = 15f;
            SpawnPopup(f.X, f.Y + 145f, f.Z, "TENAGA MUDA 15 DETIK!", 0xFFF2C14E, 1.3f, true);
        }
    }

    private void TriggerSynergyFinisher(FighterEntity a, FighterEntity b)
    {
        var synergy = CharacterRoster.FindSynergy(a.HeroId ?? HeroId.BangJali, b.HeroId ?? HeroId.MbakSekar);
        StartAction(a, FighterActionState.SynergyFinisher, 0.86f);
        StartAction(b, FighterActionState.SynergyFinisher, 0.86f);
        a.InvulnerableTimer = 1.3f;
        b.InvulnerableTimer = 1.3f;
        SlowMoTimer = 0.85f;
        HitStopTimer = 0.16f;
        WayangFreezeFlash = 1.0f;
        TriggerShake(18f);
        EmitSound(CombatSfxEvent.SynergyFlash);
        ShowBanner(synergy.Callout, 2.6f);
        SpawnBurst((a.X + b.X) * 0.5f, 65f, a.Z, 44, 0xFFE8AA3D, 1);
    }

    private void TriggerAllyAssist(FighterEntity caller)
    {
        caller.AssistMeter = 0f;
        var ally = FoodAndWarungCatalog.Allies.FirstOrDefault(a => a.Id == Profile.ActiveAllyId) ?? FoodAndWarungCatalog.Allies[0];
        ShowBanner(Strings.T(ally.Callout), 2.2f);
        EmitSound(CombatSfxEvent.SpecialBurst);
        TriggerShake(10f);

        ref var proj = ref _projectiles.Acquire();
        proj.X = caller.X + (caller.FacingRight ? 40f : -40f);
        proj.Y = 58f;
        proj.Z = caller.Z;
        proj.Vx = caller.FacingRight ? 540f : -540f;
        proj.Damage = ally.AssistDamage;
        proj.Radius = 68f;
        proj.Life = 1.4f;
        proj.Team = FighterTeam.Player;
        proj.OwnerId = caller.Id;
        proj.ColorHex = 0xFFE8AA3D;
        proj.Label = ally.AssistMoveName;
        SpawnBurst(proj.X, proj.Y, proj.Z, 18, 0xFFE8AA3D, 1);
    }

    private void ExecutePacifyWave(FighterEntity player)
    {
        bool calmedAny = false;
        for (int i = 0; i < _fighters.Count; i++)
        {
            var e = _fighters[i];
            if (e.Team != FighterTeam.Enemy || !e.IsAlive || !e.CanBePacified) continue;
            if (MathF.Abs(e.X - player.X) <= 135f && MathF.Abs(e.Z - player.Z) <= 55f)
            {
                e.State = FighterActionState.Pacified;
                e.Hp = 0f;
                calmedAny = true;
                CitizensPacified++;
                Score += 500;
                Profile.Reputation += 45;
                player.Spirit = MathF.Min(100f, player.Spirit + 30f);
                SpawnBurst(e.X, 72f, e.Z, 16, 0xFF2FB588, 5);
                SpawnPopup(e.X, 128f, e.Z, Strings.T("SABAR EMAK! +45 REP", "CALMED! +45 REP"), 0xFF2FB588, 1.2f, true);
                EmitSound(CombatSfxEvent.PacifyChime);
            }
        }
        if (!calmedAny)
        {
            SpawnPopup(player.X, 118f, player.Z, Strings.T("HORMAT!", "RESPECT!"), 0xFFE8AA3D, 0.95f, true);
            player.Spirit = MathF.Min(100f, player.Spirit + 6f);
        }
    }

    private void ExecuteAttackHitCheck(FighterEntity attacker)
    {
        // Ujang Drone / Boss Ranged Wave spawns an EnergyProjectile on Special!
        if (attacker.State == FighterActionState.Special &&
            (attacker.HeroId == HeroId.Ujang || attacker.HeroId == HeroId.ProfesorGuntur || attacker.IsBoss))
        {
            float rainMult = (attacker.HeroId == HeroId.Ujang && Chapter.Hazard == ArenaWeatherHazard.BandungRainSlip) ? 1.45f : 1f;
            ref var proj = ref _projectiles.Acquire();
            proj.X = attacker.X + (attacker.FacingRight ? 42f : -42f);
            proj.Y = 58f;
            proj.Z = attacker.Z;
            proj.Vx = (attacker.FacingRight ? 1f : -1f) * 430f;
            proj.Damage = attacker.EffectiveAttack * 1.35f * rainMult;
            proj.Radius = 42f * rainMult;
            proj.Life = 1.35f;
            proj.Team = attacker.Team;
            proj.OwnerId = attacker.Id;
            proj.ColorHex = attacker.Team == FighterTeam.Player ? 0xFF2FB588 : 0xFFE8AA3D;
            proj.Label = attacker.HeroId == HeroId.Ujang ? "DRONE SHOCK" : "PUSAKA WAVE";
        }

        float rangeBonus = 1f + (attacker.Team == FighterTeam.Player ? Profile.GetSkillStatBonus("range_pct") : 0f);
        float reach = attacker.State switch
        {
            FighterActionState.Ultimate or FighterActionState.SynergyFinisher => 260f,
            FighterActionState.Special => 138f * rangeBonus,
            FighterActionState.Heavy => 104f * rangeBonus,
            FighterActionState.Grab => 74f,
            FighterActionState.AirAttack => 96f * rangeBonus,
            _ => 86f * rangeBonus
        };
        float zDepth = attacker.State is FighterActionState.Ultimate or FighterActionState.SynergyFinisher ? 115f : 38f;
        bool isAoe360 = attacker.State is FighterActionState.Ultimate or FighterActionState.SynergyFinisher
                        || (attacker.State == FighterActionState.Special && attacker.HeroId is HeroId.MbakSekar or HeroId.MbahKromo);

        float damageMult = attacker.State switch
        {
            FighterActionState.SynergyFinisher => 3.8f * (1f + Profile.GetSkillStatBonus("ult_pct")),
            FighterActionState.Ultimate => 2.9f * (1f + Profile.GetSkillStatBonus("ult_pct")),
            FighterActionState.Special => 1.75f,
            FighterActionState.Heavy => 1.45f,
            FighterActionState.Grab => 1.65f,
            FighterActionState.AirAttack => 1.25f * (1f + Profile.GetSkillStatBonus("air_pct")),
            FighterActionState.Light3 => 1.25f,
            _ => 1.0f
        };

        bool anyHit = false;
        for (int i = 0; i < _fighters.Count; i++)
        {
            var defender = _fighters[i];
            if (defender.Team == attacker.Team || !defender.IsAlive || defender.InvulnerableTimer > 0f) continue;

            float dx = defender.X - attacker.X;
            bool inFront = isAoe360 || (attacker.FacingRight ? dx >= -18f : dx <= 18f);
            if (!inFront || MathF.Abs(dx) > reach || MathF.Abs(defender.Z - attacker.Z) > zDepth) continue;

            // Track player repeated attacks for adaptive Pendekar/Boss AI
            if (attacker.Team == FighterTeam.Player && defender.Team == FighterTeam.Enemy)
            {
                if (defender.LastPlayerAttackSeen == attacker.State)
                    defender.RepeatedPlayerAttackCount++;
                else
                {
                    defender.LastPlayerAttackSeen = attacker.State;
                    defender.RepeatedPlayerAttackCount = 1;
                }
            }

            ApplyHit(attacker, defender, attacker.EffectiveAttack * damageMult,
                attacker.State is FighterActionState.Heavy or FighterActionState.Special or FighterActionState.Ultimate or FighterActionState.SynergyFinisher or FighterActionState.Grab);
            anyHit = true;
        }

        // Weapon durability tick on hit
        if (anyHit && attacker.EquippedWeaponDurability > 0)
        {
            attacker.EquippedWeaponDurability--;
            if (attacker.EquippedWeaponDurability <= 0)
            {
                attacker.EquippedWeaponName = null;
                attacker.EquippedWeaponBonus = 0f;
            }
        }
    }

    private void ApplyHit(FighterEntity attacker, FighterEntity defender, float rawDamage, bool isHeavy)
    {
        // Check PERFECT PARRY ("Tarik Napas Wayang")!
        if (defender.State == FighterActionState.Block && defender.ParryWindowTimer > 0f)
        {
            defender.ParryWindowTimer = 0f;
            defender.CounterBuffTimer = 2.2f;
            defender.State = FighterActionState.ParryFlash;
            defender.StateTimer = 0.24f;
            defender.StateDuration = 0.24f;
            float spiritBonus = 25f + (Profile.UnlockedSkillIds.Contains("pertahanan_2") ? 10f : 0f);
            defender.Spirit = MathF.Min(100f, defender.Spirit + spiritBonus);
            attacker.StunTimer = 1.45f;
            attacker.State = FighterActionState.Hurt;
            attacker.StateTimer = 0.55f;

            HitStopTimer = 0.14f;
            WayangFreezeFlash = 1.0f;
            TriggerShake(10f);
            EmitSound(CombatSfxEvent.ParryWayang);
            SpawnBurst(defender.X, defender.Y + 64f, defender.Z, 24, 0xFFE8AA3D, 1);
            SpawnPopup(defender.X, defender.Y + 132f, defender.Z, Strings.T("TANGKIS WAYANG!", "WAYANG PARRY!"), 0xFFE8AA3D, 1.3f, true);
            if (defender.Team == FighterTeam.Player)
            {
                PerfectParries++;
                Score += 300;
            }
            return;
        }

        // Normal Block reduces damage by 68% unless heavy guard break
        bool blocked = defender.State == FighterActionState.Block && !isHeavy;
        float critRoll = (float)_rng.NextDouble();
        float bromoCrit = Chapter.Hazard == ArenaWeatherHazard.BromoHeatWave ? 0.12f : 0f;
        bool isCrit = !blocked && critRoll < (attacker.CritChance + bromoCrit);

        float defMitigation = 100f / (100f + defender.Defense * (defender.FoodDefenseBuffTimer > 0f ? 1.15f : 1f));
        float dmg = MathF.Max(3f, rawDamage * defMitigation * (blocked ? 0.32f : 1f) * (isCrit ? 1.55f : 1f));

        defender.Hp = MathF.Max(0f, defender.Hp - dmg);
        defender.HitFlashTimer = 0.13f;

        if (attacker.Team == FighterTeam.Player)
        {
            float spiritGain = (isHeavy ? 11f : 6.5f) * (1f + Profile.GetSkillStatBonus("spirit_gain"));
            attacker.Spirit = MathF.Min(100f, attacker.Spirit + spiritGain);
            attacker.AssistMeter = MathF.Min(100f, attacker.AssistMeter + (isHeavy ? 8f : 4f));
            ComboCount++;
            MaxComboReached = Math.Max(MaxComboReached, ComboCount);
            _comboResetTimer = 2.6f;
            ComboTitle = ComboCount switch
            {
                >= 20 => "LEGENDA NUSANTARA!",
                >= 12 => "JAWARA DAERAH!",
                >= 6 => "RANTAI BOGEM!",
                >= 3 => "JAGOAN KAMPUNG!",
                _ => ""
            };
            Score += (int)(dmg * (1f + ComboCount * 0.08f));
        }

        // Knockback & Stagger (Mode Nekat resists stagger!)
        float pushDir = defender.X >= attacker.X ? 1f : -1f;
        if (!blocked && !defender.IsModeNekatActive)
        {
            if (isHeavy || attacker.State == FighterActionState.Grab)
            {
                defender.State = FighterActionState.Knockdown;
                defender.StateTimer = 0.56f;
                defender.StateDuration = 0.56f;
                defender.Vx = pushDir * 310f;
                defender.Vy = 320f;
                HitStopTimer = 0.075f;
                TriggerShake(7.5f);
                EmitSound(CombatSfxEvent.HeavyHit);
            }
            else
            {
                defender.State = FighterActionState.Hurt;
                defender.StateTimer = 0.26f;
                defender.StateDuration = 0.26f;
                defender.Vx = pushDir * 110f;
                if (!defender.IsGrounded) defender.Vy = 210f; // Air juggle keep-up!
                HitStopTimer = 0.038f;
                TriggerShake(3.2f);
                EmitSound(CombatSfxEvent.LightHit);
            }
        }
        else
        {
            defender.Vx = pushDir * 55f;
            EmitSound(CombatSfxEvent.LightHit);
        }

        // Juicy VFX sparks & Indonesian comic impact callout!
        uint sparkColor = isCrit ? 0xFFE8AA3D : (isHeavy ? 0xFFD63E3A : 0xFFF3ECE1);
        SpawnBurst(defender.X, defender.Y + 68f, defender.Z, isHeavy ? 15 : 8, sparkColor, isHeavy ? (byte)1 : (byte)0);

        if (Profile.ShowDamageNumbers)
        {
            string dmgText = blocked ? $"BLOCK -{(int)dmg}" : isCrit ? $"{(int)dmg}!" : $"{(int)dmg}";
            SpawnPopup(defender.X + ((float)_rng.NextDouble() - 0.5f) * 26f, defender.Y + 95f, defender.Z, dmgText,
                isCrit ? 0xFFE8AA3D : (defender.Team == FighterTeam.Player ? 0xFFD63E3A : 0xFFF3ECE1),
                isCrit ? 1.25f : 0.95f, false);
        }

        if (isHeavy || isCrit)
        {
            string callout = (isCrit, attacker.State) switch
            {
                (_, FighterActionState.Grab) => "GUBRAK!",
                (_, FighterActionState.Ultimate or FighterActionState.SynergyFinisher) => "DUAR!!",
                (true, _) => "DAR!!",
                _ => _rng.Next(2) == 0 ? "BUK!" : "PLAK!"
            };
            SpawnPopup(defender.X, defender.Y + 125f, defender.Z, callout, 0xFFE8AA3D, 1.18f, true);
        }

        // Boss Multi-Phase Transition check!
        if (defender.IsBoss && defender.Hp > 0f && defender.BossPhase < defender.MaxBossPhases)
        {
            float nextPhaseThreshold = 1f - ((float)defender.BossPhase / defender.MaxBossPhases);
            if (defender.Hp / defender.MaxHp <= nextPhaseThreshold)
            {
                TriggerBossNextPhase(defender);
            }
        }

        // KO Check
        if (defender.Hp <= 0f)
        {
            HandleFighterDefeated(defender);
        }
    }

    private void TriggerBossNextPhase(FighterEntity boss)
    {
        boss.BossPhase++;
        boss.InvulnerableTimer = 1.2f;
        BossPhase2MusicActive = true;
        HitStopTimer = 0.14f;
        TriggerShake(14f);
        EmitSound(CombatSfxEvent.BossPhaseShift);
        SpawnBurst(boss.X, 75f, boss.Z, 30, 0xFFE8AA3D, 1);

        string phaseBanner = boss.EnemyType == EnemyArchetype.FinalBossMahajago
            ? boss.BossPhase switch
            {
                2 => Strings.T("FASE 2: SHADOW WARRIOR — DUPLIKAT BAYANGAN!", "PHASE 2: SHADOW WARRIOR — PHANTOM CLONES!"),
                3 => Strings.T("FASE 3: RAJA GEGER JAGAT — AURA PUSAKA!", "PHASE 3: KING OF GEGER JAGAT — FULL FURY!"),
                4 => Strings.T("FASE AKHIR: DUEL MURNI 1V1 TANPA KEKUATAN GAIB!", "FINAL PHASE: PURE 1V1 MARTIAL DUEL!"),
                _ => "BOS MENGAMUK!"
            }
            : Strings.T($"FASE {boss.BossPhase}: {boss.Name.ToUpperInvariant()} MENGAMUK!", $"PHASE {boss.BossPhase}: {boss.Name.ToUpperInvariant()} UNLEASHED!");

        ShowBanner(phaseBanner, 2.8f);

        // Sang Mahajago Phase 2 spawns a shadow clone!
        if (boss.EnemyType == EnemyArchetype.FinalBossMahajago && boss.BossPhase == 2)
        {
            _fighters.Add(new FighterEntity
            {
                Id = _nextEntityId++,
                Name = "Bayangan Mahajago",
                SpriteKey = "mahajago",
                Team = FighterTeam.Enemy,
                EnemyType = EnemyArchetype.SilumanGaib,
                IsShadowClone = true,
                Opacity = 0.65f,
                PlayerSlot = -1,
                X = Math.Clamp(boss.X - 180f, CameraMinX + 40f, CameraMaxX - 40f),
                Z = boss.Z + 22f,
                MaxHp = 110f,
                Hp = 110f,
                AttackPower = 15f,
                MoveSpeed = 190f,
                AccentColorHex = 0xFFE8AA3D
            });
        }
    }

    private void HandleFighterDefeated(FighterEntity f)
    {
        if (f.Team == FighterTeam.Player)
        {
            if (LivesRemaining > 1 && Mode is GameModeId.Arcade or GameModeId.Story or GameModeId.CoopStory)
            {
                LivesRemaining--;
                f.Hp = f.MaxHp;
                f.InvulnerableTimer = 2.5f;
                f.State = FighterActionState.Idle;
                SpawnBurst(f.X, 60f, f.Z, 24, 0xFF2FB588, 1);
                SpawnPopup(f.X, 130f, f.Z, Strings.T("BANGKIT LAGI!", "SECOND WIND!"), 0xFF2FB588, 1.3f, true);
                return;
            }

            f.State = FighterActionState.Defeated;
            EmitSound(CombatSfxEvent.KoSlam);
            if ((Player1 == null || !Player1.IsAlive) && (Player2 == null || !Player2.IsAlive))
            {
                Phase = StagePhase.Defeated;
                ShowBanner(Strings.T("KALAH — BANGKIT DAN COBA LAGI!", "DEFEATED — RISE AND TRY AGAIN!"), 4f);
            }
            return;
        }

        f.State = FighterActionState.Defeated;
        EnemiesDefeated++;
        Score += f.IsBoss ? 2500 : 250;
        EmitSound(CombatSfxEvent.KoSlam);
        SpawnBurst(f.X, 55f, f.Z, f.IsBoss ? 36 : 16, 0xFFE8AA3D, 1);

        if (f.IsBoss && f == ActiveBoss)
        {
            if (f.EnemyType == EnemyArchetype.MiniBoss)
            {
                // Mini-boss defeated -> journey continues toward Zone 3 & Region Boss!
                ActiveBoss = null;
                Score += 1200;
                Profile.Rupiah += 12000;
                ShowBanner(Strings.T($"MINI-BOS KALAH! MAJU MENUJU {Chapter.HumanBossName.ToUpperInvariant()}!", $"MINI-BOSS DOWN! ADVANCE TO {Chapter.HumanBossName.ToUpperInvariant()}!"), 2.8f);
                return;
            }

            SlowMoTimer = 0.9f;
            HitStopTimer = 0.16f;
            TriggerShake(14f);
            Phase = StagePhase.StageCleared;
            Profile.HighScore = Math.Max(Profile.HighScore, Score);
            Profile.Rupiah += 22000 + Chapter.Number * 4000;
            Profile.SkillPoints += 1;
            Profile.ClearedChapters.Add(Chapter.Number);
            Profile.UnlockedRegionalJurus.Add(Chapter.RegionalJurusReward);
            ShowBanner(Strings.T($"KEMENANGAN! JURUS BARU: {Chapter.RegionalJurusReward.ToUpperInvariant()}!", $"VICTORY! LEARNED: {Chapter.RegionalJurusReward.ToUpperInvariant()}!"), 4.0f);
        }
    }

    private void TryConsumeWarungFood(FighterEntity f)
    {
        foreach (var food in FoodAndWarungCatalog.Foods)
        {
            if (Profile.FoodInventory.TryGetValue(food.Id, out int count) && count > 0)
            {
                Profile.FoodInventory[food.Id] = count - 1;
                ApplyFoodBuff(f, food);
                return;
            }
        }
    }

    public void ApplyFoodBuff(FighterEntity f, NusantaraFood food)
    {
        switch (food.BuffType)
        {
            case FoodBuffType.HealHpPercent:
                f.Hp = MathF.Min(f.MaxHp, f.Hp + f.MaxHp * food.Value);
                break;
            case FoodBuffType.AttackBoost:
                f.FoodAttackBuffTimer = food.DurationSeconds;
                break;
            case FoodBuffType.DefenseBoost:
                f.FoodDefenseBuffTimer = food.DurationSeconds;
                break;
            case FoodBuffType.AttackSpeedBoost:
                f.FoodSpeedBuffTimer = food.DurationSeconds;
                break;
            case FoodBuffType.HpRegen:
                f.FoodRegenTimer = food.DurationSeconds;
                break;
            case FoodBuffType.SpiritRecovery:
                f.Spirit = MathF.Min(100f, f.Spirit + food.Value);
                break;
            case FoodBuffType.CoolAdrenaline:
                f.ModeNekatUsed = false;
                f.Hp = MathF.Min(f.MaxHp, f.Hp + f.MaxHp * 0.15f);
                break;
            default:
                f.Hp = MathF.Min(f.MaxHp, f.Hp + f.MaxHp * 0.25f);
                break;
        }
        EmitSound(CombatSfxEvent.PickupFood);
        SpawnBurst(f.X, 65f, f.Z, 14, 0xFF2FB588, 5);
        SpawnPopup(f.X, 128f, f.Z, $"{food.Name.ToUpperInvariant()}!", 0xFF2FB588, 1.15f, true);
    }

    private void CheckPropPickups()
    {
        for (int pIdx = 0; pIdx < _props.Count; pIdx++)
        {
            var prop = _props[pIdx];
            if (!prop.Active) continue;

            for (int fIdx = 0; fIdx < _fighters.Count; fIdx++)
            {
                var f = _fighters[fIdx];
                if (f.Team != FighterTeam.Player || !f.IsAlive) continue;
                if (MathF.Abs(f.X - prop.X) > 44f || MathF.Abs(f.Z - prop.Z) > 28f) continue;

                prop.Active = false;
                _props[pIdx] = prop;

                if (prop.IsFood)
                {
                    f.Hp = MathF.Min(f.MaxHp, f.Hp + f.MaxHp * prop.BonusValue);
                    EmitSound(CombatSfxEvent.PickupFood);
                    SpawnPopup(f.X, 118f, f.Z, $"+{(int)(prop.BonusValue * 100)}% HP ({prop.DisplayName})", 0xFF2FB588, 1.05f, true);
                }
                else
                {
                    f.EquippedWeaponName = prop.DisplayName;
                    f.EquippedWeaponBonus = prop.BonusValue;
                    f.EquippedWeaponDurability = prop.Durability;
                    EmitSound(CombatSfxEvent.PickupFood);
                    SpawnPopup(f.X, 118f, f.Z, $"{prop.DisplayName.ToUpperInvariant()}!", 0xFFE8AA3D, 1.05f, true);
                }
                break;
            }
        }
    }

    private void UpdateProjectiles(float dt)
    {
        var span = _projectiles.ActiveSpan;
        for (int i = span.Length - 1; i >= 0; i--)
        {
            ref var proj = ref span[i];
            proj.X += proj.Vx * dt;
            proj.Life -= dt;

            bool consumed = proj.Life <= 0f;
            if (!consumed)
            {
                for (int fIdx = 0; fIdx < _fighters.Count; fIdx++)
                {
                    var target = _fighters[fIdx];
                    if (target.Team == proj.Team || !target.IsAlive || target.InvulnerableTimer > 0f) continue;
                    if (MathF.Abs(target.X - proj.X) <= proj.Radius && MathF.Abs(target.Z - proj.Z) <= 44f)
                    {
                        var owner = FindFighterById(proj.OwnerId) ?? Player1;
                        if (owner != null)
                            ApplyHit(owner, target, proj.Damage, true);
                        consumed = true;
                        break;
                    }
                }
            }

            if (consumed)
            {
                _projectiles.RemoveAtSwapBack(i);
                span = _projectiles.ActiveSpan;
            }
        }
    }

    private void UpdateVisualPools(float dt)
    {
        var sparks = _sparks.ActiveSpan;
        for (int i = sparks.Length - 1; i >= 0; i--)
        {
            ref var s = ref sparks[i];
            s.X += s.Vx * dt;
            s.Y += s.Vy * dt;
            if (s.Kind == 0) s.Vy -= 480f * dt;
            s.Life -= dt;
            if (s.Life <= 0f)
            {
                _sparks.RemoveAtSwapBack(i);
                sparks = _sparks.ActiveSpan;
            }
        }

        var popups = _popups.ActiveSpan;
        for (int i = popups.Length - 1; i >= 0; i--)
        {
            ref var p = ref popups[i];
            p.Y += p.Vy * dt;
            p.Vy *= 0.92f;
            p.Life -= dt;
            if (p.Life <= 0f)
            {
                _popups.RemoveAtSwapBack(i);
                popups = _popups.ActiveSpan;
            }
        }

        var ghosts = _afterimages.ActiveSpan;
        for (int i = ghosts.Length - 1; i >= 0; i--)
        {
            ref var g = ref ghosts[i];
            g.Alpha -= dt * 3.8f;
            if (g.Alpha <= 0f)
            {
                _afterimages.RemoveAtSwapBack(i);
                ghosts = _afterimages.ActiveSpan;
            }
        }
    }

    private void UpdateCameraAndWaves()
    {
        if (Phase is StagePhase.StageCleared or StagePhase.Defeated) return;

        if (Player1 != null)
        {
            float targetCam = Math.Clamp(Player1.X - 360f, CameraMinX, MathF.Max(CameraMinX, CameraMaxX - 960f));
            CameraX += (targetCam - CameraX) * 0.14f;
        }

        // Announce Zone 2 & Zone 3 landmark transitions as player walks down the long street!
        int zone = CurrentZoneIndex;
        if (zone > _lastAnnouncedZone && Mode is GameModeId.Story or GameModeId.CoopStory or GameModeId.Arcade)
        {
            _lastAnnouncedZone = zone;
            ShowBanner(CurrentZoneName, 2.4f);
        }

        float advanceStride = MathF.Max(820f, (StageLength - 1120f) / Math.Max(1, _totalWaves));

        if (ActiveEnemyCount == 0 && !_bossSpawned)
        {
            if (Phase != StagePhase.AdvancePrompt)
            {
                _waveIndex++;
                if (_waveIndex < _totalWaves)
                {
                    if (Mode is GameModeId.Survival or GameModeId.KampungDefense or GameModeId.EndlessNusantara)
                    {
                        SpawnWave(_waveIndex);
                        ShowBanner(Strings.T($"GELOMBANG {_waveIndex + 1}!", $"WAVE {_waveIndex + 1}!"), 1.8f);
                    }
                    else
                    {
                        // Unlock next long scrolling Double-Dragon corridor ("MAJU! >>>")
                        Phase = StagePhase.AdvancePrompt;
                        CameraMaxX = MathF.Min(StageLength, CameraMinX + 960f + advanceStride);
                    }
                }
                else
                {
                    // Final walk into the Boss Arena at the far end of the stage!
                    Phase = StagePhase.AdvancePrompt;
                    CameraMaxX = StageLength;
                }
            }
            else if (Player1 != null)
            {
                float triggerX = _waveIndex >= _totalWaves
                    ? StageLength - 680f
                    : MathF.Min(StageLength - 680f, CameraMinX + advanceStride * 0.78f);

                if (Player1.X >= triggerX)
                {
                    CameraMinX = MathF.Min(StageLength - 960f, MathF.Max(CameraMinX, CameraX));
                    CameraMaxX = MathF.Min(StageLength, CameraMinX + 1060f);
                    Phase = StagePhase.ActiveCombat;

                    if (_waveIndex >= _totalWaves)
                        SpawnBossWave();
                    else
                        SpawnWave(_waveIndex);
                }
            }
        }
    }

    public FighterEntity? FindNearestEnemy(float x, float z)
    {
        FighterEntity? best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < _fighters.Count; i++)
        {
            var f = _fighters[i];
            if (f.Team != FighterTeam.Enemy || !f.IsAlive) continue;
            float d = MathF.Abs(f.X - x) + MathF.Abs(f.Z - z) * 1.8f;
            if (d < bestDist) { bestDist = d; best = f; }
        }
        return best;
    }

    public FighterEntity? FindNearestPlayer(float x, float z)
    {
        FighterEntity? best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < _fighters.Count; i++)
        {
            var f = _fighters[i];
            if (f.Team != FighterTeam.Player || !f.IsAlive) continue;
            float d = MathF.Abs(f.X - x) + MathF.Abs(f.Z - z) * 1.8f;
            if (d < bestDist) { bestDist = d; best = f; }
        }
        return best;
    }

    private FighterEntity? FindFighterById(int id)
    {
        for (int i = 0; i < _fighters.Count; i++)
            if (_fighters[i].Id == id) return _fighters[i];
        return null;
    }

    public void TriggerShake(float strength)
    {
        if (Profile.ScreenShakeEnabled)
            ScreenShakeStrength = MathF.Max(ScreenShakeStrength, strength);
    }

    public void SpawnBurst(float x, float y, float z, int count, uint colorHex, byte kind)
    {
        for (int i = 0; i < count; i++)
        {
            ref var s = ref _sparks.Acquire();
            float ang = (float)(_rng.NextDouble() * Math.PI * 2.0);
            float spd = 80f + (float)_rng.NextDouble() * 260f;
            s.X = x;
            s.Y = y;
            s.Z = z;
            s.Vx = MathF.Cos(ang) * spd;
            s.Vy = MathF.Sin(ang) * spd + 85f;
            s.Size = kind == 1 ? 7f + (float)_rng.NextDouble() * 6f : 3f + (float)_rng.NextDouble() * 4f;
            s.Life = 0.25f + (float)_rng.NextDouble() * 0.35f;
            s.MaxLife = s.Life;
            s.ColorHex = colorHex;
            s.Kind = kind;
        }
    }

    public void SpawnPopup(float x, float y, float z, string text, uint colorHex, float scale, bool isComic)
    {
        ref var p = ref _popups.Acquire();
        p.X = x;
        p.Y = y;
        p.Z = z;
        p.Vy = isComic ? 85f : 65f;
        p.Life = isComic ? 0.95f : 0.72f;
        p.MaxLife = p.Life;
        p.Text = text;
        p.ColorHex = colorHex;
        p.Scale = scale;
        p.IsComicCallout = isComic;
    }

    public void SpawnAfterimage(FighterEntity f, uint tintHex)
    {
        ref var g = ref _afterimages.Acquire();
        g.X = f.X;
        g.Y = f.Y;
        g.Z = f.Z;
        g.FacingRight = f.FacingRight;
        g.SpriteKey = f.SpriteKey;
        g.Pose = f.State;
        g.Alpha = 0.62f;
        g.TintHex = tintHex;
    }
}
