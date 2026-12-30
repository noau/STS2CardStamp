using BaseLib.Config.UI;
using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.RunHistoryScreen;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace STS2CardStamp;

/// <summary>
/// Compendium page "Card Stamps" (百科大全 → 卡牌贴标), styled after the game's Statistics page:
/// no background of its own (main menu backdrop shows through), game NSettingsTab tabs, gold section header,
/// translucent slate panel (#1E2B30 @ 50%) and the native NScrollableContainer scrollbar with fade masks.
/// Card titles reuse the run-history NDeckHistoryEntry (tiny card icon + name, hover zoom, click to inspect).
/// </summary>
public partial class CardStampSubmenu : NSubmenu
{
    private sealed class PoolTab
    {
        public required CardPoolModel Pool { get; init; }
        public required string DisplayName { get; init; }
        public required List<CardModel> Cards { get; init; }
        public NSettingsTab Tab { get; set; } = null!;

        public VBoxContainer? ListBox { get; set; }
        public Label? EmptyHint { get; set; }
        public List<(Control Row, bool HasStamp)> Rows { get; } = new();
        public int Stamped { get; set; }
        public int[] PerTier { get; } = new int[StampRules.MaxAscension + 1];
    }

    private const float IconSize = 42f;
    private const float NameColumnWidth = 380f;
    // NNativeScrollableContainer sizes/insets: the scrollbar lives in a 60px gutter on the right of the viewport
    // (48px bar + 12px built-in gap). Extra whitespace outside the translucent panel: top/bottom insets + extra gap
    // between the panel's right edge and the scrollbar.
    private const float ScrollbarGutter = 60f;
    private const float ScrollbarExtraGap = 16f;
    private const float PanelRightInset = ScrollbarGutter + ScrollbarExtraGap;
    private const float ScrollTopInset = 44f;
    private const float ScrollBottomInset = 52f;
    private const float TabWidth = 200f;
    private const float TabHeight = 70f;
    private const float FilterWidth = 340f;
    private const string RegularFontPath = "res://themes/kreon_regular_shared.tres";
    private const string BoldFontPath = "res://themes/kreon_bold_shared.tres";
    private const string SettingsTabScenePath = "res://scenes/screens/settings_tab.tscn";
    private const string FilterTickboxScenePath = "res://scenes/screens/card_library/card_library_tickbox.tscn";

    // Palette taken from the game's own screens (stats_screen.tscn / character_stats.tscn / card_library.tscn).
    private static readonly Color Cream = new(1f, 0.964706f, 0.886275f);
    private static readonly Color SkyBlue = new(0.529412f, 0.807843f, 0.921569f);
    private static readonly Color PanelColor = new(0.1159f, 0.16777f, 0.19f, 0.501961f);

    private static Font? _regularFont;
    private static Font? _boldFont;

    private readonly List<PoolTab> _tabs = new();
    private PoolTab? _currentTab;
    private VBoxContainer? _shownList;
    private bool _uiBuilt;
    private NBackButton? _back;
    private NNativeScrollableContainer? _scroll;
    private Control? _contentHost;
    private MegaRichTextLabel? _summaryLabel;
    private NLibraryStatTickbox? _onlyStamped;

    protected override Control? InitialFocusedControl => _tabs.Count > 0 ? _tabs[0].Tab : _back;

    public CardStampSubmenu()
    {
        Name = "CardStampSubmenu";
        SetAnchorsPreset(Control.LayoutPreset.FullRect, false);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.Both;
        MouseFilter = MouseFilterEnum.Stop;
    }

    public override void _Ready()
    {
        if (_uiBuilt) return;
        _uiBuilt = true;
        try
        {
            BuildUi();
        }
        catch (Exception e)
        {
            ModEntry.Logger.Error($"{ModEntry.ModId}: failed to build Card Stamp page: {e}");
        }
        try
        {
            ConnectSignals(); // grabs the BackButton child added last in BuildUi and wires _stack.Pop()
        }
        catch (Exception e)
        {
            ModEntry.Logger.Error($"{ModEntry.ModId}: failed to connect submenu signals: {e}");
        }
    }

