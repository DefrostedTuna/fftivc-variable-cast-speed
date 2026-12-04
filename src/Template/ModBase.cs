using fftivc.gameplay.variablecastspeed.Configuration;

namespace fftivc.gameplay.variablecastspeed.Template
{
    /// <summary>
    /// Base class for implementing mod functionality.
    /// </summary>
    public class ModBase
    {
        /// <summary>
        /// Returns true if the suspend functionality is supported, else false.
        /// </summary>
        public virtual bool CanSuspend() => false;

        /// <summary>
        /// Returns true if the unload functionality is supported, else false.
        /// </summary>
        public virtual bool CanUnload() => false;

        /// <summary>
        /// Suspends the mod, and stops performing its functionality. It is not unloaded yet.
        /// </summary>
        public virtual void Suspend()
        {
        }

        /// <summary>
        /// Unloads the mod, and stops performing its functionality. It is not unloaded yet.
        /// </summary>
        public virtual void Unload()
        {
        }

        /// <summary>
        /// Automatically called by the mod loader when the mod is about to be unloaded.
        /// </summary>
        public virtual void Disposing()
        {
        }

        /// <summary>
        /// Automatically called by the mod loader when the mod is about to be unloaded.
        /// </summary>
        public virtual void Resume()
        {
        }

        /// <summary>
        /// Called when the mod's configuration has been updated at runtime.
        /// </summary>
        /// <param name="configuration">The new configuration instance.</param>
        public virtual void ConfigurationUpdated(Config configuration)
        {
        }
    }
}
