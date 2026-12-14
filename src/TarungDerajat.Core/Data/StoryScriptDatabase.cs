namespace TarungDerajat.Core.Data;

public sealed record CutsceneBeat(
    string BackgroundKey,
    string? SpeakerName,
    string? SpeakerSpriteKey,
    LocalizedText Headline,
    LocalizedText Narration,
    float DurationSeconds,
    uint AccentColorHex,
    bool LightningFlash,
    bool EmberParticles);

public sealed record SideQuestDefinition(
    string Id,
    int ChapterNumber,
    string Location,
    LocalizedText Title,
    LocalizedText Description,
    LocalizedText RewardLabel,
    int ReputationReward,
    int RupiahReward);

public sealed record MoralChoiceOption(
    string Id,
    LocalizedText Label,
    LocalizedText Consequence,
    int ReputationDelta,
    bool RecruitsAlly,
    int EndingAlignment); // +1 Legenda/True, 0 Terakhir, -1 Penguasa Jalanan

public sealed record EndingDefinition(
    string Code,
    LocalizedText Title,
    LocalizedText Epilogue,
    LocalizedText UnlockSummary);

public static class StoryScriptDatabase
{
    public static IReadOnlyList<CutsceneBeat> OpeningStory { get; } =
    [
        new("opening_geger_jagat", null, null,
            new("BABAK I — GEGER JAGAT", "ACT I — THE GEGER JAGAT"),
            new("Malam itu langit Nusantara terbelah kilat merah-emas. Fenomena misterius 'Geger Jagat' melanda dari Jakarta hingga ujung Papua—jawara mendadak beringas, perguruan silat bertikai, dan makhluk gaib turun ke jalanan.",
                "That night, the skies of Nusantara fractured with crimson-gold lightning. A strange phenomenon called 'Geger Jagat' swept from Jakarta to Papua—champions turned hostile, martial schools clashed, and spirits walked the streets."),
            5.8f, 0xFFD63E3A, true, true),

        new("opening_lingkar_hitam", "Sang Mahajago", "mahajago",
            new("BABAK II — LINGKAR HITAM NUSANTARA", "ACT II — THE BLACK CIRCLE"),
            new("Di balik kekacauan ini berdiri organisasi bayangan LINGKAR HITAM NUSANTARA. Pemimpinnya, Sang Mahajago, memburu 12 Pusaka Pamungkas demi meruntuhkan batas alam nyata dan alam gaib.",
                "Behind the chaos stands the shadow syndicate LINGKAR HITAM NUSANTARA. Its leader, Sang Mahajago, hunts the 12 Ultimate Pusaka relics to tear down the boundary between mortal and spirit realms."),
            5.8f, 0xFFE8AA3D, true, true),

        new("opening_heroes_assemble", "Bang Jali", "jali",
            new("BABAK III — EMPAT JAGOAN BERSATU", "ACT III — FOUR CHAMPIONS RISE"),
            new("Namun Nusantara tak tinggal diam. Dari gang sempit Jakarta, panggung tari Jogja, ruang lab Bandung, hingga warung jamu Jawa Tengah—empat petarung tak terduga melangkah maju. Bang Jali: \"Lu jual, gue borong!\"",
                "Yet Nusantara will not fall quietly. From Jakarta alleys, Yogyakarta dance halls, Bandung engineering labs, and a Central Java jamu stall—four unlikely champions step forward. Bang Jali: \"You deal it, I'll buy the whole lot!\""),
            6.0f, 0xFF2FB588, false, true),

        new("ch01_jakarta_alley", "Mbah Kromo", "kromo",
            new("BABAK IV — SATU NUSANTARA", "ACT IV — ONE ARCHIPELAGO"),
            new("\"Jurus paling hebat bukan yang bisa merobohkan seribu orang. Tapi yang bisa menghentikan satu orang dari jalan yang salah.\" — Mbah Kromo. Perjalanan lintas 12 wilayah Nusantara dimulai malam ini!",
                "\"The greatest technique is not one that fells a thousand foes, but one that stops a single soul from walking the wrong path.\" — Mbah Kromo. The journey across 12 regions begins tonight!"),
            5.5f, 0xFFE8AA3D, false, false)
    ];

