using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Assets.InnerNet;
using BepInEx;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;

namespace AUTurkishTranslations.Patches;

internal static class NewsLoader
{
    public const string FeedUrl = "https://amongusturkce-website.vercel.app/haberler.json";

    internal sealed class NewsItem
    {
        public int Number;
        public string Date = "";
        public string ShortTitle = "";
        public string Title = "";
        public string SubTitle = "";
        public string Text = "";
        public bool Pinned;
    }

    private static Task<List<NewsItem>> _loadTask;
    public static volatile string HeaderTitle = "AU: Türkçe Haberleri";
    public static volatile bool Ready;

    private static string CachePath => Path.Combine(Paths.ConfigPath, "AUTurkishNews.cache.json");

    public static void Start()
    {
        _loadTask = Task.Run(FetchAsync);
    }

    private static async Task<List<NewsItem>> FetchAsync()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("AUTurkishTranslations/" + Plugin.Version);
            string json = await http.GetStringAsync(FeedUrl).ConfigureAwait(false);
            var list = Parse(json);
            if (list.Count > 0)
            {
                try { File.WriteAllText(CachePath, json, new UTF8Encoding(false)); } catch { }
                return list;
            }
        }
        catch { }

        try
        {
            if (File.Exists(CachePath))
                return Parse(File.ReadAllText(CachePath, Encoding.UTF8));
        }
        catch { }

        return new List<NewsItem>();
    }

    private static string ReadString(JsonElement el, string prop)
    {
        return el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() ?? ""
            : "";
    }

    private static List<NewsItem> Parse(string json)
    {
        var result = new List<NewsItem>();
        using var doc = JsonDocument.Parse(json);

        string header = ReadString(doc.RootElement, "ust_baslik");
        if (!string.IsNullOrWhiteSpace(header))
            HeaderTitle = header.Trim();

        if (!doc.RootElement.TryGetProperty("haberler", out var arr) || arr.ValueKind != JsonValueKind.Array)
            return result;

        foreach (var h in arr.EnumerateArray())
        {
            if (!h.TryGetProperty("numara", out var num) || num.ValueKind != JsonValueKind.Number)
                continue;

            var item = new NewsItem
            {
                Number = num.GetInt32(),
                Date = ReadString(h, "tarih"),
                ShortTitle = ReadString(h, "kisa_baslik"),
                Title = ReadString(h, "baslik"),
                SubTitle = ReadString(h, "alt_baslik"),
                Text = ReadString(h, "metin"),
                Pinned = h.TryGetProperty("sabit", out var pin) && pin.ValueKind == JsonValueKind.True
            };

            if (string.IsNullOrEmpty(item.ShortTitle))
                item.ShortTitle = item.Title;

            if (item.Number > 0 && !string.IsNullOrEmpty(item.Title))
                result.Add(item);
        }

        result.Sort((a, b) => b.Number.CompareTo(a.Number));
        if (result.Count > 0) Ready = true;
        return result;
    }

    public static List<NewsItem> Get()
    {
        var task = _loadTask;
        if (task == null) return null;
        try
        {
            if (!task.IsCompleted && !task.Wait(TimeSpan.FromSeconds(3))) return null;
            return task.Result;
        }
        catch
        {
            return null;
        }
    }

    private static string ToIsoDate(string raw)
    {
        if (DateTime.TryParse(raw, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var dt))
            return dt.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
        return raw;
    }

    public static string FormatTurkishDate(string iso)
    {
        if (DateTime.TryParse(iso, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var dt))
            return dt.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        return null;
    }

    public static Il2CppReferenceArray<Announcement> ToArray(List<NewsItem> list, uint lang)
    {
        var arr = new Il2CppReferenceArray<Announcement>(list.Count);
        for (int i = 0; i < list.Count; i++)
        {
            var h = list[i];
            var a = new Announcement
            {
                Id = "aut-" + h.Number,
                Number = h.Number,
                Language = lang,
                Date = ToIsoDate(h.Date),
                ShortTitle = h.ShortTitle,
                Title = h.Title,
                SubTitle = h.SubTitle,
                Text = h.Text,
                PinState = h.Pinned
            };
            arr[i] = a;
        }
        return arr;
    }

    public static bool IsHeaderText(TMP_Text t)
    {
        return t != null && t.gameObject.name == "Title_Text" &&
               t.transform.parent != null && t.transform.parent.name == "Header";
    }

    public static void UpdateHeader(AnnouncementPopUp popup)
    {
        if (!Ready || popup == null) return;
        foreach (var t in popup.GetComponentsInChildren<TMP_Text>(true))
        {
            if (IsHeaderText(t) && t.text != HeaderTitle)
                t.text = HeaderTitle;
        }
    }
}

