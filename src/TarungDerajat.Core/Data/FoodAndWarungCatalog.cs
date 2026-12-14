namespace TarungDerajat.Core.Data;

public enum FoodBuffType
{
    HealHpPercent,
    AttackBoost,
    CritBoost,
    DefenseBoost,
    AttackSpeedBoost,
    StaminaRecovery,
    HpRegen,
    ResistanceBoost,
    SpiritRecovery,
    MaxStaminaBoost,
    CoolAdrenaline
}

public sealed record NusantaraFood(
    string Id,
    string Name,
    string Origin,
    int PriceRupiah,
    FoodBuffType BuffType,
    float Value,
    float DurationSeconds,
    LocalizedText EffectLabel,
    LocalizedText FlavorNote);

public sealed record StreetPropWeapon(
    string Id,
    string Name,
    bool IsTraditional,
    float BonusDamage,
    float Reach,
    int Durability,
    LocalizedText Flavor);

public sealed record NusantaraCostume(
    string Id,
    string Name,
    int PriceRupiah,
    uint PrimaryTintHex,
    uint SecondaryTintHex,
    LocalizedText Description);

public sealed record RecruitableAlly(
    string Id,
    string Name,
    string Region,
    string AssistMoveName,
    float AssistDamage,
    LocalizedText Callout,
    int UnlockChapter);

public static class FoodAndWarungCatalog
{
    public static IReadOnlyList<NusantaraFood> Foods { get; } =
    [
        new("bakso", "Bakso Urat Komplit", "Jakarta", 15000, FoodBuffType.HealHpPercent, 0.30f, 0f,
            new("HP +30%", "HP +30%"), new("Kuah kaldu panas langsung bikin badan segar lagi.", "Steaming broth restores fighting grit instantly.")),
        new("nasi_padang", "Nasi Padang Bungkus", "Sumatera Barat", 28000, FoodBuffType.HealHpPercent, 0.60f, 0f,
            new("HP +60%", "HP +60%"), new("Porsi dibungkus selalu lebih banyak, tenaga pulih total!", "Takeaway portions are always double—huge recovery!")),
        new("rendang", "Rendang Daging Empuk", "Sumatera Barat", 35000, FoodBuffType.AttackBoost, 0.15f, 90f,
            new("Attack +15% (90d)", "Attack +15% (90s)"), new("Rempah Minang membakar kekuatan bogem.", "Rich Minang spices supercharge every punch.")),
        new("sate_madura", "Sate Madura 10 Tusuk", "Jawa Timur", 25000, FoodBuffType.CritBoost, 0.10f, 90f,
            new("Critical +10% (90d)", "Critical +10% (90s)"), new("Bumbu kacang legendaris menajamkan akurasi serangan.", "Legendary peanut sauce sharpens critical precision.")),
        new("gudeg", "Gudeg Krecek Jogja", "Yogyakarta", 24000, FoodBuffType.DefenseBoost, 0.15f, 90f,
            new("Defense +15% (90d)", "Defense +15% (90s)"), new("Manis gurih membuat kuda-kuda makin kokoh.", "Sweet-savory comfort fortifies your stance.")),
        new("seblak", "Seblak Ceker Level 5", "Jawa Barat", 20000, FoodBuffType.AttackSpeedBoost, 0.10f, 75f,
            new("Attack Speed +10% (75d)", "Attack Speed +10% (75s)"), new("Pedasnya bikin gerakan tangan secepat kilat!", "Fiery kencur spice accelerates combo speed!")),
        new("rawon", "Rawon Setan Surabaya", "Jawa Timur", 26000, FoodBuffType.StaminaRecovery, 0.35f, 75f,
            new("Pemulihan Stamina +35%", "Stamina Recovery +35%"), new("Kluwek pekat menjaga napas tetap panjang.", "Deep kluwek broth keeps stamina flowing.")),
        new("soto_betawi", "Soto Betawi Kuah Susu", "Jakarta", 27000, FoodBuffType.HpRegen, 3.5f, 45f,
            new("Regenerasi HP (45d)", "HP Regeneration (45s)"), new("Hangat dan gurih, menyembuhkan luka perlahan.", "Warm savory broth steadily mends wounds.")),
        new("papeda", "Papeda Ikan Kuah Kuning", "Papua & Maluku", 30000, FoodBuffType.ResistanceBoost, 0.15f, 90f,
            new("Ketahanan +15% (90d)", "Resistance +15% (90s)"), new("Kenyal penuh energi timur, kebal stagger!", "Eastern stamina staple—resists stagger and status!")),
        new("jamu", "Jamu Beras Kencur Mbah", "Jawa Tengah", 18000, FoodBuffType.SpiritRecovery, 40f, 0f,
            new("Semangat Petarung +40%", "Fighter Spirit +40%"), new("Racikan asli Mbah Kromo—semangat langsung membara.", "Mbah Kromo's secret recipe refills spirit fast.")),
        new("kopi_tubruk", "Kopi Tubruk Hitam", "Nusantara", 12000, FoodBuffType.MaxStaminaBoost, 0.20f, 90f,
            new("Stamina +20% (90d)", "Stamina +20% (90s)"), new("Wajib buat begadang ngerjain skripsi & gebuk preman.", "Mandatory for late-night thesis runs & street brawls.")),
        new("es_cendol", "Es Cendol Dawet Segar", "Jawa Tengah", 14000, FoodBuffType.CoolAdrenaline, 1.0f, 0f,
            new("Dinginkan Adrenalin + HP +15%", "Cool Overheat + HP +15%"), new("Meredakan panas Mode Nekat & menyegarkan kepala.", "Cools adrenaline overheat and resets composure.")),
    ];

