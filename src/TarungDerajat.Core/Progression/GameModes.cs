using TarungDerajat.Core.Data;

namespace TarungDerajat.Core.Progression;

public enum GameModeId
{
    Story,
    Arcade,
    BossRush,
    Survival,
    Tournament,
    CoopStory,
    Versus,
    KampungDefense,
    EndlessNusantara
}

public sealed record GameModeDefinition(
    GameModeId Id,
    LocalizedText Name,
    LocalizedText Description,
    string Badge,
    bool SupportsTwoPlayers,
    bool UsesLivesLimit);

public sealed record ReputationRank(
    int MinPoints,
    int MaxPoints,
    string TitleId,
    string TitleEn,
    float WarungDiscountPercent);

public static class GameModes
{
    public static IReadOnlyList<GameModeDefinition> All { get; } =
    [
        new(GameModeId.Story, new("Mode Cerita (12 Chapter)", "Story Mode (12 Chapters)"),
            new("Petualangan utama lintas 12 wilayah Nusantara dengan cutscene cerita, pilihan moral, dan 4 ending.",
                "Main narrative campaign across 12 Indonesian regions with animated cutscenes, moral choices, and 4 endings."),
            "MAIN", true, false),

        new(GameModeId.CoopStory, new("Co-op Cerita (2P / Partner)", "Co-op Story (2P / AI Partner)"),
            new("Bermain bersama teman di satu perangkat (WASD + Arrows) atau bersama AI Partner dengan Jurus Resonansi Nusantara!",
                "Play together locally (WASD + Arrow keys) or with an AI Partner unleashing Nusantara Resonance Finishers!"),
            "CO-OP", true, false),

        new(GameModeId.Arcade, new("Arcade Klasik", "Classic Arcade"),
            new("Mode dingdong sejati: semua stage beruntun, 3 nyawa terbatas, kejar skor tertinggi!",
                "True arcade cabinet gauntlet: continuous stages, 3 lives, pure high-score glory!"),
            "3 LIVES", true, true),

        new(GameModeId.BossRush, new("Boss Rush Nusantara", "Nusantara Boss Rush"),
            new("Hadapi seluruh bos manusia, bos gaib, hingga 4 fase Sang Mahajago secara beruntun!",
                "Face every regional human boss, supernatural guardian, and 4-phase Sang Mahajago back-to-back!"),
            "BOSSES", true, false),

        new(GameModeId.Survival, new("Survival Gelombang", "Endless Survival"),
            new("Bertahan selama mungkin dari gelombang musuh yang makin ganas dengan suplai makanan Warung acak.",
                "Survive escalating waves of thugs, duelists, and spirits with random Warung food drops."),
            "WAVES", true, true),

        new(GameModeId.Tournament, new("Turnamen Jawara 1v1", "Champion Tournament 1v1"),
            new("Duel kehormatan satu lawan satu antar jawara perguruan Nusantara tanpa gangguan.",
                "Pure 1v1 martial arts tournament duels against Nusantara's finest champions."),
            "1V1", false, false),

        new(GameModeId.Versus, new("Versus (Duel Jagoan)", "Versus Duel"),
            new("Adu jurus antara dua jagoan pilihanmu—Player vs Player lokal atau melawan AI adaptif!",
                "Head-to-head showdown between any two unlocked champions—local PvP or adaptive AI!"),
            "PVP", true, false),

        new(GameModeId.KampungDefense, new("Kampung Defense", "Kampung Defense"),
            new("Lindungi Gerobak Bakso & Pos Ronda Pak RT dari serbuan preman Lingkar Hitam!",
                "Defend the Bakso Cart and Pak RT's Watchpost from waves of Lingkar Hitam raiders!"),
            "DEFEND", true, false),

        new(GameModeId.EndlessNusantara, new("Endless Nusantara", "Endless Nusantara"),
            new("Kombinasi stage, cuaca daerah, dan musuh acak tanpa akhir untuk master sejati.",
                "Procedurally remixed Nusantara stages, weather hazards, and bosses for true masters."),
            "ROGUE", true, true)
    ];

    public static IReadOnlyList<ReputationRank> Ranks { get; } =
    [
        new(0, 100, "Anak Baru", "Rookie", 0f),
        new(101, 300, "Tukang Ribut", "Street Brawler", 0.05f),
        new(301, 600, "Jagoan Kampung", "Kampung Hero", 0.10f),
        new(601, 1000, "Jawara Daerah", "Regional Champion", 0.15f),
        new(1001, 2000, "Pendekar Nusantara", "Archipelago Master", 0.20f),
        new(2001, int.MaxValue, "Legenda Tarung Derajat", "Legend of Tarung Derajat", 0.25f)
    ];

    public static ReputationRank GetRank(int reputation)
    {
        for (int i = Ranks.Count - 1; i >= 0; i--)
        {
            if (reputation >= Ranks[i].MinPoints) return Ranks[i];
        }
        return Ranks[0];
    }
}
