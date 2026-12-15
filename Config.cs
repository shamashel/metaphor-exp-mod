using System.ComponentModel;
using Metaphor.DifficultyRewards.Template.Configuration;

namespace Metaphor.DifficultyRewards.Configuration;

public class Config : Configurable<Config>
{
    [Category("Multipliers")]
    [DisplayName("Normal Difficulty Multiplier")]
    [Description("Reward multiplier on Normal. Original ASI used 2.0.")]
    [DefaultValue(2.0)]
    public double NormalMultiplier { get; set; } = 2.0;

    [Category("Multipliers")]
    [DisplayName("Hard Difficulty Multiplier")]
    [Description("Reward multiplier on Hard. Original ASI used 3.0.")]
    [DefaultValue(3.0)]
    public double HardMultiplier { get; set; } = 3.0;

    [Category("Multipliers")]
    [DisplayName("Storyteller Multiplier")]
    [Description("Leave at 1.0 to match the original ASI (unaffected).")]
    [DefaultValue(1.0)]
    public double StorytellerMultiplier { get; set; } = 1.0;

    [Category("Multipliers")]
    [DisplayName("Easy Multiplier")]
    [Description("Leave at 1.0 to match the original ASI (unaffected).")]
    [DefaultValue(1.0)]
    public double EasyMultiplier { get; set; } = 1.0;

    [Category("Multipliers")]
    [DisplayName("Regicide Multiplier")]
    [Description("EXP/MAG/Reeve multiplier on Regicide. ASI left these at 1× (drop rate still gets ASI’s x3).")]
    [DefaultValue(1.0)]
    public double RegicideMultiplier { get; set; } = 1.0;

    [Category("What to Multiply")]
    [DisplayName("Multiply Money (Reeve) [fallback AOBs only]")]
    [DefaultValue(true)]
    public bool MultiplyMoney { get; set; } = true;

    [Category("What to Multiply")]
    [DisplayName("Multiply MAG [fallback AOBs only]")]
    [DefaultValue(true)]
    public bool MultiplyMag { get; set; } = true;

    [Category("Hooks")]
    [DisplayName("CE Money/MAG Fallback")]
    [Description("If the ASI patch layout is missing on this game build, fall back to CE money/MAG AOBs.")]
    [DefaultValue(true)]
    public bool HookMoneyAndMagFallback { get; set; } = true;

    [Category("Debug")]
    [DisplayName("Log Multiplied Rewards")]
    [Description("Write a line whenever a reward is multiplied. On Hard, Grius should show ~750 EXP.")]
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
