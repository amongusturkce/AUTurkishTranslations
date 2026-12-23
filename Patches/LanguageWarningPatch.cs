using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AUTurkishTranslations.Patches;

internal static class LanguageWarning
{
    private static GameObject _root;

    private const string Title = "Emin misin?";
    private const string Message =
        "Türkçe yamayı kurmuşsun ama dili değiştiriyorsun, bu biraz… ilginç.\n\n" +
        "Bu dilde bazı yerler bozuk görünebilir.";
    private const string OkLabel = "Tamam";

    private const string PopupText =
        "<b><size=125%>Emin misin?</size></b>\n\n" +
        "Türkçe yamayı kurmuşsun ama dili değiştiriyorsun, bu biraz… ilginç.\n\n" +
        "Bu dilde bazı yerler bozuk görünebilir.";

    internal static LanguageSetter PendingSetter;
    internal static LanguageButton PendingButton;
    internal static bool Bypass;
    /// <summary>Bilgi penceresini kullanıcı kendi eliyle (Tamam ya da X) kapattı.</summary>
    internal static bool UserClosed;

    // "Tamam"a basılınca bekleyen dil seçimini uygula
    private static void ApplyPending()
    {
        var setter = PendingSetter; var btn = PendingButton;
        PendingSetter = null; PendingButton = null;
        if (setter == null || btn == null) return;
        try { Bypass = true; setter.SetLanguage(btn); }
        catch (Exception ex) { Plugin.Logger.LogWarning("Apply language failed: " + ex.Message); }
        finally { Bypass = false; }
    }

    // Close, "Tamam" tıklamasından önce/sonra çağrılabilir; bu yüzden bekleyeni hemen silmeyiz,
    // yeni seçimde zaten üzerine yazılır. X ile kapatınca uygulanmaması yeterli.
    internal static void ClearPendingSoon() { }

    private static GameObject _dim;
    private static readonly System.Collections.Generic.List<Collider2D> _disabled = new();

    private static void DisableMenuClicks(Transform popup, bool everything)
    {
        RestoreMenuClicks();
        if (everything)
        {
            // Ana menüde: pencerenin kendisi dışındaki bütün düğmeler
            foreach (var b in UnityEngine.Object.FindObjectsOfType<PassiveButton>())
            {
                if (b == null || b.transform.IsChildOf(popup)) continue;
                foreach (var c in b.GetComponents<Collider2D>())
                    if (c != null && c.enabled) { c.enabled = false; _disabled.Add(c); }
            }
            return;
        }
        var menu = UnityEngine.Object.FindObjectOfType<OptionsMenuBehaviour>();
        if (menu == null) return;
        foreach (var c in menu.GetComponentsInChildren<Collider2D>(false))
        {
            if (c != null && c.enabled) { c.enabled = false; _disabled.Add(c); }
        }
    }

    /// <summary>Pencere kapandıysa tıklamaları geri açar; geri açılacak bir şey kalmadıysa true.</summary>
    internal static bool EnsureMenuClicks()
    {
        if (_disabled.Count == 0 && _dim == null) return true;
        bool open = false;
        try { open = DisconnectPopup.InstanceExists && DisconnectPopup.Instance.gameObject.activeInHierarchy; } catch { }
        if (!open) RestoreMenuClicks();
        return !open;
    }

    internal static void RestoreMenuClicks()
    {
        foreach (var c in _disabled)
        {
            try { if (c != null) c.enabled = true; } catch { }
        }
        _disabled.Clear();
        try { if (_dim != null) UnityEngine.Object.Destroy(_dim); } catch { }
        _dim = null;
    }

    // Oyunun kendi bildirim penceresi (GenericPopup) varsa onu kullanır; yoksa kendi paneli çizer.
    private static bool ShowNative() => ShowNative(PopupText, true, false, PopupText);

    /// <summary>Ayar değişikliği bildirimi (oyunun kendi penceresiyle).</summary>
    public static bool ShowInfo(string text, bool blockEverything = false, string shortText = null)
    {
        // Yarım kalmış bir dil seçimi bu pencerenin "Tamam"ıyla uygulanmasın
        PendingSetter = null; PendingButton = null;
        UserClosed = false;
        return ShowNative(text, false, blockEverything, shortText ?? text);
    }

