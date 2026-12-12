using System;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;

namespace AUTurkishTranslations.Patches;

internal static class TranslationHelper
{
    private static IntPtr _appliedLanguagePtr = IntPtr.Zero;

    public static void ApplyToCurrentLanguage()
    {
        if (!TranslationController.InstanceExists) return;
        var tc = TranslationController.Instance;
        if (tc == null) return;

        if (tc.Languages != null && tc.Languages.ContainsKey(SupportedLangs.English))
        {
            var en = tc.Languages[SupportedLangs.English];
            if (en != null && en.Name != "Türkçe")
                en.Name = "Türkçe";
        }

        Apply(tc.currentLanguage);
        if (tc.fallbackLanguage != null &&
            tc.fallbackLanguage.Pointer != (tc.currentLanguage?.Pointer ?? IntPtr.Zero))
        {
            Apply(tc.fallbackLanguage);
        }
    }

    public static void Reset() => _appliedLanguagePtr = IntPtr.Zero;

    private static void Apply(LanguageUnit unit)
    {
        if (unit == null || unit.languageID != SupportedLangs.English) return;
        if (unit.Pointer == _appliedLanguagePtr) return;

        var table = unit.AllStrings;
        if (table == null) return;

        bool keepEnglishRoles = Plugin.EnglishRoleNames?.Value == true;
        foreach (var kv in TurkishData.Strings)
        {
            if (keepEnglishRoles && TurkishData.EnglishRoles.ContainsKey(kv.Key))
                continue;

            table[kv.Key] = kv.Value;
        }

        _appliedLanguagePtr = unit.Pointer;
    }
}

[HarmonyPatch(typeof(TranslationController), nameof(TranslationController.Initialize))]
internal static class TranslationInitPatch
{
    public static void Postfix()
    {
        TranslationHelper.Reset();
        TranslationHelper.ApplyToCurrentLanguage();
    }
}

[HarmonyPatch(typeof(TranslationController), nameof(TranslationController.SetLanguage))]
internal static class TranslationSetLanguagePatch
{
    public static void Postfix()
    {
        TranslationHelper.Reset();
        TranslationHelper.ApplyToCurrentLanguage();
    }
}

[HarmonyPatch(typeof(TranslationController), nameof(TranslationController.GetString),
    new[] { typeof(StringNames), typeof(Il2CppReferenceArray<Il2CppSystem.Object>) })]
internal static class TranslationGetStringPatch
{
    public static void Prefix()
    {
        TranslationHelper.ApplyToCurrentLanguage();
    }
}

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
internal static class MainMenuTranslationPatch
{
    public static void Postfix()
    {
        TranslationHelper.ApplyToCurrentLanguage();
    }
}

[HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.OpenTabGroup))]
internal static class OptionsLanguageLabelPatch
{
    public static void Postfix(OptionsMenuBehaviour __instance)
    {
        if (__instance == null || !TranslationController.InstanceExists) return;
        if (TranslationController.Instance.currentLanguage?.languageID != SupportedLangs.English)
            return;

        foreach (var tmp in __instance.GetComponentsInChildren<TextMeshPro>(true))
        {
            if (tmp != null && tmp.text == "English")
                tmp.text = "Türkçe";
        }
    }
}
