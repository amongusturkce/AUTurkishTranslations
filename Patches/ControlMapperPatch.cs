using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine.UI;

namespace AUTurkishTranslations.Patches;

/// <summary>Rewired'in tuş atamaları ekranı oyunun çeviri tablosunu kullanmaz; yazıları burada çeviriyoruz.</summary>
internal static class ControlMapperText
{
    private static readonly Dictionary<string, string> Map = new(StringComparer.Ordinal)
    {
        // Sütun ve düğmeler
        ["Actions"] = "Eylemler",
        ["Keyboard"] = "Klavye",
        ["Mouse"] = "Fare",
        ["Controller"] = "Kontrolcü",
        ["Done"] = "Tamam",
        ["Restore Defaults"] = "Varsayılanlara Dön",
        ["Cancel"] = "İptal",
        ["Okay"] = "Tamam",
        ["Yes"] = "Evet",
        ["No"] = "Hayır",
        ["Add"] = "Ekle",
        ["Replace"] = "Değiştir",
        ["Remove"] = "Kaldır",
        ["Swap"] = "Yer Değiştir",
        ["None"] = "Yok",
        ["Default"] = "Varsayılan",

        // Eylemler
        ["Map Toggle / Sabotage"] = "Harita / Sabotaj",
        ["Use Vent as Impostor"] = "Katil Olarak Havalandırmayı Kullan",
        ["Interact / Pet (Hold)"] = "Etkileşim / Evcil Hayvan (Basılı Tut)",
        ["Kill"] = "Öldür",
        ["Report"] = "Bildir",
        ["Role Ability"] = "Rol Yeteneği",
        ["Move Left"] = "Sola Git",
        ["Move Right"] = "Sağa Git",
        ["Move Down"] = "Aşağı Git",
        ["Move Up"] = "Yukarı Git",
        ["Quick Chat Favorite"] = "Hızlı Sohbet Favorisi",
        ["Quick Chat Open"] = "Hızlı Sohbeti Aç",
        ["Quick Chat Clear"] = "Hızlı Sohbeti Temizle",
        ["Chat Send"] = "Sohbeti Gönder",
        ["Pause the game"] = "Oyunu Duraklat",
        ["toggle in-game player list"] = "Oyun İçi Oyuncu Listesi",

        // Tuş adları
        ["Space"] = "Boşluk",
        ["Left Arrow"] = "Sol Ok",
        ["Right Arrow"] = "Sağ Ok",
        ["Up Arrow"] = "Yukarı Ok",
        ["Down Arrow"] = "Aşağı Ok",
        ["Return"] = "Enter",
        ["Enter"] = "Enter",
        ["Escape"] = "Esc",
        ["Backspace"] = "Geri Sil",
        ["Delete"] = "Sil",
        ["Insert"] = "Ekle",
        ["Home"] = "Başa Git",
        ["End"] = "Sona Git",
        ["Page Up"] = "Sayfa Yukarı",
        ["Page Down"] = "Sayfa Aşağı",
        ["Left Shift"] = "Sol Shift",
        ["Right Shift"] = "Sağ Shift",
        ["Left Control"] = "Sol Ctrl",
        ["Right Control"] = "Sağ Ctrl",
        ["Left Alt"] = "Sol Alt",
        ["Right Alt"] = "Sağ Alt",
        ["Caps Lock"] = "Caps Lock",
    };

    private static readonly HashSet<string> Seen = new(StringComparer.Ordinal);

    public static string Translate(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        if (Map.TryGetValue(s, out var tr)) return tr;

        if (s.Length > 2 && Seen.Count < 300 && Seen.Add(s))
            Plugin.Logger.LogInfo($"[DIAG-T] '{s}'");
        return s;
    }
}

[HarmonyPatch(typeof(Text), nameof(Text.text), MethodType.Setter)]
internal static class ControlMapperTextPatch
{
    public static void Prefix(ref string value) => value = ControlMapperText.Translate(value);
}