    public override void OnSubmenuOpened()
    {
        try
        {
            HistoryScanner.EnsureCurrentProfileScanned();
            StampStore.Flush();

            // Pick up language changes and drop cached lists so the latest stamps are shown.
            _regularFont = null;
            _boldFont = null;
            ApplyFonts();
            ClearCachedLists();

            PoolTab? tab = _currentTab ?? (_tabs.Count > 0 ? _tabs[0] : null);
            if (tab != null) ShowTab(tab);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: Card Stamp page refresh failed: {e}");
        }
    }

    // ---------------------------------------------------------------- fonts

    private static Font RegularFont =>
        _regularFont ??= (GetLocaleFont(FontType.Regular) ?? PreloadManager.Cache.GetAsset<Font>(RegularFontPath));

    private static Font BoldFont =>
        _boldFont ??= (GetLocaleFont(FontType.Bold) ?? PreloadManager.Cache.GetAsset<Font>(BoldFontPath));

    /// <summary>Locale substitute font (e.g. CJK fonts for zhs) for plain Godot controls; null when not needed.</summary>
    private static Font? GetLocaleFont(FontType type)
    {
        try
        {
            LocManager? loc = LocManager.Instance;
            if (loc == null || !FontManager.NeedsFontSubstitution(loc.Language)) return null;
            return FontManager.GetSubstituteFont(loc.Language, type);
        }
        catch
        {
            return null;
        }
    }

    private void ApplyFonts()
    {
        if (_summaryLabel != null && GodotObject.IsInstanceValid(_summaryLabel))
        {
            _summaryLabel.AddThemeFontOverride("normal_font", RegularFont);
            _summaryLabel.AddThemeFontOverride("bold_font", BoldFont);
        }
    }

    // ---------------------------------------------------------------- UI construction

