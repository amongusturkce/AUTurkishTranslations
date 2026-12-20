using System.Diagnostics;
using UnityEngine;

namespace AUTurkishTranslations.Patches;

/// <summary>
/// GEÇİCİ performans ölçümü (yayından önce Acik=false yapılacak): modun her karede harcadığı süreyi toplar,
/// 30 saniyede bir kayda "[PERF]" satırı yazar (ortalama ve en yüksek kare maliyeti, mikrosaniye).
/// </summary>
internal static class Olcum
{
    internal const bool Acik = false;
    private static readonly Stopwatch _sw = Stopwatch.StartNew();
    private static long _cagri, _kareToplam, _kareMax, _buKare, _sonKareNo = -1, _kareSayisi;
    private static float _sonYazim;

    private static string Dagilim(double us)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < _parca.Length; i++) if (_parca[i] > 0) sb.Append(Adlar[i]).Append('=').Append((_parca[i] * us / System.Math.Max(1, _kareSayisi)).ToString("F1")).Append(' ');
        return sb.ToString();
    }

    private static int _uzunKayit;
    /// <summary>Tek seferde 2 ms'yi geçen işleri kayda yazar (takılma avı).</summary>
    internal static void Uzun(long bas, string ad)
    {
        if (!Acik) return;
        double ms = (_sw.ElapsedTicks - bas) * 1000.0 / Stopwatch.Frequency;
        if (ms >= 2.0 && _uzunKayit < 300) { _uzunKayit++; Plugin.Logger.LogInfo($"[PERF-UZUN] {ad} {ms:F1} ms t={Time.unscaledTime:F1}"); }
    }

    internal static long Basla() => Acik ? _sw.ElapsedTicks : 0;

    private static readonly long[] _parca = new long[8];
    internal static readonly string[] Adlar = { "OzelUpdate", "OzelLate", "TurkYazi", "BuyukHarf", "TusYazi", "Font", "Koru", "x" };
    internal static void Bitir(long bas, int parca = 7)
    {
        if (!Acik) return;
        long d = _sw.ElapsedTicks - bas; _cagri++; _parca[parca] += d;
        long kare = Time.frameCount;
        if (kare != _sonKareNo)
        {
            if (_sonKareNo >= 0) { _kareToplam += _buKare; if (_buKare > _kareMax) _kareMax = _buKare; _kareSayisi++; }
            _sonKareNo = kare; _buKare = 0;
        }
        _buKare += d;
        if (Time.unscaledTime - _sonYazim >= 30f && _kareSayisi > 0)
        {
            double us = 1e6 / Stopwatch.Frequency;
            Plugin.Logger.LogInfo($"[PERF] {_kareSayisi} kare: ort {_kareToplam * us / _kareSayisi:F1} µs/kare, en yüksek {_kareMax * us:F0} µs, {(double)_cagri / _kareSayisi:F1} çağrı/kare, sahne={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name} {OzelGunlerDavranis.ListeBilgi()} | {Dagilim(us)}");
            System.Array.Clear(_parca, 0, _parca.Length);
            _sonYazim = Time.unscaledTime; _kareToplam = 0; _kareMax = 0; _kareSayisi = 0; _cagri = 0;
        }
    }
}
