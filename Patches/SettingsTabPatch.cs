using System;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AUTurkishTranslations.Patches;

internal static class SettingsTabHelper
{
    public const string TelegramUrl = "https://t.me/amongusturkce";
    public const string WebsiteUrl = "https://amongusturkce-website.vercel.app";
    public const string TelegramLabel = "Telegram Kanalımız";
    public const string WebsiteLabel = "Web Sitemiz";
    private const string QuickChatNote =
        "Not: Hızlı sohbetten gönderdiğiniz mesajlar, yaması olmayan oyunculara İngilizce görünür. " +
        "Onların hızlı sohbetle gönderdiği mesajlar ise size Türkçe görünür.";

    private static Sprite _iconSprite;

    public static bool IsInOptionsMenu(Transform t)
    {
        for (var p = t; p != null; p = p.parent)
        {
            if (p.GetComponent<OptionsMenuBehaviour>() != null) return true;
        }
        return false;
    }

    public static Sprite GetIconSprite()
    {
        if (_iconSprite != null) return _iconSprite;

        var asm = Assembly.GetExecutingAssembly();
        using var stream = asm.GetManifestResourceStream("AUTurkishTranslations.icon.png");
        if (stream == null) return null;

        byte[] bytes = new byte[stream.Length];
        int read = 0;
        while (read < bytes.Length)
        {
            int n = stream.Read(bytes, read, bytes.Length - read);
            if (n <= 0) break;
            read += n;
        }

        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.name = "AUTurkishIcon";
        if (!ImageConversion.LoadImage(tex, bytes, false))
            return null;

        tex.filterMode = FilterMode.Bilinear;
        UnityEngine.Object.DontDestroyOnLoad(tex);

        var sprite = Sprite.Create(
            tex,
            new Rect(0, 0, tex.width, tex.height),
            new Vector2(0.5f, 0.5f),
            100f);
        sprite.name = "AUTurkishIconSprite";
        UnityEngine.Object.DontDestroyOnLoad(sprite);
        _iconSprite = sprite;
        return sprite;
    }

