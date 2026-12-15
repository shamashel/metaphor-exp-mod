using System.Runtime.InteropServices;
using MF.Toolkit.Interfaces.Library;
using Metaphor.DifficultyRewards.Configuration;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.Enums;
using Reloaded.Mod.Interfaces;
using SharedScans.Interfaces;

namespace Metaphor.DifficultyRewards.Rewards;

/// <summary>
/// Ports MetaphorRewards.asi: find the unique Regicide drop signature, verify the
/// four nearby reward epilogues, then scale EAX (rewards) / DI (drop rate) by difficulty.
/// Falls back to CE money/MAG AOBs if the ASI layout is not present.
/// </summary>
internal sealed class RewardsService
{
    public const string Owner = "Metaphor.DifficultyRewards";

    private readonly ILogger _logger;
    private readonly IMetaphorLibrary _library;
    private readonly IReloadedHooks _hooks;
    private readonly ISharedScans _scans;
    private Config _config;

    private readonly List<IAsmHook> _asiHooks = [];
    private IAsmHook? _moneyAsm;
    private IAsmHook? _magAsm;

    private IReverseWrapper<ScaleInt>? _scaleRewardWrapper;
    private IReverseWrapper<ScaleDrop>? _scaleDropWrapper;
    private IReverseWrapper<ScaleInt>? _scaleMoneyWrapper;
    private IReverseWrapper<ScaleInt>? _scaleMagWrapper;

    private bool _asiLayoutActive;
    private bool _fallbackArmed;

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ScaleInt(int amount);

    // difficulty in ECX, drop rate in EDX → scaled rate in EAX
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ScaleDrop(int difficulty, int rate);

    public RewardsService(
        ISharedScans scans,
        IMetaphorLibrary library,
        IReloadedHooks hooks,
        ILogger logger,
        Config config)
    {
        _scans = scans;
        _library = library;
        _hooks = hooks;
        _logger = logger;
        _config = config;

        // Primary path: same sites MetaphorRewards.asi patches (relocatable via AOB).
        scans.AddScan("AsiRegicideDrop", NativePatterns.RegicideDropDouble);
        scans.CreateListener("AsiRegicideDrop", OnRegicideDropFound);

        // If the ASI signature never appears, arm CE money/MAG fallback after a short wait.
        _ = Task.Run(ArmFallbackIfNeededAsync);

        _logger.WriteLine($"[{Owner}] Scanning for MetaphorRewards.asi patch layout…");
    }

    public void UpdateConfig(Config config) => _config = config;

    private async Task ArmFallbackIfNeededAsync()
    {
        try
        {
            await Task.Delay(10_000).ConfigureAwait(false);
            if (_asiLayoutActive || _fallbackArmed || !_config.HookMoneyAndMagFallback)
                return;

            ArmMoneyMagFallback();
            _logger.WriteLine($"[{Owner}] ASI layout not found within 10s — CE Money/MAG fallback armed.");
        }
        catch (Exception ex)
        {
            _logger.WriteLine($"[{Owner}] Fallback arm FAILED: {ex.Message}");
        }
    }

    private void ArmMoneyMagFallback()
    {
        if (_fallbackArmed || _asiLayoutActive)
            return;

        _fallbackArmed = true;
        _scans.AddScan("MoneyGainNative", NativePatterns.MoneyGain);
        _scans.CreateListener("MoneyGainNative", OnMoneyGainFound);
        _scans.AddScan("MagGainNative", NativePatterns.MagGain);
        _scans.CreateListener("MagGainNative", OnMagGainFound);
    }

