using fftivc.gameplay.variablecastspeed.Configuration;

using Reloaded.Mod.Interfaces;

namespace fftivc.gameplay.variablecastspeed.Template.Configuration
{
    /// <summary>
    /// Implements <see cref="IConfiguratorV3"/> to provide configuration management for the mod.
    /// The Reloaded II launcher uses this class to display and edit the mod's configuration
    /// via the "Configure Mod" button.
    /// </summary>
    public class Configurator : IConfiguratorV3
    {
        private static ConfiguratorMixin _configuratorMixin = new ConfiguratorMixin();

        /// <summary>
        /// The folder where the modification files are stored.
        /// </summary>
        public string? ModFolder { get; private set; }

        /// <summary>
        /// Full path to the config folder where <c>Config.json</c> is stored.
        /// </summary>
        public string? ConfigFolder { get; private set; }

        /// <summary>
        /// Specifies additional information for the configurator, provided by the mod loader.
        /// </summary>
        public ConfiguratorContext Context { get; private set; }

        /// <summary>
        /// Returns a list of configurations available in the launcher dropdown.
        /// Lazily initialized on first access.
        /// </summary>
        public IUpdatableConfigurable[] Configurations => _configurations ?? MakeConfigurations();
        private IUpdatableConfigurable[]? _configurations;

        /// <summary>
        /// Creates the configuration instances using the mixin and wires up self-update events
        /// so that the <see cref="Configurations"/> array stays in sync when a config is reloaded.
        /// </summary>
        /// <returns>The array of configurable instances.</returns>
        private IUpdatableConfigurable[] MakeConfigurations()
        {
            _configurations = _configuratorMixin.MakeConfigurations(ConfigFolder!);

            for (int x = 0; x < Configurations.Length; x++)
            {
                var xCopy = x;
                Configurations[x].ConfigurationUpdated += configurable =>
                {
                    Configurations[xCopy] = configurable;
                };
            }

            return _configurations;
        }

        /// <summary>
        /// Default constructor.
        /// </summary>
        public Configurator() { }

        /// <summary>
        /// Creates a new configurator with the specified config directory.
        /// </summary>
        /// <param name="configDirectory">Path to the folder where config files are stored.</param>
        public Configurator(string configDirectory) : this()
        {
            ConfigFolder = configDirectory;
        }

        /// <summary>
        /// Migrates config files from an old directory to a new one.
        /// Called by the mod loader when the config location has changed between versions.
        /// </summary>
        /// <param name="oldDirectory">Old directory containing the mod configs.</param>
        /// <param name="newDirectory">New directory pointing to the user config folder.</param>
        public void Migrate(string oldDirectory, string newDirectory) => _configuratorMixin.Migrate(oldDirectory, newDirectory);

        /// <summary>
        /// Gets an individual user configuration by index.
        /// </summary>
        /// <typeparam name="TType">The configuration type to cast to.</typeparam>
        /// <param name="index">Index into the <see cref="Configurations"/> array.</param>
        /// <returns>The configuration instance cast to <typeparamref name="TType"/>.</returns>
        public TType GetConfiguration<TType>(int index) => (TType)Configurations[index];

        /// <summary>
        /// Sets the config directory where configuration files are read from and written to.
        /// </summary>
        /// <param name="configDirectory">Path to the config folder.</param>
        public void SetConfigDirectory(string configDirectory) => ConfigFolder = configDirectory;

        /// <summary>
        /// Sets additional context information provided by the mod loader.
        /// </summary>
        /// <param name="context">The configurator context.</param>
        public void SetContext(in ConfiguratorContext context) => Context = context;

        /// <summary>
        /// Returns the list of user configurations for the launcher to display.
        /// </summary>
        /// <returns>Array of <see cref="IConfigurable"/> instances.</returns>
        public IConfigurable[] GetConfigurations() => Configurations;

        /// <summary>
        /// Allows for a custom launcher/configurator implementation.
        /// Override in the mixin to run custom configuration code and return <c>true</c>.
        /// </summary>
        /// <returns><c>true</c> if custom configuration was handled; otherwise <c>false</c>.</returns>
        public bool TryRunCustomConfiguration() => _configuratorMixin.TryRunCustomConfiguration(this);

        /// <summary>
        /// Sets the mod directory for the Configurator.
        /// </summary>
        /// <param name="modDirectory">Path to the mod's directory.</param>
        public void SetModDirectory(string modDirectory) { ModFolder = modDirectory; }
    }
}
