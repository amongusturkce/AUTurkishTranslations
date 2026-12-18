using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AmongUs.GameOptions;
using HarmonyLib;
using InnerNet;
using Il2CppInterop.Runtime.InteropTypes;

namespace AUTurkishTranslations.Patches;

/// <summary>
/// İstanbul sunucusunda sohbet dili filtresi yüzünden odaların birbirini görmemesini önler:
/// bu bölgede oda kurarken ve ararken sohbet dili her zaman aynı (English) gönderilir.
/// </summary>
internal static class IstanbulKeywords
{
    private static readonly List<Type> OptionTypes = new();
    private static readonly List<PropertyInfo> Props = new();
    private static readonly MethodInfo TryCast = typeof(Il2CppObjectBase).GetMethod("TryCast");

    public static void Apply(Harmony harmony)
    {
        try
        {
            var asm = typeof(IGameOptions).Assembly;
            var post = new HarmonyMethod(typeof(IstanbulKeywords).GetMethod(nameof(GetterPostfix), BindingFlags.Static | BindingFlags.NonPublic));
            int n = 0;
            foreach (var t in asm.GetTypes())
            {
                if (!(t.Name.Contains("GameOptionsV") || t.Name == "LegacyGameOptions")) continue;
                var prop = t.GetProperty("Keywords", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (prop == null || prop.PropertyType != typeof(GameKeywords)) continue;
                OptionTypes.Add(t);
                Props.Add(prop);
                var getter = prop.GetGetMethod(true);
                if (getter != null)
                {
                    harmony.Patch(getter, postfix: post);
                    n++;
                }
            }
            Plugin.Logger.LogInfo($"[ISTANBUL] Keywords getter patched on {n} option types");

            PatchMethod(harmony, typeof(InnerNetClient), "RequestGameList");
            PatchMethod(harmony, typeof(InnerNetClient), "HostGame");
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning("Istanbul keywords patch failed: " + ex.Message);
        }
    }

    private static void PatchMethod(Harmony harmony, Type type, string name)
    {
        var m = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .FirstOrDefault(x => x.Name == name);
        if (m == null) { Plugin.Logger.LogWarning("[ISTANBUL] method not found: " + name); return; }
        harmony.Patch(m, prefix: new HarmonyMethod(typeof(IstanbulKeywords).GetMethod(nameof(SettingsPrefix), BindingFlags.Static | BindingFlags.NonPublic)));
    }

    private static void GetterPostfix(ref GameKeywords __result)
    {
        if (LanguageLabelHelper.IsIstanbulSelected()) __result = GameKeywords.English;
    }

    // RequestGameList(IGameOptions settings, GameFilterOptions) / HostGame(IGameOptions settings, ...)
    private static void SettingsPrefix(IGameOptions settings)
    {
        try
        {
            if (settings == null || !LanguageLabelHelper.IsIstanbulSelected()) return;
            for (int i = 0; i < OptionTypes.Count; i++)
            {
                var obj = TryCast.MakeGenericMethod(OptionTypes[i]).Invoke(settings, null);
                if (obj == null) continue;
                Props[i].SetValue(obj, GameKeywords.English);
                return;
            }
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning("Istanbul keywords force failed: " + ex.Message);
        }
    }
}
