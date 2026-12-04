using fftivc.gameplay.variablecastspeed.Template.Configuration;

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace fftivc.gameplay.variablecastspeed.Configuration
{
    public class Config : Configurable<Config>
    {
        /// <summary>
        /// Multiplier applied to all magic spell cast times.
        /// A value of 1.0 = vanilla speeds.
        /// A value of 1.5 = spells cast 1.5x faster (CT values divided by 1.5).
        /// A value of 0.5 = spells cast 2x slower (CT values divided by 0.5, i.e. doubled).
        /// </summary>
        [Category("Cast Speed")]
        [DisplayName("Cast Speed Multiplier")]
        [Description("Multiplier for magic casting speed.\n" +
            "1.0 = Default speed\n" +
            "1.5 = 1.5x faster casting\n" +
            "2.0 = 2x faster casting\n" +
            "0.5 = 2x slower casting\n" +
            "Only affects magical abilities with a cast time (magic, bardsongs, etc.).\n" +
            "Changes take effect on next game launch.")]
        [DefaultValue(1.5)]
        [Range(0.1, 10.0)]
        public double CastSpeedMultiplier { get; set; } = 1.5;
    }

    /// <summary>
    /// Allows you to override certain aspects of the configuration creation process.
    /// Override elements in <see cref="ConfiguratorMixinBase"/> for finer control.
    /// </summary>
    public class ConfiguratorMixin : ConfiguratorMixinBase
    {
    }
}
