using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using TMPro;

namespace AUTurkishTranslations.Patches;

/// <summary>
/// Büyük harfle gösterilen yazılarda 'i' Türkçe kurala uymadan 'I' olur ("Katil" -> "KATIL").
/// 1) Yazı "büyük harf" stilindeyse küçük 'i' önceden 'İ' yapılır.
/// 2) Oyun kodu yazıyı kendisi büyütmüşse ("KATIL"), çevirilerden çıkarılan eşleme ile "KATİL" yapılır.
/// </summary>
[HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.text), MethodType.Setter)]
internal static class BuyukHarfPatch
{
    private static Dictionary<string, string> _esleme;
    private static int _kayit;

    private static Dictionary<string, string> Esleme()
    {
        if (_esleme != null && _esleme.Count > 0) return _esleme;
        var d = new Dictionary<string, string>(StringComparer.Ordinal);
        var tr = new CultureInfo("tr-TR");
        foreach (var v in TurkishData.Strings.Values)
        {
            if (string.IsNullOrEmpty(v) || v.IndexOf('i') < 0 || v.Length > 60) continue;
            string yanlis = v.ToUpperInvariant();
            string dogru = v.ToUpper(tr);
            if (yanlis != dogru) d[yanlis] = dogru;
        }
        _esleme = d;
        return d;
    }

    private static void Prefix(TMP_Text __instance, ref string value)
    {
        long o = Olcum.Basla();
        try
        {
            if (string.IsNullOrEmpty(value) || __instance == null) return;
            bool kucukI = value.IndexOf('i') >= 0;
            if (!kucukI && value.IndexOf('I') < 0) return;
            if (_kayit < 6 && value.IndexOf("ATIL", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _kayit++;
                Plugin.Logger.LogInfo($"[HARF] '{value}' stil={__instance.fontStyle}");
            }
            // digital-7 (kart okutma ekranı) yalnızca büyük harf çizer: küçük 'i' noktasız görünmesin
            var yazi = __instance.font;
            bool dijital = kucukI && yazi != null && yazi.name != null && yazi.name.IndexOf("digital-7", StringComparison.OrdinalIgnoreCase) >= 0;
            if (kucukI && (dijital || (__instance.fontStyle & FontStyles.UpperCase) != 0)) { value = Duzelt(value); return; }
            if (!kucukI && Esleme().TryGetValue(value, out var d)) value = d;
        }
        catch { }
        finally { Olcum.Bitir(o, 3); }
    }

    /// <summary>Etiketlerin (&lt;color=...&gt; vb.) içine dokunmadan 'i' -> 'İ'.</summary>
    internal static string Duzelt(string s)
    {
        var sb = new System.Text.StringBuilder(s.Length);
        bool etiket = false;
        foreach (char c in s)
        {
            if (c == '<') etiket = true;
            else if (c == '>') etiket = false;
            sb.Append(!etiket && c == 'i' ? 'İ' : c);
        }
        return sb.ToString();
    }
}
