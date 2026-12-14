namespace TarungDerajat.Core.Data;

public enum SkillBranch
{
    Pukulan,
    Tendangan,
    Pertahanan,
    Kelincahan,
    Spirit
}

public sealed record SkillNode(
    string Id,
    SkillBranch Branch,
    int Tier,
    string Name,
    LocalizedText Description,
    int CostPoints,
    float StatBonusValue,
    string StatKey);

public static class SkillTreeCatalog
{
    public static IReadOnlyList<SkillNode> Nodes { get; } =
    [
        // 1. PUKULAN (Damage, Combo, Critical)
        new("pukulan_1", SkillBranch.Pukulan, 1, "Tinju Aspal", new("Damage pukulan dasar +12%.", "Base punch damage +12%."), 1, 0.12f, "attack_pct"),
        new("pukulan_2", SkillBranch.Pukulan, 2, "Rantai Bogem", new("Jendela sambung combo +25% & Critical +6%.", "Combo chain window +25% & Crit +6%."), 2, 0.06f, "crit_pct"),
        new("pukulan_3", SkillBranch.Pukulan, 3, "Hantaman Penghancur", new("Finisher Heavy menembus block & memicu Wall Bounce +20% damage.", "Heavy finishers break guard & deal +20% Wall Bounce damage."), 3, 0.20f, "heavy_pct"),

        // 2. TENDANGAN (Range, Knockback, Air Combo)
        new("tendangan_1", SkillBranch.Tendangan, 1, "Sabetan Panjang", new("Jangkauan serangan tendangan +14%.", "Kick reach +14%."), 1, 0.14f, "range_pct"),
        new("tendangan_2", SkillBranch.Tendangan, 2, "Juggle Udara", new("Damage Air Combo +22% dan melayang lebih lama.", "Air Combo damage +22% with extended air hangtime."), 2, 0.22f, "air_pct"),
        new("tendangan_3", SkillBranch.Tendangan, 3, "Bantingan Geger", new("Ground Slam menghasilkan gelombang kejut lebih lebar.", "Ground Slam triggers a wider seismic shockwave."), 3, 0.25f, "slam_pct"),

        // 3. PERTAHANAN (Block, Parry, Counter)
        new("pertahanan_1", SkillBranch.Pertahanan, 1, "Kuda-Kuda Baja", new("Max HP +35 & Defense +15%.", "Max HP +35 & Defense +15%."), 1, 35f, "max_hp"),
        new("pertahanan_2", SkillBranch.Pertahanan, 2, "Tarik Napas Wayang", new("Jendela Perfect Parry lebih lebar (+60ms) & pulih +10% Spirit ekstra.", "Widens Perfect Parry window (+60ms) & restores +10% extra Spirit."), 2, 0.06f, "parry_window"),
        new("pertahanan_3", SkillBranch.Pertahanan, 3, "Balasan Pendekar", new("Counterattack pasca-parry menghasilkan damage +45% & stun instan.", "Post-parry counterattacks deal +45% damage & instant stun."), 3, 0.45f, "counter_pct"),

        // 4. KELINCAHAN (Dodge, Dash, Movement)
        new("kelincahan_1", SkillBranch.Kelincahan, 1, "Langkah Gesit", new("Kecepatan gerak +12% & cooldown dodge -15%.", "Move speed +12% & dodge cooldown -15%."), 1, 0.12f, "speed_pct"),
        new("kelincahan_2", SkillBranch.Kelincahan, 2, "Bayangan Gang", new("Perfect Dodge meninggalkan afterimage & memberi +15% Spirit.", "Perfect Dodge leaves an afterimage & awards +15% Spirit."), 2, 15f, "dodge_spirit"),
        new("kelincahan_3", SkillBranch.Kelincahan, 3, "Langkah Kilat Nusantara", new("Dash menembus kerumunan musuh tanpa terkena stagger.", "Dash phases cleanly through enemy crowds without stagger."), 3, 1.0f, "phase_dash"),

        // 5. SPIRIT (Special, Ultimate, Recovery)
        new("spirit_1", SkillBranch.Spirit, 1, "Semangat Membara", new("Pengisian meter Semangat Petarung +25% lebih cepat.", "Fighter Spirit meter fills +25% faster."), 1, 0.25f, "spirit_gain"),
        new("spirit_2", SkillBranch.Spirit, 2, "Napas Panjang", new("Biaya jurus spesial -20% & durasi Mode Nekat +4 detik.", "Special move cost -20% & Mode Nekat lasts +4s longer."), 2, 0.20f, "spirit_cost_red"),
        new("spirit_3", SkillBranch.Spirit, 3, "Resonansi Pamungkas", new("Damage Ultimate & Jurus Resonansi Nusantara +30%!", "Ultimate & Nusantara Resonance Finisher damage +30%!"), 3, 0.30f, "ult_pct")
    ];

    public static LocalizedText GetBranchLabel(SkillBranch branch) => branch switch
    {
        SkillBranch.Pukulan => new("Pukulan", "Punches"),
        SkillBranch.Tendangan => new("Tendangan", "Kicks"),
        SkillBranch.Pertahanan => new("Pertahanan", "Defense"),
        SkillBranch.Kelincahan => new("Kelincahan", "Agility"),
        SkillBranch.Spirit => new("Spirit", "Spirit"),
        _ => new("Umum", "General")
    };
}
