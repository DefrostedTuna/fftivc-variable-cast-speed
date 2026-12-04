using fftivc.gameplay.variablecastspeed.Configuration;
using fftivc.gameplay.variablecastspeed.Template;

using fftivc.utility.modloader.Interfaces;

using Reloaded.Mod.Interfaces;

using System.Reflection;
using System.Text.Json;

namespace fftivc.gameplay.variablecastspeed;

/// <summary>
/// Main mod logic. Reads the user-configured cast speed multiplier from <see cref="Config"/>,
/// then modifies the cast times based on what was set in the config.
/// </summary>
public class Mod : ModBase
{
    /// <summary>
    /// The game path for the Nex table file inside the game's data packs.
    /// </summary>
    private const string NexGamePath = "nxd/overrideabilityactiondata.nxd";

    /// <summary>
    /// NXDF magic number ('NXDF' as little-endian uint).
    /// </summary>
    private const uint NxdfMagic = 0x4644584E;

    /// <summary>
    /// Size of the NXDF file header in bytes.
    /// </summary>
    private const int HeaderSize = 0x20;

    /// <summary>
    /// Byte offset of the CT field within each row's data.
    /// In the Nex binary format, short[] (ShortArray) columns occupy 8 bytes each
    /// (an offset+length pair pointing to array data stored elsewhere in the file).
    ///
    /// Row layout (40 bytes total):
    ///   Byte  0-3:   unused (int, 4 bytes)
    ///   Byte  4-11:  Flags12 (short[], 8 bytes — offset+length to array data)
    ///   Byte 12-19:  Flags34 (short[], 8 bytes — offset+length to array data)
    ///   Byte 20-21:  Range (short)
    ///   Byte 22-23:  EffectArea (short)
    ///   Byte 24-25:  Vertical (short)
    ///   Byte 26-27:  Element (short)
    ///   Byte 28-29:  Formula (short)
    ///   Byte 30-31:  X (short)
    ///   Byte 32-33:  Y (short)
    ///   Byte 34-35:  InflictStatus (short)
    ///   Byte 36-37:  CT (short)
    ///   Byte 38-39:  MPCost (short)
    /// </summary>
    private const int CtOffsetInRow = 36;
    private const int CtFieldSize = 2;

    /// <summary>
    /// Each row info entry is 8 bytes: uint32 rowID + int32 rowDataOffset.
    /// </summary>
    private const int RowInfoSize = 8;

    private IModLoader _modLoader = null!;
    private ILogger _logger = null!;
    private IMod _owner = null!;
    private Config _configuration = null!;
    private IModConfig _modConfig = null!;

    /// <summary>
    /// Parsed ability data from the embedded <c>abilities_by_job.json</c> resource.
    /// Maps ability IDs to their CT values and categories.
    /// </summary>
    private Dictionary<int, AbilityInfo> _abilityData = new();

    /// <summary>
    /// Entry point called by the Reloaded II mod loader via <see cref="Startup"/>.
    /// Since fftivc.utility.modloader is a dependency, it is already loaded and its
    /// IFFTOModPackManager controller is registered by the time this constructor runs.
    /// We do all work here directly (not in OnModLoaderInitialized) because the
    /// modloader closes its pack file handles during its own OnModLoaderInitialized callback.
    /// </summary>
    /// <param name="context">Context containing all loader APIs and configuration.</param>
    public Mod(ModContext context)
    {
        _modLoader = context.ModLoader;
        _logger = context.Logger;
        _owner = context.Owner;
        _configuration = context.Configuration;
        _modConfig = context.ModConfig;

        _logger.WriteLine($"[{_modConfig.ModId}] Variable Cast Speed initializing...", _logger.ColorBlue);

        LoadAbilityData();

        // If multiplier is 1.0, there's nothing to do. These are default speeds.
        if (Math.Abs(_configuration.CastSpeedMultiplier - 1.0) < 0.001)
        {
            _logger.WriteLine($"[{_modConfig.ModId}] Cast speed multiplier is 1.0 (default). No changes will be applied.");

            return;
        }

        _logger.WriteLine($"[{_modConfig.ModId}] Cast speed multiplier: {_configuration.CastSpeedMultiplier}");

        // Apply the cast speed modifications immediately. The modloader is already loaded
        // as a dependency and its IFFTOModPackManager controller is available now.
        // We must NOT wait for OnModLoaderInitialized, because the modloader closes its
        // pack file handles in its own OnModLoaderInitialized callback, which would cause
        // an ObjectDisposedException when we try to read game files.
        try
        {
            ApplyCastSpeedMultiplier();
        }
        catch (Exception ex)
        {
            _logger.WriteLine($"[{_modConfig.ModId}] ERROR applying cast speed multiplier: {ex}", _logger.ColorRed);
        }
    }

