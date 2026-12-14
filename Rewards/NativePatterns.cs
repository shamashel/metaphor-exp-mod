namespace Metaphor.DifficultyRewards.Rewards;

/// <summary>
/// AOB patterns from public Metaphor Cheat Engine trainers (DrummerIX / community tables).
/// Wildcards use Reloaded's ?? form.
/// </summary>
internal static class NativePatterns
{
    /// <summary>Function prologue; EDX = character EXP amount.</summary>
    public const string CharacterExp =
        "40 53 41 56 41 57 48 83 EC ?? 45 0F B6 F8";

    /// <summary>Function prologue; R8D = archetype EXP amount.</summary>
    public const string ArchetypeExp =
        "48 89 6C 24 18 56 57 41 57 48 81 EC ?? ?? 00 00 45 0F B6 F9";

    /// <summary>Mid-function money gain/loss path; ECX = signed delta (positive = gain).</summary>
    public const string MoneyGain =
        "41 8B 90 58 2C 02 00 03 D1 48 8D 4C 24 08";

    /// <summary>Mid-function MAG gain/loss path; ECX = signed delta (positive = gain).</summary>
    public const string MagGain =
        "41 8B 90 FC 33 02 00 03 D1 3B D0 0F 47 D0";
}
