using Metaphor.DifficultyRewards.Configuration;
using Metaphor.DifficultyRewards.Rewards;
using Metaphor.DifficultyRewards.Template;
using Reloaded.Hooks.ReloadedII.Interfaces;
using Reloaded.Mod.Interfaces;
#if DEBUG
using System.Diagnostics;
#endif

namespace Metaphor.DifficultyRewards;

public class Mod : ModBase
{
    public const string NAME = RewardsService.Owner;

    private readonly IModLoader _modLoader;
    private readonly IReloadedHooks? _hooks;
    private readonly ILogger _logger;
    private readonly IMod _owner;
    private Config _configuration;
    private readonly IModConfig _modConfig;

    private RewardsService? _rewards;

    public Mod(ModContext context)
    {
        _modLoader = context.ModLoader;
        _hooks = context.Hooks;
        _logger = context.Logger;
        _owner = context.Owner;
        _configuration = context.Configuration;
        _modConfig = context.ModConfig;

#if DEBUG
        Debugger.Launch();
#endif

        if (_hooks is null)
        {
            _logger.WriteLine($"[{NAME}] Reloaded.Hooks is missing.");
            return;
        }

        _rewards = new RewardsService(_hooks, _logger, _configuration);
        _logger.WriteLine($"[{NAME}] Loaded v{_modConfig.ModVersion}. Flat x{_configuration.Multiplier:0.##} on EXP, aEXP, money, MAG, virtues, and attribute points.");
    }

    public override void ConfigurationUpdated(Config configuration)
    {
        _configuration = configuration;
        _rewards?.UpdateConfig(configuration);
        _logger.WriteLine($"[{_modConfig.ModId}] Config updated.");
    }

#pragma warning disable CS8618
    public Mod() { }
#pragma warning restore CS8618
}
