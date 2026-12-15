namespace Metaphor.DifficultyRewards.Rewards;

/// <summary>
/// Signatures derived from MetaphorRewards.asi (Nexus mod 99) and CE trainers.
/// </summary>
internal static class NativePatterns
{
    /// <summary>
    /// Unique Regicide drop bonus from MetaphorRewards.asi verification:
    /// <c>cmp eax, 4; jne +3; add di, di</c> at the ASI's drop patch site.
    /// Reward epilogues sit at fixed deltas from this instruction on the ASI's build;
    /// we re-locate them the same way so Denuvo base relocation still works when the
    /// block moves together.
    /// </summary>
    public const string RegicideDropDouble =
        "83 F8 04 75 03 66 03 FF";

    /// <summary>
    /// Epilogue overwritten by the ASI at four reward-return sites:
    /// <c>add rsp, 0x28; ret</c> with the computed amount in EAX.
    /// </summary>
    public static readonly byte[] RewardEpilogue = [0x48, 0x83, 0xC4, 0x28, 0xC3];

    /// <summary>
    /// Byte offsets from the Regicide drop signature to the four reward epilogues,
    /// matching MetaphorRewards.asi's patch table relative to RVA 0x3E5D5F.
    /// </summary>
    public static readonly int[] RewardEpilogueDeltasFromDrop =
    [
        -0x311, // ASI patch[0] @ 0x3E5A4E
        -0x2E1, // ASI patch[1] @ 0x3E5A7E
        -0x2B1, // ASI patch[2] @ 0x3E5AAE
        +0x0BF, // ASI patch[3] @ 0x3E5E1E
    ];

    /// <summary>Mid-function money gain/loss path; ECX = signed delta (fallback).</summary>
    public const string MoneyGain =
        "41 8B 90 58 2C 02 00 03 D1 48 8D 4C 24 08";

    /// <summary>Mid-function MAG gain/loss path; ECX = signed delta (fallback).</summary>
    public const string MagGain =
        "41 8B 90 FC 33 02 00 03 D1 3B D0 0F 47 D0";
}
