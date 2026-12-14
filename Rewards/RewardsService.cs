using System.Diagnostics;
using System.Runtime.InteropServices;
using MF.Toolkit.Interfaces.Library;
using Metaphor.DifficultyRewards.Configuration;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.Enums;
using Reloaded.Mod.Interfaces;
using SharedScans.Interfaces;
using static MF.Toolkit.Interfaces.Library.MetaphorDefinitions;

namespace Metaphor.DifficultyRewards.Rewards;

/// <summary>
/// Multiplies battle rewards by hooking the same native sites community CE trainers use.
/// Combat EXP/money/MAG do not go through Metaphor script wrappers (Exp_Add_*, AddMoney).
/// </summary>
internal sealed unsafe class RewardsService
{
    public const string Owner = "Metaphor.DifficultyRewards";

    private readonly ILogger _logger;
    private readonly IMetaphorLibrary _library;
    private readonly IReloadedHooks _hooks;
    private Config _config;

    private readonly HookContainer<SeqCallBattle> _seqCallBattle;

    private IHook<AddCharacterExpNative>? _characterExpHook;
    private IHook<AddArchetypeExpNative>? _archetypeExpHook;
    private IAsmHook? _moneyAsmHook;
    private IAsmHook? _magAsmHook;
    private IReverseWrapper<ScaleSignedDelta>? _moneyScaleWrapper;
    private IReverseWrapper<ScaleSignedDelta>? _magScaleWrapper;

    private readonly Stopwatch _postBattleGrace = new();
    private bool _seenBattle;
    private int _hooksReady;

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ScaleSignedDelta(int amount);

    private delegate void AddCharacterExpNative(nint actor, int amount, byte flag);
    private delegate void AddArchetypeExpNative(nint a, nint b, int amount, byte flag);

    public RewardsService(
        ISharedScans scans,
        IMetaphorLibrary library,
        IReloadedHooks hooks,
        ILogger logger,
        Config config)
    {
        _library = library;
        _hooks = hooks;
        _logger = logger;
        _config = config;

        _seqCallBattle = scans.CreateHook<SeqCallBattle>(SeqCallBattleImpl, Owner);

        scans.AddScan(nameof(AddCharacterExpNative), NativePatterns.CharacterExp);
        scans.CreateListener(nameof(AddCharacterExpNative), OnCharacterExpFound);

        scans.AddScan(nameof(AddArchetypeExpNative), NativePatterns.ArchetypeExp);
        scans.CreateListener(nameof(AddArchetypeExpNative), OnArchetypeExpFound);

        scans.AddScan("MoneyGainNative", NativePatterns.MoneyGain);
        scans.CreateListener("MoneyGainNative", OnMoneyGainFound);

        scans.AddScan("MagGainNative", NativePatterns.MagGain);
        scans.CreateListener("MagGainNative", OnMagGainFound);

        _logger.WriteLine($"[{Owner}] Native reward scans registered. Waiting for sigscan…");
    }

    public void UpdateConfig(Config config) => _config = config;

    private void OnCharacterExpFound(nint address)
    {
        _characterExpHook = _hooks.CreateHook<AddCharacterExpNative>(AddCharacterExpImpl, address).Activate();
        HookReady("Character EXP", address);
    }

    private void OnArchetypeExpFound(nint address)
    {
        _archetypeExpHook = _hooks.CreateHook<AddArchetypeExpNative>(AddArchetypeExpImpl, address).Activate();
        HookReady("Archetype EXP", address);
    }

    private void OnMoneyGainFound(nint address)
    {
        var call = _hooks.Utilities.GetAbsoluteCallMnemonics(ScaleMoneyDeltaImpl, out _moneyScaleWrapper);
        _moneyAsmHook = CreateDeltaAsmHook(address, call, "Money");
        HookReady("Money gain", address);
    }

    private void OnMagGainFound(nint address)
    {
        var call = _hooks.Utilities.GetAbsoluteCallMnemonics(ScaleMagDeltaImpl, out _magScaleWrapper);
        _magAsmHook = CreateDeltaAsmHook(address, call, "MAG");
        HookReady("MAG gain", address);
    }

    private IAsmHook CreateDeltaAsmHook(nint address, string callMnemonic, string label)
    {
        // Unique labels per hook so FASM does not collide when both money and MAG install.
        var skip = $"MetaphorRewardsNoScale_{label}";
        var asm = new[]
        {
            "use64",
            "cmp ecx, 0",
            $"jle {skip}",
            "push rax",
            "push rdx",
            "push r8",
            "push r9",
            "push r10",
            "push r11",
            "sub rsp, 0x20",
            "mov eax, ecx",
            "mov ecx, eax",
            callMnemonic,
            "mov ecx, eax",
            "add rsp, 0x20",
            "pop r11",
            "pop r10",
            "pop r9",
            "pop r8",
            "pop rdx",
            "pop rax",
            $"{skip}:",
        };

        _logger.WriteLine($"[{Owner}] Installing {label} asm hook…");
        return _hooks.CreateAsmHook(asm, (long)address, AsmHookBehaviour.ExecuteFirst).Activate();
    }

