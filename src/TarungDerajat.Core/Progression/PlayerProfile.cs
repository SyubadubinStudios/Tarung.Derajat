using System.Text.Json;
using System.Text.Json.Serialization;
using TarungDerajat.Core.Data;

namespace TarungDerajat.Core.Progression;

public sealed class PlayerProfile
{
    public HeroId SelectedHero { get; set; } = HeroId.BangJali;
    public HeroId PartnerHero { get; set; } = HeroId.MbakSekar;
    public bool EnablePartner { get; set; } = true;
    public bool PartnerIsHumanPlayer2 { get; set; }
    public GameLanguage Language { get; set; } = GameLanguage.Indonesian;

    public int Reputation { get; set; } = 120;
    public int Rupiah { get; set; } = 65000;
    public int SkillPoints { get; set; } = 3;
    public int HighestUnlockedChapter { get; set; } = 12; // All 12 viewable/playable for showcase while tracking cleared chapters
    public int MoralAlignmentScore { get; set; } = 1;
    public int HighScore { get; set; }
    public bool NewGamePlusUnlocked { get; set; }
    public bool HasSeenOpening { get; set; }
    public string EquippedCostumeId { get; set; } = "default";
    public string ActiveAllyId { get; set; } = "bang_guntur";

    public float MasterVolume { get; set; } = 0.80f;
    public float MusicVolume { get; set; } = 0.65f;
    public float SfxVolume { get; set; } = 0.85f;
    public bool ScreenShakeEnabled { get; set; } = true;
    public bool DynamicLightingEnabled { get; set; } = true;
    public bool ShowDamageNumbers { get; set; } = true;

    public HashSet<int> ClearedChapters { get; set; } = [];
    public HashSet<string> UnlockedSkillIds { get; set; } = ["pukulan_1"];
    public HashSet<string> OwnedCostumeIds { get; set; } = ["default"];
    public HashSet<string> RecruitedAllyIds { get; set; } = ["bang_guntur"];
    public HashSet<string> CompletedSideQuestIds { get; set; } = [];
    public HashSet<string> UnlockedRegionalJurus { get; set; } = ["Bantingan Betawi"];
    public HashSet<HeroId> UnlockedSecretHeroes { get; set; } = [];
    public Dictionary<string, int> JurusMasteryLevels { get; set; } = new()
    {
        ["bogem_betawi"] = 2,
        ["kembang_maut"] = 2,
        ["drone_kampus"] = 2,
        ["tapak_kakek"] = 2
    };
    public Dictionary<string, int> FoodInventory { get; set; } = new()
    {
        ["bakso"] = 2,
        ["jamu"] = 1,
        ["es_cendol"] = 1
    };

    public ReputationRank CurrentRank => GameModes.GetRank(Reputation);

    public int GetMasteryLevel(string jurusId) =>
        JurusMasteryLevels.TryGetValue(jurusId, out int lvl) ? Math.Clamp(lvl, 1, 5) : 1;

    public void AddMasteryXp(string jurusId)
    {
        int current = GetMasteryLevel(jurusId);
        if (current < 5)
            JurusMasteryLevels[jurusId] = current + 1;
    }

    public int GetDiscountedPrice(int basePrice)
    {
        float discount = CurrentRank.WarungDiscountPercent;
        return Math.Max(1000, (int)MathF.Round(basePrice * (1f - discount)));
    }

    public bool TryBuyFood(NusantaraFood food)
    {
        int price = GetDiscountedPrice(food.PriceRupiah);
        if (Rupiah < price) return false;
        Rupiah -= price;
        FoodInventory[food.Id] = FoodInventory.GetValueOrDefault(food.Id) + 1;
        return true;
    }

    public bool TryUnlockSkill(SkillNode node)
    {
        if (UnlockedSkillIds.Contains(node.Id)) return false;
        if (SkillPoints < node.CostPoints) return false;
        SkillPoints -= node.CostPoints;
        UnlockedSkillIds.Add(node.Id);
        return true;
    }

    public bool TryBuyOrEquipCostume(NusantaraCostume costume)
    {
        if (OwnedCostumeIds.Contains(costume.Id))
        {
            EquippedCostumeId = costume.Id;
            return true;
        }
        int price = GetDiscountedPrice(costume.PriceRupiah);
        if (Rupiah < price) return false;
        Rupiah -= price;
        OwnedCostumeIds.Add(costume.Id);
        EquippedCostumeId = costume.Id;
        return true;
    }

    public EndingDefinition ResolveEnding()
    {
        if (Reputation >= 1200 && RecruitedAllyIds.Count >= 3 && MoralAlignmentScore >= 3)
            return StoryScriptDatabase.Endings[0]; // True Ending
        if (MoralAlignmentScore >= 1)
            return StoryScriptDatabase.Endings[1]; // Ending A
        if (MoralAlignmentScore <= -2)
            return StoryScriptDatabase.Endings[3]; // Ending C
        return StoryScriptDatabase.Endings[2]; // Ending B
    }

    public float GetSkillStatBonus(string statKey)
    {
        float total = 0f;
        foreach (var node in SkillTreeCatalog.Nodes)
        {
            if (node.StatKey == statKey && UnlockedSkillIds.Contains(node.Id))
                total += node.StatBonusValue;
        }
        return total;
    }

    public static string DefaultSavePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SyubadubinStudios", "TarungDerajat", "save_profile.json");

    public void Save(string? path = null)
    {
        path ??= DefaultSavePath;
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        string json = JsonSerializer.Serialize(this, TarungJsonContext.Default.PlayerProfile);
        File.WriteAllText(path, json);
    }

    public static PlayerProfile LoadOrCreate(string? path = null)
    {
        path ??= DefaultSavePath;
        try
        {
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                var loaded = JsonSerializer.Deserialize(json, TarungJsonContext.Default.PlayerProfile);
                if (loaded != null) return loaded;
            }
        }
        catch
        {
            // Fall back cleanly to fresh profile if save file is corrupted
        }
        return new PlayerProfile();
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(PlayerProfile))]
public sealed partial class TarungJsonContext : JsonSerializerContext;
