using Godot;
using MegaCrit.Sts2.Core.Modding;

namespace STS2CardStamp;

/// <summary>
/// Stamp icons live next to the mod DLL as loose PNG files (assets/stamps/a0.png .. a10.png + empty.png) and are read
/// through the official ModStorage.ReadModFolderBytes API, so they do not need to be inside the PCK.
/// </summary>
public static class StampTextures
{
    /// <summary>Highest tier that ships art for (a0..a10). Tiers above it fall back to this art.</summary>
    private const int MaxArtTier = 10;

    private static readonly Texture2D?[] Cache = new Texture2D?[StampRules.MaxAscension + 1];
    private static readonly bool[] Tried = new bool[StampRules.MaxAscension + 1];
    private static Texture2D? _empty;
    private static bool _emptyTried;

    /// <summary>Dark iron "empty slot" stamp shown on cards that have no stamp yet.</summary>
    public static Texture2D? GetEmpty()
    {
        if (_emptyTried) return _empty;
        _emptyTried = true;
        _empty = LoadPng("assets/stamps/empty.png");
        return _empty;
    }

    public static Texture2D? Get(int tier)
    {
        if (tier < StampRules.MinAscension || tier > StampRules.MaxAscension) return null;
        int artTier = Math.Min(tier, MaxArtTier);
        if (Tried[artTier]) return Cache[artTier];
        Tried[artTier] = true;
        Cache[artTier] = LoadPng($"assets/stamps/a{artTier}.png");
        return Cache[artTier];
    }

    private static Texture2D? LoadPng(string name)
    {
        try
        {
            byte[]? bytes = ModStorage.For(ModEntry.ModId).ReadModFolderBytes(name);
            if (bytes == null || bytes.Length == 0)
            {
                ModEntry.Logger.Warn($"{ModEntry.ModId}: stamp texture '{name}' not found in mod folder");
                return null;
            }

            Image image = new();
            Error error = image.LoadPngFromBuffer(bytes);
            if (error != Error.Ok)
            {
                ModEntry.Logger.Warn($"{ModEntry.ModId}: failed to decode '{name}': {error}");
                return null;
            }

            return ImageTexture.CreateFromImage(image);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: failed to load stamp texture '{name}': {e.Message}");
            return null;
        }
    }
}
