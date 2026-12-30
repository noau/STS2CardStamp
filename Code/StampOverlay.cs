using Godot;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace STS2CardStamp;

/// <summary>
/// Stamp icon shown on NCard nodes (top-right corner of the card).
/// Attached directly to the NCard root and refreshed whenever NCard.Reload runs.
/// </summary>
public static class StampOverlay
{
    private const string BadgeName = "CardStampBadge";
    private const float BadgeSize = 48f;
    private const float Margin = 12f;

    public static void Refresh(NCard card)
    {
        if (card == null || !GodotObject.IsInstanceValid(card)) return;
        if (!card.IsNodeReady()) return;

        TextureRect? badge = card.GetNodeOrNull<TextureRect>(BadgeName);
        var model = card.Model;
        if (model == null)
        {
            if (badge != null) badge.Visible = false;
            return;
        }

        // Backfill lazily once the profile is loaded (no-op afterwards, and before profile load).
        HistoryScanner.EnsureCurrentProfileScanned();

        int mask = StampStore.GetMask(model.Id.Entry);
        int top = StampConfig.ShowStamps ? StampRules.HighestAscension(mask) : -1;
        if (top < 0)
        {
            if (badge != null) badge.Visible = false;
            return;
        }

        Texture2D? texture = StampTextures.Get(top);
        if (texture == null)
        {
            if (badge != null) badge.Visible = false;
            return;
        }

        badge ??= CreateBadge(card);
        if (badge.Texture != texture) badge.Texture = texture;
        badge.Visible = true;
    }

    private static TextureRect CreateBadge(NCard card)
    {
        // NCard's root has size (0,0) and its children are laid out around the card centre
        // (card.tscn: Frame sits at (-150,-211) with size 300x422). Anchors do nothing here, so place explicitly:
        // top-right corner inside the frame, using NCard.defaultSize as the card rect.
        Vector2 cardSize = NCard.defaultSize;
        TextureRect badge = new()
        {
            Name = BadgeName,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Size = new Vector2(BadgeSize, BadgeSize),
            Position = new Vector2(
                cardSize.X * 0.5f - Margin - BadgeSize,
                -cardSize.Y * 0.5f + Margin),
        };
        card.AddChild(badge);
        return badge;
    }

    /// <summary>Re-evaluates every card currently in the scene tree (used when settings change).</summary>
    public static void RefreshAll()
    {
        try
        {
            if (Engine.GetMainLoop() is not SceneTree tree || tree.Root == null) return;
            RefreshSubtree(tree.Root);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: RefreshAll failed: {e.Message}");
        }
    }

    private static void RefreshSubtree(Node node)
    {
        if (node is NCard card) Refresh(card);
        foreach (Node child in node.GetChildren())
        {
            RefreshSubtree(child);
        }
    }
}
