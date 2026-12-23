using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;

namespace AUTurkishTranslations.Patches;

internal static class RoleNamesHelper
{
    private const string Letters = "abcçdefgğhıijklmnoöprsştuüvyzABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZ";

    private static readonly Dictionary<string, string> DirectMap = new(StringComparer.Ordinal)
    {
        ["ScientistRole"] = "Scientist",
        ["EngineerRole"] = "Engineer",
        ["GuardianAngelRole"] = "Guardian Angel",
        ["ShapeshifterRole"] = "Shapeshifter",
        ["OracleRole"] = "Oracle",
        ["NoisemakerRole"] = "Noisemaker",
        ["PhantomRole"] = "Phantom",
        ["TrackerRole"] = "Tracker",
        ["DetectiveRole"] = "Detective",
        ["ViperRole"] = "Viper",
        ["JudgeRole"] = "Judge",
        ["SpiritGuideRole"] = "Influencer",
    };

    private static readonly (string Tr, string En, char Vowel)[] Replacements =
    {
        ("Şekil Değiştirici", "Shapeshifter", 'ı'),
        ("Koruyucu Melek", "Guardian Angel", 'ı'),
        ("Koruyucu Meleğ", "Guardian Angel", 'ı'),
        ("Bilim İnsanı", "Scientist", 'ı'),
        ("Gürültücü", "Noisemaker", 'ı'),
        ("Mühendis", "Engineer", 'ı'),
        ("Dedektif", "Detective", 'i'),
        ("Takipçi", "Tracker", 'ı'),
        ("Engerek", "Viper", 'ı'),
        ("Engereğ", "Viper", 'ı'),
        ("Fenomen", "Influencer", 'ı'),
        ("Yargıç", "Judge", 'ı'),
        ("Yargıc", "Judge", 'ı'),
        ("Kahin", "Oracle", 'ı'),
        ("Sinsi", "Phantom", 'ı'),
    };

    public static string ButtonLabel()
    {
        bool eng = Plugin.EnglishRoleNames?.Value == true;
        return "Rol Adları: " + (eng ? "İngilizce" : "Türkçe");
    }

    private static bool IsLetter(char c) => Letters.IndexOf(c) >= 0;

    private static string AdaptSuffix(string suffix, char vowel)
    {
        bool front = vowel == 'i';
        var sb = new StringBuilder(suffix.Length);
        foreach (char c in suffix)
        {
            if ("ıiuü".IndexOf(c) >= 0) sb.Append(front ? 'i' : 'ı');
            else if ("ae".IndexOf(c) >= 0) sb.Append(front ? 'e' : 'a');
            else sb.Append(c);
        }
        return sb.ToString();
    }

    public static string ReplaceInText(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;

        foreach (var (tr, en, vowel) in Replacements)
        {
            int i = 0;
            while ((i = text.IndexOf(tr, i, StringComparison.Ordinal)) >= 0)
            {
                if (i > 0 && IsLetter(text[i - 1]))
                {
                    i += tr.Length;
                    continue;
                }

                int j = i + tr.Length;
                int k = j;
                while (k < text.Length && IsLetter(text[k])) k++;

                string suffix = text.Substring(j, k - j);
                string next = suffix.Length == 0 ? en : en + "'" + AdaptSuffix(suffix, vowel);
                text = text.Substring(0, i) + next + text.Substring(k);
                i += next.Length;
            }
        }

        return text;
    }

    public static void Apply(string key, ref string result)
    {
        if (Plugin.EnglishRoleNames == null || !Plugin.EnglishRoleNames.Value) return;
        if (string.IsNullOrEmpty(result) || string.IsNullOrEmpty(key)) return;
        if (key.StartsWith("Cosmetic", StringComparison.Ordinal)) return;

        if (DirectMap.TryGetValue(key, out var en))
        {
            result = en;
            return;
        }

        result = ReplaceInText(result);
    }
}

[HarmonyPatch(typeof(TranslationController), nameof(TranslationController.GetString),
    new[] { typeof(StringNames), typeof(Il2CppReferenceArray<Il2CppSystem.Object>) })]
internal static class RoleNamesGetStringPatch
{
    public static void Postfix(StringNames __0, ref string __result)
    {
        try
        {
            RoleNamesHelper.Apply(__0.ToString(), ref __result);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(RoleNamesGetStringPatch), ex); }
    }
}

[HarmonyPatch(typeof(TranslationController), nameof(TranslationController.GetStringWithDefault),
    new[] { typeof(StringNames), typeof(string), typeof(Il2CppReferenceArray<Il2CppSystem.Object>) })]
internal static class RoleNamesGetStringDefaultPatch
{
    public static void Postfix(StringNames __0, ref string __result)
    {
        try
        {
            RoleNamesHelper.Apply(__0.ToString(), ref __result);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(RoleNamesGetStringDefaultPatch), ex); }
    }
}

[HarmonyPatch(typeof(TranslationController), nameof(TranslationController.GetString),
    new[] { typeof(string), typeof(string), typeof(Il2CppReferenceArray<Il2CppSystem.Object>) })]
internal static class RoleNamesStringKeyPatch
{
    public static void Postfix(string __0, ref string __result)
    {
        try
        {
            RoleNamesHelper.Apply(__0, ref __result);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(RoleNamesStringKeyPatch), ex); }
    }
}

[HarmonyPatch(typeof(TextTranslatorTMP), nameof(TextTranslatorTMP.ResetText))]
internal static class RoleNamesSceneTextPatch
{
    public static void Postfix(TextTranslatorTMP __instance)
    {
        try
        {
            if (__instance == null || Plugin.EnglishRoleNames == null || !Plugin.EnglishRoleNames.Value)
                return;

            var tmp = __instance.GetComponent<TMP_Text>();
            if (tmp == null) return;

            string text = tmp.text;
            RoleNamesHelper.Apply(__instance.TargetText.ToString(), ref text);
            if (text != tmp.text) tmp.text = text;
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(RoleNamesSceneTextPatch), ex); }
    }
}
