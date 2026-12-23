using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace AUTurkishTranslations;

/// <summary>
/// Oyun güncellenince yama tümden durmasın: her bağlantı ayrı kurulur. Oyunda yeri değişmiş ya da
/// silinmiş olanlar atlanır ve kayda yazılır; kalanlar çalışır, yeni gelen yazılar İngilizce kalır.
/// </summary>
internal static class Guvenli
{
    private static readonly HashSet<string> _yazilan = new();

    /// <summary>Aynı hata kayda bir kez yazılır (her karede çalışan yerler kaydı şişirmesin).</summary>
    public static void Hata(string yer, Exception ex)
    {
        if (_yazilan.Add(yer)) Plugin.Logger?.LogWarning($"[GUVENLI] {yer}: {ex.GetType().Name}: {ex.Message}");
    }

    public static void Dene(string yer, Action is_)
    {
        try { is_(); } catch (Exception ex) { Hata(yer, ex); }
    }

    public static void HepsiniKur(Harmony harmony)
    {
        int toplam = 0;
        var atlanan = new List<string>();
        foreach (var tip in AccessTools.GetTypesFromAssembly(typeof(Guvenli).Assembly))
        {
            string ad = tip.Name;
            try
            {
                if (!tip.GetCustomAttributesData().Any(a => a.AttributeType == typeof(HarmonyPatch))) continue;
                toplam++;
                // Olmayan bir üyeye dokunan metot ilk çalıştığında patlar ve oyunun kendi işini de yarıda keser;
                // baştan derletilir, derlenmiyorsa hiç bağlanmaz.
                foreach (var m in tip.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (!m.ContainsGenericParameters) RuntimeHelpers.PrepareMethod(m.MethodHandle);
                harmony.CreateClassProcessor(tip).Patch();
            }
            catch (Exception ex)
            {
                atlanan.Add(ad);
                Hata(ad, ex.InnerException ?? ex);
            }
        }
        Plugin.Logger.LogInfo($"[GUVENLI] {toplam - atlanan.Count}/{toplam} bağlantı kuruldu, {harmony.GetPatchedMethods().Count()} yer." +
                              (atlanan.Count > 0 ? " Atlanan: " + string.Join(", ", atlanan) : ""));
    }
}
