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
/// Scales battle rewards. Money/MAG use unique CE offset AOBs (safe on Denuvo Steam).
/// Native Character/Archetype EXP AOBs are optional and strict-gated — the short CE
/// prologues false-positive on a mid-combat sync function and crash if left open.
/// </summary>
internal sealed class RewardsService
{
    public const string Owner = "Metaphor.DifficultyRewards";

    /// <summary>CE trainer caps one enemy's multiplied reward at 65535.</summary>
    private const int MaxRewardAmount = 65535;

    private readonly ILogger _logger;
    private readonly IMetaphorLibrary _library;
    private readonly IReloadedHooks _hooks;
    private Config _config;

    private IAsmHook? _characterExpAsm;
    private IAsmHook? _archetypeExpAsm;
    private IAsmHook? _moneyAsm;
    private IAsmHook? _magAsm;

    private IReverseWrapper<ScaleInt>? _scaleCharacterExpWrapper;
    private IReverseWrapper<ScaleInt>? _scaleArchetypeExpWrapper;
    private IReverseWrapper<ScaleInt>? _scaleMoneyWrapper;
    private IReverseWrapper<ScaleInt>? _scaleMagWrapper;

    private HookContainer<AddMoney>? _addMoney;
    private HookContainer<AddMag>? _addMag;
    private HookContainer<Exp_Add_Character_Hero>? _expHero;
    private HookContainer<Exp_Add_Character_All>? _expAll;
    private HookContainer<Exp_Add_Class_Category_Hero>? _aexpHero;
    private HookContainer<Exp_Add_Class_Category_All>? _aexpAll;

    private readonly Stopwatch _rewardWindow = new();
    private int _hooksReady;

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ScaleInt(int amount);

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

        if (_config.HookNativeExp)
        {
            scans.AddScan("NativeCharacterExp", NativePatterns.CharacterExp);
            scans.CreateListener("NativeCharacterExp", OnCharacterExpFound);

            scans.AddScan("NativeArchetypeExp", NativePatterns.ArchetypeExp);
            scans.CreateListener("NativeArchetypeExp", OnArchetypeExpFound);
            _logger.WriteLine($"[{Owner}] Native EXP scans ON (strict={_config.StrictExpScaling}).");
        }
        else
        {
            _logger.WriteLine($"[{Owner}] Native EXP AOBs disabled (crash-safe). Money/MAG still scale.");
        }

        if (_config.HookMoneyAndMag)
        {
            scans.AddScan("MoneyGainNative", NativePatterns.MoneyGain);
            scans.CreateListener("MoneyGainNative", OnMoneyGainFound);

            scans.AddScan("MagGainNative", NativePatterns.MagGain);
            scans.CreateListener("MagGainNative", OnMagGainFound);
        }
        else
        {
            _logger.WriteLine($"[{Owner}] Money/MAG native hooks disabled.");
        }

        if (_config.HookScriptRewards)
        {
            _addMoney = scans.CreateHook<AddMoney>(AddMoneyImpl, Owner);
            _addMag = scans.CreateHook<AddMag>(AddMagImpl, Owner);
            _expHero = scans.CreateHook<Exp_Add_Character_Hero>(ExpAddCharacterHeroImpl, Owner);
            _expAll = scans.CreateHook<Exp_Add_Character_All>(ExpAddCharacterAllImpl, Owner);
            _aexpHero = scans.CreateHook<Exp_Add_Class_Category_Hero>(ExpAddClassHeroImpl, Owner);
            _aexpAll = scans.CreateHook<Exp_Add_Class_Category_All>(ExpAddClassAllImpl, Owner);
            _logger.WriteLine($"[{Owner}] Script reward hooks registered (Exp_Add / AddMoney / AddMag).");
        }

