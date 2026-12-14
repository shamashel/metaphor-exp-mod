using System.Runtime.InteropServices;
using MF.Toolkit.Interfaces.Library;
using Metaphor.DifficultyRewards.Configuration;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.Enums;
using Reloaded.Mod.Interfaces;
using SharedScans.Interfaces;

namespace Metaphor.DifficultyRewards.Rewards;

/// <summary>
/// Scales native battle rewards. Uses CE-style ExecuteFirst asm hooks for EXP
/// (modify the amount register, then run the original prologue) — not full
/// function replacements, and not a SeqCallBattle hook (that crashed on attack).
/// </summary>
internal sealed class RewardsService
{
    public const string Owner = "Metaphor.DifficultyRewards";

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

        // Character EXP: amount in EDX at function entry (CE trainer).
        scans.AddScan("NativeCharacterExp", NativePatterns.CharacterExp);
        scans.CreateListener("NativeCharacterExp", OnCharacterExpFound);

        // Archetype EXP: amount in R8D at function entry (CE trainer).
        scans.AddScan("NativeArchetypeExp", NativePatterns.ArchetypeExp);
        scans.CreateListener("NativeArchetypeExp", OnArchetypeExpFound);

        // Money / MAG mid-function hooks are optional — they were crash-prone.
        if (_config.HookMoneyAndMag)
        {
            scans.AddScan("MoneyGainNative", NativePatterns.MoneyGain);
            scans.CreateListener("MoneyGainNative", OnMoneyGainFound);

            scans.AddScan("MagGainNative", NativePatterns.MagGain);
            scans.CreateListener("MagGainNative", OnMagGainFound);
        }
        else
        {
            _logger.WriteLine($"[{Owner}] Money/MAG native hooks disabled (safer). EXP-only mode.");
        }

        _logger.WriteLine($"[{Owner}] Native EXP scans registered. Waiting for sigscan…");
    }

    public void UpdateConfig(Config config) => _config = config;

    private void OnCharacterExpFound(nint address)
    {
        try
        {
            var call = _hooks.Utilities.GetAbsoluteCallMnemonics(ScaleCharacterExpImpl, out _scaleCharacterExpWrapper);
            // EDX = amount → pass in ECX for stdcall/Microsoft arg1 → write result back to EDX.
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
        try
        {
            var call = _hooks.Utilities.GetAbsoluteCallMnemonics(ScaleArchetypeExpImpl, out _scaleArchetypeExpWrapper);
            // R8D = amount → ECX → result back to R8D.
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
            // ecx already holds the delta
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

    private int ScaleCharacterExpImpl(int amount)
        => ScaleAmount(amount, _config.MultiplyCharacterExp, "CharacterEXP");

    private int ScaleArchetypeExpImpl(int amount)
        => ScaleAmount(amount, _config.MultiplyArchetypeExp, "ArchetypeEXP");

    private int ScaleMoneyImpl(int amount)
        => amount <= 0 ? amount : ScaleAmount(amount, _config.MultiplyMoney, "Money");

    private int ScaleMagImpl(int amount)
        => amount <= 0 ? amount : ScaleAmount(amount, _config.MultiplyMag, "MAG");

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
