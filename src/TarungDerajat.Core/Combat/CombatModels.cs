using TarungDerajat.Core.Data;

namespace TarungDerajat.Core.Combat;

public enum FighterTeam : byte
{
    Player,
    Enemy
}

public enum EnemyArchetype : byte
{
    None,
    Preman,
    EmakRusun,
    Pendekar,
    SilumanGaib,
    MiniBoss,
    HumanBoss,
    GaibBoss,
    FinalBossMahajago
}

public enum FighterActionState : byte
{
    Idle,
    Walk,
    Run,
    Jump,
    Light1,
    Light2,
    Light3,
    Heavy,
    AirAttack,
    Special,
    Ultimate,
    SynergyFinisher,
    Grab,
    Block,
    ParryFlash,
    Dodge,
    Pacify,
    Hurt,
    Knockdown,
    Pacified,
    Defeated
}

public struct CombatInput
{
    public float MoveX;
    public float MoveZ;
    public bool LightPressed;
    public bool HeavyPressed;
    public bool JumpPressed;
    public bool DodgePressed;
    public bool GrabPressed;
    public bool BlockHeld;
    public bool BlockJustPressed;
    public bool SpecialPressed;
    public bool UltimatePressed;
    public bool ModeNekatPressed;
    public bool AssistPressed;
    public bool PacifyPressed;
    public bool UseFoodPressed;
}

public struct DamagePopup
{
    public float X;
    public float Y;
    public float Z;
    public float Vy;
    public float Life;
    public float MaxLife;
    public string Text;
    public uint ColorHex;
    public float Scale;
    public bool IsComicCallout;
}

public struct VfxSpark
{
    public float X;
    public float Y;
    public float Z;
    public float Vx;
    public float Vy;
    public float Size;
    public float Life;
    public float MaxLife;
    public uint ColorHex;
    public byte Kind; // 0=spark, 1=ring, 2=ember, 3=rain, 4=slash, 5=heart/calm
}

public struct AfterimageGhost
{
    public float X;
    public float Y;
    public float Z;
    public bool FacingRight;
    public string SpriteKey;
    public FighterActionState Pose;
    public float Alpha;
    public uint TintHex;
}

public struct EnergyProjectile
{
    public float X;
    public float Y;
    public float Z;
    public float Vx;
    public float Damage;
    public float Radius;
    public float Life;
    public FighterTeam Team;
    public int OwnerId;
    public uint ColorHex;
    public string Label;
}

public struct StagePropItem
{
    public int Id;
    public float X;
    public float Z;
    public bool IsFood;
    public string ItemId;
    public string DisplayName;
    public float BonusValue;
    public int Durability;
    public bool Active;
}

public sealed class FighterEntity
{
    public int Id { get; init; }
    public string Name { get; set; } = "";
    public string SpriteKey { get; set; } = "jali";
    public FighterTeam Team { get; init; }
    public HeroId? HeroId { get; init; }
    public EnemyArchetype EnemyType { get; init; }
    public bool IsPlayerControlled { get; set; }
    public int PlayerSlot { get; set; } // 0 = P1, 1 = P2/AI Partner, -1 = Enemy
    public bool IsBoss { get; set; }
    public int BossPhase { get; set; } = 1;
    public int MaxBossPhases { get; set; } = 1;
    public bool CanBePacified { get; set; }

    // 2.5D World Coordinates: X = left-right, Z = walkable depth lane, Y = height above ground (>= 0)
    public float X { get; set; }
    public float Z { get; set; }
    public float Y { get; set; }
    public float Vx { get; set; }
    public float Vz { get; set; }
    public float Vy { get; set; }
    public bool FacingRight { get; set; } = true;

    // Combat Stats
    public float MaxHp { get; set; } = 200f;
    public float Hp { get; set; } = 200f;
    public float Spirit { get; set; } = 35f; // Semangat Petarung (0..100)
    public float AssistMeter { get; set; } = 50f; // 0..100
    public float AttackPower { get; set; } = 20f;
    public float Defense { get; set; } = 10f;
    public float MoveSpeed { get; set; } = 220f;
    public float ComboSpeed { get; set; } = 1f;
    public float CritChance { get; set; } = 0.08f;
    public uint AccentColorHex { get; set; } = 0xFFE8AA3D;

    // Action State Machine
    public FighterActionState State { get; set; } = FighterActionState.Idle;
    public float StateTimer { get; set; }
    public float StateDuration { get; set; }
    public bool HitTriggeredInState { get; set; }
    public int ComboStep { get; set; }
    public float ComboWindowTimer { get; set; }
    public float HitFlashTimer { get; set; }
    public float InvulnerableTimer { get; set; }
    public float ParryWindowTimer { get; set; }
    public float CounterBuffTimer { get; set; }
    public float StunTimer { get; set; }
    public float AnimClock { get; set; }
    public float WalkCycleClock { get; set; }
    public int LastWalkStepIndex { get; set; } = -1;

    // Mode Nekat (below 25% HP, once per stage)
    public bool ModeNekatUsed { get; set; }
    public float ModeNekatTimer { get; set; }
    public bool IsModeNekatActive => ModeNekatTimer > 0f;

    // Mbah Kromo "Mbah Mengamuk" or food buffs
    public float UltimateEmpowerTimer { get; set; }
    public float FoodAttackBuffTimer { get; set; }
    public float FoodDefenseBuffTimer { get; set; }
    public float FoodSpeedBuffTimer { get; set; }
    public float FoodRegenTimer { get; set; }

    // Equipped street weapon
    public string? EquippedWeaponName { get; set; }
    public float EquippedWeaponBonus { get; set; }
    public int EquippedWeaponDurability { get; set; }

    // AI memory & adaptive counter tracking
    public float AiThinkTimer { get; set; }
    public float AiAttackCooldown { get; set; }
    public float AiSpecialCooldown { get; set; }
    public float AiTeleportCooldown { get; set; }
    public FighterActionState LastPlayerAttackSeen { get; set; }
    public int RepeatedPlayerAttackCount { get; set; }
    public bool IsShadowClone { get; set; }
    public float Opacity { get; set; } = 1f;

    public bool IsAlive => State != FighterActionState.Defeated && State != FighterActionState.Pacified && Hp > 0f;
    public bool IsGrounded => Y <= 0.5f;
    public bool IsAttacking => State is FighterActionState.Light1 or FighterActionState.Light2 or FighterActionState.Light3
        or FighterActionState.Heavy or FighterActionState.AirAttack or FighterActionState.Special
        or FighterActionState.Ultimate or FighterActionState.SynergyFinisher or FighterActionState.Grab;
    public bool CanAct => IsAlive && StunTimer <= 0f && State is FighterActionState.Idle or FighterActionState.Walk or FighterActionState.Run or FighterActionState.Block;

    public float EffectiveAttack =>
        (AttackPower + EquippedWeaponBonus)
        * (IsModeNekatActive ? 1.15f : 1f)
        * (UltimateEmpowerTimer > 0f ? 1.35f : 1f)
        * (FoodAttackBuffTimer > 0f ? 1.15f : 1f)
        * (CounterBuffTimer > 0f ? 1.45f : 1f);

    public float EffectiveSpeed =>
        MoveSpeed
        * (IsModeNekatActive ? 1.18f : 1f)
        * (UltimateEmpowerTimer > 0f ? 1.28f : 1f)
        * (FoodSpeedBuffTimer > 0f ? 1.12f : 1f);

    public float EffectiveComboSpeed =>
        ComboSpeed
        * (IsModeNekatActive ? 1.20f : 1f)
        * (FoodSpeedBuffTimer > 0f ? 1.10f : 1f);
}