    private void OnRegicideDropFound(nint dropAddress)
    {
        try
        {
            if (_asiLayoutActive)
                return;

            if (!IsLikelyInstructionSite(dropAddress))
            {
                _logger.WriteLine($"[{Owner}] Regicide drop sig @ 0x{dropAddress:X} misaligned — ignored.");
                return;
            }

            var rewardSites = new List<nint>(NativePatterns.RewardEpilogueDeltasFromDrop.Length);
            foreach (var delta in NativePatterns.RewardEpilogueDeltasFromDrop)
            {
                var site = dropAddress + delta;
                if (!Matches(site, NativePatterns.RewardEpilogue))
                {
                    _logger.WriteLine(
                        $"[{Owner}] ASI layout mismatch at drop{delta:+#x} (0x{site:X}) — epilogue not found.");
                    if (_config.HookMoneyAndMagFallback)
                        ArmMoneyMagFallback();
                    return;
                }

                rewardSites.Add(site);
            }

            _logger.WriteLine($"[{Owner}] ASI layout matched. Drop @ 0x{dropAddress:X}; installing reward + drop hooks.");

            foreach (var site in rewardSites)
                InstallRewardEpilogueHook(site);

            InstallDropRateHook(dropAddress);
            _asiLayoutActive = true;

            _moneyAsm?.Disable();
            _magAsm?.Disable();

            _logger.WriteLine($"[{Owner}] ASI-style hooks active (EXP / A-EXP / MAG / Reeve / Drop).");
        }
        catch (Exception ex)
        {
            _logger.WriteLine($"[{Owner}] ASI-style install FAILED: {ex}");
            if (_config.HookMoneyAndMagFallback)
                ArmMoneyMagFallback();
        }
    }

    private void InstallRewardEpilogueHook(nint address)
    {
        // EAX = computed reward. Scale it, then run original `add rsp, 0x28; ret`.
        var call = _hooks.Utilities.GetAbsoluteCallMnemonics(ScaleRewardAmountImpl, out _scaleRewardWrapper);
        var asm = new[]
        {
            "use64",
            "push rcx",
            "push rdx",
            "push r8",
            "push r9",
            "push r10",
            "push r11",
            "sub rsp, 0x20",
            "mov ecx, eax",
            call,
            "add rsp, 0x20",
            "pop r11",
            "pop r10",
            "pop r9",
            "pop r8",
            "pop rdx",
            "pop rcx",
        };

        var hook = _hooks.CreateAsmHook(asm, (long)address, AsmHookBehaviour.ExecuteFirst).Activate();
        _asiHooks.Add(hook);
        _logger.WriteLine($"[{Owner}] Hooked reward epilogue @ 0x{address:X}");
    }

    private void InstallDropRateHook(nint address)
    {
        // Original: cmp eax,4 / jne / add di,di. EAX=difficulty, DI=drop rate.
        // Replace entirely (like the ASI) so Regicide's vanilla x2 is not double-applied.
        var call = _hooks.Utilities.GetAbsoluteCallMnemonics(ScaleDropRateImpl, out _scaleDropWrapper);
        var resume = _hooks.Utilities.GetAbsoluteJumpMnemonics(address + 8, is64bit: true);
        var asm = new[]
        {
            "use64",
            "push rcx",
            "push rdx",
            "push r8",
            "push r9",
            "push r10",
            "push r11",
            "sub rsp, 0x20",
            "mov ecx, eax",
            "movzx edx, di",
            call,
            "movzx edi, ax",
            "add rsp, 0x20",
            "pop r11",
            "pop r10",
            "pop r9",
            "pop r8",
            "pop rdx",
            "pop rcx",
            resume,
        };

        var hook = _hooks.CreateAsmHook(asm, (long)address, AsmHookBehaviour.DoNotExecuteOriginal).Activate();
        _asiHooks.Add(hook);
        _logger.WriteLine($"[{Owner}] Hooked drop rate @ 0x{address:X}");
    }

