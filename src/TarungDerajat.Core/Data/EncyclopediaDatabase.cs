namespace TarungDerajat.Core.Data;

public enum EncyclopediaCategory
{
    MartialArts,
    Folklore,
    Cuisine,
    Regions,
    Characters
}

public sealed record EncyclopediaEntry(
    string Id,
    EncyclopediaCategory Category,
    string Title,
    LocalizedText CulturalFact,
    LocalizedText GameFiction);

public static class EncyclopediaDatabase
{
    public static IReadOnlyList<EncyclopediaEntry> Entries { get; } =
    [
        new("enc_td", EncyclopediaCategory.MartialArts, "Tarung Derajat & Silat Nusantara",
            new("FAKTA BUDAYA: Tarung Derajat adalah seni bela diri asli Indonesia yang diciptakan oleh Achmad Dradjat di Bandung, menekankan gerak realistis, ketegasan, dan kendali diri. Pencak Silat adalah warisan budaya takbenda UNESCO dari Nusantara.",
                "CULTURAL FACT: Tarung Derajat is an authentic Indonesian martial art founded by Achmad Dradjat in Bandung, emphasizing practical strikes and self-control. Pencak Silat is UNESCO Intangible Cultural Heritage."),
            new("FIKSI GIM: Energi 'Semangat Petarung', jurus petir, dan 12 Pusaka Pamungkas dalam gim ini murni rekaan fiksi bergaya arcade.",
                "GAME FICTION: 'Semangat Petarung' energy, lightning kicks, and the 12 Ultimate Pusaka relics are pure arcade action fiction.")),

        new("enc_maenpo", EncyclopediaCategory.MartialArts, "Maenpo Cikalong & Silek Harimau",
            new("FAKTA BUDAYA: Maenpo Cikalong berasal dari Cianjur, Jawa Barat (menekankan rasa dan elakan halus), sedangkan Silek Harimau adalah aliran silat tradisional Minangkabau, Sumatera Barat.",
                "CULTURAL FACT: Maenpo Cikalong originates from Cianjur, West Java (focusing on sensitivity and redirection), while Silek Harimau is a traditional martial art of Minangkabau, West Sumatra."),
            new("FIKSI GIM: Kang Dadan dan Datuk Marajo mengadaptasi prinsip gerak tersebut menjadi jurus counter dan terkaman berapi-api di arena 2.5D.",
                "GAME FICTION: Kang Dadan and Datuk Marajo channel stylized versions of these arts into fiery counters and pounce combos in 2.5D combat.")),

        new("enc_folklore", EncyclopediaCategory.Folklore, "Mitologi Nusantara (Genderuwo, Leak, Begu Ganjang, Ratu Laut)",
            new("FAKTA BUDAYA: Cerita rakyat dari Jawa, Bali, Sumatera, dan Sulawesi kaya dengan kisah simbolis penjaga alam dan pesan moral bagi masyarakat setempat.",
                "CULTURAL FACT: Folklore across Java, Bali, Sumatra, and Sulawesi carries rich symbolic tales of nature spirits and local moral wisdom."),
            new("FIKSI GIM: Seluruh bos gaib seperti Manifestasi Ratu Laut Selatan atau Rangda Bayangan adalah konstruksi fiksi ciptaan alat resonator Lingkar Hitam.",
                "GAME FICTION: All supernatural bosses in-game are fictional constructs manifested by Lingkar Hitam's Geger Jagat resonator.")),

        new("enc_culinary", EncyclopediaCategory.Cuisine, "Kuliner Warung Nusantara",
            new("FAKTA BUDAYA: Bakso, Rendang, Gudeg, Seblak, Rawon, Soto Betawi, Papeda, dan Jamu Beras Kencur adalah kekayaan kuliner autentik dari berbagai provinsi Indonesia.",
                "CULTURAL FACT: Bakso, Rendang, Gudeg, Seblak, Rawon, Soto Betawi, Papeda, and Jamu Beras Kencur are beloved culinary staples across Indonesia."),
            new("FIKSI GIM: Di Warung Hub, setiap hidangan memberikan buff tempur instan mulai dari pemulihan HP hingga pendinginan adrenalin Mode Nekat.",
                "GAME FICTION: At the Warung Hub, each dish grants instant arcade combat buffs ranging from HP recovery to Mode Nekat cooldowns.")),

        new("enc_ikn", EncyclopediaCategory.Regions, "12 Wilayah Nusantara: Dari Gang Jakarta hingga Papua",
            new("FAKTA BUDAYA: Indonesia membentang dari Sabang sampai Merauke dengan ratusan budaya, alat musik (Gamelan, Angklung, Talempong, Gondang, Sasando, Tifa), dan arsitektur unik.",
                "CULTURAL FACT: Indonesia spans over 17,000 islands with diverse traditional instruments (Gamelan, Angklung, Talempong, Gondang, Sasando, Tifa) and architecture."),
            new("FIKSI GIM: Setiap chapter menggabungkan arsitektur daerah dengan arena 2.5D interaktif, stage kendaraan, dan modifikator cuaca fantasi.",
                "GAME FICTION: Each chapter blends regional architecture with interactive 2.5D arenas, vehicle chases, and stylized weather modifiers."))
    ];
}
