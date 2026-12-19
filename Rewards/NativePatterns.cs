namespace Metaphor.DifficultyRewards.Rewards;

/// <summary>
/// AOB patterns copied from the Metaphor CE table that works on the Steam/Denuvo build.
/// Reloaded wildcards use ??.
/// </summary>
internal static class NativePatterns
{
    public const string CharacterExp =
        "40 53 41 56 41 57 48 83 EC ?? 45 0F B6 F8";

    public const string ArchetypeExp =
        "48 89 6C 24 18 56 57 41 57 48 81 EC ?? ?? 00 00 45 0F B6 F9";

    public const string RoyalVirtue =
        "48 89 5C 24 08 48 89 6C 24 18 56 57 41 56 48 83 EC ?? 49 8B F0 0F B7 DA";

    public const string MoneyAdd =
        "41 8B 90 58 2C 02 00 03 D1 48 8D 4C 24 08";

    public const string MoneyStore =
        "89 88 58 2C 02 00 C3";

    public const string MagAdd =
        "41 8B 90 FC 33 02 00 03 D1 3B D0 0F 47 D0";

    public const string MagStore =
        "89 88 FC 33 02 00 C3";

    public const string AttributeStore =
        "42 89 94 80 F4 33 02 00 C3";
}
