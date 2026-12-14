namespace TarungDerajat.Core.Data;

public enum GameLanguage
{
    Indonesian,
    English
}

public readonly record struct LocalizedText(string Id, string En)
{
    public string Resolve(GameLanguage lang) => lang == GameLanguage.English ? En : Id;
    public override string ToString() => Id;
}

public static class Strings
{
    public static GameLanguage CurrentLanguage { get; set; } = GameLanguage.Indonesian;

    public static string T(string id, string en) => CurrentLanguage == GameLanguage.English ? en : id;
    public static string T(LocalizedText text) => text.Resolve(CurrentLanguage);

    public static readonly LocalizedText GameTitle = new(
        "TARUNG DERAJAT: LEGENDA JAGOAN NUSANTARA",
        "TARUNG DERAJAT: LEGEND OF THE ARCHIPELAGO CHAMPIONS");

    public static readonly LocalizedText Tagline = new(
        "Satu Nusantara, Seribu Jagoan, Sejuta Jurus!",
        "One Archipelago, A Thousand Champions, A Million Techniques!");

    public static readonly LocalizedText TaglineAlt = new(
        "Dari Gang Sempit Sampai Ujung Nusantara, Semua Jagoan Ada Lawannya!",
        "From Narrow Alleys to the Ends of Nusantara, Every Champion Meets Their Match!");

    public static readonly LocalizedText StudioCredit = new(
        "Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios",
        "Created by Ariana Mischa Fadhila of Syubadubin Studios");

    public static readonly LocalizedText CulturalDisclaimer = new(
        "Catatan: Tarung Derajat adalah seni bela diri asli Indonesia. Seluruh kisah, karakter, dan unsur supernatural dalam gim ini bersifat fiksi untuk hiburan.",
        "Note: Tarung Derajat is a real Indonesian martial art. All stories, characters, and supernatural powers in this game are fictional.");
}
