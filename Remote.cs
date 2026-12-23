using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using BepInEx;

namespace AUTurkishTranslations;

/// <summary>
/// 1) Sessiz güncelleyiciyi tetikler (Windows): uygulamanın kurduğu "AU Turkce Ceviri Sessiz Guncelleme" görevini
///    oyun açılınca başlatır. Görev yoksa hiçbir şey olmaz.
/// 2) Güncelleme gerektirmeyen yazı düzeltmeleri: sitedeki duzeltmeler.json ("metinler" bölümü) önbelleğe alınır
///    ve bir sonraki açılışta çeviri tablosunun üzerine uygulanır. Siteye ulaşılamazsa oyun etkilenmez.
/// </summary>
internal static class Remote
{
    private const string SiteUrl = "https://amongusturkce-website.vercel.app/duzeltmeler.json";
    private const int MaxFile = 1024 * 1024;
    private static string CachePath => Path.Combine(Paths.ConfigPath, "AutDuzeltmeler.onbellek.json");

    /// <summary>Sitedeki duzeltmeler.json'da "yas": true ise ana menüde yas logosu gösterilir (milli yas günleri).</summary>
    public static volatile bool Yas;

    /// <summary>Sitedeki "oyun_surumleri" listesi: yeni oyun sürümü eldeki yamayla da sorunsuzsa uyarı çıkmasın diye.</summary>
    public static volatile string[] DestekliOyunlar = Array.Empty<string>();

    public static void Start()
    {
        try { ApplyCache(); }
        catch (Exception ex) { Plugin.Logger.LogWarning("Duzeltmeler: onbellek okunamadi: " + ex.Message); }

        Task.Run(Download);
        Task.Run(TriggerUpdater);
    }

    private static void ApplyCache()
    {
        if (!File.Exists(CachePath)) return;
        var text = File.ReadAllText(CachePath, Encoding.UTF8);
        Yas = YasMi(text);
        DestekliOyunlar = OyunSurumleri(text);
        if (Yas) Plugin.Logger.LogInfo("Duzeltmeler: milli yas acik.");
        var fixes = Parse(text);
        foreach (var kv in fixes) TurkishData.Strings[kv.Key] = kv.Value;
        if (fixes.Count > 0) Plugin.Logger.LogInfo($"Duzeltmeler: onbellekten {fixes.Count} metin uygulandi.");
    }

    private static async Task Download()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("AmongUsTurkce-Eklenti/" + Plugin.Version);
            var json = await http.GetStringAsync(SiteUrl + "?v=" + DateTime.UtcNow.ToString("yyyyMMddHH")).ConfigureAwait(false);
            if (json.Length > MaxFile) throw new InvalidDataException("dosya cok buyuk");
            var fixes = Parse(json); // bozuksa burada hata verir, önbelleğe yazılmaz
            DestekliOyunlar = OyunSurumleri(json);
            File.WriteAllText(CachePath, json, new UTF8Encoding(false));
            Plugin.Logger.LogInfo($"Duzeltmeler: siteden alindi ({fixes.Count} metin; sonraki acilista uygulanir).");
        }
        catch (Exception ex) { Plugin.Logger.LogInfo("Duzeltmeler: siteye ulasilamadi (" + ex.Message + ")."); }
    }

    private static string[] OyunSurumleri(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object ||
                !doc.RootElement.TryGetProperty("oyun_surumleri", out var l) || l.ValueKind != JsonValueKind.Array)
                return Array.Empty<string>();
            var s = new List<string>();
            foreach (var e in l.EnumerateArray())
                if (e.ValueKind == JsonValueKind.String && Version.TryParse(e.GetString(), out _)) s.Add(e.GetString());
            return s.ToArray();
        }
        catch { return Array.Empty<string>(); }
    }

    private static bool YasMi(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object &&
                   doc.RootElement.TryGetProperty("yas", out var y) && y.ValueKind == JsonValueKind.True;
        }
        catch { return false; }
    }

    private static Dictionary<string, string> Parse(string json)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Object ||
            !doc.RootElement.TryGetProperty("metinler", out var sec) || sec.ValueKind != JsonValueKind.Object)
            return result;

        foreach (var p in sec.EnumerateObject())
        {
            if (result.Count >= 5000) break;
            if (p.Value.ValueKind != JsonValueKind.String) continue;
            var key = p.Name?.Trim();
            var val = Clean(p.Value.GetString(), 1000);
            if (string.IsNullOrEmpty(key) || key.Length > 200 || val == null) continue;
            result[key] = val;
        }
        return result;
    }

    private static string Clean(string s, int max)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
        {
            if (char.IsControl(c) && c != '\n') continue;
            sb.Append(c);
        }
        var t = sb.ToString().Trim();
        if (t.Length == 0) return null;
        return t.Length > max ? t.Substring(0, max) : t;
    }

    private static void TriggerUpdater()
    {
        try
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return;
            var psi = new System.Diagnostics.ProcessStartInfo("schtasks.exe",
                "/Run /TN \"AU Turkce Ceviri Sessiz Guncelleme\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var p = System.Diagnostics.Process.Start(psi);
            if (p == null) return;
            p.StandardOutput.ReadToEnd();
            p.StandardError.ReadToEnd();
            p.WaitForExit(15000);
            Plugin.Logger.LogInfo("Sessiz guncelleyici: " + (p.HasExited && p.ExitCode == 0 ? "tetiklendi." : "gorev yok ya da baslatilamadi."));
        }
        catch (Exception ex) { Plugin.Logger.LogInfo("Sessiz guncelleyici tetiklenemedi: " + ex.Message); }
    }
}