    /// <summary>
    /// Parameterless constructor required for the mod loader's serialization infrastructure.
    /// </summary>
    public Mod() { }

    /// <summary>
    /// Loads the embedded <c>abilities_by_job.json</c> resource and builds a lookup
    /// of ability ID to CT value and category. Only abilities with a positive CT value
    /// and a category of "Magic" or "Bardsong" are retained for modification.
    /// </summary>
    private void LoadAbilityData()
    {
        var assembly = Assembly.GetExecutingAssembly();
        string resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("abilities_by_job.json"))
            ?? throw new FileNotFoundException("Embedded resource abilities_by_job.json not found.");

        using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var reader = new StreamReader(stream);
        string json = reader.ReadToEnd();

        using var doc = JsonDocument.Parse(json);

        foreach (var jobProp in doc.RootElement.EnumerateObject())
        {
            // Each job property value is one of the following;
            // - An object that reflects the job's skillset (White Magicks, Black Magicks, etc...)
            // - An array of abilities that are uncategorized
            if (jobProp.Value.ValueKind == JsonValueKind.Object)
            {
                foreach (var skillsetProp in jobProp.Value.EnumerateObject())
                {
                    if (skillsetProp.Value.ValueKind == JsonValueKind.Array)
                    {
                        ParseAbilitiesArray(skillsetProp.Value);
                    }
                }
            }
            else if (jobProp.Value.ValueKind == JsonValueKind.Array)
            {
                ParseAbilitiesArray(jobProp.Value);
            }
        }