[HarmonyPatch(typeof(AmongUs.Data.Player.PlayerAnnouncementData), nameof(AmongUs.Data.Player.PlayerAnnouncementData.SetAnnouncements))]
internal static class NewsSetAnnouncementsPatch
{
    public static void Prefix(ref Il2CppReferenceArray<Announcement> aRange)
    {
        try
        {
            var list = NewsLoader.Get();
            if (list == null || list.Count == 0) return;

            uint lang = 0;
            if (aRange != null && aRange.Length > 0 && aRange[0] != null)
                lang = aRange[0].Language;

            aRange = NewsLoader.ToArray(list, lang);
        }
        catch { }
    }
}

[HarmonyPatch(typeof(AnnouncementPanel), nameof(AnnouncementPanel.SetUp))]
internal static class NewsPanelDatePatch
{
    public static void Postfix(AnnouncementPanel __instance, Announcement announcement)
    {
        try
        {
            if (!NewsLoader.Ready || announcement == null || __instance?.DateText == null) return;
            var d = NewsLoader.FormatTurkishDate(announcement.Date);
            if (d != null) __instance.DateText.text = d;
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(NewsPanelDatePatch), ex); }
    }
}

[HarmonyPatch(typeof(AnnouncementPopUp), nameof(AnnouncementPopUp.UpdateAnnouncementText))]
internal static class NewsPopupTextPatch
{
    public static void Postfix(AnnouncementPopUp __instance)
    {
        try
        {
            if (!NewsLoader.Ready || __instance == null) return;
            OzelGunlerDavranis.HaberKaydet(__instance);
            NewsLoader.UpdateHeader(__instance);
            if (__instance.DateString != null && __instance.selectedPanel != null)
            {
                var d = NewsLoader.FormatTurkishDate(__instance.selectedPanel.announcement.Date);
                if (d != null) __instance.DateString.text = d;
            }
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(NewsPopupTextPatch), ex); }
    }
}

[HarmonyPatch(typeof(AnnouncementPopUp), nameof(AnnouncementPopUp.CreateAnnouncementList))]
internal static class NewsPopupListPatch
{
    public static void Postfix(AnnouncementPopUp __instance)
    {
        try
        {
            OzelGunlerDavranis.HaberKaydet(__instance);
            NewsLoader.UpdateHeader(__instance);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(NewsPopupListPatch), ex); }
    }
}

[HarmonyPatch(typeof(TextTranslatorTMP), nameof(TextTranslatorTMP.ResetText))]
internal static class NewsHeaderTextPatch
{
    public static void Postfix(TextTranslatorTMP __instance)
    {
        try
        {
            if (!NewsLoader.Ready || __instance == null) return;
            var t = __instance.GetComponent<TextMeshPro>();
            if (!NewsLoader.IsHeaderText(t)) return;

            for (var p = t.transform.parent; p != null; p = p.parent)
            {
                if (p.name.IndexOf("Announcement", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    t.text = NewsLoader.HeaderTitle;
                    break;
                }
            }
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(NewsHeaderTextPatch), ex); }
    }
}