    private void OnMoneyGainFound(nint address)
    {
        if (_asiLayoutActive)
            return;

        if (!IsLikelyInstructionSite(address))
            return;

        try
        {
            var call = _hooks.Utilities.GetAbsoluteCallMnemonics(ScaleMoneyImpl, out _scaleMoneyWrapper);
            _moneyAsm = CreatePositiveEcxAsmHook(address, call, "Money");
            _logger.WriteLine($"[{Owner}] Fallback hooked Money @ 0x{address:X}");
        }
        catch (Exception ex)
        {
            _logger.WriteLine($"[{Owner}] Money hook FAILED: {ex}");
        }
    }

    private void OnMagGainFound(nint address)
    {
        if (_asiLayoutActive)
            return;

        if (!IsLikelyInstructionSite(address))
            return;

        try
        {
            var call = _hooks.Utilities.GetAbsoluteCallMnemonics(ScaleMagImpl, out _scaleMagWrapper);
            _magAsm = CreatePositiveEcxAsmHook(address, call, "MAG");
            _logger.WriteLine($"[{Owner}] Fallback hooked MAG @ 0x{address:X}");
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

    private static bool IsLikelyInstructionSite(nint address) => (address & 0x3) == 0;

    private static bool Matches(nint address, ReadOnlySpan<byte> expected)
    {
        if (address == 0)
            return false;

        unsafe
        {
            var p = (byte*)address;
            for (var i = 0; i < expected.Length; i++)
            {
                if (p[i] != expected[i])
                    return false;
            }
        }

        return true;
    }

    private int ScaleRewardAmountImpl(int amount)
    {
        if (amount <= 0)
            return amount;

        return ScaleAmount(amount, "Reward");
    }

    private int ScaleDropRateImpl(int difficulty, int rate)
    {
        if (rate <= 0)
            return rate;

        // Match MetaphorRewards.asi drop stub: Normal x2, Hard x3, Regicide x3.
        var multiplier = difficulty switch
        {
            (int)Difficulty.Normal => Math.Max(0, _config.NormalMultiplier),
            (int)Difficulty.Hard => Math.Max(0, _config.HardMultiplier),
            (int)Difficulty.Regicide => 3.0,
            _ => 1.0
        };

        if (Math.Abs(multiplier - 1.0) < 0.0001)
            return rate;

        var scaled = (int)Math.Round(rate * multiplier);
        if (scaled < rate)
            scaled = rate;
        if (scaled > 100)
            scaled = 100;

        if (_config.LogMultipliedRewards)
            _logger.WriteLine($"[{Owner}] Drop x{multiplier:0.##}: {rate} -> {scaled} (diff={(Difficulty)difficulty})");

        return scaled;
    }

    private int ScaleMoneyImpl(int amount)
        => amount <= 0 ? amount : ScaleAmount(amount, "Money");

    private int ScaleMagImpl(int amount)
        => amount <= 0 ? amount : ScaleAmount(amount, "MAG");

    private int ScaleAmount(int amount, string label)
    {
        if (amount == 0)
            return amount;

        // ASI reward stub only multiplies Normal (2) and Hard (3); Regicide stays 1× for EXP/money/MAG.
        var difficulty = ReadDifficulty();
        var multiplier = difficulty switch
        {
            Difficulty.Normal => Math.Max(0, _config.NormalMultiplier),
            Difficulty.Hard => Math.Max(0, _config.HardMultiplier),
            Difficulty.Storyteller => Math.Max(0, _config.StorytellerMultiplier),
            Difficulty.Easy => Math.Max(0, _config.EasyMultiplier),
            Difficulty.Regicide => Math.Max(0, _config.RegicideMultiplier),
            _ => 1.0
        };

        if (Math.Abs(multiplier - 1.0) < 0.0001)
            return amount;

        var scaled = (int)Math.Round(amount * multiplier);
        if (amount > 0 && scaled < amount)
            scaled = amount;

        if (_config.LogMultipliedRewards)
            _logger.WriteLine($"[{Owner}] {label} x{multiplier:0.##}: {amount} -> {scaled} (diff={difficulty})");

        return scaled;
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
