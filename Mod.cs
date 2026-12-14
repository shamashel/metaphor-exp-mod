using MF.Toolkit.Interfaces.Library;
using Metaphor.DifficultyRewards.Configuration;
using Metaphor.DifficultyRewards.Rewards;
using Metaphor.DifficultyRewards.Template;
using Reloaded.Hooks.ReloadedII.Interfaces;
using Reloaded.Mod.Interfaces;
using SharedScans.Interfaces;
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

        if (!_modLoader.GetController<ISharedScans>().TryGetTarget(out var scans) || scans is null)
        {
            _logger.WriteLine($"[{NAME}] SharedScans is missing. Enable SharedScans.Reloaded.");
            return;
        }

        if (!_modLoader.GetController<IMetaphorLibrary>().TryGetTarget(out var library) || library is null)
        {
            _logger.WriteLine($"[{NAME}] MF.Toolkit library is missing. Enable Metaphor Modding Toolkit.");
            return;
        }

        _rewards = new RewardsService(scans, library, _hooks, _logger, _configuration);
        _logger.WriteLine($"[{NAME}] Loaded v{_modConfig.ModVersion}. Normal x{_configuration.NormalMultiplier}, Hard x{_configuration.HardMultiplier}. Expect Money/MAG hooks; native EXP off by default.");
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
