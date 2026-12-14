using System.Diagnostics;
using MF.Toolkit.Interfaces.Library;
using Metaphor.DifficultyRewards.Configuration;
using Reloaded.Mod.Interfaces;
using SharedScans.Interfaces;
using static MF.Toolkit.Interfaces.Library.MetaphorDefinitions;

namespace Metaphor.DifficultyRewards.Rewards;

/// <summary>
/// Hooks Metaphor script reward APIs published by MF.Toolkit via SharedScans
/// and scales combat payouts by difficulty.
/// </summary>
internal sealed class RewardsService
{
    public const string Owner = "Metaphor.DifficultyRewards";

    private readonly ILogger _logger;
    private readonly IMetaphorLibrary _library;
    private Config _config;

    private readonly HookContainer<AddMoney> _addMoney;
    private readonly HookContainer<AddMag> _addMag;
    private readonly HookContainer<Exp_Add_Character_Hero> _expHero;
    private readonly HookContainer<Exp_Add_Character_All> _expAll;
    private readonly HookContainer<Exp_Add_Class_Category_Hero> _aexpHero;
    private readonly HookContainer<Exp_Add_Class_Category_All> _aexpAll;
    private readonly HookContainer<AddBagItem> _addBagItem;
    private readonly HookContainer<SeqCallBattle> _seqCallBattle;

    private readonly Stopwatch _postBattleGrace = new();
    private bool _seenBattle;

    public RewardsService(ISharedScans scans, IMetaphorLibrary library, ILogger logger, Config config)
    {
        _library = library;
        _logger = logger;
        _config = config;

        _addMoney = scans.CreateHook<AddMoney>(AddMoneyImpl, Owner);
        _addMag = scans.CreateHook<AddMag>(AddMagImpl, Owner);
        _expHero = scans.CreateHook<Exp_Add_Character_Hero>(ExpAddCharacterHeroImpl, Owner);
        _expAll = scans.CreateHook<Exp_Add_Character_All>(ExpAddCharacterAllImpl, Owner);
        _aexpHero = scans.CreateHook<Exp_Add_Class_Category_Hero>(ExpAddClassHeroImpl, Owner);
        _aexpAll = scans.CreateHook<Exp_Add_Class_Category_All>(ExpAddClassAllImpl, Owner);
        _addBagItem = scans.CreateHook<AddBagItem>(AddBagItemImpl, Owner);
        _seqCallBattle = scans.CreateHook<SeqCallBattle>(SeqCallBattleImpl, Owner);

        _logger.WriteLine($"[{Owner}] Hooks registered. Waiting for MF.Toolkit SharedScans broadcasts…");
    }

    public void UpdateConfig(Config config) => _config = config;

    private void SeqCallBattleImpl(int param1)
    {
        _seenBattle = true;
        _postBattleGrace.Reset();
        _seqCallBattle.Hook!.OriginalFunction(param1);
    }

    private byte AddMoneyImpl(int amount)
    {
        var scaled = ScaleAmount(amount, _config.MultiplyMoney, "AddMoney");
        return _addMoney.Hook!.OriginalFunction(scaled);
    }

    private byte AddMagImpl(int amount)
    {
        var scaled = ScaleAmount(amount, _config.MultiplyMag, "AddMag");
        return _addMag.Hook!.OriginalFunction(scaled);
    }

    private byte ExpAddCharacterHeroImpl(int amount)
    {
        var scaled = ScaleAmount(amount, _config.MultiplyCharacterExp, "Exp_Add_Character_Hero");
        return _expHero.Hook!.OriginalFunction(scaled);
    }

    private byte ExpAddCharacterAllImpl(int amount, byte param2)
    {
        var scaled = ScaleAmount(amount, _config.MultiplyCharacterExp, "Exp_Add_Character_All");
        return _expAll.Hook!.OriginalFunction(scaled, param2);
    }

    private byte ExpAddClassHeroImpl(int amount, int category)
    {
        var scaled = ScaleAmount(amount, _config.MultiplyArchetypeExp, "Exp_Add_Class_Category_Hero");
        return _aexpHero.Hook!.OriginalFunction(scaled, category);
    }

    private byte ExpAddClassAllImpl(int amount, int category)
    {
        var scaled = ScaleAmount(amount, _config.MultiplyArchetypeExp, "Exp_Add_Class_Category_All");
        return _aexpAll.Hook!.OriginalFunction(scaled, category);
    }

    private byte AddBagItemImpl(int itemId, byte amount, nint param3, nint param4)
    {
        if (_config.ItemDropHandling == DropHandling.Off || !ShouldApplyMultiplier())
            return _addBagItem.Hook!.OriginalFunction(itemId, amount, param3, param4);

        var multiplier = GetActiveMultiplier();
        if (multiplier <= 1.0 || amount <= 0)
            return _addBagItem.Hook!.OriginalFunction(itemId, amount, param3, param4);

        var scaled = ClampToByte((int)Math.Round(amount * multiplier));
        if (_config.LogMultipliedRewards)
            _logger.WriteLine($"[{Owner}] AddBagItem x{multiplier:0.##}: item {itemId} {amount} -> {scaled}");

        return _addBagItem.Hook!.OriginalFunction(itemId, scaled, param3, param4);
    }

    private int ScaleAmount(int amount, bool enabled, string label)
    {
        if (!enabled || amount <= 0 || !ShouldApplyMultiplier())
            return amount;

        var multiplier = GetActiveMultiplier();
        if (multiplier <= 1.0)
            return amount;

        // Keep the same sign; battle payouts are positive.
        var scaled = (int)Math.Round(amount * multiplier);
        if (scaled < amount)
            scaled = amount; // never reduce on overflow/rounding quirks

        if (_config.LogMultipliedRewards)
            _logger.WriteLine($"[{Owner}] {label} x{multiplier:0.##}: {amount} -> {scaled}");

        return scaled;
    }

    private bool ShouldApplyMultiplier()
    {
        if (!_config.CombatRewardsOnly)
            return true;

        try
        {
            var inBattle = _library.SeqExistBattle() != 0;
            if (inBattle)
            {
                _seenBattle = true;
                _postBattleGrace.Reset();
                return true;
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
        }
        catch (Exception ex)
        {
            // Wrappers may not be ready on the very first frames.
            _logger.WriteLine($"[{Owner}] SeqExistBattle check failed: {ex.Message}");
        }

        return false;
    }

    private double GetActiveMultiplier()
    {
        var difficulty = ReadDifficulty();
        return difficulty switch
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
            // Fall through to counter 44.
        }

        try
        {
            // Counter 44 is the difficulty counter used by community tools.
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

    private static byte ClampToByte(int value)
    {
        if (value < 0)
            return 0;
        if (value > byte.MaxValue)
            return byte.MaxValue;
        return (byte)value;
    }
}
