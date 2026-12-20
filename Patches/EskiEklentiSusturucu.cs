using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace AUTurkishTranslations.Patches;

// Eski AutCeviriDuzeltme.dll / AutModDamga.dll silinemediğinde (yüklü DLL kilitli; MSIX'te WindowsApps yolu yazmaya kapalı)
// Harmony yamalarını geri alır, böylece ayarlar sekmesini ikinci kez kurmazlar.
public class EskiEklentiSusturucu : MonoBehaviour
{
    private static readonly string[] Eskiler = { "AutCeviriDuzeltme", "AutModDamga" };
    private int _kare;

    private void Update()
    {
        if (++_kare != 3) return; // tüm eklentiler yüklendikten sonra bir kez
        try
        {
            int n = 0;
            var h = new Harmony("aut.eski.susturucu");
            foreach (var asil in Harmony.GetAllPatchedMethods().ToList())
            {
                var info = Harmony.GetPatchInfo(asil);
                if (info == null) continue;
                foreach (var p in info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Concat(info.Finalizers).ToList())
                {
                    var ad = p.PatchMethod?.DeclaringType?.Assembly?.GetName()?.Name;
                    if (ad == null || Array.IndexOf(Eskiler, ad) < 0) continue;
                    h.Unpatch(asil, p.PatchMethod);
                    n++;
                }
            }
            foreach (var mb in FindObjectsOfType<MonoBehaviour>())
            {
                var ad = mb?.GetType().Assembly.GetName().Name;
                if (ad != null && Array.IndexOf(Eskiler, ad) >= 0) { Destroy(mb); n++; }
            }
            if (n > 0) Plugin.Logger.LogInfo("Eski eklenti etkisizlestirildi: " + n + " yama/bilesen.");
        }
        catch (Exception ex) { Plugin.Logger.LogWarning("Eski eklenti susturucu: " + ex.Message); }
        enabled = false;
    }
}
