using System.ComponentModel;
using Metaphor.DifficultyRewards.Template.Configuration;

namespace Metaphor.DifficultyRewards.Configuration;

public class Config : Configurable<Config>
{
    [Category("Multipliers")]
    [DisplayName("Normal Difficulty Multiplier")]
    [Description("Reward multiplier on Normal. Original ASI used 2.0 (or 1.0 in the later \"Hard only\" file).")]
    [DefaultValue(2.0)]
    public double NormalMultiplier { get; set; } = 2.0;

    [Category("Multipliers")]
    [DisplayName("Hard Difficulty Multiplier")]
    [Description("Reward multiplier on Hard. Original ASI used 3.0 (or 2.0 in the later \"Hard only\" file).")]
    [DefaultValue(3.0)]
    public double HardMultiplier { get; set; } = 3.0;

    [Category("Multipliers")]
    [DisplayName("Storyteller Multiplier")]
    [Description("Leave at 1.0 to match the original mod (unaffected).")]
    [DefaultValue(1.0)]
    public double StorytellerMultiplier { get; set; } = 1.0;

    [Category("Multipliers")]
    [DisplayName("Easy Multiplier")]
    [Description("Leave at 1.0 to match the original mod (unaffected).")]
    [DefaultValue(1.0)]
    public double EasyMultiplier { get; set; } = 1.0;

    [Category("Multipliers")]
    [DisplayName("Regicide Multiplier")]
    [Description("Leave at 1.0 to match the original mod (unaffected). Vanilla Regicide already has its own drop bonus.")]
    [DefaultValue(1.0)]
    public double RegicideMultiplier { get; set; } = 1.0;

    [Category("What to Multiply")]
    [DisplayName("Multiply Money (Reeve)")]
    [DefaultValue(true)]
    public bool MultiplyMoney { get; set; } = true;

    [Category("What to Multiply")]
    [DisplayName("Multiply MAG")]
    [DefaultValue(true)]
    public bool MultiplyMag { get; set; } = true;

    [Category("What to Multiply")]
    [DisplayName("Multiply Character EXP")]
    [DefaultValue(true)]
    public bool MultiplyCharacterExp { get; set; } = true;

    [Category("What to Multiply")]
    [DisplayName("Multiply Archetype EXP (aEXP)")]
    [DefaultValue(true)]
    public bool MultiplyArchetypeExp { get; set; } = true;

    [Category("What to Multiply")]
    [DisplayName("Hook Money and MAG (experimental)")]
    [Description("Off by default. Mid-function money/MAG hooks crashed some setups when starting combat. Leave off unless you want to test Reeve/MAG multipliers.")]
    [DefaultValue(false)]
    public bool HookMoneyAndMag { get; set; } = false;

    [Category("Debug")]
    [DisplayName("Log Multiplied Rewards")]
    [Description("Write a line to the Reloaded log whenever a reward is multiplied. Useful to confirm hooks on Hard (expect ~750 EXP for Grius).")]
    [DefaultValue(true)]
    public bool LogMultipliedRewards { get; set; } = true;
}

/// <summary>
/// Allows you to override certain aspects of the configuration creation process (e.g. create multiple configurations).
/// Override elements in <see cref="ConfiguratorMixinBase"/> for finer control.
/// </summary>
public class ConfiguratorMixin : ConfiguratorMixinBase
{
}
