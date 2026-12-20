using System;
using System.Collections.Generic;
using UnityEngine;

namespace AUTurkishTranslations.Patches;

/// <summary>
/// "Kod Gir" kartındaki tahtada yazan "A M O G" harflerinin üstüne aynı yerde "T Ü R K" çizer.
/// Atlası değiştirmez (telefonda atlas okunamıyor): kartın üstüne küçük bir yama görseli koyar.
/// Yama, kartın sprite'ındaki (378x264) x=112..370, y=4..54 (üstten) alanını birebir örter.
/// </summary>
public class TurkYaziDavranis : MonoBehaviour
{
    public TurkYaziDavranis(IntPtr p) : base(p) { }

    private const string Onek = "IMAGE-EnterCode-";
    private const string CocukAd = "TurkYazi";
    private const float X0 = 112f, Y0 = 4f, G = 258f, Y = 50f;

    private static readonly Dictionary<string, Sprite> _yamalar = new(StringComparer.Ordinal);
    private readonly List<SpriteRenderer> _kartlar = new();
    private float _sonrakiTarama, _hizliBitis;
    private bool _tiklamaTaramasi;
    internal static TurkYaziDavranis Ornek;
    private void Awake() { Ornek = this; }

    /// <summary>Bir butona tıklanınca çağrılır: yeni açılan pencerede kart varsa birkaç karede bulunur.</summary>
    internal static void Tetikle()
    {
        var o = Ornek;
        if (o == null || o._kartYok.Contains(o._sahneAdi) || o._kartlar.Count > 0) return;
        if (o._hizliBitis <= 0f) { o._hizliBitis = Time.unscaledTime + 0.5f; o._tiklamaTaramasi = true; }
    }
    private int _sonSahne = int.MinValue;
    private string _sahneAdi = "";
    private readonly HashSet<string> _kartYok = new(StringComparer.Ordinal);
    private bool _hata;

    private static string Durum(string ad)
    {
        if (ad.IndexOf("Hover", StringComparison.Ordinal) >= 0) return "Hover";
        if (ad.IndexOf("Click", StringComparison.Ordinal) >= 0) return "Click";
        return "Inactive";
    }

    private static Sprite Yama(string durum, float ppu)
    {
        string k = durum + "|" + ppu;
        if (_yamalar.TryGetValue(k, out var s) && s != null) return s;
        var tex = VisualLoader.LoadEmbeddedTexture($"AUTurkishTranslations.Resources.Textures.TurkYazi-{durum}.png");
        if (tex == null) return null;
        tex.wrapMode = TextureWrapMode.Clamp;
        s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
        s.name = "TurkYazi-" + durum;
        DontDestroyOnLoad(s);
        _yamalar[k] = s;
        return s;
    }

