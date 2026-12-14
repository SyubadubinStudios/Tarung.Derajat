namespace TarungDerajat.Core.Data;

public enum HeroId
{
    BangJali,
    MbakSekar,
    Ujang,
    MbahKromo,
    // Unlockable Secret Characters
    BangGuntur,
    NyiBayang,
    PakRt,
    SiUcok,
    ProfesorGuntur,
    SangMahajago
}

public enum FighterArchetype
{
    BalancedBrawler,
    SpeedAcrobat,
    GadgetController,
    CounterMaster,
    HeavyPowerhouse,
    ShadowAssassin
}

public sealed record JurusMove(
    string Id,
    string Name,
    LocalizedText Description,
    float BaseDamage,
    float SpiritCost,
    float Range,
    int HitCount,
    bool ArmorBreakAtMaxMastery,
    string MasteryLv1Desc,
    string MasteryLv3Desc,
    string MasteryLv5Desc);

public sealed record SynergyFinisher(
    HeroId PartnerA,
    HeroId PartnerB,
    string Name,
    LocalizedText Description,
    float Damage,
    string Callout);

public sealed record HeroDefinition(
    HeroId Id,
    string DisplayName,
    string FullName,
    string Title,
    int Age,
    string Origin,
    LocalizedText Bio,
    LocalizedText FightingStyle,
    string Catchphrase,
    FighterArchetype Archetype,
    string SpriteKey,
    uint AccentColorHex,
    float MaxHp,
    float BaseAttack,
    float BaseDefense,
    float MoveSpeed,
    float ComboSpeed,
    bool IsSecret,
    string UnlockCondition,
    HeroId? RivalId,
    string UltimateName,
    LocalizedText UltimateDesc,
    IReadOnlyList<JurusMove> Moves);

