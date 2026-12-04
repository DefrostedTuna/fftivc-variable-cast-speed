using Reloaded.Mod.Interfaces;

using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace fftivc.gameplay.variablecastspeed.Template.Configuration
{
    /// <summary>
    /// Base class for mod configurations. Provides automatic file loading, saving,
    /// and live-update watching via <see cref="FileSystemWatcher"/>.
    /// </summary>
    /// <typeparam name="TParentType">The concrete configuration type.</typeparam>
    public class Configurable<TParentType> : IUpdatableConfigurable where TParentType : Configurable<TParentType>, new()
    {
        public static JsonSerializerOptions SerializerOptions { get; } = new JsonSerializerOptions()
        {
            Converters = { new JsonStringEnumConverter() },
            WriteIndented = true
        };

        /// <summary>
        /// Automatically executed when the external configuration file is updated.
        /// Passes a new instance of the configuration as parameter.
        /// </summary>
        [Browsable(false)]
        public event Action<IUpdatableConfigurable>? ConfigurationUpdated;

        /// <summary>
        /// The full path to the configuration file.
        /// </summary>
        [JsonIgnore]
        [Browsable(false)]
        public string? FilePath { get; private set; }

        /// <summary>
        /// The name of the configuration file.
        /// </summary>
        [JsonIgnore]
        [Browsable(false)]
        public string? ConfigName { get; private set; }

        /// <summary>
        /// Receives events whenever the file is actively changed or updated.
        /// </summary>
        [JsonIgnore]
        [Browsable(false)]
        private FileSystemWatcher? ConfigWatcher { get; set; }

        /// <summary>
        /// Default constructor. Called by the JSON deserializer and when creating a fresh default config.
        /// </summary>
        public Configurable() { }

        /// <summary>
        /// Initializes the configuration instance after construction, setting the file path,
        /// creating the file watcher, and wiring up the save action.
        /// </summary>
        /// <param name="filePath">Full path to the config file on disk.</param>
        /// <param name="configName">Human-readable name for this configuration.</param>
        private void Initialize(string filePath, string configName)
        {
            FilePath = filePath;
            ConfigName = configName;

            MakeConfigWatcher();
            Save = OnSave;
        }

        /// <summary>
        /// Disposes the <see cref="FileSystemWatcher"/> and clears all event subscribers.
        /// Call this when the configuration is no longer needed to prevent resource leaks.
        /// </summary>
        public void DisposeEvents()
        {
            ConfigWatcher?.Dispose();
            ConfigurationUpdated = null;
        }

        /// <summary>
        /// Saves the configuration to the hard disk.
        /// </summary>
        [JsonIgnore]
        [Browsable(false)]
        public Action? Save { get; private set; }

        /// <summary>
        /// Safety lock for when changed event gets raised twice on file save.
        /// </summary>
        [Browsable(false)]
        private static object _readLock = new object();

        /// <summary>
        /// Loads a specified configuration from the hard disk, or creates a default if it does not exist.
        /// </summary>
        /// <param name="filePath">The full file path of the config.</param>
        /// <param name="configName">The name of the configuration.</param>
        public static TParentType FromFile(string filePath, string configName) => ReadFrom(filePath, configName);

        /// <summary>
        /// Creates a <see cref="FileSystemWatcher"/> that monitors the config file for changes
        /// and raises <see cref="OnConfigurationUpdated"/> when an external edit is detected.
        /// </summary>
        private void MakeConfigWatcher()
        {
            ConfigWatcher = new FileSystemWatcher(Path.GetDirectoryName(FilePath)!, Path.GetFileName(FilePath)!);
            ConfigWatcher.Changed += (sender, e) => OnConfigurationUpdated();
            ConfigWatcher.EnableRaisingEvents = true;
        }

        /// <summary>
        /// Reloads the configuration from disk and raises the <see cref="ConfigurationUpdated"/> event
        /// so subscribers can swap to the new config instance.
        /// </summary>
        private void OnConfigurationUpdated()
        {
            lock (_readLock)
            {
                var newConfig = Utilities.TryGetValue(() => ReadFrom(FilePath!, ConfigName!), 250, 2);
                newConfig.ConfigurationUpdated = ConfigurationUpdated;

                DisposeEvents();

                newConfig.ConfigurationUpdated?.Invoke(newConfig);
            }
        }

        /// <summary>
        /// Serializes the current configuration to the config file on disk as JSON.
        /// </summary>
        private void OnSave()
        {
            var parent = (TParentType)this;
            File.WriteAllText(FilePath!, JsonSerializer.Serialize(parent, SerializerOptions));
        }

        /// <summary>
        /// Reads a configuration from disk, or returns a default instance if the file is missing or invalid.
        /// </summary>
        /// <param name="filePath">Full path to the config file.</param>
        /// <param name="configName">Human-readable name for the configuration.</param>
        /// <returns>The deserialized or default configuration, initialized with file path and watcher.</returns>
        private static TParentType ReadFrom(string filePath, string configName)
        {
            var result = (File.Exists(filePath)
                ? JsonSerializer.Deserialize<TParentType>(File.ReadAllBytes(filePath), SerializerOptions)
                : new TParentType()) ?? new TParentType();

            result.Initialize(filePath, configName);

            return result;
        }
    }
}
