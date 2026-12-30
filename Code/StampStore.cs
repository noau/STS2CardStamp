using System.Text.Json;
using System.Text.Json.Serialization;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Saves;

namespace STS2CardStamp;

public sealed class StampFile
{
    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; } = 1;

    [JsonPropertyName("profiles")]
    public Dictionary<string, StampProfile> Profiles { get; set; } = new();
}

public sealed class StampProfile
{
    /// <summary>Card key (ModelId.Entry, e.g. "STRIKE_IRONCLAD") -> ascension bitmask.</summary>
    [JsonPropertyName("cards")]
    public Dictionary<string, int> Cards { get; set; } = new();
}

/// <summary>
/// Persistent stamp data, stored via the official ModStorage API (one file per account, keyed by profile id).
/// </summary>
public static class StampStore
{
    private const string FileName = "stamps.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    private static StampFile? _file;
    private static bool _dirty;

    public static bool HasUnsavedChanges => _dirty;

    public static int? CurrentProfileId =>
        SaveManager.Instance.IsProfileInitialized ? SaveManager.Instance.CurrentProfileId : null;

    public static StampProfile? CurrentProfile
    {
        get
        {
            int? id = CurrentProfileId;
            return id.HasValue ? GetProfile(id.Value) : null;
        }
    }

    public static StampProfile GetProfile(int profileId)
    {
        EnsureLoaded();
        string key = profileId.ToString();
        if (!_file!.Profiles.TryGetValue(key, out StampProfile? profile))
        {
            profile = new StampProfile();
            _file.Profiles[key] = profile;
        }
        return profile;
    }

    private static void EnsureLoaded()
    {
        if (_file != null) return;
        StampFile file = new();
        try
        {
            ModStorage storage = ModStorage.For(ModEntry.ModId);
            if (storage.Exists(FileName))
            {
                string? text = storage.ReadText(FileName);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    file = JsonSerializer.Deserialize<StampFile>(text, JsonOptions) ?? new StampFile();
                }
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: failed to load {FileName}: {e.Message}");
            file = new StampFile();
        }
        file.Profiles ??= new();
        _file = file;
    }

    public static int GetMask(string cardKey)
    {
        StampProfile? profile = CurrentProfile;
        if (profile == null) return 0;
        return profile.Cards.TryGetValue(cardKey, out int mask) ? mask : 0;
    }

    /// <summary>Records a win at the given ascension (also covers all lower ascensions). Returns true if anything changed.</summary>
    public static bool AddWin(string cardKey, int ascension)
    {
        StampProfile? profile = CurrentProfile;
        if (profile == null) return false;
        profile.Cards.TryGetValue(cardKey, out int current);
        int next = current | StampRules.BitsUpTo(ascension);
        if (next == current) return false;
        profile.Cards[cardKey] = next;
        _dirty = true;
        return true;
    }

    public static void Flush()
    {
        if (!_dirty || _file == null) return;
        try
        {
            string json = JsonSerializer.Serialize(_file, JsonOptions);
            if (ModStorage.For(ModEntry.ModId).WriteText(FileName, json))
            {
                _dirty = false;
            }
            else
            {
                ModEntry.Logger.Warn($"{ModEntry.ModId}: write of {FileName} was refused");
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: failed to save {FileName}: {e.Message}");
        }
    }

    /// <summary>Stamped card count and per-tier counts (index = highest achieved ascension) for a profile.</summary>
    public static (int Count, int[] PerTier) CountStamped(StampProfile? profile)
    {
        int[] perTier = new int[StampRules.MaxAscension + 1];
        int count = 0;
        if (profile != null)
        {
            foreach (int mask in profile.Cards.Values)
            {
                int top = StampRules.HighestAscension(mask);
                if (top >= StampRules.MinAscension && top <= StampRules.MaxAscension)
                {
                    count++;
                    perTier[top]++;
                }
            }
        }
        return (count, perTier);
    }

    /// <summary>For debug / settings UI.</summary>
    public static bool ClearCurrentProfile()
    {
        StampProfile? profile = CurrentProfile;
        if (profile == null) return false;
        profile.Cards.Clear();
        _dirty = true;
        Flush();
        return true;
    }
}
