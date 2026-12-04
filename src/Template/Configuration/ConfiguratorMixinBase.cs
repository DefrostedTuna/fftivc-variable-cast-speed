using fftivc.gameplay.variablecastspeed.Configuration;

using Reloaded.Mod.Interfaces;

namespace fftivc.gameplay.variablecastspeed.Template.Configuration
{
    /// <summary>
    /// Base class for overriding aspects of the configuration creation process.
    /// Derive from this to customize which configurations are created, implement
    /// custom configuration UIs, or handle config file migration.
    /// </summary>
    public class ConfiguratorMixinBase
    {
        /// <summary>
        /// Defines the configuration items to create for this mod.
        /// By default, creates a single <see cref="Config"/> from <c>Config.json</c>.
        /// </summary>
        /// <param name="configFolder">Folder where configuration files are stored.</param>
        /// <returns>Array of <see cref="IUpdatableConfigurable"/> instances.</returns>
        public virtual IUpdatableConfigurable[] MakeConfigurations(string configFolder)
        {
            return new IUpdatableConfigurable[]
            {
                Configurable<Config>.FromFile(Path.Combine(configFolder, "Config.json"), "Default Config")
            };
        }

        /// <summary>
        /// Allows for a custom launcher/configurator implementation.
        /// </summary>
        /// <param name="configurator">The configurator instance requesting custom configuration.</param>
        /// <returns><c>true</c> if custom configuration was handled; otherwise <c>false</c>.</returns>
        public virtual bool TryRunCustomConfiguration(Configurator configurator)
        {
            return false;
        }

        #region Config Migration

        /// <summary>
        /// Migrates config files from an old directory to a new one.
        /// </summary>
        /// <param name="oldDirectory">Old directory containing the mod configs.</param>
        /// <param name="newDirectory">New directory pointing to the user config folder.</param>
        public virtual void Migrate(string oldDirectory, string newDirectory) {}
        #endregion
    }
}
