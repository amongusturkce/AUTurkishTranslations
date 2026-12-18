using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace AUTurkishTranslations;

[BepInPlugin(Id, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Id = "com.draxen.auturkishtranslations";
    public const string Name = "AUTurkishTranslations";
    public const string Version = "1.0.1";

    internal static ManualLogSource Logger { get; private set; }
    internal static ConfigEntry<bool> EnglishRoleNames { get; private set; }

    private Harmony _harmony;

    public override void Load()
    {
        Logger = Log;
        EnglishRoleNames = Config.Bind("General", "EnglishRoleNames", false,
            "Keep role names in English while using Turkish UI.");

        TurkishData.Load();
        Patches.NewsLoader.Start();
        Remote.Start();

        _harmony = new Harmony(Id);
        _harmony.PatchAll();
        Patches.IstanbulKeywords.Apply(_harmony);

        Logger.LogInfo($"{Name} {Version} loaded ({TurkishData.Strings.Count} strings, {TurkishData.Cosmicubes.Count} cosmicubes).");
    }

    public override bool Unload()
    {
        _harmony?.UnpatchSelf();
        return base.Unload();
    }
}
