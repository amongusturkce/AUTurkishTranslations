using System;
using System.Collections.Generic;
using UnityEngine;

namespace AUTurkishTranslations.Patches;

/// <summary>
/// Kırmızı tema: oyunun arayüz atlaslarını ekran kartında yerinde kırmızıya boyar
/// (kırmızı kopya oyunun sıkıştırma biçimine çevrilip Graphics.CopyTexture ile üstüne yazılır).
/// Oyun aynı Sprite nesnelerini kullanmaya devam ettiği için ekran geçişlerinde ya da açılışta
/// orijinal renk hiç görünmez ve sürekli sahne taramasına gerek kalmaz.
/// Biçimi uymayan dokular (ör. mobilde) için eski yöntem (sprite değiştirme) devrede kalır.
/// </summary>
internal static class KirmiziAtlas
{
    /// <summary>Tamamı işlenen arayüz atlasları.</summary>
    private static readonly HashSet<string> Atlaslar = new()
    {
        "MainMenuSprites", "UiButtons", "LobbyReworkAssets", "GameSettingReworkAssets",
        "Online_EnterCode_CreateLobby", "FindGameSheet",
    };

    /// <summary>Tonu tamamen döndürülen parçalar (arka plan + standart butonlar); diğerlerinde yalnızca mavi-yeşil pikseller döner.</summary>
    internal static readonly HashSet<string> TamDonen = new()
    {
        "IMAGE-ShipBG", "CTAInactive", "CTAActive", "StandardInactive", "StandardActive",
        "StandardNoShadow", "StandardNoShadowActive", "StandardNoShadowInactive",
        "PlayModeInactive", "PlayModeActive",
    };

    /// <summary>Atlas içinde boyanmayıp sıkıştırılmamış ayrı kopyayla değiştirilen görseller (arka plan).</summary>
    private static readonly HashSet<string> AyriKopya = new() { "IMAGE-ShipBG", "BUTTON-FListInactive", "BUTTON-FListActive", "BUTTON-FListSelected", "StandardNoShadow", "StandardNoShadowActive", "StandardNoShadowInactive", "StandardInactive", "StandardActive" };

    private static readonly HashSet<int> _denenenAtlas = new();             // beyaz liste: bir kez denenir
    private static readonly HashSet<int> _basarisiz = new();                // biçim uymadı -> eski yöntem
    private static readonly Dictionary<int, HashSet<string>> _boyanan = new(); // doku -> ekran kartında boyanmış sprite adları
    private static readonly Dictionary<int, Color32[]> _pikseller = new();
    private static readonly Dictionary<int, Texture2D> _temiz = new();        // sıkıştırılmamış kırmızı atlas (kaliteli görüntü)
    private static readonly Dictionary<string, Sprite> _temizSprite = new();

    /// <summary>Ekran kartında boyanmış sprite'ın sıkıştırma bozulması olmayan kopyası (yoksa null).</summary>
    internal static Sprite TemizSprite(Sprite sp)
    {
        if (sp == null || sp.texture == null || !Boyandi(sp)) return null;
        int id = sp.texture.GetInstanceID();
        if (!_temiz.TryGetValue(id, out var t) || t == null) return null;
        string k = id + "#" + sp.name;
        if (_temizSprite.TryGetValue(k, out var y) && y != null) return y;
        try
        {
            var tr = sp.textureRect;
            var pv = new Vector2(sp.pivot.x / sp.rect.width, sp.pivot.y / sp.rect.height);
            y = Sprite.Create(t, tr, pv, sp.pixelsPerUnit, 0u, SpriteMeshType.FullRect, sp.border);
            y.name = sp.name + "-Kirmizi";
            y.hideFlags = HideFlags.HideAndDontSave;
        }
        catch { y = null; }
        _temizSprite[k] = y;
        return y;
    }  // tek tek boyanan dokuların güncel hâli

    /// <summary>
    /// Görsel boyama yalnızca Windows + Direct3D'de denendi. Telefonda doku okuma farklı (ters/döndürülmüş)
    /// çıkıp yanlış bölgeyi gösterdi (sohbet penceresi) -> orada yalnızca renk ayarları değişir.
    /// </summary>
    internal static readonly bool Destek =
        Application.platform == RuntimePlatform.WindowsPlayer &&
        (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 ||
         SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Direct3D12);

    internal static bool BeyazListe(Texture2D t) => t != null && Atlaslar.Contains(t.name);

    /// <summary>Bu sprite ekran kartında zaten kırmızı mı? (false ise eski yöntem kullanılabilir)</summary>
    internal static bool Boyandi(Sprite sp)
    {
        var tex = sp != null ? sp.texture : null;
        if (tex == null) return false;
        return _boyanan.TryGetValue(tex.GetInstanceID(), out var s) && s.Contains(sp.name);
    }

