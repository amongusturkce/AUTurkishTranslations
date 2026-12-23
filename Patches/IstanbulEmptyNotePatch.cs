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
    private static Vector3? _localPos; // kapsayıcıya göre sabit konum (animasyon bittiğinde bir kez hesaplanır)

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

            if (_note == null && !Create(m)) { if (_note != null) _note.SetActive(false); return; }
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

        var parent = m.container != null ? m.container : m.transform;

        // Kapsayıcıya göre konumu, ekran kayma animasyonu bittiğinde bir kez hesapla
        if (_localPos == null)
        {
            if (m.animating) return false; // animasyon sürerken bekle
            var cam0 = Camera.main;
            if (cam0 == null) return false;
            var w = cam0.ViewportToWorldPoint(new Vector3(0.47f, 0.45f, Mathf.Abs(cam0.transform.position.z)));
            _localPos = parent.InverseTransformPoint(new Vector3(w.x, w.y, src.transform.position.z));
        }

        var go = UnityEngine.Object.Instantiate(src.gameObject, parent);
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
        go.transform.localPosition = _localPos.Value;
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
        try
        {
            int count = response?.Games?.Count ?? 0;
            IstanbulEmptyNote.OnList(__instance, count);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(FindAGameHandleListPatch), ex); }
    }
}

[HarmonyPatch(typeof(FindAGameManager), nameof(FindAGameManager.Update))]
internal static class FindAGameUpdatePatch
{
    private static float _next;
    public static void Postfix(FindAGameManager __instance)
    {
        try
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.15f;
            IstanbulEmptyNote.Refresh(__instance);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(FindAGameUpdatePatch), ex); }
    }
}
