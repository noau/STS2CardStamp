using MegaCrit.Sts2.Core.Localization;

namespace STS2CardStamp;

/// <summary>
/// Thin wrapper over MegaCrit's LocString tables merged from our PCK
/// (res://STS2CardStamp/localization/{eng,zhs}/*.json), with safe fallbacks.
/// </summary>
public static class Loc
{
    public const string SettingsTable = "settings_ui";
    public const string MenuTable = "main_menu_ui";

    public static string Get(string table, string key, string fallback = "")
    {
        try
        {
            LocString? loc = LocString.GetIfExists(table, key);
            if (loc != null)
            {
                string text = loc.GetFormattedText();
                if (!string.IsNullOrEmpty(text)) return text;
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: loc lookup failed for {table}/{key}: {e.Message}");
        }
        return string.IsNullOrEmpty(fallback) ? key : fallback;
    }

    public static string Format(string table, string key, string fallback, params (string Name, object? Value)[] args)
    {
        try
        {
            LocString? loc = LocString.GetIfExists(table, key);
            if (loc != null)
            {
                foreach ((string name, object? value) in args)
                {
                    if (value != null) loc.AddObj(name, value);
                }
                return loc.GetFormattedText();
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: loc format failed for {table}/{key}: {e.Message}");
        }

        string text = fallback;
        foreach ((string name, object? value) in args)
        {
            text = text.Replace("{" + name + "}", value?.ToString() ?? string.Empty);
        }
        return text;
    }
}