    public static IReadOnlyList<StreetPropWeapon> Weapons { get; } =
    [
        new("sapu_lidi", "Sapu Lidi", false, 11f, 95f, 8, new("Senjata legendaris teras rumah.", "Legendary front-porch discipline tool.")),
        new("sandal_jepit", "Sandal Jepit Swallow", false, 14f, 150f, 6, new("Dilempar dengan akurasi panas Emak-emak.", "Thrown with heat-seeking maternal accuracy.")),
        new("gayung", "Gayung Pink", false, 12f, 70f, 7, new("Ringan, nyaring, dan memalukan lawan.", "Light, loud, and deeply humiliating.")),
        new("panci", "Panci Warteg", false, 19f, 78f, 6, new("Efek 'DONG!' yang langsung membuat pusing.", "Guaranteed 'CLANG!' concussion stun.")),
        new("kursi_plastik", "Kursi Plastik Warung", false, 22f, 92f, 4, new("Ikon perkelahian jalanan sejati.", "True street-brawl icon.")),
        new("galon", "Galon Kosong", false, 20f, 88f, 5, new("Bunyi 'BUNG!' keras saat menghantam preman.", "Booming hollow thud on impact.")),
        new("gitar_pengamen", "Gitar Pengamen", false, 24f, 98f, 4, new("Satu akor keras membubarkan satu geng.", "One loud chord clears the entire alley.")),
        new("tongkat_parkir", "Tongkat Parkir", false, 16f, 86f, 9, new("Terus... terus... OP! Kena kepala!", "Keep backing up... STOP! Bonk!")),
        new("tongkat_kayu", "Tongkat Kayu Silat", true, 23f, 110f, 10, new("Senjata latihan pendekar lintas daerah.", "Traditional martial arts training staff.")),
        new("bambu_latihan", "Bambu Latihan Nusantara", true, 26f, 118f, 9, new("Lentur, panjang, dan penuh daya lenting.", "Flexible bamboo staff with immense reach."))
    ];

    public static IReadOnlyList<NusantaraCostume> Costumes { get; } =
    [
        new("default", "Seragam Asli Jagoan", 0, 0xFFFFFFFF, 0xFFE8AA3D, new("Tampilan ikonik khas sang jagoan.", "Signature iconic fighter outfit.")),
        new("preman_80s", "Jaket Preman 1980-an", 45000, 0xFFF5C6A5, 0xFFD63E3A, new("Gaya klasik jalanan retro tahun 80-an.", "Classic 1980s retro Jakarta street style.")),
        new("mahasiswa", "Jaket Almamater Kampus", 35000, 0xFF7DD3FC, 0xFF2FB588, new("Seragam kebanggaan pejuang SKS.", "Proud university varsity jacket.")),
        new("pendekar", "Jubah Pendekar Pusaka", 75000, 0xFFFDE68A, 0xFFE8AA3D, new("Motif batik emas megah para penjaga Nusantara.", "Regal gold-batik attire of Nusantara guardians.")),
        new("festival", "Busana Festival Nusantara", 60000, 0xFFFCA5A5, 0xFFF59E0B, new("Warna meriah karnaval budaya daerah.", "Vibrant archipelago cultural festival attire.")),
        new("retro_arcade", "Palet Retro Arcade 1991", 50000, 0xFFA7F3D0, 0xFF38BDF8, new("Palet warna nostalgia mesin dingdong 90-an.", "Nostalgic 1990s CRT arcade cabinet palette."))
    ];

    public static IReadOnlyList<RecruitableAlly> Allies { get; } =
    [
        new("bang_guntur", "Bang Guntur", "Jakarta", "Halilintar Betawi", 68f,
            new("Bang Guntur masuk arena: \"Awas, giliran Betawi bicara!\"", "Bang Guntur drops in: \"Stand back, Betawi thunder incoming!\""), 1),
        new("kang_dadan", "Kang Dadan Macan Tutul", "Jawa Barat", "Cakar Maenpo", 74f,
            new("Kang Dadan melesat: \"Punten, numpang lewat!\"", "Kang Dadan dashes in: \"Pardon me, Maenpo coming through!\""), 2),
        new("datuk_marajo", "Datuk Marajo", "Sumatera Barat", "Terkaman Silek Harimau", 84f,
            new("Datuk Marajo menerjang: \"Harimau Minang tak pernah mundur!\"", "Datuk Marajo pounces: \"The Minang Tiger never retreats!\""), 6),
        new("panglima_banyu", "Panglima Banyu", "Kalimantan", "Sapu Mandau Rimba", 90f,
            new("Panglima Banyu hadir: \"Rimba membalas!\"", "Panglima Banyu strikes: \"The rainforest strikes back!\""), 9),
        new("daeng_manggala", "Daeng Manggala", "Sulawesi", "Kilat Badik Makassar", 96f,
            new("Daeng Manggala menebas: \"Ewako! Habisi mereka!\"", "Daeng Manggala slashes: \"Ewako! Finish them!\""), 10)
    ];
}
