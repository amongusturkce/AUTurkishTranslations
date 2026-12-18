using System;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace AUTurkishTranslations.Patches;

/// <summary>İstanbul (Beta) seçiliyken ve oda yokken, oda listesinin ortasında bilgi yazısı gösterir.</summary>
internal static class IstanbulEmptyNote
{
    private const string Text =
        "<size=130%><b>İstanbul sunucumuz açıldı!</b></size>\n\n" +
        "Oda kurarken İstanbul (Beta) bölgesini seçip\ndüşük ping ile Türk oyuncularla oynayabilirsin.";

    private static GameObject _note;
    private static bool _noGames;

    public static void OnList(FindAGameManager m, int count)
    {
        _noGames = count == 0;
        Refresh(m);
    }

    public static void Refresh(FindAGameManager m)
    {
        try
        {
            bool show = _noGames && LanguageLabelHelper.IsIstanbulSelected();
            if (show) show = !AnyContainerActive(m);
            if (show && m.filterPopUp != null && m.filterPopUp.gameObject.activeInHierarchy) show = false;

            if (!show)
            {
                if (_note != null) _note.SetActive(false);
                return;
            }

            if (_note == null && !Create(m)) return;
            if (!_note.activeSelf) _note.SetActive(true);
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning("Istanbul note failed: " + ex.Message);
        }
    }

    private static bool AnyContainerActive(FindAGameManager m)
    {
        var arr = m.gameContainers;
        if (arr == null) return false;
        foreach (var c in arr)
            if (c != null && c.gameObject.activeInHierarchy) return true;
        return false;
    }

    private static bool Create(FindAGameManager m)
    {
        var src = m.matchesFoundText;
        if (src == null) return false;

        var go = UnityEngine.Object.Instantiate(src.gameObject, m.transform);
        go.name = "AutIstanbulNote";
        foreach (var tr in go.GetComponents<TextTranslatorTMP>())
            UnityEngine.Object.Destroy(tr);

        var t = go.GetComponent<TextMeshPro>();
        t.text = Text;
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = true;
        t.richText = true;
        t.rectTransform.sizeDelta = new Vector2(11f, 4f);
        t.sortingOrder = src.sortingOrder + 5;

        // Ekranın ortasına (liste alanı) yerleştir
        var cam = Camera.main;
        if (cam != null)
        {
            var p = cam.ViewportToWorldPoint(new Vector3(0.48f, 0.52f, Mathf.Abs(cam.transform.position.z)));
            go.transform.position = new Vector3(p.x, p.y, src.transform.position.z);
        }
        _note = go;
        return true;
    }
}

[HarmonyPatch(typeof(FindAGameManager), nameof(FindAGameManager.HandleList))]
internal static class FindAGameHandleListPatch
{
    public static void Postfix(FindAGameManager __instance,
        HttpMatchmakerManager.FindGamesListFilteredResponse response)
    {
        int count = response?.Games?.Count ?? 0;
        IstanbulEmptyNote.OnList(__instance, count);
    }
}

[HarmonyPatch(typeof(FindAGameManager), nameof(FindAGameManager.Update))]
internal static class FindAGameUpdatePatch
{
    private static float _next;
    public static void Postfix(FindAGameManager __instance)
    {
        if (Time.unscaledTime < _next) return;
        _next = Time.unscaledTime + 0.15f;
        IstanbulEmptyNote.Refresh(__instance);
    }
}
