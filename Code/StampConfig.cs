using System.Reflection;
using BaseLib.Config;
using BaseLib.Config.UI;
using Godot;
using MegaCrit.Sts2.addons.mega_text;

namespace STS2CardStamp;

/// <summary>
/// In-game settings page, shown through BaseLib's Mod Configuration menu (main menu).
/// Config file: %APPDATA%\SlayTheSpire2\mod_configs\STS2CardStamp.cfg
/// UI text comes from our PCK localization table settings_ui.json.
/// </summary>
public class StampConfig : SimpleModConfig
{
    public static bool ShowStamps { get; set; } = true;

    private MegaRichTextLabel? _statusLabel;

    public StampConfig()
    {
        ConfigChanged += (_, _) => StampOverlay.RefreshAll();
        OnConfigReloaded += () => StampOverlay.RefreshAll();
    }

    public override void SetupConfigUI(Control optionContainer)
    {
        // 1) Show stamps on cards
        PropertyInfo showProperty = typeof(StampConfig).GetProperty(nameof(ShowStamps))!;
        NConfigTickbox tickbox = CreateRawTickboxControl(showProperty);
        MegaRichTextLabel showLabel = CreateRawLabelControl(
            Loc.Get(Loc.SettingsTable, "STS2CARDSTAMP-SHOW_STAMPS.title", "Show stamps on cards"), 28);
        AddRow(optionContainer, new NConfigOptionRow(ModPrefix, nameof(ShowStamps), showLabel, tickbox));

        optionContainer.AddChild(CreateDividerControl());

        // 2) Rescan run history
        MegaRichTextLabel rescanLabel = CreateRawLabelControl(
            Loc.Get(Loc.SettingsTable, "STS2CARDSTAMP-RESCAN_HISTORY.title", "Scan run history again (safe to repeat)"), 28);
        NConfigButton rescanButton = CreateRawButtonControl(
            Loc.Get(Loc.SettingsTable, "STS2CARDSTAMP-RESCAN.title", "Rescan"), OnRescanPressed);
        AddRow(optionContainer, new NConfigOptionRow(ModPrefix, "RescanHistory", rescanLabel, rescanButton));

        // 3) Reset current profile's stamps
        MegaRichTextLabel resetLabel = CreateRawLabelControl(
            Loc.Get(Loc.SettingsTable, "STS2CARDSTAMP-RESET_PROFILE.title", "Clear this profile's stamps (Rescan restores them)"), 28);
        NConfigButton resetButton = CreateRawButtonControl(
            Loc.Get(Loc.SettingsTable, "STS2CARDSTAMP-RESET.title", "Reset"), OnResetPressed);
        AddRow(optionContainer, new NConfigOptionRow(ModPrefix, "ResetProfile", resetLabel, resetButton));

        // 4) Status / summary. MegaRichTextLabel defaults to a zero-height scroll area; FitContent makes it visible in a VBox.
        optionContainer.AddChild(CreateDividerControl());
        _statusLabel = CreateRawLabelControl("", 24);
        _statusLabel.FitContent = true;
        _statusLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _statusLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _statusLabel.CustomMinimumSize = new Vector2(0f, 40f);
        optionContainer.AddChild(_statusLabel);
        RefreshStatus(null);

        AddRestoreDefaultsButton(optionContainer);
        SetupFocusNeighbors(optionContainer);
    }

    private static void AddRow(Control container, NConfigOptionRow row)
    {
        row.UniqueNameInOwner = true;
        container.AddChild(row);
        row.Owner = container;
    }

    private void OnRescanPressed()
    {
        ScanResult result = HistoryScanner.ScanCurrentProfile();
        string message = Loc.Format(
            Loc.SettingsTable,
            "STS2CARDSTAMP-SCAN_RESULT.title",
            "Rescanned {Runs} runs: {Eligible} eligible wins, {New} new stamps.",
            ("Runs", result.RunsSeen),
            ("Eligible", result.EligibleRuns),
            ("New", result.NewStamps));
        RefreshStatus(message);
        StampOverlay.RefreshAll();
    }

    private void OnResetPressed()
    {
        bool cleared = StampStore.ClearCurrentProfile();
        string message = cleared
            ? Loc.Get(Loc.SettingsTable, "STS2CARDSTAMP-RESET_RESULT.title",
                "Stamps of this profile were cleared. Press Rescan to restore them from run history.")
            : Loc.Get(Loc.SettingsTable, "STS2CARDSTAMP-NO_PROFILE.title", "No active profile.");
        RefreshStatus(message);
        StampOverlay.RefreshAll();
    }

    private void RefreshStatus(string? message)
    {
        if (_statusLabel == null || !GodotObject.IsInstanceValid(_statusLabel)) return;
        string summary = GetSummaryText();
        _statusLabel.Text = string.IsNullOrEmpty(message) ? summary : message + "\n" + summary;
    }

    private static string GetSummaryText()
    {
        (int count, int[] perTier) = StampStore.CountStamped(StampStore.CurrentProfile);
        List<string> parts = new();
        for (int tier = StampRules.MaxAscension; tier >= StampRules.MinAscension; tier--)
        {
            if (perTier[tier] > 0) parts.Add($"A{tier}: {perTier[tier]}");
        }
        string detail = parts.Count == 0 ? "-" : string.Join("  ", parts);
        return Loc.Format(
            Loc.SettingsTable,
            "STS2CARDSTAMP-SUMMARY.title",
            "This profile: {Count} stamped cards ({Detail})",
            ("Count", count),
            ("Detail", detail));
    }
}