    private void BuildUi()
    {
        // No opaque background here: like the Statistics / Card Library pages, the main menu backdrop stays visible.
        MarginContainer pageMargin = new() { Name = "Page", MouseFilter = MouseFilterEnum.Ignore };
        pageMargin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        pageMargin.AddThemeConstantOverride("margin_left", 60);
        pageMargin.AddThemeConstantOverride("margin_right", 60);
        pageMargin.AddThemeConstantOverride("margin_top", 24);
        pageMargin.AddThemeConstantOverride("margin_bottom", 24);
        AddChild(pageMargin);

        VBoxContainer page = new()
        {
            Name = "PageBox",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        page.AddThemeConstantOverride("separation", 4);
        pageMargin.AddChild(page);

        // Top tabs: the game's own NSettingsTab buttons, like on the Statistics screen.
        HBoxContainer tabs = new()
        {
            Name = "Tabs",
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        tabs.AddThemeConstantOverride("separation", 10);
        page.AddChild(tabs);
        BuildTabs(tabs);

        // Horizontally centered column (same 1120px width as the Statistics content) that fills the remaining height.
        // (A CenterContainer would shrink the column to its minimum height; an HBoxContainer stretches it vertically.)
        HBoxContainer center = new()
        {
            Name = "Center",
            Alignment = BoxContainer.AlignmentMode.Center,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        page.AddChild(center);

        VBoxContainer column = new()
        {
            Name = "Column",
            CustomMinimumSize = new Vector2(1120f, 0f),
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        column.AddThemeConstantOverride("separation", 8);
        center.AddChild(column);

        // The scroll viewport (NNativeScrollableContainer) owns both the list clipper and the scrollbar (right 48px +
        // its 60px gutter), so the translucent panel cannot sit between them. Instead the panel is drawn behind
        // ONLY the content area: it spans the full height of the viewport inset by the scroll's top/bottom fade
        // padding and stops 60px before the right edge, leaving the scrollbar outside the panel.
        Control scrollArea = new()
        {
            Name = "ScrollArea",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        column.AddChild(scrollArea);

        // Translucent slate panel, same color/alpha as the stats panels (background only, rows have their own insets).
        PanelContainer panelBg = new()
        {
            Name = "ListPanel",
            MouseFilter = MouseFilterEnum.Ignore,
        };
        panelBg.AnchorLeft = 0f;
        panelBg.AnchorTop = 0f;
        panelBg.AnchorRight = 1f;
        panelBg.AnchorBottom = 1f;
        panelBg.OffsetLeft = 0f;
        panelBg.OffsetTop = ScrollTopInset;
        panelBg.OffsetRight = -PanelRightInset;
        panelBg.OffsetBottom = -ScrollBottomInset;
        panelBg.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = PanelColor });
        scrollArea.AddChild(panelBg);

        // Game-style scrollable list (custom scrollbar + fade masks from BaseLib's NScrollableContainer subclass).
        // Top/bottom padding equals the panel insets, so the fade zones live OUTSIDE the panel and rows start/end
        // right at the panel's inner edges.
        _scroll = new NNativeScrollableContainer(ScrollTopInset, ScrollBottomInset)
        {
            Name = "Scroll",
        };
        scrollArea.AddChild(_scroll);
        _scroll.DisableScrollingIfContentFits();

        _contentHost = new Control { Name = "ContentHost", MouseFilter = MouseFilterEnum.Ignore };
        _scroll.AttachContent(_contentHost);
        // Connected after NNativeScrollableContainer's own Resized handler, so our fade-mask adjustment wins.
        _scroll.Resized += OnScrollResized;

        // Footer row OUTSIDE the list panel, at the bottom of the page:
        // game-style tickbox (same one as the Card Library sidebar) on the left, progress numbers on the right.
        HBoxContainer footerRow = new() { Name = "FooterRow", MouseFilter = MouseFilterEnum.Ignore };
        footerRow.AddThemeConstantOverride("separation", 24);
        footerRow.CustomMinimumSize = new Vector2(0f, 48f);
        column.AddChild(footerRow);

        NLibraryStatTickbox tickbox = PreloadManager.Cache.GetScene(FilterTickboxScenePath)
            .Instantiate<NLibraryStatTickbox>(PackedScene.GenEditState.Disabled);
        tickbox.Name = "OnlyStamped";
        tickbox.CustomMinimumSize = new Vector2(FilterWidth, 42f);
        tickbox.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        footerRow.AddChild(tickbox);
        tickbox.SetLabel(Loc.Get(Loc.MenuTable, "STS2CARDSTAMP-ONLY_STAMPED.title", "Only show stamped cards"));
        tickbox.IsTicked = false; // default is ticked; show all cards first
        tickbox.Toggled += _ => ApplyFilterAndSummary(resetScroll: true);
        _onlyStamped = tickbox;

        _summaryLabel = MakeRichText("", 28, Cream);
        _summaryLabel.Name = "Summary";
        _summaryLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _summaryLabel.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        footerRow.AddChild(_summaryLabel);

        // Back button LAST so it is on top of everything and receives clicks. ConnectSignals() looks up "BackButton".
        _back = PreloadManager.Cache.GetScene(SceneHelper.GetScenePath("ui/back_button"))
            .Instantiate<NBackButton>(PackedScene.GenEditState.Disabled);
        _back.Name = "BackButton";
        AddChild(_back);
    }

    private void BuildTabs(HBoxContainer tabs)
    {
        List<CardPoolModel> pools = new();
        pools.AddRange(ModelDb.AllCharacterCardPools);
        pools.Add(ModelDb.CardPool<ColorlessCardPool>());

        PackedScene tabScene = PreloadManager.Cache.GetScene(SettingsTabScenePath);
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        foreach (CardPoolModel pool in pools)
        {
            if (!seen.Add(pool.Title)) continue;

            List<CardModel> cards = pool.AllCards
                .Where(StampRules.IsEligibleCard)
                .GroupBy(c => c.Id.Entry, StringComparer.Ordinal)
                .Select(g => g.First())
                .OrderBy(c => c.Title, StringComparer.CurrentCulture)
                .ToList();

            string displayName = GetPoolDisplayName(pool);
            PoolTab tab = new() { Pool = pool, DisplayName = displayName, Cards = cards };

            NSettingsTab button = tabScene.Instantiate<NSettingsTab>(PackedScene.GenEditState.Disabled);
            button.Name = "Tab_" + pool.Title;
            button.CustomMinimumSize = new Vector2(TabWidth, TabHeight);
            button.PivotOffset = new Vector2(TabWidth * 0.5f, TabHeight * 0.5f);
            tabs.AddChild(button);
            button.SetLabel(displayName);

            if (_tabs.Count == 0)
            {
                _currentTab = tab;
                button.Select();
            }
            tab.Tab = button;
            button.Connect(NClickableControl.SignalName.Released, Callable.From<NClickableControl>(_ => ShowTab(tab)));
            _tabs.Add(tab);
        }
    }

    private static string GetPoolDisplayName(CardPoolModel pool)
    {
        if (pool.IsColorless)
        {
            return Loc.Get(Loc.MenuTable, "STS2CARDSTAMP-COLORLESS.title", "Colorless");
        }
        string key = pool.Title.ToUpperInvariant() + ".title";
        string fallback = pool.Title.Length > 0
            ? char.ToUpperInvariant(pool.Title[0]) + pool.Title[1..]
            : pool.Title;
        return Loc.Get("characters", key, fallback);
    }

    // ---------------------------------------------------------------- tab switching & list layout

    private void ClearCachedLists()
    {
        if (_contentHost != null && GodotObject.IsInstanceValid(_contentHost) && _shownList != null && _shownList.GetParent() == _contentHost)
        {
            _contentHost.RemoveChild(_shownList);
        }
        _shownList = null;

        foreach (PoolTab tab in _tabs)
        {
            VBoxContainer? list = tab.ListBox;
            if (list != null && GodotObject.IsInstanceValid(list))
            {
                if (list.GetParent() is Node parent) parent.RemoveChild(list);
                list.QueueFree();
            }
            tab.ListBox = null;
            tab.EmptyHint = null;
            tab.Rows.Clear();
        }
    }

    private void ShowTab(PoolTab tab)
    {
        if (!_uiBuilt) return;
        if (_currentTab != tab)
        {
            _currentTab?.Tab?.Deselect();
            tab.Tab.Select();
            _currentTab = tab;
        }

        if (tab.ListBox == null || !GodotObject.IsInstanceValid(tab.ListBox))
        {
            tab.ListBox = BuildTabList(tab);
        }
        AttachShownList(tab.ListBox);
        ApplyFilterAndSummary(resetScroll: true);
    }

    private void AttachShownList(VBoxContainer list)
    {
        if (_contentHost == null || !GodotObject.IsInstanceValid(_contentHost)) return;
        if (!ReferenceEquals(_shownList, list))
        {
            if (_shownList != null && GodotObject.IsInstanceValid(_shownList) && _shownList.GetParent() == _contentHost)
            {
                _contentHost.RemoveChild(_shownList);
            }
            _contentHost.AddChild(list);
            _shownList = list;
        }
        LayoutShownList();
    }

    private void OnScrollResized()
    {
        LayoutShownList();
        UpdateScrollFadeMask();
    }

    /// <summary>
    /// NNativeScrollableContainer's default fade mask fades the bottom 70px of the scroll VIEWPORT down to zero, but
    /// our content is clipped ScrollBottomInset above the viewport bottom, so bottom rows would be hard-cut at partial
    /// alpha (no visible fade). Shift the gradient stops so the bottom fade ends exactly at the clip edge (= panel
    /// bottom) and starts 70px above it, while keeping the default 5-stop layout (BaseLib tweaks the top stop's alpha
    /// while scrolling, so the array must keep 5 entries).
    /// </summary>
    private void UpdateScrollFadeMask()
    {
        if (_scroll == null || !GodotObject.IsInstanceValid(_scroll)) return;
        if (_scroll.GetNodeOrNull<TextureRect>("Mask") is not { } mask) return;
        if (mask.Texture is not GradientTexture2D texture || texture.Gradient is not { } gradient) return;

        float height = _scroll.Size.Y;
        const float bottomFade = 70f;
        const float topFade = 24f;
        if (height < ScrollTopInset + ScrollBottomInset + topFade + bottomFade + 8f) return;

        gradient.Offsets = new[]
        {
            ScrollBottomInset / height,
            (ScrollBottomInset + 28f) / height,
            (ScrollBottomInset + bottomFade) / height,
            1f - (ScrollTopInset + topFade) / height,
            1f - ScrollTopInset / height,
        };
        gradient.Colors = new[]
        {
            new Color(1f, 1f, 1f, 0f),
            new Color(1f, 1f, 1f, 0.4f),
            new Color(1f, 1f, 1f, 1f),
            new Color(1f, 1f, 1f, 1f),
            new Color(1f, 1f, 1f, 0f),
        };
        texture.EmitChanged();
    }

    /// <summary>Sizes the attached tab list and its host to the scroll viewport width and content height.</summary>
    private void LayoutShownList()
    {
        if (_scroll == null || !GodotObject.IsInstanceValid(_scroll)) return;
        if (_contentHost == null || !GodotObject.IsInstanceValid(_contentHost)) return;
        if (_shownList == null || !GodotObject.IsInstanceValid(_shownList)) return;
        if (!_shownList.IsInsideTree()) return;

        // Rows are exactly as wide as the translucent panel (the clipper itself is ScrollbarGutter wider).
        float width = Mathf.Max(100f, _scroll.Size.X - PanelRightInset);
        float height = _shownList.GetMinimumSize().Y;
        Vector2 target = new(width, height);
        _shownList.Position = Vector2.Zero;
        if (_shownList.Size != target) _shownList.Size = target;
        if (_contentHost.CustomMinimumSize != target) _contentHost.CustomMinimumSize = target;
        if (_contentHost.Size != target) _contentHost.Size = target;
    }

    private VBoxContainer BuildTabList(PoolTab tab)
    {
        VBoxContainer list = new()
        {
            Name = "List_" + tab.Pool.Title,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Pass,
        };
        list.AddThemeConstantOverride("separation", 0);

        tab.Rows.Clear();
        tab.Stamped = 0;
        Array.Clear(tab.PerTier);

        for (int i = 0; i < tab.Cards.Count; i++)
        {
            CardModel card = tab.Cards[i];
            int mask = StampStore.GetMask(card.Id.Entry);
            int top = StampRules.HighestAscension(mask);
            if (top >= 0)
            {
                tab.Stamped++;
                tab.PerTier[top]++;
            }
            Control row = CreateCardRow(tab, card, i, top);
            list.AddChild(row);
            tab.Rows.Add((row, top >= 0));
        }

        Label hint = MakeLabel(Loc.Get(Loc.MenuTable, "STS2CARDSTAMP-EMPTY.title", "No cards to show."), 28, Cream, false);
        hint.Name = "EmptyHint";
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        hint.CustomMinimumSize = new Vector2(0f, 120f);
        hint.Visible = false;
        list.AddChild(hint);
        tab.EmptyHint = hint;

        return list;
    }

    private void ApplyFilterAndSummary(bool resetScroll)
    {
        PoolTab? tab = _currentTab;
        if (tab == null) return;
        bool onlyStamped = _onlyStamped != null && _onlyStamped.IsTicked;

        int visibleRows = 0;
        foreach ((Control row, bool hasStamp) in tab.Rows)
        {
            bool visible = !onlyStamped || hasStamp;
            if (row.Visible != visible) row.Visible = visible;
            if (visible) visibleRows++;
        }
        if (tab.EmptyHint != null) tab.EmptyHint.Visible = visibleRows == 0;

        LayoutShownList();

        if (_summaryLabel != null)
        {
            List<string> parts = new();
            for (int tier = StampRules.MaxAscension; tier >= StampRules.MinAscension; tier--)
            {
                if (tab.PerTier[tier] > 0) parts.Add($"A{tier}: {tab.PerTier[tier]}");
            }
            string detail = parts.Count == 0 ? "" : string.Join("   ", parts);
            string text = Loc.Format(
                Loc.MenuTable,
                "STS2CARDSTAMP-PROGRESS.title",
                "Stamped [color=#87ceeb]{Stamped} / {Total}[/color]   [color=#efc851]{Detail}[/color]",
                ("Stamped", tab.Stamped),
                ("Total", tab.Cards.Count),
                ("Detail", detail));
            _summaryLabel.Text = "[right]" + text + "[/right]";
        }

        if (resetScroll && _scroll != null && GodotObject.IsInstanceValid(_scroll))
        {
            _scroll.InstantlyScrollToTop();
        }
    }

    private Control CreateCardRow(PoolTab tab, CardModel card, int cardIndex, int top)
    {
        // Transparent row with a faint bottom divider; the translucent panel background comes from the parent.
        PanelContainer panel = new()
        {
            CustomMinimumSize = new Vector2(0f, 56f),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Pass,
        };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(1f, 1f, 1f, 0f),
            BorderWidthBottom = 1,
            BorderColor = new Color(1f, 1f, 1f, 0.07f),
            ContentMarginLeft = 20,
            ContentMarginRight = 16,
            ContentMarginTop = 0,
            ContentMarginBottom = 0,
        });

        HBoxContainer row = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Pass,
        };
        row.AddThemeConstantOverride("separation", 14);
        panel.AddChild(row);

        // 1) Stamp icon: the tier's stamp, or a hollow-seal silhouette for cards that have no stamp yet.
        TextureRect icon = new()
        {
            CustomMinimumSize = new Vector2(IconSize, IconSize),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            Texture = top >= 0 ? StampTextures.Get(top) : StampTextures.GetEmpty(),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        row.AddChild(icon);

        // Extra breathing room between the stamp column and the card title column.
        row.AddChild(new Control { CustomMinimumSize = new Vector2(24f, 0f), MouseFilter = MouseFilterEnum.Ignore });

        // 2) Card title — reuse the run history entry: tiny card icon + localized name, hover zoom, click to inspect.
        HBoxContainer nameSlot = new()
        {
            CustomMinimumSize = new Vector2(NameColumnWidth, 0f),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        row.AddChild(nameSlot);

        NDeckHistoryEntry entry = NDeckHistoryEntry.Create(card, 1);
        entry.Name = "CardEntry";
        entry.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        if (top < 0) entry.Modulate = new Color(1f, 1f, 1f, 0.6f);
        nameSlot.AddChild(entry);
        entry.Clicked += _ => OpenInspect(tab, card, cardIndex);

        // 3) Achieved tiers / hint
        string infoText;
        if (top >= 0)
        {
            List<string> tiers = new();
            for (int tier = StampRules.MinAscension; tier <= top; tier++) tiers.Add($"A{tier}");
            infoText = Loc.Format(Loc.MenuTable, "STS2CARDSTAMP-TIERS.title", "Achieved: {Tiers}", ("Tiers", string.Join(" ", tiers)));
        }
        else
        {
            infoText = Loc.Get(Loc.MenuTable, "STS2CARDSTAMP-TIERS_NONE.title", "Win a run with this card to earn a stamp.");
        }
        Label info = MakeLabel(infoText, 22, top >= 0 ? SkyBlue : new Color(Cream, 0.38f), false);
        info.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        row.AddChild(info);

        return panel;
    }

    private static void OpenInspect(PoolTab tab, CardModel card, int fallbackIndex)
    {
        try
        {
            int index = tab.Cards.IndexOf(card);
            if (index < 0) index = fallbackIndex;
            NGame? game = NGame.Instance;
            if (game == null) return;
            game.GetInspectCardScreen()?.Open(tab.Cards, index);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: failed to open card inspect: {e}");
        }
    }

    private static Label MakeLabel(string text, int fontSize, Color color, bool bold)
    {
        Label label = new()
        {
            Text = text,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        label.AddThemeFontOverride("font", bold ? BoldFont : RegularFont);
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    /// <summary>Used only for the few rich labels (summary); rows use plain Labels for performance.</summary>
    private static MegaRichTextLabel MakeRichText(string text, int fontSize, Color color)
    {
        MegaRichTextLabel label = new()
        {
            BbcodeEnabled = true,
            AutoSizeEnabled = false,
            ScrollActive = false,
            FitContent = true,
            MouseFilter = MouseFilterEnum.Ignore,
            Text = text,
        };
        label.AddThemeFontOverride("normal_font", RegularFont);
        label.AddThemeFontOverride("bold_font", BoldFont);
        label.AddThemeFontOverride("italics_font", RegularFont);
        label.AddThemeFontOverride("bold_italics_font", BoldFont);
        label.AddThemeFontSizeOverride("normal_font_size", fontSize);
        label.AddThemeFontSizeOverride("bold_font_size", fontSize);
        label.AddThemeFontSizeOverride("italics_font_size", fontSize);
        label.AddThemeFontSizeOverride("bold_italics_font_size", fontSize);
        label.AddThemeColorOverride("default_color", color);
        return label;
    }
}
