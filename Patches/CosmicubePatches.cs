using System;
using HarmonyLib;
using TMPro;

namespace AUTurkishTranslations.Patches;

[HarmonyPatch(typeof(CosmicubeData), nameof(CosmicubeData.GetCosmicubeName))]
internal static class CosmicubeNamePatch
{
    public static void Postfix(CosmicubeData __instance, ref string __result)
    {
        try
        {
            if (__instance == null) return;
            string podId = __instance.podId;
            if (!string.IsNullOrEmpty(podId) && TurkishData.Cosmicubes.TryGetValue(podId, out var trName))
            {
                __result = trName;
            }
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(CosmicubeNamePatch), ex); }
    }
}

/// <summary>
/// Kıyafet ekranındaki küp kartı adı GetCosmicubeName'e uğramadan yazılıyor ("MIRA Cosmicube").
/// Sayfanın başlığı zaten "Kozmik Küpler" olduğundan kartta yalnızca küpün adı gösterilir; uzun adlar da sığar.
/// </summary>
[HarmonyPatch(typeof(CubeChip))]
internal static class CubeChipNamePatch
{
    private const string Prefix = "Kozmik Küp: ";

    [HarmonyPostfix, HarmonyPatch(nameof(CubeChip.SetUp))]
    private static void SetUp(CubeChip __instance) => Apply(__instance);

    [HarmonyPostfix, HarmonyPatch(nameof(CubeChip.RefreshText))]
    private static void RefreshText(CubeChip __instance) => Apply(__instance);

    [HarmonyPostfix, HarmonyPatch(nameof(CubeChip.OnEnable))]
    private static void OnEnable(CubeChip __instance) => Apply(__instance);

    private static void Apply(CubeChip chip)
    {
        try { Yaz(chip); } catch (Exception ex) { Guvenli.Hata(nameof(CubeChipNamePatch), ex); }
    }

    private static void Yaz(CubeChip chip)
    {
        if (chip == null || chip.cubeTitle == null || chip.cube == null) return;
        string podId = chip.cube.podId;
        if (string.IsNullOrEmpty(podId) || !TurkishData.Cosmicubes.TryGetValue(podId, out var name)) return;
        if (name.StartsWith(Prefix, StringComparison.Ordinal)) name = name.Substring(Prefix.Length);
        if (chip.cubeTitle.text != name) chip.cubeTitle.text = name;
    }
}

[HarmonyPatch(typeof(CurrencyEarned), nameof(CurrencyEarned.Initialize))]
internal static class CurrencyEarnedPatch
{
    private const string Prefix = "Kozmik Küp: ";

    public static void Postfix(CurrencyEarned __instance)
    {
        try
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
        catch (System.Exception ex) { Guvenli.Hata(nameof(CurrencyEarnedPatch), ex); }
    }
}

[HarmonyPatch(typeof(EndGameNavigation), nameof(EndGameNavigation.ShowDefaultNavigation))]
internal static class EndGameExitButtonPatch1
{
    public static void Postfix(EndGameNavigation __instance)
    {
        try
        {
            EndGameExitHelper.Apply(__instance);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(EndGameExitButtonPatch2), ex); }
    }
}

[HarmonyPatch(typeof(EndGameNavigation), nameof(EndGameNavigation.ShowProgression))]
internal static class EndGameExitButtonPatch2
{
    public static void Postfix(EndGameNavigation __instance)
    {
        try
        {
            EndGameExitHelper.Apply(__instance);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(EndGameExitButtonPatch2), ex); }
    }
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
