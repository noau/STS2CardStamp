using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace STS2CardStamp;

/// <summary>
/// Lets NMainMenuSubmenuStack return our code-built CardStampSubmenu (same pattern BaseLib uses for its config submenu).
/// </summary>
[HarmonyPatch(typeof(NMainMenuSubmenuStack), nameof(NMainMenuSubmenuStack.GetSubmenuType), new[] { typeof(Type) })]
internal static class SubmenuStackPatch
{
    private static CardStampSubmenu? _instance;

    private static bool Prefix(NMainMenuSubmenuStack __instance, Type type, ref NSubmenu __result)
    {
        if (type != typeof(CardStampSubmenu)) return true;
        try
        {
            if (_instance == null || !GodotObject.IsInstanceValid(_instance))
            {
                CardStampSubmenu submenu = new() { Visible = false };
                __instance.AddChild(submenu);
                _instance = submenu;
            }
            __result = _instance;
        }
        catch (Exception e)
        {
            ModEntry.Logger.Error($"{ModEntry.ModId}: failed to create CardStampSubmenu: {e}");
            _instance = null;
            __result = null!;
        }
        return false;
    }
}

/// <summary>
/// Adds a "Card Stamps" entry next to the Statistics / Run History buttons in the Compendium submenu.
/// </summary>
[HarmonyPatch(typeof(NCompendiumSubmenu), "_Ready")]
internal static class CompendiumSubmenuPatch
{
    private const string ButtonName = "CardStampButton";
    private static readonly FieldInfo? StackField = AccessTools.Field(typeof(NSubmenu), "_stack");

    // Button look: warm copper/brick stone (hsv shader rotation of the shared slab texture) + our own medal icon.
    private const float ButtonHue = 0.30f;
    private const float ButtonSaturation = 3.0f;
    private const float ButtonValue = 1.1f;
    private const string IconAssetName = "assets/ui/card_stamp_icon.png";
    private static readonly FieldInfo? HsvField = AccessTools.Field(typeof(NCompendiumBottomButton), "_hsv");
    private static Texture2D? _iconTexture;
    private static bool _iconTried;

    private static void Postfix(NCompendiumSubmenu __instance)
    {
        try
        {
            InjectButton(__instance);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: failed to add compendium entry: {e}");
        }
    }

    private static void InjectButton(NCompendiumSubmenu compendium)
    {
        Control? runHistoryButton = compendium.GetNodeOrNull<Control>("%RunHistoryButton")
            ?? AccessTools.Field(typeof(NCompendiumSubmenu), "_runHistoryButton")?.GetValue(compendium) as Control;
        if (runHistoryButton?.GetParent() is not Node parent) return;
        if (parent.HasNode(ButtonName)) return;

        // Duplicate the existing bottom button so the look & animations match the other compendium entries.
        NCompendiumBottomButton button = (NCompendiumBottomButton)runHistoryButton.Duplicate();
        button.Name = ButtonName;
        // SetLocalization() touches the "Label" child, which is only resolved in _Ready (when the node enters the tree),
        // so add the duplicate first and set the localization afterwards.
        parent.AddChild(button);
        parent.MoveChild(button, runHistoryButton.GetIndex() + 1);
        button.SetLocalization("CARD_STAMP");
        ApplyButtonLook(button);

        button.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ => OpenCardStamps(compendium)));

        if (runHistoryButton is Control previous)
        {
            previous.FocusNeighborRight = button.GetPath();
            button.FocusNeighborLeft = previous.GetPath();
            button.FocusNeighborRight = button.GetPath();
            button.FocusNeighborTop = button.GetPath();
            button.FocusNeighborBottom = button.GetPath();
        }
    }

    /// <summary>
    /// Recolors the stone slab and swaps the icon. The duplicate shares its local-to-scene ShaderMaterial with the
    /// original Run History button, so we duplicate the material and re-point the button's private _hsv field at it
    /// (keeps the hover/focus brightness tween working without recoloring Run History).
    /// </summary>
    private static void ApplyButtonLook(NCompendiumBottomButton button)
    {
        try
        {
            if (button.GetNodeOrNull<TextureRect>("BgPanel") is { } bgPanel && bgPanel.Material is ShaderMaterial sharedMaterial)
            {
                ShaderMaterial material = (ShaderMaterial)sharedMaterial.Duplicate();
                material.SetShaderParameter("h", ButtonHue);
                material.SetShaderParameter("s", ButtonSaturation);
                material.SetShaderParameter("v", ButtonValue);
                bgPanel.Material = material;
                HsvField?.SetValue(button, material);
            }

            if (button.GetNodeOrNull<TextureRect>("Icon") is { } icon)
            {
                Texture2D? texture = GetButtonIcon();
                if (texture != null) icon.Texture = texture;
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: failed to style Card Stamp button: {e}");
        }
    }

    private static Texture2D? GetButtonIcon()
    {
        if (_iconTried) return _iconTexture;
        _iconTried = true;
        try
        {
            byte[]? bytes = ModStorage.For(ModEntry.ModId).ReadModFolderBytes(IconAssetName);
            if (bytes == null || bytes.Length == 0)
            {
                ModEntry.Logger.Warn($"{ModEntry.ModId}: button icon '{IconAssetName}' not found in mod folder");
                return null;
            }
            Image image = new();
            Error error = image.LoadPngFromBuffer(bytes);
            if (error != Error.Ok)
            {
                ModEntry.Logger.Warn($"{ModEntry.ModId}: failed to decode '{IconAssetName}': {error}");
                return null;
            }
            image.GenerateMipmaps();
            _iconTexture = ImageTexture.CreateFromImage(image);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: failed to load button icon: {e.Message}");
        }
        return _iconTexture;
    }

    private static void OpenCardStamps(NCompendiumSubmenu compendium)
    {
        try
        {
            if (StackField?.GetValue(compendium) is not NSubmenuStack stack)
            {
                ModEntry.Logger.Warn($"{ModEntry.ModId}: compendium submenu stack not found");
                return;
            }
            CardStampSubmenu screen = stack.GetSubmenuType<CardStampSubmenu>();
            if (screen == null) return;
            stack.Push(screen);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"{ModEntry.ModId}: failed to open Card Stamp page: {e}");
        }
    }
}