    // İki yol ayrı yöntemlerde: oyun güncellenip biri bozulursa öteki yine denenebilsin.
    private static bool ShowNative(string popupText, bool applyLanguage, bool blockEverything, string smallText)
    {
        try { if (ShowDisconnect(popupText, applyLanguage, blockEverything)) return true; }
        catch (Exception ex) { Plugin.Logger.LogWarning("DisconnectPopup failed: " + ex.Message); }
        try
        {
            UserClosed = true; // yedek pencere izlenmez, yeniden açılmaz
            return ShowGeneric(smallText);
        }
        catch (Exception ex) { Plugin.Logger.LogWarning("Native popup failed: " + ex.Message); return false; }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static bool ShowDisconnect(string popupText, bool applyLanguage, bool blockEverything)
    {
            // Oyunun asıl bildirim penceresi ("Odadan atıldın." penceresi)
            if (DisconnectPopup.InstanceExists)
            {
                var dp = DisconnectPopup.Instance;
                dp.ShowCustom(popupText);
                // Bildirim açıkken ayarlar menüsünün tıklamalarını kapat
                DisableMenuClicks(dp.transform, blockEverything);
                if (blockEverything)
                    foreach (var b in dp.GetComponentsInChildren<PassiveButton>(true))
                        b.OnClick.AddListener((UnityAction)(() => UserClosed = true));
                // Ayarlar menüsünün önüne al: çizim sırasını yükselt
                int minOrder = int.MaxValue;
                SpriteRenderer refSr = null;
                foreach (var r in dp.GetComponentsInChildren<Renderer>(true))
                {
                    r.sortingOrder += 1000;
                    if (r.sortingOrder < minOrder) minOrder = r.sortingOrder;
                    if (refSr == null) refSr = r.TryCast<SpriteRenderer>();
                }
                // Arka planı karart
                try
                {
                    if (_dim != null) UnityEngine.Object.Destroy(_dim);
                    MakeQuad(dp.transform, "AutDim", 1f, 1f, new Color(0f, 0f, 0f, 0.65f), new Vector3(0f, 0f, 0.5f), refSr,
                        minOrder == int.MaxValue ? 1000 : minOrder - 1);
                    _dim = dp.transform.Find("AutDim")?.gameObject;
                    if (_dim != null)
                    {
                        var ls = dp.transform.lossyScale;
                        float sx = ls.x == 0f ? 1f : 1f / ls.x, sy = ls.y == 0f ? 1f : 1f / ls.y;
                        _dim.transform.localScale = new Vector3(100f * sx, 100f * sy, 1f);
                    }
                }
                catch (Exception ex) { Plugin.Logger.LogWarning("dim failed: " + ex.Message); }
                var p = dp.transform.localPosition;
                dp.transform.localPosition = new Vector3(p.x, p.y, Mathf.Min(p.z, -60f));
                // Düğme etiketi seçili dilde kalmasın
                foreach (var t in dp.GetComponentsInChildren<TextMeshPro>(true))
                {
                    if (t == null || t.GetComponentInParent<PassiveButton>() == null) continue;
                    foreach (var tr in t.GetComponents<TextTranslatorTMP>())
                        UnityEngine.Object.Destroy(tr);
                    t.text = OkLabel;
                    var okBtn = t.GetComponentInParent<PassiveButton>();
                    Ortala(t, okBtn);
                    if (okBtn != null && applyLanguage)
                    {
                        okBtn.OnClick.AddListener((UnityAction)(() => ApplyPending()));
                    }
                }
                Plugin.Logger.LogInfo("[LANG-WARN] DisconnectPopup shown");
                return true;
            }
            return false;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static bool ShowGeneric(string popupText)
    {
            GenericPopup src = null;
            var mdb = UnityEngine.Object.FindObjectOfType<ManageDataCollectionButton>(true);
            if (mdb != null && mdb.PopupPrefab != null) src = mdb.PopupPrefab;
            if (src == null && Twitch.TwitchManager.InstanceExists && Twitch.TwitchManager.Instance.TwitchPopup != null)
                src = Twitch.TwitchManager.Instance.TwitchPopup;
            if (src == null && DiscordManager.InstanceExists && DiscordManager.Instance.discordPopup != null)
                src = DiscordManager.Instance.discordPopup;
            if (src == null) return false;

            // Kopyalamak yerine oyunun kendi yerinde duran pencereyi kullan
            var popup = src;
            popup.gameObject.SetActive(true);
            if (popup.TextAreaTMP != null)
            {
                foreach (var tr in popup.TextAreaTMP.GetComponents<TextTranslatorTMP>())
                    UnityEngine.Object.Destroy(tr);
            }
            popup.Show(popupText);
            var area = popup.TextAreaTMP;
            if (area != null)
            {
                area.text = popupText;
                area.enableWordWrapping = true;
                area.overflowMode = TextOverflowModes.Overflow;
                area.alignment = TextAlignmentOptions.Center;
                area.enableAutoSizing = true;
                area.fontSizeMax = Mathf.Max(area.fontSize * 1.35f, 3.4f);
                area.fontSizeMin = area.fontSize * 0.6f;
                var rt = area.rectTransform;
                rt.sizeDelta = new Vector2(Mathf.Min(rt.sizeDelta.x, 5.0f), Mathf.Max(rt.sizeDelta.y, 2.4f));
            }

            // Düğme etiketi seçili dilde kalmasın: her zaman "Tamam"
            foreach (var t in popup.GetComponentsInChildren<TextMeshPro>(true))
            {
                if (t == null || t == area) continue;
                foreach (var tr in t.GetComponents<TextTranslatorTMP>())
                    UnityEngine.Object.Destroy(tr);
                if (t.GetComponentInParent<PassiveButton>() != null) t.text = OkLabel;
            }
            Plugin.Logger.LogInfo("[LANG-WARN] native popup shown from " + src.name);
            return true;
    }

    /// <summary>Oyun bu düğmenin yazısını sağa yaslıyor; ortaya al.</summary>
    private static void Ortala(TextMeshPro t, PassiveButton dugme)
    {
        try
        {
            if (dugme == null || t.transform == dugme.transform) return;
            t.horizontalAlignment = HorizontalAlignmentOptions.Center;
            // Pencere sıfır boydan büyüyerek açılıyor; dünya konumu kullanılamaz, düğmenin içindeki konum hesaplanır.
            float x = t.rectTransform.rect.center.x * t.transform.localScale.x + t.transform.localPosition.x, olcek = 1f;
            for (var u = t.transform.parent; u != null && u != dugme.transform; u = u.parent)
            {
                x = x * u.localScale.x + u.localPosition.x;
                olcek *= u.localScale.x;
            }
            if (olcek == 0f) return;
            var kutu = dugme.GetComponent<BoxCollider2D>();
            var p = t.transform.localPosition;
            t.transform.localPosition = new Vector3(p.x + ((kutu != null ? kutu.offset.x : 0f) - x) / olcek, p.y, p.z);
        }
        catch (Exception ex) { Guvenli.Hata("TamamOrtala", ex); }
    }

    public static bool Show()
    {
        if (ShowNative()) return true;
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
            float W = bw * 1.55f, H = bh * 5.0f;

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

            var ok = MakeButton(tou, _root.transform, "Ok", new Vector3(0f, -H * 0.34f, -1f), OkLabel, () => Close());
            ok.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            Raise(ok, 210, 20);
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
    // Sadece Türkçe'den başka bir dile geçerken uyarı göster. "Tamam" → değişir, X → Türkçe kalır.
    public static bool Prefix(LanguageSetter __instance, LanguageButton selected)
    {
        try
        {
            if (LanguageWarning.Bypass) return true;
            if (selected == null || selected.Language == null) return true;
            if (selected.Language.languageID == SupportedLangs.English) return true; // Türkçe'ye geçiş/aynı dil

            // Şu anki dil Türkçe mi? (Türkçe, oyunun "English" yuvasında)
            if (AmongUs.Data.DataManager.Settings.Language.CurrentLanguage != SupportedLangs.English) return true;

            LanguageWarning.PendingSetter = __instance;
            LanguageWarning.PendingButton = selected;
            if (LanguageWarning.Show()) return false; // seçim "Tamam" ile uygulanacak
            return true; // pencere açılamadıysa eski davranış
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning("Language prefix failed: " + ex.Message);
            return true;
        }
    }
}

[HarmonyPatch(typeof(DisconnectPopup), nameof(DisconnectPopup.Close))]
internal static class DisconnectPopupClosePatch
{
    public static void Postfix()
    {
        try
        {
            LanguageWarning.RestoreMenuClicks();
            LanguageWarning.ClearPendingSoon();
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(DisconnectPopupClosePatch), ex); }
    }
}
