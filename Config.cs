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

    [Category("Hooks")]
    [DisplayName("Hook Money and MAG")]
    [Description("Unique structure-offset AOBs. Safe on Denuvo Steam (did not fire during combat-turn spam). On by default.")]
    [DefaultValue(true)]
    public bool HookMoneyAndMag { get; set; } = true;

    [Category("Hooks")]
    [DisplayName("Hook Native EXP AOBs")]
    [Description("CE Character/Archetype EXP prologues. Off by default: on Denuvo Steam they matched a mid-combat sync function and crashed when amounts were doubled. Turn on only with Strict EXP Scaling.")]
    [DefaultValue(false)]
    public bool HookNativeExp { get; set; } = false;

    [Category("Hooks")]
    [DisplayName("Strict EXP Scaling")]
    [Description("Only scale native EXP while a money/MAG gain reward window is open, and only for amounts in 1..65535. Prevents mid-combat false-positive corruption.")]
    [DefaultValue(true)]
    public bool StrictExpScaling { get; set; } = true;

    [Category("Hooks")]
    [DisplayName("Reward Window (ms)")]
    [Description("How long after a money/MAG gain native EXP may be scaled (strict mode).")]
    [DefaultValue(8000)]
    public int RewardWindowMs { get; set; } = 8000;

    [Category("Hooks")]
    [DisplayName("Hook Script Exp_Add / AddMoney")]
    [Description("Also hook Metaphor script wrappers. Combat payouts usually bypass these; kept for quests/events and diagnostic logging.")]
    [DefaultValue(true)]
    public bool HookScriptRewards { get; set; } = true;

    [Category("Debug")]
    [DisplayName("Log Multiplied Rewards")]
    [Description("Write a line whenever a reward is multiplied. On Hard, Grius should show ~750 if EXP hooks are correct.")]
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