        _logger.WriteLine($"[{Owner}] Waiting for sigscan…");
    }

    public void UpdateConfig(Config config) => _config = config;

    private void OnCharacterExpFound(nint address)
    {
        if (!IsLikelyFunctionStart(address))
        {
            _logger.WriteLine($"[{Owner}] Rejected Character EXP @ 0x{address:X} (misaligned).");
            return;
        }

        try
        {
            var call = _hooks.Utilities.GetAbsoluteCallMnemonics(ScaleCharacterExpImpl, out _scaleCharacterExpWrapper);
            var asm = new[]
            {
                "use64",
                "push rax",
                "push rcx",
                "push r8",
                "push r9",
                "push r10",
                "push r11",
                "sub rsp, 0x20",
                "mov ecx, edx",
                call,
                "mov edx, eax",
                "add rsp, 0x20",
                "pop r11",
                "pop r10",
                "pop r9",
                "pop r8",
                "pop rcx",
                "pop rax",
            };
            _characterExpAsm = _hooks.CreateAsmHook(asm, (long)address, AsmHookBehaviour.ExecuteFirst).Activate();
            HookReady("Character EXP", address);
        }
        catch (Exception ex)
        {
            _logger.WriteLine($"[{Owner}] Character EXP hook FAILED: {ex}");
        }
    }

    private void OnArchetypeExpFound(nint address)
    {
        if (!IsLikelyFunctionStart(address))
        {
            _logger.WriteLine($"[{Owner}] Rejected Archetype EXP @ 0x{address:X} (misaligned — common Denuvo false positive).");
            return;
        }

        try
        {
            var call = _hooks.Utilities.GetAbsoluteCallMnemonics(ScaleArchetypeExpImpl, out _scaleArchetypeExpWrapper);
            var asm = new[]
            {
                "use64",
                "push rax",
                "push rcx",
                "push rdx",
                "push r9",
                "push r10",
                "push r11",
                "sub rsp, 0x20",
                "mov ecx, r8d",
                call,
                "mov r8d, eax",
                "add rsp, 0x20",
                "pop r11",
                "pop r10",
                "pop r9",
                "pop rdx",
                "pop rcx",
                "pop rax",
            };
            _archetypeExpAsm = _hooks.CreateAsmHook(asm, (long)address, AsmHookBehaviour.ExecuteFirst).Activate();
            HookReady("Archetype EXP", address);
        }
        catch (Exception ex)
        {
            _logger.WriteLine($"[{Owner}] Archetype EXP hook FAILED: {ex}");
        }
    }

    private void OnMoneyGainFound(nint address)
    {
        if (!IsLikelyInstructionSite(address))
        {
            _logger.WriteLine($"[{Owner}] Rejected Money @ 0x{address:X} (misaligned).");
            return;
        }

        try
        {
            var call = _hooks.Utilities.GetAbsoluteCallMnemonics(ScaleMoneyImpl, out _scaleMoneyWrapper);
            _moneyAsm = CreatePositiveEcxAsmHook(address, call, "Money");
            HookReady("Money gain", address);
        }
        catch (Exception ex)
        {
            _logger.WriteLine($"[{Owner}] Money hook FAILED: {ex}");
        }
    }

    private void OnMagGainFound(nint address)
    {
        if (!IsLikelyInstructionSite(address))
        {
            _logger.WriteLine($"[{Owner}] Rejected MAG @ 0x{address:X} (misaligned).");
            return;
        }

        try
        {
            var call = _hooks.Utilities.GetAbsoluteCallMnemonics(ScaleMagImpl, out _scaleMagWrapper);
            _magAsm = CreatePositiveEcxAsmHook(address, call, "MAG");
            HookReady("MAG gain", address);
        }
        catch (Exception ex)
        {
            _logger.WriteLine($"[{Owner}] MAG hook FAILED: {ex}");
        }
    }

    private IAsmHook CreatePositiveEcxAsmHook(nint address, string callMnemonic, string label)
    {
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

        return _hooks.CreateAsmHook(asm, (long)address, AsmHookBehaviour.ExecuteFirst).Activate();
    }

    private void HookReady(string name, nint address)
    {
        _hooksReady++;
        _logger.WriteLine($"[{Owner}] Hooked {name} @ 0x{address:X}");
    }

    private static bool IsLikelyFunctionStart(nint address)
        // MSVC x64 functions are typically 16-byte aligned.
        => (address & 0xF) == 0;

    private static bool IsLikelyInstructionSite(nint address)
        => (address & 0x3) == 0;

    private void OpenRewardWindow(int amount)
    {
        if (amount <= 0)
            return;

        _rewardWindow.Restart();
    }

    private bool IsRewardWindowOpen()
    {
        if (!_rewardWindow.IsRunning)
            return false;

        var ms = Math.Max(0, _config.RewardWindowMs);
        if (_rewardWindow.ElapsedMilliseconds <= ms)
            return true;

        _rewardWindow.Reset();
        return false;
    }

    private int ScaleCharacterExpImpl(int amount)
    {
        if (!ShouldScaleNativeExp(amount))
            return amount;

        return ScaleAmount(amount, _config.MultiplyCharacterExp, "CharacterEXP");
    }

    private int ScaleArchetypeExpImpl(int amount)
    {
        if (!ShouldScaleNativeExp(amount))
            return amount;

        return ScaleAmount(amount, _config.MultiplyArchetypeExp, "ArchetypeEXP");
    }

    private bool ShouldScaleNativeExp(int amount)
    {
        if (!_config.StrictExpScaling)
            return amount > 0 && amount <= MaxRewardAmount;

        // Mid-combat false positive passed huge totals and negatives; never touch those.
        if (amount <= 0 || amount > MaxRewardAmount)
            return false;

        // Only scale while a money/MAG gain just happened (battle payout path).
        return IsRewardWindowOpen();
    }

    private int ScaleMoneyImpl(int amount)
    {
        if (amount <= 0)
            return amount;

        OpenRewardWindow(amount);
        return ScaleAmount(amount, _config.MultiplyMoney, "Money");
    }

    private int ScaleMagImpl(int amount)
    {
        if (amount <= 0)
            return amount;

        OpenRewardWindow(amount);
        return ScaleAmount(amount, _config.MultiplyMag, "MAG");
    }

    private byte AddMoneyImpl(int amount)
    {
        if (amount > 0)
            OpenRewardWindow(amount);

        var scaled = ScaleAmount(amount, _config.MultiplyMoney, "Script.AddMoney");
        return _addMoney!.Hook!.OriginalFunction(scaled);
    }

    private byte AddMagImpl(int amount)
    {
        if (amount > 0)
            OpenRewardWindow(amount);

        var scaled = ScaleAmount(amount, _config.MultiplyMag, "Script.AddMag");
        return _addMag!.Hook!.OriginalFunction(scaled);
    }

    private byte ExpAddCharacterHeroImpl(int amount)
    {
        var scaled = ScaleAmount(amount, _config.MultiplyCharacterExp, "Script.Exp_Add_Character_Hero");
        return _expHero!.Hook!.OriginalFunction(scaled);
    }

    private byte ExpAddCharacterAllImpl(int amount, byte param2)
    {
        var scaled = ScaleAmount(amount, _config.MultiplyCharacterExp, "Script.Exp_Add_Character_All");
        return _expAll!.Hook!.OriginalFunction(scaled, param2);
    }

    private byte ExpAddClassHeroImpl(int amount, int category)
    {
        var scaled = ScaleAmount(amount, _config.MultiplyArchetypeExp, "Script.Exp_Add_Class_Category_Hero");
        return _aexpHero!.Hook!.OriginalFunction(scaled, category);
    }

    private byte ExpAddClassAllImpl(int amount, int category)
    {
        var scaled = ScaleAmount(amount, _config.MultiplyArchetypeExp, "Script.Exp_Add_Class_Category_All");
        return _aexpAll!.Hook!.OriginalFunction(scaled, category);
    }

    private int ScaleAmount(int amount, bool enabled, string label)
    {
        if (!enabled || amount == 0)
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