public static class CharacterRoster
{
    public static IReadOnlyList<HeroDefinition> All { get; } =
    [
        new HeroDefinition(
            HeroId.BangJali,
            "Bang Jali",
            "Jali Saputra",
            "Raja Jalanan",
            35,
            "Jakarta",
            new("Mantan tukang parkir & pelatih bela diri Jakarta yang ceplas-ceplos, humoris, dan selalu membela warga kecil.",
                "Former Jakarta parking attendant & martial arts coach—outspoken, witty, and fierce protector of everyday folks."),
            new("Street fighting, pukulan cepat, sikut, lutut, bantingan, dan counterattack keras.",
                "Street fighting, rapid punches, elbows, knees, asphalt slams, and heavy counterattacks."),
            "\"Lu jual, gue borong!\"",
            FighterArchetype.BalancedBrawler,
            "jali",
            0xFFD63E3A,
            MaxHp: 220f,
            BaseAttack: 22f,
            BaseDefense: 14f,
            MoveSpeed: 230f,
            ComboSpeed: 1.05f,
            IsSecret: false,
            UnlockCondition: "Starter",
            RivalId: HeroId.BangGuntur,
            UltimateName: "Amukan Jali",
            UltimateDesc: new("Rangkaian combo beringas dengan efek slow-motion yang menghancurkan pertahanan lawan.",
                "Relentless slow-motion street brawler combo flurry that shatters enemy guard."),
            Moves:
            [
                new("bogem_betawi", "Bogem Betawi", new("Kombo tinju jalanan Betawi beruntun.", "Rapid Betawi street boxing flurry."), 24f, 15f, 76f, 3, true,
                    "3 pukulan cepat", "5 pukulan + knockback", "7 pukulan + armor break + finisher"),
                new("tendangan_petir", "Tendangan Petir", new("Tendangan melompat menyambar dari udara.", "Leaping thunderbolt kick."), 28f, 18f, 92f, 2, true,
                    "1 hantaman udara", "2 hantaman + wall bounce", "3 hantaman petir + stun"),
                new("sikut_terminal", "Sikut Terminal", new("Serangan sikut jarak dekat pemecah blok.", "Close-range elbow guard breaker."), 26f, 16f, 64f, 2, true,
                    "Pecah guard ringan", "Pecah guard + stun 1.2d", "Armor break total + shockwave"),
                new("bantingan_aspal", "Bantingan Aspal", new("Bantingan keras ke aspal dengan getaran area.", "Devastating asphalt slam with AoE shockwave."), 34f, 22f, 88f, 1, true,
                    "Banting 1 lawan", "Banting + gelombang area", "Banting raksasa + pantulan tanah"),
                new("hajar_keroyokan", "Hajar Keroyokan", new("Sapuan putar untuk membubarkan kepungan preman.", "360-degree crowd-clearing sweep."), 30f, 24f, 115f, 4, true,
                    "Sapuan 360 derajat", "Sapuan + pushback luas", "Tornado tinju + armor break")
            ]),

        new HeroDefinition(
            HeroId.MbakSekar,
            "Mbak Sekar",
            "Sekar Ayuningtyas",
            "Bunga Berduri",
            27,
            "Yogyakarta",
            new("Instruktur bela diri dan penari tradisional Yogyakarta yang anggun, cerdas, dan tajam sindirannya.",
                "Yogyakarta martial arts instructor and classical dancer—graceful, razor-sharp, and sarcastically fearless."),
            new("Pencak silat dipadu dance combat—sangat cepat, akrobatik, dan mematikan di udara.",
                "Pencak silat fused with classical dance combat—blistering speed, acrobatics, and aerial combos."),
            "\"Tenang, nanti saya ajari cara keluar arena.\"",
            FighterArchetype.SpeedAcrobat,
            "sekar",
            0xFFE8AA3D,
            MaxHp: 180f,
            BaseAttack: 19f,
            BaseDefense: 10f,
            MoveSpeed: 285f,
            ComboSpeed: 1.32f,
            IsSecret: false,
            UnlockCondition: "Starter",
            RivalId: HeroId.SangMahajago,
            UltimateName: "Tari Badai",
            UltimateDesc: new("Tarian selendang badai berputar yang melibas seluruh musuh dalam radius lebar.",
                "Whirling crimson selendang tempest shredding every enemy across the arena."),
            Moves:
            [
                new("kembang_maut", "Kembang Maut", new("Tusukan silat beruntun secepat kelopak gugur.", "Blinding petal-flurry silat strikes."), 20f, 14f, 84f, 4, true,
                    "4 tebasan cepat", "6 tebasan + bleed ringan", "8 tebasan badai + kritikal"),
                new("putaran_kenanga", "Putaran Kenanga", new("Tendangan berputar melayang yang memicu air combo.", "Rising spinning kick that launches foes."), 24f, 16f, 94f, 3, true,
                    "Angkat musuh ke udara", "Putaran ganda + juggle", "Topan kenanga + wall bounce"),
                new("tendangan_merak", "Tendangan Merak", new("Tendangan tinggi jangkauan jauh mematahkan momentum lawan.", "High-arc peacock kick with long reach."), 26f, 18f, 108f, 2, true,
                    "Jangkauan jauh", "Jangkauan + dorongan keras", "Merak emas + armor break"),
                new("selendang_angin", "Selendang Angin", new("Cambukan selendang sutra yang menarik musuh ke dekat.", "Silk scarf whip pulling enemies in."), 22f, 18f, 145f, 3, false,
                    "Tarik 1 musuh", "Tarik kelompok kecil", "Pusaran selendang + stun"),
                new("seribu_kelopak", "Seribu Kelopak", new("Tarian tebasan udara tanpa henti.", "Relentless aerial petal barrage."), 32f, 25f, 120f, 6, true,
                    "6 serangan kelopak", "9 serangan + gerak cepat", "12 serangan + ledakan kelopak")
            ]),

        new HeroDefinition(
            HeroId.Ujang,
            "Ujang",
            "Ujang Firmansyah",
            "Mahasiswa Semester Abadi",
            24,
            "Bandung",
            new("Mahasiswa teknik semester 14 asal Bandung, jago meretas dan merakit gadget, namun skripsinya tak kunjung ACC.",
                "14th-semester Bandung engineering student—brilliant hacker and gadgeteer still battling his unfinished thesis."),
            new("Urban martial arts & gadget combat jarak menengah dengan drone, tas berat, dan crowd control.",
                "Urban martial arts and mid-range gadget combat with campus drone, weighted backpack, and crowd control."),
            "\"Bang, saya cuma mau nyari Wi-Fi buat upload skripsi.\"",
            FighterArchetype.GadgetController,
            "ujang",
            0xFF2FB588,
            MaxHp: 195f,
            BaseAttack: 20f,
            BaseDefense: 11f,
            MoveSpeed: 248f,
            ComboSpeed: 1.12f,
            IsSecret: false,
            UnlockCondition: "Starter",
            RivalId: HeroId.ProfesorGuntur,
            UltimateName: "Sidang Terakhir",
            UltimateDesc: new("Combo brutal tas penuh buku referensi + laser overcharge Drone Kampus!",
                "Thesis-defense barrage swinging an encyclopedia-packed backpack backed by overcharged campus drone beams!"),
            Moves:
            [
                new("tendangan_deadline", "Tendangan Deadline", new("Tendangan gesit penuh kepanikan jelang tenggat.", "Panic-fueled sprint kick before midnight."), 22f, 14f, 92f, 2, false,
                    "Tendangan dorong cepat", "Tendangan ganda + dash", "Kilat deadline + stun"),
                new("bogem_revisi", "Bogem Revisi", new("Pukulan berulang bak catatan revisi dosen.", "Relentless strikes like endless advisor revisions."), 23f, 15f, 82f, 3, true,
                    "3 pukulan revisi", "5 pukulan + debuff defense", "7 pukulan + armor break"),
                new("tas_ransel_sakti", "Tas Ransel Sakti", new("Ayunan tas berisi laptop dan 5 jilid buku teknik.", "Heavy backpack slam loaded with textbooks."), 30f, 20f, 112f, 2, true,
                    "Ayunan area depan", "Ayunan + knockback jauh", "Hantaman raksasa + ground slam"),
                new("drone_kampus", "Drone Kampus", new("Drone menyetrum musuh dari kejauhan (bonus saat hujan!).", "Campus drone zaps foes at range (rain bonus!)."), 25f, 20f, 195f, 4, false,
                    "Sengatan listrik tunggal", "Sengatan berantai 3 target", "EMP kampus + stun area"),
                new("skripsi_pamungkas", "Skripsi Pamungkas", new("Lemparan tumpukan draf skripsi setebal 800 halaman.", "Hurls an 800-page thesis draft shockwave."), 34f, 25f, 160f, 3, true,
                    "Proyektil berat", "Tembus 3 musuh", "Ledakan ACC + armor break")
            ]),

        new HeroDefinition(
            HeroId.MbahKromo,
            "Mbah Kromo",
            "Kromo Wijoyo",
            "Legenda Tua",
            73,
            "Jawa Tengah",
            new("Penjual jamu yang tampak pikun dan sering tertidur—padahal pendekar legendaris dan mantan guru Sang Mahajago.",
                "Sleepy 73-year-old herbal tonic vendor—secretly a living martial legend and former master of Sang Mahajago."),
            new("Silat tua penuh tenaga dalam, counter mematikan, kuncian tulang, dan damage raksasa.",
                "Ancient internal-energy silat focused on devastating counters, bone locks, and colossal palm strikes."),
            "\"Mbah punya asam urat, mau sekalian?\"",
            FighterArchetype.CounterMaster,
            "kromo",
            0xFFF2C14E,
            MaxHp: 255f,
            BaseAttack: 29f,
            BaseDefense: 20f,
            MoveSpeed: 192f,
            ComboSpeed: 0.92f,
            IsSecret: false,
            UnlockCondition: "Starter",
            RivalId: HeroId.SangMahajago,
            UltimateName: "Mbah Mengamuk",
            UltimateDesc: new("Membangkitkan tenaga prima masa muda selama 15 detik: kecepatan & damage melonjak drastis!",
                "Awakens prime-of-youth golden chi for 15 seconds—massively surging speed, poise, and palm strike damage!"),
            Moves:
            [
                new("tapak_kakek", "Tapak Kakek", new("Hantaman telapak tenaga dalam yang menggetarkan tanah.", "Golden internal-energy palm blast."), 32f, 16f, 96f, 2, true,
                    "Gelombang tapak emas", "Tapak + dorong jauh", "Tapak gempa + armor break"),
                new("sapu_jagat", "Sapu Jagat", new("Sapuan rendah merobohkan seluruh lawan sekitar.", "Low sweeping strike knocking down nearby foes."), 28f, 18f, 118f, 2, false,
                    "Sapuan jatuh area", "Sapuan + pantulan tanah", "Badai sapu jagat + stun"),
                new("kunci_tulang", "Kunci Tulang", new("Kuncian silat tua dengan efek counter brutal.", "Ancient joint lock with brutal counter follow-up."), 35f, 20f, 70f, 1, true,
                    "Kunci & banting 1 musuh", "Kunci + stun 2 detik", "Kunci pamungkas + armor break"),
                new("langkah_bayangan", "Langkah Bayangan", new("Menghilang sekejap dan muncul di belakang musuh.", "Vanish step reappearing behind targets."), 26f, 18f, 140f, 2, false,
                    "Tembus 1 lawan", "Tembus + serangan belakang", "Bayangan emas + kritikal pasti"),
                new("pukulan_seratus_tahun", "Pukulan Seratus Tahun", new("Satu pukulan terfokus dari pengalaman tujuh dekade.", "One focused punch forged over seven decades."), 44f, 28f, 104f, 1, true,
                    "Damage tunggal masif", "Damage + gelombang kejut", "Hancurkan armor + wall bounce")
            ]),

        // === 6 UNLOCKABLE SECRET CHARACTERS (Section 14) ===
        new HeroDefinition(
            HeroId.BangGuntur, "Bang Guntur", "Guntur Mahendra", "Jawara Silat Betawi", 38, "Jakarta",
            new("Jawara silat Betawi yang awalnya salah paham, lalu menjadi sekutu terkuat Bang Jali.",
                "Formidable Betawi silat champion—first a rival, later Bang Jali's fiercest ally."),
            new("Silat Betawi berat, tangkisan baja, dan tendangan petir ganda.", "Heavy Betawi silat, iron guard, and twin lightning kicks."),
            "\"Jagoan sejati gak pernah mukul warga sendiri!\"", FighterArchetype.HeavyPowerhouse, "jali", 0xFFDC7633,
            240f, 26f, 17f, 222f, 1.0f, true, "Kalahkan & Rekrut Bang Guntur di Chapter 1", HeroId.BangJali,
            "Halilintar Betawi", new("Badai petir silat Betawi melumpuhkan satu layar.", "Betawi thunderstorm strike stunning the arena."),
            [new("bantingan_betawi", "Bantingan Betawi", new("Bantingan jawara Jakarta.", "Jakarta champion throw."), 32f, 18f, 84f, 2, true, "Banting kuat", "Banting area", "Banting halilintar")]),

        new HeroDefinition(
            HeroId.NyiBayang, "Nyi Bayang", "Rarasati", "Penjaga Bayangan Keraton", 29, "Yogyakarta",
            new("Pendekar misterius yang menguasai jurus bayangan dan selendang kabut.",
                "Mysterious shadow guardian mastering phantom steps and mist ribbons."),
            new("Langkah bayangan & tebasan cepat.", "Shadow steps and rapid phantom slashes."),
            "\"Bayangan tidak pernah meleset.\"", FighterArchetype.ShadowAssassin, "sekar", 0xFF9B59B6,
            185f, 23f, 11f, 292f, 1.36f, true, "Selesaikan Chapter 4 dengan Rank A+", null,
            "Gerhana Keraton", new("Serangan duplikat bayangan dari segala arah.", "Multi-angle shadow clone assault."),
            [new("putaran_keris", "Putaran Keris", new("Tebasan pusaka berputar.", "Whirling keris slash."), 28f, 18f, 96f, 4, true, "4 tebasan", "6 tebasan", "8 tebasan bayangan")]),

        new HeroDefinition(
            HeroId.PakRt, "Pak RT", "Haji Darman", "Penjaga Keamanan Kampung", 54, "Jakarta",
            new("Pak RT legendaris bersenjata kentongan bambu dan stempel sakti yang ditakuti preman se-kelurahan.",
                "Legendary neighborhood chief wielding a bamboo kentongan and official rubber stamp feared by every thug."),
            new("Jurus ronda malam, pukul kentongan, dan panggil warga gotong royong.", "Night-watch patrol strikes, kentongan shockwaves, and neighborhood summons."),
            "\"Woi! Tamu wajib lapor 1x24 jam!\"", FighterArchetype.BalancedBrawler, "kromo", 0xFF27AE60,
            235f, 24f, 18f, 215f, 1.0f, true, "Selesaikan 3 Quest Keamanan Kampung", null,
            "Siskamling Total", new("Memanggil seluruh warga kampung menyerbu arena!", "Summons the whole neighborhood watch to stampede foes!"),
            [new("kentongan_sakti", "Kentongan Sakti", new("Bunyi kentongan memekakkan & men-stun musuh.", "Deafening bamboo alarm stun wave."), 29f, 18f, 130f, 3, true, "Stun ringan", "Stun area", "Gelombang Siskamling")]),

        new HeroDefinition(
            HeroId.SiUcok, "Si Ucok", "Ucok Nainggolan", "Petarung Beton Medan", 31, "Sumatera Utara",
            new("Jawara terminal Medan berotot baja dengan hati lembut bagi musafir.",
                "Iron-muscled Medan terminal brawler with a big heart for travelers."),
            new("Bantingan keras dan pukulan batu.", "Bone-rattling grapples and boulder punches."),
            "\"Horas! Coba dulu kerasnya tangan Medan!\"", FighterArchetype.HeavyPowerhouse, "preman", 0xFFE67E22,
            265f, 28f, 18f, 206f, 0.94f, true, "Rekrut setelah Chapter 7", null,
            "Gempa Danau Toba", new("Hantaman ganda membelah tanah arena.", "Twin seismic slams cracking the battlefield."),
            [new("pukulan_batu", "Pukulan Batu", new("Tinju sekeras granit.", "Granite-hard straight punch."), 36f, 20f, 88f, 1, true, "Tinju keras", "Knockback jauh", "Hancur armor")]),

        new HeroDefinition(
            HeroId.ProfesorGuntur, "Profesor Guntur", "Dr. Guntur Wibisono", "Arsitek Teknologi Gaib", 46, "Bandung",
            new("Ilmuwan eksentrik pencipta resonator Geger Jagat yang akhirnya bertobat membantu Ujang.",
                "Eccentric scientist behind the Geger Jagat resonator who turns ally to help Ujang."),
            new("Meriam elektro, perisai plasma, dan drone elit.", "Electro-cannons, plasma barriers, and elite drones."),
            "\"Secara ilmiah, kamu sudah kalah 3 detik lalu!\"", FighterArchetype.GadgetController, "ujang", 0xFF3498DB,
            205f, 25f, 14f, 232f, 1.15f, true, "Capai Ending A atau True Ending", HeroId.Ujang,
            "Resonator Kiamat Mini", new("Ledakan gelombang elektromagnetik satu arena.", "Full-screen electromagnetic surge."),
            [new("pulsa_resonansi", "Pulsa Resonansi", new("Gelombang energi jarak jauh.", "Long-range energy wave."), 30f, 20f, 210f, 3, true, "Gelombang tunggal", "Gelombang ganda", "Badai resonansi")]),

        new HeroDefinition(
            HeroId.SangMahajago, "Sang Mahajago", "Arya Wisesa", "Mantan Murid Legendaris", 49, "Pulau Terlarang",
            new("Mantan murid terbaik Mbah Kromo yang menguasai 12 aliran silat Nusantara.",
                "Mbah Kromo's fallen prodigy who mastered all 12 martial arts of Nusantara."),
            new("Kombinasi 12 aliran silat Nusantara + bayangan pusaka.", "Mastery of all 12 Nusantara martial arts plus shadow pusaka strikes."),
            "\"Tunjukkan padaku kekuatan Nusantara yang sebenarnya!\"", FighterArchetype.CounterMaster, "mahajago", 0xFFF39C12,
            280f, 32f, 19f, 260f, 1.25f, true, "Tamatkan Story Mode (True Ending)", HeroId.MbahKromo,
            "Dua Belas Pusaka Pamungkas", new("Memanggil 12 bayangan pusaka Nusantara menghantam seluruh musuh.", "Summons all 12 radiant Nusantara pusaka silhouettes in one cataclysmic volley."),
            [new("tapak_mahajago", "Tapak Mahajago", new("Gelombang telapak hitam-emas.", "Obsidian-gold palm shockwave."), 40f, 22f, 150f, 3, true, "Gelombang emas", "Duplikat bayangan", "Ledakan pusaka")])
    ];

