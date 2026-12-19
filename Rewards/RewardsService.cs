using System.Runtime.InteropServices;
using Metaphor.DifficultyRewards.Configuration;
using Reloaded.Hooks.Definitions;
using Reloaded.Hooks.Definitions.Enums;
using Reloaded.Mod.Interfaces;

namespace Metaphor.DifficultyRewards.Rewards;

/// <summary>
/// Applies the same CE table hooks the user already verified, using in-process
/// FPU multiply (no C# call on the hot path). Gains only; losses stay vanilla.
/// </summary>
internal sealed class RewardsService
{
    public const string Owner = "Metaphor.DifficultyRewards";

    private const int MultCharacterExp = 0;
    private const int MultArchetypeExp = 1;
    private const int MultMoney = 2;
    private const int MultMag = 3;
    private const int MultVirtue = 4;
    private const int MultAttribute = 5;
    private const int MultCount = 6;

    private readonly ILogger _logger;
    private readonly IReloadedHooks _hooks;
    private Config _config;

    private readonly float[] _multipliers = new float[MultCount];
    private readonly GCHandle _multiplierHandle;
    private readonly nint _multiplierBase;
    private readonly List<IAsmHook> _hooksInstalled = [];

    public RewardsService(IReloadedHooks hooks, ILogger logger, Config config)
    {
        _hooks = hooks;
        _logger = logger;
        _config = config;

        _multiplierHandle = GCHandle.Alloc(_multipliers, GCHandleType.Pinned);
        _multiplierBase = _multiplierHandle.AddrOfPinnedObject();
        WriteMultipliers();

        _ = Task.Run(InstallWhenReadyAsync);
        _logger.WriteLine($"[{Owner}] CE-style reward hooks queued. Multiplier x{_config.Multiplier:0.##}.");
    }

    public void UpdateConfig(Config config)
    {
        _config = config;
        WriteMultipliers();
        _logger.WriteLine($"[{Owner}] Multipliers updated to x{_config.Multiplier:0.##}.");
    }

    private void WriteMultipliers()
    {
        var value = (float)Math.Max(0, _config.Multiplier);
        _multipliers[MultCharacterExp] = _config.MultiplyCharacterExp ? value : 1f;
        _multipliers[MultArchetypeExp] = _config.MultiplyArchetypeExp ? value : 1f;
        _multipliers[MultMoney] = _config.MultiplyMoney ? value : 1f;
        _multipliers[MultMag] = _config.MultiplyMag ? value : 1f;
        _multipliers[MultVirtue] = _config.MultiplyRoyalVirtues ? value : 1f;
        _multipliers[MultAttribute] = _config.MultiplyAttributePoints ? value : 1f;
    }

    private async Task InstallWhenReadyAsync()
    {
        for (var attempt = 1; attempt <= 30; attempt++)
        {
            try
            {
                if (TryInstallAll())
                    return;
            }
            catch (Exception ex)
            {
                _logger.WriteLine($"[{Owner}] Scan attempt {attempt} failed: {ex.Message}");
            }

            await Task.Delay(500).ConfigureAwait(false);
        }

        _logger.WriteLine($"[{Owner}] Gave up waiting for CE reward patterns.");
    }