    public static IReadOnlyList<CutsceneBeat> GetChapterIntro(int chapterNumber, HeroId heroId)
    {
        var ch = ChapterDatabase.Get(chapterNumber);
        var hero = CharacterRoster.Get(heroId);
        var banter = GetSignatureBanter(chapterNumber, heroId);

        return
        [
            new(ch.BackgroundAssetKey, ch.RegionName, null,
                new($"CHAPTER {ch.Number}: {ch.Title.Id.ToUpperInvariant()}", $"CHAPTER {ch.Number}: {ch.Title.En.ToUpperInvariant()}"),
                ch.StoryBeat,
                4.2f, ch.ThemeTintHex, chapterNumber >= 8, chapterNumber is 3 or 5 or 12),

            new(ch.BackgroundAssetKey, hero.DisplayName, hero.SpriteKey,
                new($"{hero.DisplayName} — {hero.Title}", $"{hero.DisplayName} — {hero.Title}"),
                banter,
                4.0f, hero.AccentColorHex, false, false)
        ];
    }

    public static LocalizedText GetSignatureBanter(int chapterNumber, HeroId heroId) => (chapterNumber, heroId) switch
    {
        (1, HeroId.BangJali) => new("Preman: \"Lu tahu siapa gue?\"  |  Bang Jali: \"Emang lu siapa? Ketua panitia tujuhbelasan?\"",
            "Thug: \"Do you know who I am?\"  |  Bang Jali: \"Who? Chair of the Independence Day committee?\""),
        (2, HeroId.Ujang) => new("Geng Motor: \"Wilayah sini punya kita!\"  |  Ujang: \"Bang, saya cuma mau nyari Wi-Fi buat upload skripsi.\"",
            "Biker Gang: \"This turf is ours!\"  |  Ujang: \"Bro, I literally just need Wi-Fi to upload my thesis.\""),
        (3, HeroId.MbahKromo) => new("Genderuwo: \"AKU AKAN MEMAKAN JIWAMU!\"  |  Mbah Kromo: \"Mbah punya asam urat, mau sekalian?\"",
            "Genderuwo: \"I SHALL DEVOUR YOUR SOUL!\"  |  Mbah Kromo: \"Grandpa's got gout too—want a serving?\""),
        (4, HeroId.MbakSekar) => new("Jawara: \"Perempuan tidak pantas masuk arena!\"  |  Sekar: \"Tenang, nanti saya ajari cara keluar arena.\"",
            "Champion: \"Women don't belong in the arena!\"  |  Sekar: \"Relax, I'll teach you the fastest way out.\""),
        (12, _) => new("Sang Mahajago: \"Tunjukkan apakah silat Nusantara masih layak bertahan!\"  |  Mbah Kromo: \"Pulanglah, Arya. Guru datang menjemputmu.\"",
            "Sang Mahajago: \"Show me if Nusantara's martial spirit still deserves to stand!\"  |  Mbah Kromo: \"Come home, Arya. Your master came to bring you back.\""),
        _ => new($"{CharacterRoster.Get(heroId).DisplayName}: {CharacterRoster.Get(heroId).Catchphrase} — Mari bereskan Geger Jagat di {ChapterDatabase.Get(chapterNumber).RegionName}!",
            $"{CharacterRoster.Get(heroId).DisplayName}: {CharacterRoster.Get(heroId).Catchphrase} — Let's end the Geger Jagat in {ChapterDatabase.Get(chapterNumber).RegionName}!")
    };

    public static IReadOnlyList<MoralChoiceOption> PostBossChoices { get; } =
    [
        new("forgive_recruit",
            new("Maafkan & Rekrut Jadi Sekutu", "Forgive & Recruit as Ally"),
            new("Reputasi +150 • Membuka Assist Sekutu • Mengarah ke Ending Legenda / True Ending",
                "Reputation +150 • Unlocks Ally Assist • Leads toward Legend / True Ending"),
            150, true, +1),

        new("hand_to_citizens",
            new("Serahkan ke Pak RT & Warga", "Hand Over to Local Elders"),
            new("Reputasi +90 • Diskon Warung Hub 15% • Mengarah ke Ending Jagoan Terakhir",
                "Reputation +90 • 15% Warung Hub Discount • Leads toward Last Champion Ending"),
            90, false, 0),

        new("claim_turf",
            new("Biarkan Pergi & Kuasai Arena", "Let Go & Claim Underground Turf"),
            new("Rupiah +40.000 • Reputasi +40 • Mengarah ke Ending Penguasa Jalanan",
                "Rupiah +40,000 • Reputation +40 • Leads toward Street Overlord Ending"),
            40, false, -1)
    ];