    public static IReadOnlyList<HeroDefinition> StarterHeroes { get; } =
        All.Where(h => !h.IsSecret).ToArray();

    public static HeroDefinition Get(HeroId id)
    {
        for (int i = 0; i < All.Count; i++)
        {
            if (All[i].Id == id) return All[i];
        }
        return All[0];
    }

    public static IReadOnlyList<SynergyFinisher> Synergies { get; } =
    [
        new(HeroId.BangJali, HeroId.MbakSekar, "Angin Ribut Tanah Abang",
            new("Selendang Sekar mengikat musuh lalu Bang Jali menghantam dengan Bogem Petir!",
                "Sekar binds foes in a silk cyclone while Bang Jali detonates a thunder uppercut!"),
            115f, "RESONANSI: ANGIN RIBUT TANAH ABANG!"),
        new(HeroId.BangJali, HeroId.Ujang, "Overclock Terminal",
            new("Drone Ujang mengisi listrik ke tinju Bang Jali untuk hantaman kejut area!",
                "Ujang's drone supercharges Bang Jali's fists for an electrified ground slam!"),
            110f, "RESONANSI: OVERCLOCK TERMINAL!"),
        new(HeroId.BangJali, HeroId.MbahKromo, "Lintas Generasi",
            new("Tapak emas Mbah Kromo mendorong musuh tepat ke bantingan aspal Bang Jali!",
                "Mbah Kromo's golden palm launches enemies straight into Bang Jali's asphalt slam!"),
            125f, "RESONANSI: LINTAS GENERASI!"),
        new(HeroId.MbakSekar, HeroId.Ujang, "Tari Siber Malioboro",
            new("Tarian kelopak Sekar memantulkan laser drone Ujang ke seluruh penjuru arena!",
                "Sekar's whirlwind reflects Ujang's drone beams across the entire street!"),
            112f, "RESONANSI: TARI SIBER MALIOBORO!"),
        new(HeroId.MbakSekar, HeroId.MbahKromo, "Pusaka Keraton",
            new("Keanggunan tarian Yogyakarta berpadu tenaga dalam seratus tahun!",
                "Yogyakarta classical dance fused with a century of internal silat power!"),
            122f, "RESONANSI: PUSAKA KERATON!"),
        new(HeroId.Ujang, HeroId.MbahKromo, "Skripsi Seratus Tahun",
            new("Mbah Kromo menyalurkan chi emas ke draf skripsi Ujang—menjadi meteor pengetahuan!",
                "Mbah Kromo infuses Ujang's thesis draft with golden chi—an unstoppable meteor!"),
            128f, "RESONANSI: SKRIPSI SERATUS TAHUN!")
    ];

    public static SynergyFinisher FindSynergy(HeroId a, HeroId b)
    {
        for (int i = 0; i < Synergies.Count; i++)
        {
            var s = Synergies[i];
            if ((s.PartnerA == a && s.PartnerB == b) || (s.PartnerA == b && s.PartnerB == a))
                return s;
        }
        return new SynergyFinisher(a, b, "Geger Gotong Royong",
            new("Serangan gabungan dua jagoan Nusantara!", "Synchronized dual-champion Nusantara assault!"),
            105f, "RESONANSI NUSANTARA!");
    }
}