    private bool TryInstallAll()
    {
        if (_hooksInstalled.Count > 0)
            return true;

        var character = PickFunctionStart(ModuleScanner.FindAll(NativePatterns.CharacterExp), "Character EXP");
        var archetype = PickFunctionStart(ModuleScanner.FindAll(NativePatterns.ArchetypeExp), "Archetype EXP");
        var virtue = PickFunctionStart(ModuleScanner.FindAll(NativePatterns.RoyalVirtue), "Royal Virtue");
        var moneyAdd = First(ModuleScanner.FindAll(NativePatterns.MoneyAdd), "Money add");
        var moneyStore = First(ModuleScanner.FindAll(NativePatterns.MoneyStore), "Money store");
        var magAdd = First(ModuleScanner.FindAll(NativePatterns.MagAdd), "MAG add");
        var magStore = First(ModuleScanner.FindAll(NativePatterns.MagStore), "MAG store");
        var attribute = First(ModuleScanner.FindAll(NativePatterns.AttributeStore), "Attribute store");

        // Wait until the core CE sites exist. Denuvo may still be decrypting.
        if (character == 0 || archetype == 0 || moneyAdd == 0 || magAdd == 0)
            return false;

        InstallRegisterScale(character, "edx", MultCharacterExp, "Character EXP", minHookLength: 14);
        InstallRegisterScale(archetype, "r8d", MultArchetypeExp, "Archetype EXP", minHookLength: 16);

        if (virtue != 0)
            InstallRegisterScale(virtue, "edx", MultVirtue, "Royal Virtue", minHookLength: 18);

        InstallPositiveEcxScale(moneyAdd, MultMoney, "Money add", minHookLength: 14);
        InstallPositiveEcxScale(magAdd, MultMag, "MAG add", minHookLength: 14);

        if (moneyStore != 0)
            InstallMoneyOrMagStore(moneyStore, 0x22C58, MultMoney, "Money store", magCap: false);
        if (magStore != 0)
            InstallMoneyOrMagStore(magStore, 0x233FC, MultMag, "MAG store", magCap: true);
        if (attribute != 0)
            InstallAttributeStore(attribute);

        _logger.WriteLine($"[{Owner}] Installed {_hooksInstalled.Count} CE-style hooks.");
        return _hooksInstalled.Count > 0;
    }

    private nint PickFunctionStart(List<nint> hits, string label)
    {
        if (hits.Count == 0)
            return 0;

        _logger.WriteLine($"[{Owner}] {label} matches: {string.Join(", ", hits.Select(h => $"0x{h:X}"))}");

        foreach (var hit in hits)
        {
            if ((hit & 0xF) != 0)
                continue;

            var prev = ReadByte(hit - 1);
            if (prev is 0xCC or 0xC3 or 0xC2 or 0x90)
                return hit;
        }

        foreach (var hit in hits)
        {
            if ((hit & 0xF) == 0)
                return hit;
        }

        _logger.WriteLine($"[{Owner}] {label}: no aligned function start; skipping.");
        return 0;
    }

    private nint First(List<nint> hits, string label)
    {
        if (hits.Count == 0)
            return 0;

        _logger.WriteLine($"[{Owner}] {label} matches: {string.Join(", ", hits.Select(h => $"0x{h:X}"))}");
        return hits[0];
    }

    private void InstallRegisterScale(nint address, string register, int multIndex, string label, int minHookLength)
    {
        var skip = $"Skip_{label.Replace(" ", "")}";
        var mult = MultAddress(multIndex);
        var asm = new[]
        {
            "use64",
            $"cmp {register}, 0",
            $"jle {skip}",
            "sub rsp, 8",
            $"mov dword [rsp], {register}",
            "fild dword [rsp]",
            "push rax",
            $"mov rax, 0x{mult:X}",
            "fmul dword [rax]",
            "pop rax",
            "fistp dword [rsp]",
            $"mov {register}, dword [rsp]",
            "add rsp, 8",
            $"{skip}:",
        };

        Activate(asm, address, label, minHookLength);
    }

    private void InstallPositiveEcxScale(nint address, int multIndex, string label, int minHookLength)
    {
        var skip = $"Skip_{label.Replace(" ", "")}";
        var mult = MultAddress(multIndex);
        var asm = new[]
        {
            "use64",
            "cmp ecx, 0",
            $"jle {skip}",
            "sub rsp, 8",
            "mov dword [rsp], ecx",
            "fild dword [rsp]",
            "push rax",
            $"mov rax, 0x{mult:X}",
            "fmul dword [rax]",
            "pop rax",
            "fistp dword [rsp]",
            "mov ecx, dword [rsp]",
            "add rsp, 8",
            $"{skip}:",
        };

        Activate(asm, address, label, minHookLength);
    }