        _logger.WriteLine($"[{_modConfig.ModId}] Loaded {_abilityData.Count} magical abilities with cast times from abilities_by_job.json");
    }

    /// <summary>
    /// Parses an array of ability entries from the JSON and adds qualifying ones to <see cref="_abilityData"/>.
    /// </summary>
    /// <param name="abilitiesArray">A JSON array of ability objects.</param>
    private void ParseAbilitiesArray(JsonElement abilitiesArray)
    {
        foreach (var ability in abilitiesArray.EnumerateArray())
        {
            if (!ability.TryGetProperty("Id", out var idProp) ||
                !ability.TryGetProperty("Ct_Value", out var ctProp) ||
                !ability.TryGetProperty("Category", out var catProp))
                continue;

            int id = idProp.GetInt32();

            // Skip if Ct_Value is null (unknown abilities).
            if (ctProp.ValueKind == JsonValueKind.Null)
                continue;

            int ctValue = ctProp.GetInt32();

            // Only include abilities that have a positive CT value (meaning they have a cast time).
            if (ctValue <= 0)
                continue;

            string category = catProp.GetString() ?? "";

            // Only modify magical abilities and bardsongs.
            if (category != "Magic" && category != "Bardsong")
                continue;

            // Dedupe the abilities based on ID. The same ability ID may appear under multiple jobs if it is shared.
            _abilityData[id] = new AbilityInfo
            {
                Id = id,
                CtValue = ctValue,
                Category = category,
                Name = ability.TryGetProperty("Name", out var nameProp) ? nameProp.GetString() ?? "" : ""
            };
        }
    }

    /// <summary>
    /// Reads the original <c>OverrideAbilityActionData.nxd</c> from the game's data packs,
    /// modifies all magical ability CT values in-place by dividing them by the configured
    /// multiplier, and registers the modified byte array with the mod loader.
    /// </summary>
    private void ApplyCastSpeedMultiplier()
    {
        // Get the FFT mod loader's pack manager controller.
        var modPackManagerController = _modLoader.GetController<IFFTOModPackManager>();
        if (modPackManagerController == null || !modPackManagerController.TryGetTarget(out var modPackManager))
        {
            _logger.WriteLine($"[{_modConfig.ModId}] Could not find IFFTOModPackManager. Is fftivc.utility.modloader enabled?", _logger.ColorRed);

            return;
        }

        if (!modPackManager.Initialized)
        {
            _logger.WriteLine($"[{_modConfig.ModId}] FFT mod loader is not initialized. Cannot apply changes.", _logger.ColorRed);

            return;
        }

        // Determine the current game mode (Enhanced or Classic).
        FFTOGameMode gameMode = modPackManager.GameMode;
        _logger.WriteLine($"[{_modConfig.ModId}] Game mode: {gameMode}");

        // Check if the OverrideAbilityActionData.nxd file exists in the game data.
        if (!modPackManager.FileExists(gameMode, NexGamePath))
        {
            _logger.WriteLine($"[{_modConfig.ModId}] Could not find {NexGamePath} in game data.", _logger.ColorRed);

            return;
        }

        // Read the original Nex table file from the game's data packs.
        byte[] data = modPackManager.GetFileData(gameMode, NexGamePath);
        _logger.WriteLine($"[{_modConfig.ModId}] Read original {NexGamePath} ({data.Length} bytes)");

        // Modify CT values in-place within the byte array.
        int modifiedCount = ModifyCastTimes(data);
        _logger.WriteLine($"[{_modConfig.ModId}] Modified CT values for {modifiedCount} abilities.");

        // Register the modified byte array with the mod loader using the byte[] overload.
        modPackManager.AddModdedFile(_modConfig.ModId, gameMode, NexGamePath, data);

        _logger.WriteLine($"[{_modConfig.ModId}] Cast speed modifications registered successfully.");
    }

    /// <summary>
    /// Parses the SingleKeyed .nxd binary in-place and modifies CT values for all
    /// magical abilities. The CT value is divided by the configured multiplier.
    /// A higher multiplier results in a lower CT. A lower CT results in a faster casting time.
    /// </summary>
    /// <param name="data">The raw bytes of the .nxd file, modified in-place.</param>
    /// <returns>The number of rows whose CT value was changed.</returns>
    private int ModifyCastTimes(byte[] data)
    {
        uint magic = BitConverter.ToUInt32(data, 0x00);
        if (magic != NxdfMagic)
            throw new InvalidDataException($"Invalid NXDF magic: 0x{magic:X8} (expected 0x{NxdfMagic:X8}).");

        byte type = data[0x08];
        if (type != 1)
            throw new InvalidDataException($"Unsupported NXDF table type: {type} (expected 1 = SingleKeyed).");

        int rowInfosOffset = BitConverter.ToInt32(data, HeaderSize);
        uint numRows = BitConverter.ToUInt32(data, HeaderSize + 4);

        _logger.WriteLine($"[{_modConfig.ModId}] Row info section offset: {rowInfosOffset}, row count: {numRows}");

        int modified = 0;

        for (int i = 0; i < numRows; i++)
        {
            int infoOffset = rowInfosOffset + i * RowInfoSize;
            if (infoOffset + RowInfoSize > data.Length)
                break;

            uint rowId = BitConverter.ToUInt32(data, infoOffset);
            int rowDataOffset = BitConverter.ToInt32(data, infoOffset + 4);

            // rowDataOffset is relative to the row info entry itself (infoOffset),
            // not the start of the row info section.
            int rowDataBase = infoOffset + rowDataOffset;
            int ctFieldOffset = rowDataBase + CtOffsetInRow;

            if (ctFieldOffset + CtFieldSize > data.Length)
                continue;

            short ct = BitConverter.ToInt16(data, ctFieldOffset);

            // Check if this ability ID is in our magic/bardsong list.
            if (!_abilityData.TryGetValue((int)rowId, out var info))
                continue;

            // Determine the base CT value.
            // If the override table already has a CT value (ct >= 0), use that as the base.
            // If CT is -1 (no override), use the Ct_Value from our JSON as the base.
            int originalCt;
            if (ct >= 0)
            {
                originalCt = ct;
            }
            else
            {
                originalCt = info.CtValue;
            }

            // Divide by the multiplier to adjust cast time.
            // A higher multiplier results in a lower CT. A lower CT results in a faster casting time.
            // Use ceiling division to ensure we don't round down to 0.
            int newCtInt = Math.Max(1, (int)Math.Ceiling(originalCt / _configuration.CastSpeedMultiplier));
            short newCt = (short)newCtInt;

            // If nothing has changed, don't modify anything.
            if (ct == newCt)
                continue;

            _logger.WriteLine($"[{_modConfig.ModId}] {info.Name} (ID {rowId}): CT {ct} -> {newCt}", System.Drawing.Color.Gray);

            BitConverter.GetBytes(newCt).CopyTo(data, ctFieldOffset);
            modified++;
        }

        return modified;
    }

    /// <summary>
    /// Called when the mod's configuration is updated at runtime.
    /// Note: Changes to the cast speed multiplier require a game restart to take effect,
    /// since Nex table packs are built once at startup.
    /// </summary>
    /// <param name="configuration">The new configuration instance.</param>
    public override void ConfigurationUpdated(Config configuration)
    {
        _configuration = configuration;
        _logger.WriteLine($"[{_modConfig.ModId}] Configuration updated. New multiplier: {configuration.CastSpeedMultiplier}");
        _logger.WriteLine($"[{_modConfig.ModId}] Note: Changes will take effect on next game launch.");
    }
}

/// <summary>
/// Parsed ability information from <c>abilities_by_job.json</c>.
/// </summary>
internal class AbilityInfo
{
    /// <summary>The ability ID as used in the game's data (with offset applied).</summary>
    public int Id { get; set; }

    /// <summary>The original CT (cast time) value from the game.</summary>
    public int CtValue { get; set; }

    /// <summary>The ability category (e.g. "Magic", "Bardsong").</summary>
    public string Category { get; set; } = "";

    /// <summary>The display name of the ability.</summary>
    public string Name { get; set; } = "";
}