    /// <summary>Doku denendi ve biçimi uymadı mı?</summary>
    internal static bool Basarisiz(Sprite sp) => sp != null && sp.texture != null && _basarisiz.Contains(sp.texture.GetInstanceID());

    /// <summary>Yüklü beyaz liste atlaslarını boyar (sahne değişiminde; yalnızca yeni yüklenenler işlenir).</summary>
    internal static void TumAtlaslar()
    {
        if (!Destek) return;
        Dictionary<int, (Texture2D tex, List<Sprite> sps)> gruplar = null;
        foreach (var sp in Resources.FindObjectsOfTypeAll<Sprite>())
        {
            if (sp == null) continue;
            var tex = sp.texture;
            if (tex == null || !Atlaslar.Contains(tex.name)) continue;
            int id = tex.GetInstanceID();
            if (_denenenAtlas.Contains(id)) continue;
            gruplar ??= new();
            if (!gruplar.TryGetValue(id, out var g)) { g = (tex, new List<Sprite>()); gruplar[id] = g; }
            g.sps.Add(sp);
        }
        if (gruplar == null) return;
        foreach (var kv in gruplar)
        {
            _denenenAtlas.Add(kv.Key);
            Boya(kv.Value.tex, kv.Value.sps, false);
        }
    }

    /// <summary>Beyaz listede olmayan dokulardaki tek tek sprite'ları (lobi/oyun içi butonlar) boyar.</summary>
    internal static void SpritelariBoya(List<Sprite> sps)
    {
        if (!Destek) return;
        if (sps.Count == 0) return;
        var gruplar = new Dictionary<int, (Texture2D tex, List<Sprite> sps)>();
        foreach (var sp in sps)
        {
            var tex = sp.texture;
            if (tex == null || _basarisiz.Contains(tex.GetInstanceID())) continue;
            int id = tex.GetInstanceID();
            if (!gruplar.TryGetValue(id, out var g)) { g = (tex, new List<Sprite>()); gruplar[id] = g; }
            g.sps.Add(sp);
        }
        foreach (var g in gruplar.Values) Boya(g.tex, g.sps, true);
    }

    /// <summary>Anlamı olan renkler (çevrimiçi durumu yeşili vb.) boyanmaz.</summary>
    internal static bool DokunmaPublic(string ad) => Dokunma(ad);
    private static bool Dokunma(string ad) =>
        ad.IndexOf("Status", StringComparison.OrdinalIgnoreCase) >= 0 || ad.IndexOf("Glow", StringComparison.OrdinalIgnoreCase) >= 0
        || ad.IndexOf("Crew", StringComparison.OrdinalIgnoreCase) >= 0 || ad.IndexOf("Player", StringComparison.OrdinalIgnoreCase) >= 0
        || ad.IndexOf("Chat", StringComparison.OrdinalIgnoreCase) >= 0 || ad.IndexOf("Avatar", StringComparison.OrdinalIgnoreCase) >= 0
        || ad.IndexOf("Tooltip", StringComparison.OrdinalIgnoreCase) >= 0 || ad.IndexOf("RoleButton", StringComparison.OrdinalIgnoreCase) >= 0 || ad.IndexOf("Rolebutton", StringComparison.OrdinalIgnoreCase) >= 0;

    private static Color32[] Oku(Texture2D src)
    {
        var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(src, rt);
        var onceki = RenderTexture.active;
        RenderTexture.active = rt;
        var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
        t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
        RenderTexture.active = onceki;
        RenderTexture.ReleaseTemporary(rt);
        var px = t.GetPixels32();
        UnityEngine.Object.Destroy(t);
        return px;
    }