    private void HookReady(string name, nint address)
    {
        _hooksReady++;
        _logger.WriteLine($"[{Owner}] Hooked {name} @ 0x{address:X} ({_hooksReady}/4)");
        if (_hooksReady >= 4)
            _logger.WriteLine($"[{Owner}] All native reward hooks active.");
    }

    private void SeqCallBattleImpl(int param1)
    {
        _seenBattle = true;
        _postBattleGrace.Reset();
        _seqCallBattle.Hook!.OriginalFunction(param1);
    }

    private void AddCharacterExpImpl(nint actor, int amount, byte flag)
    {
        MarkRewardMoment(amount);
        var scaled = ScaleAmount(amount, _config.MultiplyCharacterExp, "CharacterEXP");
        _characterExpHook!.OriginalFunction(actor, scaled, flag);
    }

    private void AddArchetypeExpImpl(nint a, nint b, int amount, byte flag)
    {
        MarkRewardMoment(amount);
        var scaled = ScaleAmount(amount, _config.MultiplyArchetypeExp, "ArchetypeEXP");
        _archetypeExpHook!.OriginalFunction(a, b, scaled, flag);
    }

    private int ScaleMoneyDeltaImpl(int amount)
    {
        MarkRewardMoment(amount);
        return amount <= 0 ? amount : ScaleAmount(amount, _config.MultiplyMoney, "Money");
    }

    private int ScaleMagDeltaImpl(int amount)
    {
        MarkRewardMoment(amount);
        return amount <= 0 ? amount : ScaleAmount(amount, _config.MultiplyMag, "MAG");
    }

    private void MarkRewardMoment(int amount)
    {
        if (amount > 0)
        {
            _seenBattle = true;
            _postBattleGrace.Reset();
        }
    }

    private int ScaleAmount(int amount, bool enabled, string label)
    {
        if (!enabled || amount == 0 || !ShouldApplyMultiplier())
            return amount;

        var multiplier = GetActiveMultiplier();
        if (Math.Abs(multiplier - 1.0) < 0.0001)
            return amount;

        var scaled = (int)Math.Round(amount * multiplier);
        if (amount > 0 && scaled < amount)
            scaled = amount;
        if (amount < 0 && scaled > amount)
            scaled = amount;

        if (_config.LogMultipliedRewards)
            _logger.WriteLine($"[{Owner}] {label} x{multiplier:0.##}: {amount} -> {scaled} (diff={ReadDifficulty()})");

        return scaled;
    }

    private bool ShouldApplyMultiplier()
    {
        if (!_config.CombatRewardsOnly)
            return true;

        try
        {
            if (_library.SeqExistBattle() != 0)
            {
                _seenBattle = true;
                _postBattleGrace.Reset();
                return true;
            }
        }
        catch
        {
            // Fall through to seen-battle grace / fail-open below.
        }

        if (_seenBattle)
        {
            if (!_postBattleGrace.IsRunning)
                _postBattleGrace.Restart();

            if (_postBattleGrace.ElapsedMilliseconds <= Math.Max(0, _config.PostBattleGraceMs))
                return true;

            _seenBattle = false;
            _postBattleGrace.Reset();
        }

        return false;
    }

    private double GetActiveMultiplier()
    {
        return ReadDifficulty() switch
        {
            Difficulty.Storyteller => Math.Max(0, _config.StorytellerMultiplier),
            Difficulty.Easy => Math.Max(0, _config.EasyMultiplier),
            Difficulty.Normal => Math.Max(0, _config.NormalMultiplier),
            Difficulty.Hard => Math.Max(0, _config.HardMultiplier),
            Difficulty.Regicide => Math.Max(0, _config.RegicideMultiplier),
            _ => 1.0
        };
    }

    private Difficulty ReadDifficulty()
    {
        try
        {
            var value = _library.GetDifficulty();
            if (Enum.IsDefined(typeof(Difficulty), value))
                return (Difficulty)value;
        }
        catch
        {
            // Fall through.
        }

        try
        {
            var value = _library.CounterGet(44);
            if (Enum.IsDefined(typeof(Difficulty), value))
                return (Difficulty)value;
        }
        catch
        {
            // Ignore.
        }

        return Difficulty.Normal;
    }
}
