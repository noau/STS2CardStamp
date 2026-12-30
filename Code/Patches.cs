using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Runs;

namespace STS2CardStamp;

/// <summary>NCard.Reload is called from _Ready and from the Model setter, so it covers pooling, inspect, shop, etc.</summary>
[HarmonyPatch(typeof(NCard), "Reload")]
internal static class NCardReloadPatch
{
    private static void Postfix(NCard __instance)
    {
        try
        {
            StampOverlay.Refresh(__instance);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: stamp overlay refresh failed: {e.Message}");
        }
    }
}

/// <summary>RunManager.OnEnded writes the .run history entry; re-scan afterwards to pick up the new result.</summary>
[HarmonyPatch(typeof(RunManager), nameof(RunManager.OnEnded))]
internal static class RunManagerOnEndedPatch
{
    private static void Postfix(bool isVictory)
    {
        try
        {
            HistoryScanner.NotifyRunEnded();
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: run-end scan failed: {e.Message}");
        }
    }
}