    private void LateUpdate()
    {
        long olc = Olcum.Basla();
        try
        {
            // Kart yalnızca menü sahnelerinde var. Tarama (FindObjectsOfType) pahalı olduğu için:
            // - sahne değişince en fazla 3 sn her karede tara, kart bulununca hemen bırak (orijinal yazı bir an bile görünmesin);
            // - kart bulunmayan sahneyi (maç, lobi) not et, orada bir daha hiç tarama;
            // - kartın olduğu sahnede yalnızca saniyede bir tara.
            var aktif = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            int sahne = aktif.handle;
            if (sahne != _sonSahne)
            {
                _sonSahne = sahne; _sahneAdi = aktif.name; _kartlar.Clear(); _cocuklar.Clear();
                _hizliBitis = _kartYok.Contains(_sahneAdi) ? 0f : Time.unscaledTime + 3f;
            }
            if (_kartlar.Count > 0 && _kartlar.Exists(k => k == null)) _kartlar.RemoveAll(k => k == null);

            bool hizli = Time.unscaledTime < _hizliBitis;
            // Sürekli tarama yok: yalnızca sahne değişince ve tıklamadan sonra kısa süre (Tetikle) taranır.
            bool tara = hizli;
            if (tara)
            {
                _sonrakiTarama = Time.unscaledTime + 1f;
                foreach (var sr in FindObjectsOfType<SpriteRenderer>(true))
                {
                    var sp = sr.sprite;
                    if (sp == null || !sp.name.StartsWith(Onek, StringComparison.Ordinal)) continue;
                    if (!_kartlar.Contains(sr)) _kartlar.Add(sr);
                }
                if (hizli && _kartlar.Count > 0) { _hizliBitis = 0f; _tiklamaTaramasi = false; }
            }
            else if (_hizliBitis > 0f && !hizli && _kartlar.Count == 0)
            {
                if (!_tiklamaTaramasi) _kartYok.Add(_sahneAdi);
                _hizliBitis = 0f; _tiklamaTaramasi = false;
            }

            for (int i = 0; i < _kartlar.Count; i++)
                if (_kartlar[i] != null) Guncelle(_kartlar[i]);
        }
        catch (Exception e)
        {
            if (!_hata) { _hata = true; Plugin.Logger.LogWarning("TurkYazi: " + e.Message); }
        }
        finally { Olcum.Bitir(olc, 2); }
    }

    // kart -> (yama görseli, son bakılan kart sprite'ı): her karede yalnızca sprite değişti mi diye bakılır.
    private static readonly Dictionary<int, (SpriteRenderer cocuk, Sprite son)> _cocuklar = new();

    private static void Guncelle(SpriteRenderer sr)
    {
        if (!sr.gameObject.activeInHierarchy) return; // görünmüyorsa iş yok
        var sp = sr.sprite;
        int id = sr.GetInstanceID();
        _cocuklar.TryGetValue(id, out var kayit);
        var cocuk = kayit.cocuk;
        if (cocuk != null && kayit.son == sp && sp != null)
        {
            if (cocuk.enabled != sr.enabled) cocuk.enabled = sr.enabled;
            float a = sr.color.a;
            if (cocuk.color.a != a) cocuk.color = new Color(1f, 1f, 1f, a);
            return; // değişiklik yok
        }

        if (cocuk == null)
        {
            var t = sr.transform.Find(CocukAd);
            if (t != null) cocuk = t.GetComponent<SpriteRenderer>();
            if (cocuk == null)
            {
                var go = new GameObject(CocukAd);
                go.layer = sr.gameObject.layer;
                go.transform.SetParent(sr.transform, false);
                cocuk = go.AddComponent<SpriteRenderer>();
            }
        }
        _cocuklar[id] = (cocuk, sp);

        if (sp == null || !sp.name.StartsWith(Onek, StringComparison.Ordinal))
        {
            cocuk.gameObject.SetActive(false);
            return;
        }
        if (!cocuk.gameObject.activeSelf) cocuk.gameObject.SetActive(true);

        var yama = Yama(Durum(sp.name), sp.pixelsPerUnit);
        if (yama == null) return;
        cocuk.sprite = yama;

        // Kartın sprite'ında yamanın merkezi (piksel, alttan): pivot'a göre birime çevir.
        var r = sp.rect;
        float px = X0 + G / 2f, py = r.height - (Y0 + Y / 2f);
        var pv = sp.pivot;
        cocuk.transform.localPosition = new Vector3((px - pv.x) / sp.pixelsPerUnit, (py - pv.y) / sp.pixelsPerUnit, -0.0001f);
        cocuk.transform.localRotation = Quaternion.identity;
        cocuk.transform.localScale = Vector3.one;
        cocuk.flipX = sr.flipX; cocuk.flipY = sr.flipY;
        cocuk.sortingLayerID = sr.sortingLayerID;
        cocuk.sortingOrder = sr.sortingOrder + 1;
        cocuk.maskInteraction = sr.maskInteraction;
        cocuk.color = new Color(1f, 1f, 1f, sr.color.a);
        cocuk.enabled = sr.enabled;
    }
}
