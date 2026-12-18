using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;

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
        ["Use Vent as Impostor"] = "Havalandırma (Katil)",
        ["Interact / Pet (Hold)"] = "Etkileşim / Evcil (Basılı Tut)",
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
        ["RightStickPress"] = "Sağ Çubuğa Bas",
        ["LeftStickPress"] = "Sol Çubuğa Bas",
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
        ["Left Windows"] = "Sol Windows",
        ["Right Windows"] = "Sağ Windows",
        ["Left Command"] = "Sol Cmd",
        ["Right Command"] = "Sağ Cmd",
        ["Assignment Conflict"] = "Tuş Çakışması",
        ["Scroll Lock"] = "Scroll Lock",
        ["Num Lock"] = "Num Lock",
        ["Print Screen"] = "Print Screen",
        ["Pause"] = "Pause",
        ["Menu"] = "Menü",
        ["Left Mouse Button"] = "Sol Fare Tuşu",
        ["Right Mouse Button"] = "Sağ Fare Tuşu",
        ["Mouse Button 3"] = "Fare Tuşu 3",
        ["Mouse Button 4"] = "Fare Tuşu 4",
        ["Mouse Button 5"] = "Fare Tuşu 5",
        // PC yamasıyla birebir (global-metadata)
        ["Back Quote"] = "Ters Kesme",
        ["Backspace"] = "Geri Sil",
        ["Break"] = "Kes",
        ["Clear"] = "Temizle",
        ["Down Arrow"] = "Aşağı Ok",
        ["ESC"] = "Esc",
        ["Help"] = "Yardım",
        ["Insert"] = "Ekle",
        ["Keypad *"] = "Sayı *",
        ["Keypad +"] = "Sayı +",
        ["Keypad -"] = "Sayı -",
        ["Keypad ."] = "Sayı .",
        ["Keypad /"] = "Sayı /",
        ["Keypad 0"] = "Sayı 0",
        ["Keypad 1"] = "Sayı 1",
        ["Keypad 2"] = "Sayı 2",
        ["Keypad 3"] = "Sayı 3",
        ["Keypad 4"] = "Sayı 4",
        ["Keypad 5"] = "Sayı 5",
        ["Keypad 6"] = "Sayı 6",
        ["Keypad 7"] = "Sayı 7",
        ["Keypad 8"] = "Sayı 8",
        ["Keypad 9"] = "Sayı 9",
        ["Keypad ="] = "Sayı =",
        ["Keypad Enter"] = "Sayı Enter",
        ["Left Alt"] = "Sol Alt",
        ["Left Arrow"] = "Sol Ok",
        ["Left Command"] = "Sol Komut",
        ["Left Control"] = "Sol Ctrl",
        ["Left Shift"] = "Sol Shift",
        ["Left Windows"] = "Sol Windows",
        ["Numlock"] = "Num Lock",
        ["Page Down"] = "Sayfa Aşağı",
        ["Page Up"] = "Sayfa Yukarı",
        ["Pause"] = "Duraklat",
        ["Return"] = "Enter",
        ["Right Alt"] = "Sağ Alt",
        ["Right Arrow"] = "Sağ Ok",
        ["Right Command"] = "Sağ Komut",
        ["Right Control"] = "Sağ Ctrl",
        ["Right Shift"] = "Sağ Shift",
        ["Right Windows"] = "Sağ Windows",
        ["Space"] = "Boşluk",
        ["Up Arrow"] = "Yukarı Ok",
    };

    private static readonly HashSet<string> Seen = new(StringComparer.Ordinal);

    public static string Translate(TMP_Text owner, string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        if (Map.TryGetValue(s, out var tr)) return tr;

        // Keypad görevi notu: "today's code:\r\n36738" → "Günün kodu:\r\n36738"
        const string todays = "today's code:";
        if (s.StartsWith(todays, StringComparison.OrdinalIgnoreCase))
            return "Günün kodu:" + s.Substring(todays.Length);

        // "Cmd + Shift + Left Windows" gibi birleşik tuşlar
        if (s.Contains(" + "))
        {
            var parts = s.Split(new[] { " + " }, StringSplitOptions.None);
            bool any = false;
            for (int i = 0; i < parts.Length; i++)
                if (Map.TryGetValue(parts[i], out var t2)) { parts[i] = t2; any = true; }
            if (any) return string.Join(" + ", parts);
        }

        const string inUse = " is already in use. Do you want to replace it?";
        if (s.EndsWith(inUse, StringComparison.Ordinal))
        {
            var key = s.Substring(0, s.Length - inUse.Length);
            if (Map.TryGetValue(key, out var k2)) key = k2;
            return key + " zaten kullanımda. Yerine yenisi atansın mı?";
        }

        const string pressPrefix = "Press a key to assign it to ";
        const string pressSuffix = ". Modifier keys may also be used. To assign a modifier key alone, hold it down for 1 second.";
        if (s.StartsWith(pressPrefix, StringComparison.Ordinal) && s.EndsWith(pressSuffix, StringComparison.Ordinal))
        {
            var act = s.Substring(pressPrefix.Length, s.Length - pressPrefix.Length - pressSuffix.Length);
            if (Map.TryGetValue(act, out var a2)) act = a2;
            return act + " için bir tuşa bas. Ctrl, Shift gibi tuşlar da kullanılabilir. Tek başına bir ek tuş atamak için onu 1 saniye basılı tut.";
        }

        // Sadece tuş atamaları ekranındaki bilinmeyen yazıları kaydet (bir kez)
        if (s.Length > 2 && Seen.Count < 3000 && Seen.Add(s))
        {
            try
            {
                if (owner != null && owner.GetComponentInParent<Rewired.UI.ControlMapper.ControlMapper>() != null)
                    Plugin.Logger.LogInfo($"[DIAG-T] '{s}'");
            }
            catch { }
        }
        return s;
    }
}

[HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.text), MethodType.Setter)]
internal static class ControlMapperTextPatch
{
    public static void Prefix(TMP_Text __instance, ref string value) => value = ControlMapperText.Translate(__instance, value);
}
