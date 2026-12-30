using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace STS2CardStamp;

/// <summary>
/// Rules from docs/requirements.md (v1: standard single-player only).
/// </summary>
public static class StampRules
{
    public const int MinAscension = 0;

    /// <summary>
    /// Highest ascension tier tracked, read from the game (AscensionManager.maxAscensionAllowed, currently 10) so a
    /// future bump only needs matching art (a11.png, ...). Falls back to 10 if the game API is unavailable.
    /// </summary>
    public static readonly int MaxAscension = ResolveMaxAscension();

    private static int ResolveMaxAscension()
    {
        try
        {
            return Math.Max(1, AscensionManager.maxAscensionAllowed);
        }
        catch
        {
            return 10;
        }
    }

    /// <summary>
    /// R2: formal pool cards only. Excludes Token / Status / Curse / Quest / None rarities.
    /// MadScience (Event rarity, hidden from Card Library) is intentionally eligible.
    /// </summary>
    public static bool IsEligibleCard(CardModel card)
    {
        bool validType = card.Type is CardType.Attack or CardType.Skill or CardType.Power;
        bool validRarity = card.Rarity is CardRarity.Basic
            or CardRarity.Common
            or CardRarity.Uncommon
            or CardRarity.Rare
            or CardRarity.Ancient
            or CardRarity.Event;
        return validType && validRarity;
    }

    /// <summary>
    /// Qualification: Standard mode, not a custom/seeded game, win, not abandoned.
    /// v1 only handles solo runs (co-op is deferred to v2).
    /// </summary>
    public static bool IsEligibleRun(RunHistory run)
    {
        if (!run.Win || run.WasAbandoned) return false;
        if (run.GameMode != GameMode.Standard) return false;
        if (run.IsCustomGame) return false;
        if (run.Players == null || run.Players.Count != 1) return false;
        if (run.Ascension < MinAscension || run.Ascension > MaxAscension) return false;
        return true;
    }

    /// <summary>Highest set bit (ascension) in the mask, or -1 when empty.</summary>
    public static int HighestAscension(int mask)
    {
        for (int i = MaxAscension; i >= MinAscension; i--)
        {
            if ((mask & (1 << i)) != 0) return i;
        }
        return -1;
    }

    /// <summary>Winning at ascension N also counts as achieving every lower ascension.</summary>
    public static int BitsUpTo(int ascension)
    {
        if (ascension < MinAscension) ascension = MinAscension;
        if (ascension > MaxAscension) ascension = MaxAscension;
        int bits = 0;
        for (int i = 0; i <= ascension; i++) bits |= 1 << i;
        return bits;
    }
}
