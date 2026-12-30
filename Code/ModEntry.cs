using BaseLib.Config;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace STS2CardStamp;

[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    public const string ModId = "STS2CardStamp";

    public static readonly Logger Logger = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        Logger.Info($"{ModId}: initializing (game {ModHelper.GetGameVersion() ?? "unknown"})");
        try
        {
            ModConfigRegistry.Register(ModId, new StampConfig());
            new Harmony(ModId).PatchAll(typeof(ModEntry).Assembly);
            Logger.Info($"{ModId}: patches applied");
        }
        catch (Exception e)
        {
            Logger.Error($"{ModId}: failed to initialize: {e}");
        }
    }
}