    private void InstallMoneyOrMagStore(nint address, int fieldOffset, int multIndex, string label, bool magCap)
    {
        // CE AOB2: ecx is the new stored total. Scale only the gained delta, leave losses alone.
        var skip = $"Skip_{label.Replace(" ", "")}";
        var gain = $"Gain_{label.Replace(" ", "")}";
        var mult = MultAddress(multIndex);
        var offset = fieldOffset.ToString("X");
        var asm = new List<string>
        {
            "use64",
            "push r14",
            "xor r14, r14",
            $"mov r14d, dword [rax+0x{offset}]",
            "sub r14d, ecx",
            "cmp r14d, 0",
            $"jge {skip}",
            $"{gain}:",
            "neg r14d",
            "sub rsp, 8",
            "mov dword [rsp], r14d",
            "fild dword [rsp]",
            "push rax",
            $"mov rax, 0x{mult:X}",
            "fmul dword [rax]",
            "pop rax",
            "fistp dword [rsp]",
            "mov r14d, dword [rsp]",
            "add rsp, 8",
            "neg r14d",
            $"mov ecx, dword [rax+0x{offset}]",
            "sub ecx, r14d",
        };

        if (magCap)
        {
            // MAG store path clamps to the cap already in the add path; keep the scaled total non-negative.
            asm.Add("cmp ecx, 0");
            asm.Add($"jge {skip}");
            asm.Add("xor ecx, ecx");
        }

        asm.Add($"{skip}:");
        asm.Add("pop r14");

        // Steal the 6-byte mov, leave the trailing ret intact.
        if (!Activate(asm.ToArray(), address, label, minHookLength: 6))
            return;

        if (ReadByte(address + 6) != 0xC3)
            _logger.WriteLine($"[{Owner}] WARNING: {label} hook may have overwritten the ret at 0x{address + 6:X}.");
    }

    private void InstallAttributeStore(nint address)
    {
        // CE: only when r8d == 99. Scale gains (new value edx > current).
        var skip = "Skip_Attribute";
        var mult = MultAddress(MultAttribute);
        var asm = new[]
        {
            "use64",
            "cmp r8d, 99",
            $"jne {skip}",
            "push r14",
            "xor r14, r14",
            "mov r14d, dword [rax+r8*4+0x233F4]",
            "sub r14d, edx",
            "cmp r14d, 0",
            "jge AttrDone",
            "neg r14d",
            "sub rsp, 8",
            "mov dword [rsp], r14d",
            "fild dword [rsp]",
            "push rax",
            $"mov rax, 0x{mult:X}",
            "fmul dword [rax]",
            "pop rax",
            "fistp dword [rsp]",
            "mov r14d, dword [rsp]",
            "add rsp, 8",
            "neg r14d",
            "mov edx, dword [rax+r8*4+0x233F4]",
            "sub edx, r14d",
            "AttrDone:",
            "pop r14",
            $"{skip}:",
        };

        if (!Activate(asm, address, "Attribute store", minHookLength: 8))
            return;

        if (ReadByte(address + 8) != 0xC3)
            _logger.WriteLine($"[{Owner}] WARNING: Attribute hook may have overwritten the ret at 0x{address + 8:X}.");
    }

    private bool Activate(string[] asm, nint address, string label, int minHookLength)
    {
        try
        {
            var hook = _hooks.CreateAsmHook(asm, (long)address, AsmHookBehaviour.ExecuteFirst, minHookLength).Activate();
            _hooksInstalled.Add(hook);
            _logger.WriteLine($"[{Owner}] Hooked {label} @ 0x{address:X}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.WriteLine($"[{Owner}] {label} hook FAILED @ 0x{address:X}: {ex.Message}");
            return false;
        }
    }

    private nint MultAddress(int index) => _multiplierBase + (index * sizeof(float));

    private static byte ReadByte(nint address)
    {
        unsafe
        {
            return *(byte*)address;
        }
    }
}
