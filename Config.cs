using System.ComponentModel;
using Metaphor.DifficultyRewards.Template.Configuration;

namespace Metaphor.DifficultyRewards.Configuration;

public class Config : Configurable<Config>
{
    [Category("Multiplier")]
    [DisplayName("Reward Multiplier")]
    [Description("Applied to every enabled reward. Default 3.0, matching a flat 3× trainer setup.")]
    [DefaultValue(3.0)]
    public double Multiplier { get; set; } = 3.0;

    [Category("What to Multiply")]
    [DisplayName("Character EXP")]
    [DefaultValue(true)]
    public bool MultiplyCharacterExp { get; set; } = true;

    [Category("What to Multiply")]
    [DisplayName("Archetype EXP (aEXP)")]
    [DefaultValue(true)]
    public bool MultiplyArchetypeExp { get; set; } = true;

    [Category("What to Multiply")]
    [DisplayName("Money (Reeve) gains")]
    [DefaultValue(true)]
    public bool MultiplyMoney { get; set; } = true;

    [Category("What to Multiply")]
    [DisplayName("MAG gains")]
    [DefaultValue(true)]
    public bool MultiplyMag { get; set; } = true;

    [Category("What to Multiply")]
    [DisplayName("Royal Virtue gains")]
    [DefaultValue(true)]
    public bool MultiplyRoyalVirtues { get; set; } = true;

    [Category("What to Multiply")]
    [DisplayName("Attribute Point gains")]
    [DefaultValue(true)]
    public bool MultiplyAttributePoints { get; set; } = true;
}

/// <summary>
/// Allows you to override certain aspects of the configuration creation process (e.g. create multiple configurations).
/// Override elements in <see cref="ConfiguratorMixinBase"/> for finer control.
/// </summary>
public class ConfiguratorMixin : ConfiguratorMixinBase
{
}
