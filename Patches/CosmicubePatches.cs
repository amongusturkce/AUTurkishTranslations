using System;
using HarmonyLib;
using TMPro;

namespace AUTurkishTranslations.Patches;

[HarmonyPatch(typeof(CosmicubeData), nameof(CosmicubeData.GetCosmicubeName))]
internal static class CosmicubeNamePatch
{
    public static void Postfix(CosmicubeData __instance, ref string __result)
    {
        if (__instance == null) return;
        string podId = __instance.podId;
        if (!string.IsNullOrEmpty(podId) && TurkishData.Cosmicubes.TryGetValue(podId, out var trName))
        {
            __result = trName;
        }
    }
}

[HarmonyPatch(typeof(CurrencyEarned), nameof(CurrencyEarned.Initialize))]
internal static class CurrencyEarnedPatch
{
    private const string Prefix = "Kozmik Küp: ";

    public static void Postfix(CurrencyEarned __instance)
    {
        if (__instance == null || __instance.NameText == null) return;
        string text = __instance.NameText.text;
        if (string.IsNullOrEmpty(text)) return;

        if (text == "Beans")
        {
            __instance.NameText.text = "Fasulyeler";
            return;
        }

        if (text.EndsWith(" Pods", StringComparison.Ordinal))
        {
            string cubeName = text.Substring(0, text.Length - " Pods".Length).Trim();
            if (cubeName.StartsWith(Prefix, StringComparison.Ordinal))
                cubeName = cubeName.Substring(Prefix.Length).Trim();

            __instance.NameText.text = cubeName + " Podları";
        }
    }
}

[HarmonyPatch(typeof(EndGameNavigation), nameof(EndGameNavigation.ShowDefaultNavigation))]
internal static class EndGameExitButtonPatch1
{
    public static void Postfix(EndGameNavigation __instance) => EndGameExitHelper.Apply(__instance);
}

[HarmonyPatch(typeof(EndGameNavigation), nameof(EndGameNavigation.ShowProgression))]
internal static class EndGameExitButtonPatch2
{
    public static void Postfix(EndGameNavigation __instance) => EndGameExitHelper.Apply(__instance);
}

internal static class EndGameExitHelper
{
    public static void Apply(EndGameNavigation nav)
    {
        if (nav == null || nav.ExitButton == null) return;
        var tmp = nav.ExitButton.GetComponentInChildren<TextMeshPro>(true);
        if (tmp != null && tmp.text != "MENÜYE DÖN")
        {
            tmp.text = "MENÜYE DÖN";
        }
    }
}
