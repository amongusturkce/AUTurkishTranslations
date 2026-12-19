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

        foreach (var kv in TurkishData.Strings)
        {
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

    public static void Postfix(StringNames id, ref string __result)
    {
        if (id == StringNames.OtherLanguage)
        {
            __result = LanguageLabelHelper.GetOtherLabel();
        }
    }
}

internal static class LanguageLabelHelper
{
    public static bool IsIstanbulSelected()
    {
        return ServerManager.InstanceExists &&
               ServerManager.Instance.CurrentRegion != null &&
               IstanbulServer.IsIstanbulName(ServerManager.Instance.CurrentRegion.Name);
    }

    public static string GetOtherLabel() => IsIstanbulSelected() ? "Türkçe" : "Diğer (Türkçe)";
}

[HarmonyPatch(typeof(VersionShower), nameof(VersionShower.Start))]
internal static class VersionShowerPatch
{
    private const string PatchTag = " | Türkçe Yama v2.7";

    public static void Postfix(VersionShower __instance)
    {
        if (__instance == null || __instance.text == null) return;
        string s = __instance.text.text;
        if (string.IsNullOrEmpty(s)) return;

        s = s.Replace("(build num:", "(Derleme:");
        if (!s.Contains("Türkçe Yama", StringComparison.Ordinal))
            s += PatchTag;

        __instance.text.text = s;
    }
}

[HarmonyPatch(typeof(CreateGameOptions), nameof(CreateGameOptions.OpenConfirmPopup))]
internal static class CreateGameConfirmLanguagePatch
{
    public static void Postfix(CreateGameOptions __instance)
    {
        if (__instance == null) return;
        string target = LanguageLabelHelper.GetOtherLabel();
        bool istanbul = LanguageLabelHelper.IsIstanbulSelected();
        foreach (var tmp in __instance.GetComponentsInChildren<TextMeshPro>(true))
        {
            if (tmp == null || string.IsNullOrEmpty(tmp.text)) continue;
            string trimmed = tmp.text.Trim();
            // İstanbul'da sohbet dili arka planda hep English gönderilir; kullanıcıya Türkçe göster.
            if (istanbul && string.Equals(trimmed, "English", StringComparison.OrdinalIgnoreCase))
            {
                tmp.text = "Türkçe";
                continue;
            }
            if (string.Equals(trimmed, "Other", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "Diğer (Türkçe)", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(trimmed, "Türkçe", StringComparison.OrdinalIgnoreCase))
            {
                if (tmp.name.IndexOf("Lang", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    string.Equals(trimmed, "Other", StringComparison.OrdinalIgnoreCase))
                {
                    tmp.text = target;
                }
            }
        }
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

[HarmonyPatch(typeof(TaskAdderGame), nameof(TaskAdderGame.Begin))]
internal static class TaskAdderTitlePatch
{
    public static void Postfix(TaskAdderGame __instance)
    {
        if (__instance == null) return;
        foreach (var tmp in __instance.GetComponentsInChildren<TextMeshPro>(true))
        {
            if (tmp != null && tmp.text == "Task Tester 2000")
                tmp.text = "Görev Test Edici 2000";
        }
    }
}

[HarmonyPatch(typeof(FriendsListUI), nameof(FriendsListUI.OpenTab))]
internal static class FriendsListRequestsLabelPatch
{
    public static void Postfix(FriendsListUI __instance)
    {
        if (__instance == null) return;
        foreach (var tmp in __instance.GetComponentsInChildren<TextMeshPro>(true))
        {
            if (tmp != null && string.Equals(tmp.text?.Trim(), "VIEW REQUESTS", StringComparison.OrdinalIgnoreCase))
                tmp.text = "İSTEKLERİ GÖRÜNTÜLE";
        }
    }
}

[HarmonyPatch(typeof(FindGameMoreInfoPopup), nameof(FindGameMoreInfoPopup.SetupInfo))]
internal static class FindGameMoreInfoLanguagePatch
{
    public static void Postfix(FindGameMoreInfoPopup __instance)
    {
        if (__instance == null) return;
        if (__instance.languageText != null)
        {
            string lt = __instance.languageText.text?.Trim();
            if (string.Equals(lt, "Other", StringComparison.OrdinalIgnoreCase) ||
                (LanguageLabelHelper.IsIstanbulSelected() && string.Equals(lt, "English", StringComparison.OrdinalIgnoreCase)) ||
                string.Equals(lt, "Diğer (Türkçe)", StringComparison.OrdinalIgnoreCase))
            {
                __instance.languageText.text = LanguageLabelHelper.GetOtherLabel();
            }
        }

        foreach (var tmp in __instance.GetComponentsInChildren<TextMeshPro>(true))
        {
            if (tmp == null || string.IsNullOrEmpty(tmp.text)) continue;
            string s = tmp.text;
            if (s.Length >= 2 && s[s.Length - 1] == 's' && char.IsDigit(s[s.Length - 2]))
            {
                bool allDigits = true;
                for (int i = 0; i < s.Length - 1; i++)
                {
                    if (!char.IsDigit(s[i]) && s[i] != '.' && s[i] != ',')
                    {
                        allDigits = false;
                        break;
                    }
                }
                if (allDigits) tmp.text = s + "n";
            }
        }
    }
}
