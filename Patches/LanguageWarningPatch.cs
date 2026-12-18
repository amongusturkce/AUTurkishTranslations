using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AUTurkishTranslations.Patches;

internal static class LanguageWarning
{
    public static bool Bypass;
    private static GameObject _root;

    private const string Title = "Emin misin?";
    private const string Message =
        "Türkçe yamayı kurmuşsun ama dili değiştiriyorsun, bu biraz… ilginç.\n\n" +
        "Bu dilde bazı yerler bozuk görünebilir.";
    private const string KeepLabel = "Türkçe Kalsın";
    private const string ChangeLabel = "Yine de Değiştir";

    public static bool Show(LanguageSetter setter, LanguageButton selected)
    {
        try
        {
            var menu = UnityEngine.Object.FindObjectOfType<OptionsMenuBehaviour>();
            var tou = menu != null ? menu.transform.Find("DataTab/TermsOfUse") : null;
            var col = tou != null ? tou.GetComponent<BoxCollider2D>() : null;
            var srcText = tou != null ? tou.GetComponentInChildren<TextMeshPro>(true) : null;
            if (menu == null || tou == null || col == null || srcText == null) return false;

            if (_root != null) UnityEngine.Object.Destroy(_root);

            float bw = col.size.x * tou.localScale.x;
            float bh = col.size.y * tou.localScale.y;
            float W = bw * 1.55f, H = bh * 5.4f;

            _root = new GameObject("AutLangWarn");
            _root.layer = menu.gameObject.layer;
            _root.transform.SetParent(menu.transform, false);
            _root.transform.localPosition = new Vector3(0f, 0f, -12f);

            // Tıklamaları engelleyen görünmez engel (düğme kopyası, çizimi kapalı)
            var blocker = MakeButton(tou, _root.transform, "Blocker", Vector3.zero, null, null);
            blocker.transform.localScale = new Vector3(W / bw * 1.05f, H / bh * 1.05f, 1f);
            var rollover = blocker.GetComponent<ButtonRolloverHandler>();
            if (rollover != null) UnityEngine.Object.Destroy(rollover);
            foreach (var t in blocker.GetComponentsInChildren<TextMeshPro>(true)) t.gameObject.SetActive(false);
            foreach (var sr in blocker.GetComponentsInChildren<SpriteRenderer>(true)) sr.enabled = false;

            var refSr = tou.GetComponentInChildren<SpriteRenderer>(true);
            MakeQuad(_root.transform, "Border", W + bh * 0.12f, H + bh * 0.12f, Color.white, new Vector3(0f, 0f, 0.02f), refSr, 200);
            MakeQuad(_root.transform, "Panel", W, H, Color.black, new Vector3(0f, 0f, 0.01f), refSr, 201);

            MakeText(srcText, _root.transform, "Title", Title, new Vector3(0f, H * 0.34f, -1f),
                W * 0.9f, bh * 1.2f, 1.0f, true);
            MakeText(srcText, _root.transform, "Msg", Message, new Vector3(0f, H * 0.04f, -1f),
                W * 0.9f, H * 0.42f, 0.8f, false);

            float s = 0.6f;
            var keep = MakeButton(tou, _root.transform, "Keep", new Vector3(-bw * 0.37f, -H * 0.34f, -1f), KeepLabel,
                () => Close());
            var change = MakeButton(tou, _root.transform, "Change", new Vector3(bw * 0.37f, -H * 0.34f, -1f), ChangeLabel,
                () =>
                {
                    Close();
                    Bypass = true;
                    try { setter.SetLanguage(selected); }
                    finally { Bypass = false; }
                });
            keep.transform.localScale = new Vector3(s, s, 1f);
            change.transform.localScale = new Vector3(s, s, 1f);
            Raise(keep, 210, 20);
            Raise(change, 210, 20);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning("Language warning failed: " + ex.Message);
            return false;
        }
    }

    private static Sprite _px;

    private static void MakeQuad(Transform parent, string name, float w, float h, Color color, Vector3 pos,
        SpriteRenderer reference, int order)
    {
        if (_px == null)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color32[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(cols);
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            UnityEngine.Object.DontDestroyOnLoad(tex);
            _px = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            UnityEngine.Object.DontDestroyOnLoad(_px);
        }

        var go = new GameObject(name);
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(w, h, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _px;
        sr.color = color;
        if (reference != null)
        {
            sr.sharedMaterial = reference.sharedMaterial;
            sr.sortingLayerID = reference.sortingLayerID;
        }
        sr.sortingOrder = order;
    }

    private static void Close()
    {
        if (_root != null) UnityEngine.Object.Destroy(_root);
        _root = null;
    }

    private static GameObject MakeButton(Transform src, Transform parent, string name, Vector3 pos, string label, Action onClick)
    {
        var go = UnityEngine.Object.Instantiate(src.gameObject, parent);
        go.name = name;
        go.SetActive(true);
        go.transform.localPosition = pos;
        foreach (var tr in go.GetComponentsInChildren<TextTranslatorTMP>(true)) UnityEngine.Object.Destroy(tr);

        var tmp = go.GetComponentInChildren<TextMeshPro>(true);
        if (tmp != null && label != null)
        {
            float size = tmp.fontSize;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMax = size;
            tmp.fontSizeMin = size * 0.5f;
            tmp.enableWordWrapping = false;
            tmp.text = label;
        }

        var pb = go.GetComponent<PassiveButton>();
        if (pb != null)
        {
            pb.OnClick = new Button.ButtonClickedEvent();
            if (onClick != null) pb.OnClick.AddListener((UnityAction)onClick);
        }
        return go;
    }

    private static void MakeText(TextMeshPro src, Transform parent, string name, string text, Vector3 pos,
        float width, float height, float sizeFactor, bool bold)
    {
        var go = UnityEngine.Object.Instantiate(src.gameObject, parent);
        go.name = name;
        go.SetActive(true);
        foreach (var tr in go.GetComponents<TextTranslatorTMP>()) UnityEngine.Object.Destroy(tr);

        var t = go.GetComponent<TextMeshPro>();
        float size = src.fontSize;
        t.text = text;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = true;
        t.enableAutoSizing = true;
        t.fontSizeMax = size * sizeFactor;
        t.fontSizeMin = size * 0.3f;
        t.rectTransform.sizeDelta = new Vector2(width, height);

        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        t.sortingOrder += 230;
    }

    private static void Raise(GameObject go, int spriteOrder, int textExtra)
    {
        foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
            sr.sortingOrder += spriteOrder;
        foreach (var t in go.GetComponentsInChildren<TextMeshPro>(true))
            t.sortingOrder += spriteOrder + 20 + textExtra;
    }
}

[HarmonyPatch(typeof(LanguageSetter), nameof(LanguageSetter.SetLanguage))]
internal static class LanguageSetterWarningPatch
{
    public static bool Prefix(LanguageSetter __instance, LanguageButton selected)
    {
        if (LanguageWarning.Bypass) return true;
        if (selected == null || selected.Language == null) return true;
        if (selected.Language.languageID == SupportedLangs.English) return true; // Türkçe slot

        return !LanguageWarning.Show(__instance, selected);
    }
}