    public static void HideLanguageRow(Transform root)
    {
        if (root == null) return;
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(false))
        {
            if (t == null) continue;
            string s = t.text;
            if (s != "English" && s != "Türkçe") continue;

            Transform btn = t.transform;
            for (var p = t.transform; p != null && p != root; p = p.parent)
            {
                if (p.GetComponent<PassiveButton>() != null || p.GetComponent<Collider2D>() != null)
                {
                    btn = p;
                    break;
                }
            }

            var row = btn.parent;
            btn.gameObject.SetActive(false);

            if (row != null)
            {
                foreach (var lbl in row.GetComponentsInChildren<TMP_Text>(false))
                {
                    if (lbl == null) continue;
                    var tt = lbl.GetComponent<TextTranslatorTMP>();
                    bool isLangLabel = lbl.text == "Dil" || lbl.text == "Language" ||
                        (tt != null && tt.TargetText.ToString().IndexOf("Language", StringComparison.Ordinal) >= 0);
                    if (isLangLabel)
                        lbl.gameObject.SetActive(false);
                }
            }
        }
    }

    public static void SetupDataTab(OptionsMenuBehaviour menu)
    {
        if (menu == null) return;
        var tab = menu.transform.Find("DataTab");
        if (tab == null) return;

        var twitch = tab.Find("TwitchLinkButton");
        if (twitch != null && twitch.gameObject.activeSelf)
            twitch.gameObject.SetActive(false);

        if (tab.Find("AutIcon") == null)
            CreateIcon(tab, twitch);

        if (tab.Find("AutRoleNamesBtn") == null)
            CreateRoleNamesButton(tab);

        if (tab.Find("AutLayoutDone") == null)
            CenterLayout(tab);
    }

    private static void CreateIcon(Transform tab, Transform twitch)
    {
        var pp = tab.Find("PrivacyPolicy");
        var tou = tab.Find("TermsOfUse");
        if (pp == null || tou == null) return;

        var src = twitch != null ? twitch.GetComponent<SpriteRenderer>() : null;
        if (src == null) src = pp.Find("Background")?.GetComponent<SpriteRenderer>();
        if (src == null) return;

        var ppCol = pp.GetComponent<BoxCollider2D>();
        var touCol = tou.GetComponent<BoxCollider2D>();
        if (ppCol == null || touCol == null) return;

        var iconSprite = GetIconSprite();
        if (iconSprite == null) return;

        float topY = pp.localPosition.y + (ppCol.offset.y + ppCol.size.y / 2f) * pp.localScale.y;
        float botY = tou.localPosition.y + (touCol.offset.y - touCol.size.y / 2f) * tou.localScale.y;
        float h = topY - botY;
        float centerX = pp.localPosition.x + ppCol.offset.x * pp.localScale.x;

        var go = new GameObject("AutIcon");
        go.layer = src.gameObject.layer;
        var t = go.transform;
        t.SetParent(tab, false);
        float scale = h / iconSprite.bounds.size.y;
        t.localPosition = new Vector3(centerX, topY + 0.78f * h, pp.localPosition.z - 1f);
        t.localScale = new Vector3(scale, scale, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = iconSprite;
        sr.sharedMaterial = src.sharedMaterial;
        sr.sortingLayerID = src.sortingLayerID;
        sr.sortingOrder = src.sortingOrder;
    }

    private static void CreateRoleNamesButton(Transform tab)
    {
        var pp = tab.Find("PrivacyPolicy");
        var tou = tab.Find("TermsOfUse");
        if (pp == null || tou == null) return;

        float step = pp.localPosition.y - tou.localPosition.y;
        var copy = UnityEngine.Object.Instantiate(tou.gameObject, tab);
        copy.name = "AutRoleNamesBtn";
        copy.transform.localPosition = new Vector3(tou.localPosition.x, tou.localPosition.y - step, tou.localPosition.z);

        foreach (var tr in copy.GetComponentsInChildren<TextTranslatorTMP>(true))
            UnityEngine.Object.Destroy(tr);

        var label = copy.GetComponentInChildren<TextMeshPro>(true);
        if (label != null)
        {
            float size = label.fontSize;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = size * 0.5f;
            label.enableWordWrapping = true;
            label.text = RoleNamesHelper.ButtonLabel();
        }

        var pb = copy.GetComponent<PassiveButton>();
        if (pb != null)
        {
            pb.OnClick = new Button.ButtonClickedEvent();
            pb.OnClick.AddListener((UnityAction)new Action(() =>
            {
                if (Plugin.EnglishRoleNames != null)
                {
                    Plugin.EnglishRoleNames.Value = !Plugin.EnglishRoleNames.Value;
                    TranslationHelper.Reset();
                    TranslationHelper.ApplyToCurrentLanguage();
                    if (label != null) label.text = RoleNamesHelper.ButtonLabel();
                }
            }));
        }
    }

    private static void CenterLayout(Transform tab)
    {
        string[] parts = { "PrivacyPolicy", "TermsOfUse", "AutIcon", "AutRoleNamesBtn" };
        foreach (var p in parts)
        {
            if (tab.Find(p) == null) return;
        }

        var pp = tab.Find("PrivacyPolicy");
        var tou = tab.Find("TermsOfUse");
        float step = pp.localPosition.y - tou.localPosition.y;

        foreach (var p in parts)
        {
            var t = tab.Find(p);
            t.localPosition += new Vector3(0f, step * 0.65f, 0f);
        }

        var icon = tab.Find("AutIcon");
        icon.localPosition += new Vector3(0f, step * 0.5f, 0f);

        CreateTitle(tab, pp, step);
        CreateNote(tab, tou, step);

        new GameObject("AutLayoutDone").transform.SetParent(tab, false);
    }

    private static void CreateTitle(Transform tab, Transform pp, float step)
    {
        var src = pp.GetComponentInChildren<TextMeshPro>(true);
        if (src == null) return;

        var go = UnityEngine.Object.Instantiate(src.gameObject, tab);
        go.name = "AutTitle";
        foreach (var tt in go.GetComponents<TextTranslatorTMP>())
            UnityEngine.Object.Destroy(tt);

        var t = go.GetComponent<TextMeshPro>();
        t.text = "AU: Türkçe Çeviri";
        t.fontStyle = FontStyles.Normal;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = false;

        go.transform.localPosition = new Vector3(pp.localPosition.x, pp.localPosition.y + step * 1.05f, pp.localPosition.z - 0.5f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        go.SetActive(true);
    }

    private static void CreateNote(Transform tab, Transform tou, float step)
    {
        var src = tou.GetComponentInChildren<TextMeshPro>(true);
        if (src == null) return;

        var go = UnityEngine.Object.Instantiate(src.gameObject, tab);
        go.name = "AutNote";
        foreach (var tt in go.GetComponents<TextTranslatorTMP>())
            UnityEngine.Object.Destroy(tt);

        var t = go.GetComponent<TextMeshPro>();
        float size = src.fontSize;
        t.text = QuickChatNote;
        t.fontStyle = FontStyles.Normal;
        t.color = new Color(0.78f, 0.78f, 0.78f, 1f);
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = true;
        t.enableAutoSizing = true;
        t.fontSizeMax = size * 0.62f;
        t.fontSizeMin = size * 0.3f;

        var rt = t.rectTransform;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x * 1.65f, rt.sizeDelta.y * 2.6f);

        go.transform.localPosition = new Vector3(tou.localPosition.x, tou.localPosition.y - step * 2.35f, tou.localPosition.z - 0.5f);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        go.SetActive(true);
    }
}

[HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.OpenPrivacyPolicy))]
internal static class OptionsTelegramButtonPatch
{
    public static bool Prefix()
    {
        try
        {
            Application.OpenURL(SettingsTabHelper.TelegramUrl);
            return false;
        }
        catch
        {
            return true;
        }
    }
}

[HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.OpenTermsOfUse))]
internal static class OptionsWebsiteButtonPatch
{
    public static bool Prefix()
    {
        try
        {
            Application.OpenURL(SettingsTabHelper.WebsiteUrl);
            return false;
        }
        catch
        {
            return true;
        }
    }
}

[HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Update))]
internal static class OptionsDataTabUpdatePatch
{
    public static void Postfix(OptionsMenuBehaviour __instance)
    {
        try
        {
            if (__instance == null) return;
            SettingsTabHelper.HideLanguageRow(__instance.transform);
            SettingsTabHelper.SetupDataTab(__instance);
        }
        catch { }
    }
}

[HarmonyPatch(typeof(TextTranslatorTMP), nameof(TextTranslatorTMP.ResetText))]
internal static class OptionsLinkLabelsPatch
{
    public static void Postfix(TextTranslatorTMP __instance)
    {
        if (__instance == null) return;
        var key = __instance.TargetText;
        string replacement = null;
        if (key == StringNames.PrivacyPolicyTitle) replacement = SettingsTabHelper.TelegramLabel;
        else if (key == StringNames.SettingsData) replacement = "Hakkında";
        else if (key == StringNames.TermsOfUseTitle) replacement = SettingsTabHelper.WebsiteLabel;

        if (replacement == null) return;
        if (!SettingsTabHelper.IsInOptionsMenu(__instance.transform)) return;

        var tmp = __instance.GetComponent<TextMeshPro>();
        if (tmp != null) tmp.text = replacement;
    }
}
