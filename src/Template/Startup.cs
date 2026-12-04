using fftivc.gameplay.variablecastspeed.Configuration;
using fftivc.gameplay.variablecastspeed.Template.Configuration;

using Reloaded.Hooks.ReloadedII.Interfaces;
using Reloaded.Mod.Interfaces;
using Reloaded.Mod.Interfaces.Internal;

namespace fftivc.gameplay.variablecastspeed.Template
{
    /// <summary>
    /// Entry point class for the mod, implementing <see cref="IMod"/>.
    /// The Reloaded II mod loader instantiates this class and calls <see cref="StartEx"/>
    /// when the mod is loaded. This class handles wiring up configuration and delegates
    /// all mod logic to <see cref="Mod"/>.
    /// </summary>
    public class Startup : IMod
    {
        /// <summary>
        /// Used for writing text to the Reloaded log.
        /// </summary>
        private ILogger _logger = null!;

        /// <summary>
        /// Provides access to the mod loader API.
        /// </summary>
        private IModLoader _modLoader = null!;

        /// <summary>
        /// Stores the contents of the mod's configuration. Automatically updated by template.
        /// </summary>
        private Config _configuration = null!;

        /// <summary>
        /// An interface to Reloaded's function hooks/detours library.
        /// See: https://github.com/Reloaded-Project/Reloaded.Hooks
        /// </summary>
        private IReloadedHooks? _hooks;

        /// <summary>
        /// Configuration of the current mod.
        /// </summary>
        private IModConfig _modConfig = null!;

        /// <summary>
        /// Encapsulates the mod logic.
        /// </summary>
        private ModBase _mod = new Mod();

        /// <summary>
        /// Entry point for the mod. Called by the Reloaded II mod loader on startup.
        /// </summary>
        /// <param name="loaderApi">The mod loader API (version 1).</param>
        /// <param name="modConfig">The configuration for this mod.</param>
        public void StartEx(IModLoaderV1 loaderApi, IModConfigV1 modConfig)
        {
            _modLoader = (IModLoader)loaderApi;
            _modConfig = (IModConfig)modConfig;
            _logger = (ILogger)_modLoader.GetLogger();
            _modLoader.GetController<IReloadedHooks>()?.TryGetTarget(out _hooks!);

            // The config file is in Config.json.
            var configurator = new Configurator(_modLoader.GetModConfigDirectory(_modConfig.ModId));
            _configuration = configurator.GetConfiguration<Config>(0);
            _configuration.ConfigurationUpdated += OnConfigurationUpdated;

            _mod = new Mod(new ModContext()
            {
                Logger = _logger,
                Hooks = _hooks,
                ModLoader = _modLoader,
                ModConfig = _modConfig,
                Owner = this,
                Configuration = _configuration,
            });
        }

        /// <summary>
        /// Executed when the configuration file gets updated by the user at runtime.
        /// Replaces the stored configuration and forwards the update to the mod.
        /// </summary>
        /// <param name="obj">The new configuration instance.</param>
        private void OnConfigurationUpdated(IConfigurable obj)
        {
            _configuration = (Config)obj;
            _mod.ConfigurationUpdated(_configuration);
        }

        /// <summary>Suspends the mod.</summary>
        public void Suspend() => _mod.Suspend();

        /// <summary>Resumes the mod from suspension.</summary>
        public void Resume() => _mod.Resume();

        /// <summary>Unloads the mod.</summary>
        public void Unload() => _mod.Unload();

        /// <summary>Returns whether the mod can be unloaded.</summary>
        public bool CanUnload() => _mod.CanUnload();

        /// <summary>Returns whether the mod can be suspended.</summary>
        public bool CanSuspend() => _mod.CanSuspend();

        /// <summary>
        /// Automatically called by the mod loader when the mod is about to be unloaded.
        /// </summary>
        public Action Disposing => () => _mod.Disposing();
    }
}
