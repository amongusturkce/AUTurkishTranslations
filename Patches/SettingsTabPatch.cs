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

        tex = AddWhiteOutline(tex);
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

    // Simgenin çevresine beyaz kontur ekler (silüeti genişletip beyaza boyar).
    private static Texture2D AddWhiteOutline(Texture2D src)
    {
        try
        {
            int w = src.width, h = src.height;
            int r = Mathf.Max(3, w / 55);
            int pad = r + 2;
            int nw = w + pad * 2, nh = h + pad * 2;
            var sp = src.GetPixels32();
            // Köşeleri yuvarla (yuvarlatılmış dikdörtgen maskesi, kenarlarda yumuşatma)
            float cr = Mathf.Min(w, h) * 0.2f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float cx = Mathf.Clamp(px, cr, w - cr), cy = Mathf.Clamp(py, cr, h - cr);
                    float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                    float m = Mathf.Clamp01(cr - d + 0.5f);
                    if (m >= 1f) continue;
                    var c = sp[y * w + x];
                    c.a = (byte)(c.a * m);
                    sp[y * w + x] = c;
                }
            }
            var alpha = new byte[nw * nh];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    alpha[(y + pad) * nw + x + pad] = sp[y * w + x].a;

            var dil = new byte[nw * nh];
            int r2 = r * r;
            for (int y = 0; y < nh; y++)
            {
                for (int x = 0; x < nw; x++)
                {
                    byte best = 0;
                    for (int dy = -r; dy <= r && best < 255; dy++)
                    {
                        int yy = y + dy; if (yy < 0 || yy >= nh) continue;
                        for (int dx = -r; dx <= r; dx++)
                        {
                            if (dx * dx + dy * dy > r2) continue;
                            int xx = x + dx; if (xx < 0 || xx >= nw) continue;
                            byte a = alpha[yy * nw + xx];
                            if (a > best) best = a;
                        }
                    }
                    dil[y * nw + x] = best;
                }
            }

            var outPx = new Color32[nw * nh];
            for (int y = 0; y < nh; y++)
            {
                for (int x = 0; x < nw; x++)
                {
                    int i = y * nw + x;
                    Color32 white = new Color32(255, 255, 255, dil[i]);
                    int ox = x - pad, oy = y - pad;
                    if (ox >= 0 && oy >= 0 && ox < w && oy < h)
                    {
                        var c = sp[oy * w + ox];
                        float a = c.a / 255f;
                        // orijinal piksel beyaz kontur üstüne
                        byte rr = (byte)(c.r * a + 255 * (1 - a));
                        byte gg = (byte)(c.g * a + 255 * (1 - a));
                        byte bb = (byte)(c.b * a + 255 * (1 - a));
                        outPx[i] = new Color32(rr, gg, bb, dil[i]);
                    }
                    else outPx[i] = white;
                }
            }

            var res = new Texture2D(nw, nh, TextureFormat.RGBA32, false);
            res.name = "AUTurkishIconOutlined";
            res.SetPixels32(outPx);
            res.Apply();
            return res;
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning("Outline failed: " + ex.Message);
            return src;
        }
    }

    public static void HideLanguageRow(Transform root, bool includeInactive = false)
    {
        if (root == null) return;
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(includeInactive))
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
                foreach (var lbl in row.GetComponentsInChildren<TMP_Text>(includeInactive))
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

    public static void SetupAboutTab(OptionsMenuBehaviour menu)
    {
        if (menu == null || menu.Tabs == null || menu.Tabs.Length < 3) return;
        if (menu.transform.Find("AutAboutTab") != null) return;

        var dataGroup = menu.Tabs[2];
        if (dataGroup == null || dataGroup.Content == null) return;

        // Content clone
        var content = UnityEngine.Object.Instantiate(dataGroup.Content, dataGroup.Content.transform.parent);
        content.name = "AutAboutTab";
        content.SetActive(false);
        foreach (var tr in content.GetComponentsInChildren<TextTranslatorTMP>(true))
            UnityEngine.Object.Destroy(tr);

        var tab = content.transform;
        HideLanguageRow(tab, true);
        var twitch = tab.Find("TwitchLinkButton");
        if (twitch != null) twitch.gameObject.SetActive(false);

        SetLinkButton(tab.Find("PrivacyPolicy"), TelegramLabel, TelegramUrl);
        SetLinkButton(tab.Find("TermsOfUse"), WebsiteLabel, WebsiteUrl);

        CreateIcon(tab, twitch);
        CreateRoleNamesButton(tab);
        CenterLayout(tab);
        CreateMenuColorButton(tab);

        // Tab button clone
        var btnGo = UnityEngine.Object.Instantiate(dataGroup.gameObject, dataGroup.transform.parent);
        btnGo.name = "AutAboutButton";
        foreach (var tr in btnGo.GetComponentsInChildren<TextTranslatorTMP>(true))
            UnityEngine.Object.Destroy(tr);
        var label = btnGo.GetComponentInChildren<TextMeshPro>(true);
        if (label != null) label.text = "AU: Türkçe";

        var group = btnGo.GetComponent<TabGroup>();
        group.Content = content;
        group.Button = btnGo.GetComponentInChildren<SpriteRenderer>(true);
        group.Rollover = btnGo.GetComponent<ButtonRolloverHandler>();

        int index = menu.Tabs.Length;
        var pb = btnGo.GetComponent<PassiveButton>();
        if (pb != null)
        {
            pb.OnClick = new Button.ButtonClickedEvent();
            pb.OnClick.AddListener((UnityAction)new Action(() => menu.OpenTabGroup(index)));
        }

        var tabs = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<TabGroup>(index + 1);
        for (int i = 0; i < index; i++) tabs[i] = menu.Tabs[i];
        tabs[index] = group;
        menu.Tabs = tabs;

        LayoutTabButtons(tabs);
    }

    public static void HideSupportButtons(Transform root)
    {
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(false))
        {
            if (t == null) continue;
            string s = t.text ?? "";
            bool support = s.IndexOf("Destek ID", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           s.IndexOf("Support ID", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           s.IndexOf("support@innersloth.com", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!support) continue;

            Transform target = t.transform;
            while (target.parent != null && target.parent != root) target = target.parent;
            target.gameObject.SetActive(false);
        }
    }

    private static void SetLinkButton(Transform btn, string label, string url)
    {
        if (btn == null) return;
        var tmp = btn.GetComponentInChildren<TextMeshPro>(true);
        if (tmp != null) tmp.text = label;
        var pb = btn.GetComponent<PassiveButton>();
        if (pb != null)
        {
            pb.OnClick = new Button.ButtonClickedEvent();
            pb.OnClick.AddListener((UnityAction)new Action(() => Application.OpenURL(url)));
        }
    }

    private static void LayoutTabButtons(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<TabGroup> tabs)
    {
        int n = tabs.Length;
        float sum = 0f;
        for (int i = 0; i < n; i++) sum += tabs[i].transform.localPosition.x;
        // original three buttons keep their centre; the new one extends the row
        float centre = (tabs[0].transform.localPosition.x + tabs[2].transform.localPosition.x) / 2f;
        float step = Mathf.Abs(tabs[1].transform.localPosition.x - tabs[0].transform.localPosition.x);
        const float shrink = 0.84f;
        float newStep = step * shrink;
        for (int i = 0; i < n; i++)
        {
            var t = tabs[i].transform;
            var pos = t.localPosition;
            pos.x = centre + (i - (n - 1) / 2f) * newStep;
            t.localPosition = pos;
            t.localScale = new Vector3(shrink, shrink, 1f);
        }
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

    public static string MenuColorLabel() =>
        "Menü Rengi: " + (Plugin.KirmiziTema == null || Plugin.KirmiziTema.Value ? "Kırmızı" : "Orijinal");

    private static GameObject CopyButton(Transform tab, Transform src, string name, string text, Vector3 pos, Action onClick, out TextMeshPro label)
    {
        var copy = UnityEngine.Object.Instantiate(src.gameObject, tab);
        copy.name = name;
        copy.transform.localPosition = pos;
        foreach (var tr in copy.GetComponentsInChildren<TextTranslatorTMP>(true))
            UnityEngine.Object.Destroy(tr);
        label = copy.GetComponentInChildren<TextMeshPro>(true);
        if (label != null)
        {
            float size = label.fontSize;
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = size * 0.5f;
            label.text = text;
        }
        var pb = copy.GetComponent<PassiveButton>();
        if (pb != null)
        {
            pb.OnClick = new Button.ButtonClickedEvent();
            pb.OnClick.AddListener((UnityAction)onClick);
        }
        copy.SetActive(true);
        return copy;
    }

    /// <summary>Rol adları butonunun altına "Menü Rengi: Kırmızı/Orijinal" butonu.</summary>
    private static void CreateMenuColorButton(Transform tab)
    {
        var pp = tab.Find("PrivacyPolicy");
        var tou = tab.Find("TermsOfUse");
        var roles = tab.Find("AutRoleNamesBtn");
        if (pp == null || tou == null || roles == null || tab.Find("AutMenuColorBtn") != null) return;
        float step = pp.localPosition.y - tou.localPosition.y;

        var note = tab.Find("AutNote");
        if (note != null) note.localPosition -= new Vector3(0f, step * 1.5f, 0f);

        var btnPos = roles.localPosition - new Vector3(0f, step, 0f);

        // butonun altında: ayar açılıştakinden farklıysa "yeniden başlat" uyarısı
        TextMeshPro hint = null;
        if (note != null)
        {
            var hg = UnityEngine.Object.Instantiate(note.gameObject, tab);
            hg.name = "AutMenuColorHint";
            hint = hg.GetComponent<TextMeshPro>();
            hint.text = "Bu ayarın uygulanması için oyunu yeniden başlatın.";
            hint.color = new Color(1f, 0.42f, 0.5f, 1f);
            hint.fontSizeMax = hint.fontSizeMax * 0.95f;
            var rt = hint.rectTransform;
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, rt.sizeDelta.y * 0.3f);
            hg.transform.localPosition = new Vector3(btnPos.x, btnPos.y - step * 0.75f, note.localPosition.z);
        }
        void HintGuncelle()
        {
            if (hint != null && Plugin.KirmiziTema != null)
                hint.gameObject.SetActive(Plugin.KirmiziTema.Value != Plugin.KirmiziTemaAktif);
        }
        HintGuncelle();

        TextMeshPro colorLabel = null;
        CopyButton(tab, roles, "AutMenuColorBtn", MenuColorLabel(), btnPos, () =>
        {
            if (Plugin.KirmiziTema == null) return;
            Plugin.KirmiziTema.Value = !Plugin.KirmiziTema.Value;
            if (colorLabel != null) colorLabel.text = MenuColorLabel();
            HintGuncelle();
            LanguageWarning.ShowInfo(
                "<b><size=125%>Ayar kaydedildi</size></b>\n\n" +
                "Bu ayarın uygulanması için oyunu yeniden başlatman gerekiyor.");
        }, out colorLabel);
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

[HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Update))]
internal static class OptionsDataTabUpdatePatch
{
    public static void Postfix(OptionsMenuBehaviour __instance)
    {
        try
        {
            if (__instance == null) return;
            var about = __instance.transform.Find("AutAboutTab");
            if (about != null)
            {
                SettingsTabHelper.HideLanguageRow(about);
                SettingsTabHelper.HideSupportButtons(about);
            }
            LanguageWarning.EnsureMenuClicks();
            SettingsTabHelper.SetupAboutTab(__instance);
        }
        catch { }
    }
}
