using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace STS2CardStamp;

public struct ScanResult
{
    public int RunsSeen;
    public int EligibleRuns;
    public int NewStamps;
    public int NewCards;
}

/// <summary>
/// Backfill + real-time stamping share one path: read run history through the official ModHelper API
/// and apply RunHistory -> stamps. Idempotent (masks are OR-ed).
/// </summary>
public static class HistoryScanner
{
    private static int _scannedProfileId = -1;
    private static bool _scanning;

    /// <summary>
    /// Scans the current profile once (again if the profile changed). Safe to call before the profile is loaded:
    /// it simply does nothing and retries next time.
    /// </summary>
    public static void EnsureCurrentProfileScanned()
    {
        if (!SaveManager.Instance.IsProfileInitialized) return;
        int profileId = SaveManager.Instance.CurrentProfileId;
        if (_scannedProfileId == profileId) return;
        ScanCurrentProfile(profileId);
    }

    /// <summary>Called after a run ends so the newly written history entry is picked up.</summary>
    public static void NotifyRunEnded()
    {
        _scannedProfileId = -1;
        EnsureCurrentProfileScanned();
    }

    public static ScanResult ScanCurrentProfile()
    {
        if (!SaveManager.Instance.IsProfileInitialized) return default;
        return ScanCurrentProfile(SaveManager.Instance.CurrentProfileId);
    }

    private static ScanResult ScanCurrentProfile(int profileId)
    {
        ScanResult result = default;
        if (_scanning) return result;
        _scanning = true;
        try
        {
            IReadOnlyList<string> names = ModHelper.GetRunHistoryNames();
            result.RunsSeen = names.Count;
            foreach (string name in names)
            {
                RunHistory? history;
                try
                {
                    history = ModHelper.LoadRunHistory(name);
                }
                catch (Exception e)
                {
                    ModEntry.Logger.Warn($"{ModEntry.ModId}: failed to read run history '{name}': {e.Message}");
                    continue;
                }

                if (history == null || !StampRules.IsEligibleRun(history)) continue;
                result.EligibleRuns++;

                RunHistoryPlayer? player = history.Players[0];
                if (player?.Deck == null) continue;

                HashSet<string> seenOnThisRun = new(StringComparer.Ordinal);
                foreach (SerializableCard? serializableCard in player.Deck)
                {
                    if (serializableCard?.Id is not ModelId id) continue;

                    CardModel? card = ModelDb.GetByIdOrNull<CardModel>(id);
                    if (card == null || !StampRules.IsEligibleCard(card)) continue;

                    string cardKey = card.Id.Entry;
                    if (!seenOnThisRun.Add(cardKey)) continue;

                    if (StampStore.AddWin(cardKey, history.Ascension))
                    {
                        result.NewStamps++;
                        result.NewCards++;
                    }
                }
            }

            StampStore.Flush();
            _scannedProfileId = profileId;
            ModEntry.Logger.Info(
                $"{ModEntry.ModId}: scanned profile {profileId}: {result.RunsSeen} runs, {result.EligibleRuns} eligible, " +
                $"{result.NewStamps} new stamps");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: history scan failed: {e}");
        }
        finally
        {
            _scanning = false;
        }
        return result;
    }
}