    private static void Boya(Texture2D tex, List<Sprite> sps, bool parcaParca)
    {
        int id = tex.GetInstanceID();
        try
        {
            if (_basarisiz.Contains(id)) return;
            int w = tex.width, h = tex.height;
            if (w % 4 != 0 || h % 4 != 0) { _basarisiz.Add(id); return; }
            _boyanan.TryGetValue(id, out var yapilan);
            var yeniYapilan = new List<string>();
            var alanlar = new List<RectInt>();
            var boyananAdlar = new List<string>();
            Color32[] px = null;
            int degisen = 0;
            foreach (var sp in sps)
            {
                if (sp == null) continue;
                string ad = sp.name;
                if ((yapilan != null && yapilan.Contains(ad)) || yeniYapilan.Contains(ad)) continue;
                // ana menü atlası: yalnızca butonlar ve kart bantları; simgeler (sandık, megafon vb.) dokunulmaz
                if (tex.name == "MainMenuSprites" && !TamDonen.Contains(ad) && !ad.StartsWith("BUTTON-")) continue;
                if (AyriKopya.Contains(ad)) continue; // büyük geçişli görsel: sıkıştırma bozar, ayrı kopya kullanılır
                yeniYapilan.Add(ad);
                if (OzelGunlerDavranis.HaritaCizimiPublic(sp) || Dokunma(ad)) continue;
                boyananAdlar.Add(ad);
                Rect r;
                try { r = sp.textureRect; } catch { continue; }
                if (px == null && !_pikseller.TryGetValue(id, out px)) px = Oku(tex);
                bool tam = TamDonen.Contains(ad);
                bool kart = ad.StartsWith("IMAGE-CreateLobby") || ad.StartsWith("IMAGE-EnterCode") || ad.StartsWith("IMAGE-FindGame");
                int x0 = Mathf.Max(0, (int)r.x), y0 = Mathf.Max(0, (int)r.y);
                int x1 = Mathf.Min(w, (int)(r.x + r.width)), y1 = Mathf.Min(h, (int)(r.y + r.height));
                int ust = kart ? Mathf.Min(y1, y0 + (int)(r.height * 0.3f)) : y1; // resimli kart: yalnızca alttaki yazı bandı
                { int ax = x0 & ~3, ay = y0 & ~3; alanlar.Add(new RectInt(ax, ay, Mathf.Min(w, (x1 + 3) & ~3) - ax, Mathf.Min(h, (ust + 3) & ~3) - ay)); }
                for (int y = y0; y < ust; y++)
                {
                    int satir = y * w;
                    for (int x = x0; x < x1; x++)
                    {
                        var c = px[satir + x];
                        if (c.a < 5) continue;
                        Color.RGBToHSV(c, out float hh, out float ss, out float vv);
                        if (ss < 0.05f) continue;
                        if (!tam && (ss < 0.08f || hh < 0.38f || hh > 0.58f)) continue;
                        var n = Color.HSVToRGB(Mathf.Repeat(hh + 0.495f, 1f), Mathf.Min(1f, ss * 1.7f), Mathf.Min(1f, vv * 1.08f));
                        px[satir + x] = new Color32((byte)(n.r * 255f), (byte)(n.g * 255f), (byte)(n.b * 255f), c.a);
                        degisen++;
                    }
                }
            }
            if (degisen > 0)
            {
                bool mip = tex.mipmapCount > 1;
                var kopya = new Texture2D(w, h, TextureFormat.RGBA32, mip);
                kopya.SetPixels32(px);
                kopya.Apply(mip, false);
                // temiz (sıkıştırılmamış) kopya: ekrandaki görseller buna geçirilir, sıkıştırılmış hâli yalnızca ilk karede görünür
                if (_temiz.TryGetValue(id, out var eskiTemiz) && eskiTemiz != null) UnityEngine.Object.Destroy(eskiTemiz);
                var temiz = new Texture2D(w, h, TextureFormat.RGBA32, mip);
                temiz.SetPixels32(px);
                temiz.Apply(mip, true);
                temiz.filterMode = tex.filterMode;
                temiz.wrapMode = tex.wrapMode;
                temiz.anisoLevel = tex.anisoLevel;
                temiz.hideFlags = HideFlags.HideAndDontSave;
                _temiz[id] = temiz;
                foreach (var k in new List<string>(_temizSprite.Keys)) if (k.StartsWith(id + "#")) _temizSprite.Remove(k);
                kopya.Compress(true);
                if (kopya.format != tex.format)
                {
                    Plugin.Logger.LogInfo($"[TEMA] {tex.name}: biçim uymadı ({tex.format} / {kopya.format}), eski yöntem");
                    UnityEngine.Object.Destroy(kopya);
                    _basarisiz.Add(id);
                    _pikseller.Remove(id);
                    return;
                }
                int seviye = Mathf.Min(tex.mipmapCount, kopya.mipmapCount);
                if (seviye <= 1)
                {
                    // yalnızca boyanan parçaların blokları yazılır; atlasın geri kalanı bit bit orijinal kalır
                    foreach (var a in alanlar)
                        if (a.width > 0 && a.height > 0)
                            Graphics.CopyTexture(kopya, 0, 0, a.x, a.y, a.width, a.height, tex, 0, 0, a.x, a.y);
                }
                else for (int m = 0; m < seviye; m++) Graphics.CopyTexture(kopya, 0, m, tex, 0, m);
                UnityEngine.Object.Destroy(kopya);
                Plugin.Logger.LogInfo($"[TEMA] {tex.name} ({tex.format}, {w}x{h}, mip {tex.mipmapCount}) boyandı: {yeniYapilan.Count} parça, {degisen} piksel: " + string.Join(", ", boyananAdlar));
            }
            if (parcaParca && px != null) _pikseller[id] = px; else _pikseller.Remove(id);
            if (yapilan == null) { yapilan = new HashSet<string>(); _boyanan[id] = yapilan; }
            foreach (var a in yeniYapilan) yapilan.Add(a);
        }
        catch (Exception ex)
        {
            _basarisiz.Add(id);
            _pikseller.Remove(id);
            Plugin.Logger.LogWarning("[TEMA] " + tex.name + " boyanamadı, eski yöntem: " + ex.Message);
        }
    }
}