    public static IReadOnlyList<SideQuestDefinition> SideQuests { get; } =
    [
        new("sq_bakso", 1, "Jakarta — Gang Kampung",
            new("Bakso Hilang Misterius", "The Vanishing Meatballs"),
            new("Tuyul jahil mencuri stok bakso gerobak Mang Udin. Tangkap biang keroknya sebelum jam makan siang!",
                "Mischievous tuyul spirits are stealing Mang Udin's bakso cart stock. Catch them before lunch rush!"),
            new("Resep Bakso Sakti (Heal +45%)", "Sacred Bakso Recipe (Heal +45%)"), 120, 25000),

        new("sq_skripsi", 2, "Bandung — Kampus & Braga",
            new("Skripsi Tak Kunjung Selesai", "The Never-Ending Thesis"),
            new("Ujang harus menyelamatkan dosen pembimbingnya yang dicegat geng motor demi tanda tangan ACC Bab 4.",
                "Ujang must rescue his thesis advisor cornered by bikers just to get Chapter 4 signed off."),
            new("Modifikasi Drone Overcharge", "Overcharged Drone Gadget"), 140, 30000),

        new("sq_sandal", 1, "Jakarta — Rusun",
            new("Sandal Emak Hilang", "The Cursed Flip-Flop"),
            new("Sandal jepit milik Ketua Arisan terkena energi Geger Jagat dan mulai beterbangan menghajar warga!",
                "The Arisan Chairwoman's flip-flop got infused by Geger Jagat energy and is flying around bonking people!"),
            new("Senjata Sandal Legendaris", "Legendary Flip-Flop Weapon"), 160, 22000),

        new("sq_pocong", 2, "Sukabumi — Jalan Malam",
            new("Balapan Pocong", "Midnight Pocong Sprint"),
            new("Tantangan adu cepat melompat melawan pocong lokal di jalanan berkabut Sukabumi.",
                "A high-speed midnight hopping race against a surprisingly competitive Sukabumi pocong."),
            new("Skill Pasif Lompat Kilat", "Flash Hop Passive"), 150, 28000),

        new("sq_mbah", 3, "Jawa Tengah — Desa Lama",
            new("Mbah Lupa Jalan Pulang", "Grandpa's Forgotten Road"),
            new("Misi emosional menelusuri padepokan masa kecil Mbah Kromo tempat Arya Wisesa pertama kali berlatih.",
                "An emotional walk through Mbah Kromo's childhood dojo where Arya Wisesa first trained."),
            new("Ultimate Alternatif: Cahaya Padepokan", "Alternate Ultimate: Dojo Radiance"), 220, 35000)
    ];

    public static IReadOnlyList<EndingDefinition> Endings { get; } =
    [
        new("TRUE", new("True Ending — Satu Nusantara", "True Ending — One Nusantara"),
            new("Seluruh jawara daerah dan penjaga gaib bersatu di Pulau Terlarang. Arya Wisesa sadar di pelukan gurunya Mbah Kromo, 12 Pusaka kembali ke tempatnya, dan Geger Jagat sirna selamanya.",
                "Regional champions and spirit guardians unite on Pulau Terlarang. Arya Wisesa reconciles with Master Kromo, the 12 Pusaka return home, and Geger Jagat fades forever."),
            new("Membuka Karakter Rahasia Sang Mahajago & New Game+!", "Unlocks Secret Character Sang Mahajago & New Game+!")),

        new("A", new("Ending A — Legenda Nusantara", "Ending A — Legend of Nusantara"),
            new("Daerah-daerah Nusantara kembali bersatu dan Sang Mahajago disadarkan dari ambisinya. Empat jagoan merayakan kemenangan dengan makan nasi padang bersama warga.",
                "The archipelago's regions reunite and Sang Mahajago turns away from darkness. The four champions celebrate over a giant Nasi Padang feast."),
            new("Membuka Profesor Guntur & Kostum Pendekar Pusaka!", "Unlocks Profesor Guntur & Heritage Warrior Costume!")),

        new("B", new("Ending B — Jagoan Terakhir", "Ending B — The Last Champion"),
            new("Sang Mahajago berhasil dikalahkan, namun sisa jaringan Lingkar Hitam masih bersembunyi di pelabuhan bayangan—menunggu petualangan berikutnya.",
                "Sang Mahajago falls in battle, yet remnants of Lingkar Hitam still linger in the shadows—setting the stage for another fight."),
            new("Membuka Mode Boss Rush & Endless Nusantara!", "Unlocks Boss Rush & Endless Nusantara Modes!")),

        new("C", new("Ending C — Penguasa Jalanan", "Ending C — Overlord of the Streets"),
            new("Kamu mengambil alih seluruh arena bawah tanah Nusantara dengan tangan besi—ditakuti semua jawara, namun kehilangan kepercayaan para sekutu.",
                "You seize every underground arena across Nusantara with an iron fist—feared by all, yet standing alone without allies."),
            new("Membuka Palet Gelap & Mode Versus Hardcore!", "Unlocks Shadow Palette & Hardcore Versus Mode!"))
    ];
}
