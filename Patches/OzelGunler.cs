using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;

namespace AUTurkishTranslations.Patches;

/// <summary>
/// Özel günlerde ana menüye ve lobiye küçük süslemeler ekler:
/// milli bayramlarda kırmızı logo + dalgalanan bayrak, 10 Kasım'da yarıya inmiş bayrak,
/// uçan karakterler kırmızı ve ellerinde bayrak.
/// </summary>
internal enum OzelGun { Yok, Cumhuriyet, Cocuk, Genclik, Zafer, Anma, Yas }

public class OzelGunlerDavranis : MonoBehaviour
{
    public OzelGunlerDavranis(IntPtr p) : base(p) { }

    internal static OzelGunlerDavranis Ornek;
    private bool _hemenTara;
    private int _sahne = int.MinValue;
    internal int HizliTara; // tıklamadan sonra birkaç kare: yeni açılan pencere çizilmeden boyansın

    private void TemaUygula(bool periyodik = false)
    {
        if (!_oyunda) { long k = Olcum.Basla(); if (!periyodik) KirmiziAtlas.TumAtlaslar(); Olcum.Uzun(k, "TumAtlaslar"); k = Olcum.Basla(); TemaTara(); Olcum.Uzun(k, "TemaTara"); k = Olcum.Basla(); RolloverRenkleri(); Olcum.Uzun(k, "Rollover"); }
        else if (ShipStatus.Instance == null) ButonlariTara(); // lobi
        else
        {
            // maç: zamanlayıcıyla tarama yok; tıklamayla açılan pencereler için, en sık 1,5 sn'de bir
            if (Time.unscaledTime - _sonMacTarama >= 1.5f) { _sonMacTarama = Time.unscaledTime; ButonlariTara(); }
            else RolloverRenkleri();
        }
    }

    /// <summary>Boyanmış atlas parçalarını kullanan görselleri sıkıştırılmamış temiz kopyaya geçirir (pikselleşme olmaz).</summary>
    private static int _dokum;
    /// <summary>Geçici tanı: arkadaş butonunun katmanlarını kayda yazar.</summary>
    private static void ArkadasDok()
    {
        if (_dokum >= 2) return;
        foreach (var t in FindObjectsOfType<TMP_Text>(true))
        {
            if (t == null || t.text == null || t.text.IndexOf("ARKADA", StringComparison.OrdinalIgnoreCase) < 0) continue;
            var kok = t.transform.parent != null ? t.transform.parent : t.transform;
            if (kok.parent != null) kok = kok.parent;
            _dokum++;
            Plugin.Logger.LogInfo($"[DOKUM] kok={kok.name} yazi={t.name} renk={t.color}");
            foreach (var sr in kok.GetComponentsInChildren<SpriteRenderer>(true))
                Plugin.Logger.LogInfo($"[DOKUM]  {sr.name} aktif={sr.gameObject.activeInHierarchy} sprite={(sr.sprite != null ? sr.sprite.name : "-")} doku={(sr.sprite != null && sr.sprite.texture != null ? sr.sprite.texture.name : "-")} renk={sr.color} draw={sr.drawMode} boyut={sr.size} sira={sr.sortingOrder} mat={(sr.sharedMaterial != null ? sr.sharedMaterial.name : "-")}");
            break;
        }
    }

    private void TemizeGecir()
    {
        if (!KirmiziAtlas.Destek) return;
        foreach (var sr in FindObjectsOfType<SpriteRenderer>(true))
        {
            if (sr == null || sr.sprite == null) continue;
            var yeni = KirmiziAtlas.TemizSprite(sr.sprite);
            if (yeni == null) continue;
            _degisenSprite.Add((sr, sr.sprite));
            sr.sprite = yeni;
        }
    }

    /// <summary>Kare sonunda (çizimden önce): sahne değiştiyse ya da tıklandıysa hemen boya.</summary>
    private void LateUpdate()
    {
        long olc = Olcum.Basla();
        try
        {
            int sh = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            if (sh != _sahne)
            {
                _sahne = sh; _hemenTara = true;
                OluleriAyikla();
                Guvenli.Dene("Haber ekranı", () => { foreach (var h in FindObjectsOfType<AnnouncementPopUp>(true)) HaberKaydet(h); });
                _menuNesne = FindObjectOfType<MainMenuManager>(); // yalnızca sahne değişince (eskiden 0,5 sn'de bir aranıyordu)
                SahneKontrol(); return;
            }
            if (HizliTara > 0 && _temaAktif) { HizliTara--; TemaUygula(); }
        }
        catch { }
        finally { Olcum.Bitir(olc, 1); }
    }

    private MainMenuManager _menuNesne;

    // ---- dilimli yedek tarama (menü): tüm sahneyi bir karede değil, kare başına küçük parçalarla tarar
    private Il2CppArrayBase<SpriteRenderer> _dilimSr;
    private Il2CppArrayBase<TMP_Text> _dilimYazi;
    private int _dilimSira, _dilimAsama;
    private const int DilimBoyu = 80;

    private void DilimliTaramaBaslat()
    {
        if (_dilimAsama != 0) return;
        _dilimAsama = 1; _dilimSira = 0; _dilimSr = null; _dilimYazi = null;
    }

    private void DilimliTaramaAdim()
    {
        if (_dilimAsama == 0) return;
        if (!_temaAktif || _oyunda) { _dilimAsama = 0; _dilimSr = null; _dilimYazi = null; return; }
        switch (_dilimAsama)
        {
            case 1: _dilimSr = FindObjectsOfType<SpriteRenderer>(true); _dilimSira = 0; _dilimAsama = 2; return;
            case 2:
            {
                int son = Math.Min(_dilimSr.Length, _dilimSira + DilimBoyu);
                var parca = new List<SpriteRenderer>(son - _dilimSira);
                for (int i = _dilimSira; i < son; i++) parca.Add(_dilimSr[i]);
                TemaTara(parca, Array.Empty<TMP_Text>());
                _dilimSira = son;
                if (_dilimSira >= _dilimSr.Length) { _dilimSr = null; _dilimAsama = 3; }
                return;
            }
            case 3: _dilimYazi = FindObjectsOfType<TMP_Text>(true); _dilimSira = 0; _dilimAsama = 4; return;
            case 4:
            {
                int son = Math.Min(_dilimYazi.Length, _dilimSira + DilimBoyu);
                var parca = new List<TMP_Text>(son - _dilimSira);
                for (int i = _dilimSira; i < son; i++) parca.Add(_dilimYazi[i]);
                TemaTara(Array.Empty<SpriteRenderer>(), parca);
                _dilimSira = son;
                if (_dilimSira >= _dilimYazi.Length) { _dilimYazi = null; _dilimAsama = 5; }
                return;
            }
            default: RolloverRenkleri(); _dilimAsama = 0; return;
        }
    }

    /// <summary>Sahne değişince silinmiş nesnelerin kayıtlarını atar: yoksa listeler her geçişte büyür ve
    /// her karede dolaşılan ölü kayıtlar uzun oturumda (özellikle telefonda) kasmaya yol açar.</summary>
    private void OluleriAyikla()
    {
        _degisenSprite.RemoveAll(x => x.sr == null);
        _degisenRenk.RemoveAll(x => x.sr == null);
        _degisenYazi.RemoveAll(x => x.t == null);
        if (_bakilan.Count > 20000) _bakilan.Clear();
        if (_temaGorulen.Count > 20000) _temaGorulen.Clear();
        if (_rolloverGorulen.Count > 20000) _rolloverGorulen.Clear();
    }

    internal static string ListeBilgi() => Ornek == null ? "" :
        $"liste: sprite={Ornek._degisenSprite.Count} renk={Ornek._degisenRenk.Count} yazi={Ornek._degisenYazi.Count}";
    private bool _oyunda;
    private float _sonMacTarama = -10f;
    private float _sonOyunTarama;

    /// <summary>Lobi ve oyun içi: yalnızca butonların içindeki parçalar boyanır (oyuncu renkleri, harita vb. dokunulmaz).</summary>
    private static readonly Dictionary<string, Sprite> _seciciSpriteler = new(); // null = mavi yok, dokunma

    private static readonly HashSet<long> _bakilan = new();
    private static readonly HashSet<long> _temaGorulen = new();
    private static readonly HashSet<int> _rolloverGorulen = new();

    private void ButonlariTara()
    {
        // arayüz katmanı (UI): mavi-yeşil renkler + henüz boyanmamış çizimler (atlasta yerinde boyanır)
        List<Sprite> yeniler = null;
        bool atlasYukle = false;
        foreach (var sr in FindObjectsOfType<SpriteRenderer>(true))
        {
            if (sr == null || sr.sprite == null || sr.gameObject.layer != 5) continue;
            var sp = sr.sprite;
            if (!_bakilan.Add(((long)sr.GetInstanceID() << 32) ^ (uint)sp.GetInstanceID())) continue; // daha önce karar verildi
            if (MaviYesil(sr.color) && !OyuncuParcasi(sr) && !OzelEkran(sr))
            {
                if (_islenen.Add(sr.GetInstanceID())) _degisenRenk.Add((sr, sr.color));
                sr.color = RenkDondur(sr.color);
            }
            if (!KirmiziAtlas.Destek) continue; // telefonda görsel boyama yok, yalnızca renkler
            if (sp.name.EndsWith("-Kirmizi") || HaritaCizimi(sp)) continue;
            if (KirmiziAtlas.Boyandi(sp)) continue; // TemizeGecir halleder
            if (OyuncuParcasi(sr) || OzelEkran(sr)) continue;
            if (!KirmiziAtlas.BeyazListe(sp.texture)) continue; // yalnızca bilinen arayüz atlasları
            if (KirmiziAtlas.Basarisiz(sp))
            {
                // yedek yöntem: sprite'ın kırmızı kopyası
                string anahtar = sp.name + "#" + sp.texture.GetInstanceID();
                if (!_seciciSpriteler.TryGetValue(anahtar, out var yeni))
                {
                    try { yeni = TonDondur(sp, true); } catch { yeni = null; }
                    _seciciSpriteler[anahtar] = yeni;
                }
                if (yeni != null) { _degisenSprite.Add((sr, sp)); sr.sprite = yeni; }
                continue;
            }
            atlasYukle = true;
        }
        if (atlasYukle) KirmiziAtlas.TumAtlaslar();
        if (yeniler != null) KirmiziAtlas.SpritelariBoya(yeniler);
        foreach (var pb in FindObjectsOfType<PassiveButton>(true))
            if (pb != null) TemaTara(pb.GetComponentsInChildren<SpriteRenderer>(true), pb.GetComponentsInChildren<TMP_Text>(true));
        RolloverRenkleri();
    }

    /// <summary>Butonların fare üstü/dışı renk ayarları mavi-yeşilse kırmızıya çevrilir (oyun kendisi kırmızı uygular).</summary>
    private static void RolloverRenkleri()
    {
        foreach (var rh in FindObjectsOfType<ButtonRolloverHandler>(true))
        {
            if (rh == null || !_rolloverGorulen.Add(rh.GetInstanceID()) || OzelEkran(rh)) continue;
            if (MaviYesil(rh.OverColor)) rh.OverColor = RenkDondur(rh.OverColor);
            if (MaviYesil(rh.OutColor)) rh.OutColor = RenkDondur(rh.OutColor);
            if (MaviYesil(rh.UnselectedColor)) rh.UnselectedColor = RenkDondur(rh.UnselectedColor);
        }
    }

    internal static bool HaritaCizimiPublic(Sprite sp) => HaritaCizimi(sp);

    /// <summary>Harita simgeleri ve afişleri haritanın kendi çizimi: boyanmaz.</summary>
    private static bool HaritaCizimi(Sprite sp)
    {
        string tex = sp.texture != null ? sp.texture.name : "";
        return tex.IndexOf("MapIcons", StringComparison.OrdinalIgnoreCase) >= 0
            || sp.name.IndexOf("Banner", StringComparison.OrdinalIgnoreCase) >= 0
            || sp.name.IndexOf("FieldBG", StringComparison.OrdinalIgnoreCase) >= 0 // oda listesindeki harita arka planları
            || (sp.name.StartsWith("ICON-") && tex.IndexOf("Map", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    /// <summary>Rol tanıtımı / oyun sonu: renkler anlam taşır (mürettebat mavisi), dokunma.</summary>
    private static bool OzelEkran(Component c) =>
        Haberde(c) || c.GetComponentInParent<IntroCutscene>() != null || c.GetComponentInParent<EndGameManager>() != null
        || c.GetComponentInParent<RolesSettingsMenu>() != null
        || c.GetComponentInParent<MeetingHud>() != null
        || c.GetComponentInParent<Minigame>() != null; // görev pencereleri (Görev Test Edici vb.): renkler anlam taşır // toplantı ekranı: oy simgeleri orijinal kalır // rol menüsü: mavi = mürettebat, kırmızı = sahtekâr

    // ---- Haberler ekranı hiç boyanmaz (kapalıyken de taranır, o yüzden köküne bakılır)
    private static readonly List<Transform> _haberler = new();

    internal static void HaberKaydet(AnnouncementPopUp p)
    {
        if (p == null) return;
        var kok = p.transform;
        foreach (var h in _haberler) if (h != null && h.Pointer == kok.Pointer) return;
        _haberler.RemoveAll(x => x == null);
        _haberler.Add(kok);
        Ornek?.HaberiGeriAl(kok);
    }

    private static bool Haberde(Component c)
    {
        foreach (var h in _haberler) if (h != null && c.transform.IsChildOf(h)) return true;
        return false;
    }

    /// <summary>Ekran kaydedilmeden önce boyanmış parça varsa asıl hâline döner.</summary>
    private void HaberiGeriAl(Transform kok)
    {
        _degisenSprite.RemoveAll(x => { if (x.sr == null || !x.sr.transform.IsChildOf(kok)) return false; x.sr.sprite = x.asil; return true; });
        _degisenRenk.RemoveAll(x => { if (x.sr == null || !x.sr.transform.IsChildOf(kok)) return false; x.sr.color = x.asil; return true; });
        _degisenYazi.RemoveAll(x => { if (x.t == null || !x.t.transform.IsChildOf(kok)) return false; x.t.color = x.asil; return true; });
    }

    private static bool OyuncuParcasi(Component c)
    {
        if (c.GetComponentInParent<PlayerParticle>() != null) return true;
        if (c.GetComponentInParent<PlayerControl>() != null) return true;
        if (c.GetComponentInParent<PoolablePlayer>() != null) return true;
        if (c is Renderer r && r.sharedMaterial != null && r.sharedMaterial.name.IndexOf("Player", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }
    private void Awake() { Ornek = this; }

    /// <summary>Fare bir butonun üstüne gelince/çıkınca o butonu beklemeden boyar.</summary>
    internal void ButonuBoya(Transform kok)
    {
        if (!_temaAktif || kok == null || OzelEkran(kok)) return;
        TemaTara(kok.GetComponentsInChildren<SpriteRenderer>(true), kok.GetComponentsInChildren<TMP_Text>(true));
    }

    // ---- test (F8) ----
    private static readonly string[] TestAdlari = { "Otomatik (bugünün tarihi)", "29 Ekim", "10 Kasım", "23 Nisan", "Milli yas (siteden)" };
    private int _test;
    private TimeSpan _saatFarki = TimeSpan.Zero;

    private DateTime Simdi => DateTime.Now + _saatFarki;

    // ---- durum ----
    private OzelGun _aktif = OzelGun.Yok;
    private float _sonKontrol;
    private bool _menuVar, _lobiVar, _tema, _temaAktif;
    private readonly HashSet<int> _islenen = new();

    private SpriteRenderer _logo;
    private Color _logoRenk;
    private Sprite _logoSprite;
    private Vector3 _logoPos, _logoOlcek;
    private readonly List<(SpriteRenderer sr, Sprite asil)> _degisenSprite = new();
    private readonly List<(SpriteRenderer sr, Color asil)> _degisenRenk = new();
    private readonly List<(TMP_Text t, Color asil)> _degisenYazi = new();
    private static readonly Dictionary<string, Sprite> _kirmiziSpriteler = new();

    /// <summary>Milli bayramda tonu kırmızıya döndürülen menü parçaları (arka plan + butonlar).</summary>
    private static readonly HashSet<string> KirmiziParcalar = new()
    {
        "IMAGE-ShipBG", "CTAInactive", "CTAActive", "StandardInactive", "StandardActive",
        "StandardNoShadow", "StandardNoShadowActive", "StandardNoShadowInactive",
        "PlayModeInactive", "PlayModeActive",
        "BUTTON-FListInactive", "BUTTON-FListActive", "BUTTON-FListSelected",
    };
    private GameObject _menuKok;      // bayrak + alt yazı
    private readonly List<SpriteRenderer> _bayrakSeritleri = new();
    private float _bayrakAltY;
    private bool _yariya;



    private TextMeshPro _testYazi;
    private float _testYaziBitis;

    private static Sprite _yuvarlak, _kare;
    private static Texture2D _bayrakTex;
    private static TMP_FontAsset _font;

    // ------------------------------------------------------------------ tarih
    internal static bool TestYas;

    private static OzelGun GunuBul(DateTime t)
    {
        if (Remote.Yas || TestYas) return OzelGun.Yas; // sitedeki "yas": true -> her şeyin önüne geçer
        switch (t.Month)
        {
            case 4 when t.Day == 23: return OzelGun.Cocuk;
            case 5 when t.Day == 19: return OzelGun.Genclik;
            case 8 when t.Day == 30: return OzelGun.Zafer;
            case 10 when t.Day == 29: return OzelGun.Cumhuriyet;
            case 11 when t.Day == 10: return OzelGun.Anma;
        }
        return OzelGun.Yok;
    }

    private static bool MilliBayram(OzelGun g) =>
        g == OzelGun.Cumhuriyet || g == OzelGun.Cocuk || g == OzelGun.Genclik || g == OzelGun.Zafer;

    private string AltYazi(OzelGun g, DateTime t) => g switch
    {
        OzelGun.Cumhuriyet => "Cumhuriyet Bayramımız kutlu olsun!",
        OzelGun.Cocuk => "Ulusal Egemenlik ve Çocuk Bayramı kutlu olsun!",
        OzelGun.Genclik => "Gençlik ve Spor Bayramı kutlu olsun!",
        OzelGun.Zafer => "Zafer Bayramımız kutlu olsun!",
        OzelGun.Anma => "Atatürk'ü saygı ve özlemle anıyoruz.",
        _ => null
    };

    // ------------------------------------------------------------------ döngü
    private float _sonKoruma;
    private int _koruSira;

    private void Update()
    {
        long olc = Olcum.Basla();
        try
        {
            TestTusu();

            if (Time.time - _sonKontrol > 0.5f)
            {
                _sonKontrol = Time.time;
                SahneKontrol();
            }

            BayrakDalgala();
            { long d = Olcum.Basla(); DilimliTaramaAdim(); Olcum.Uzun(d, "Dilim"); }
            // maçta renk koruması 0,2 sn'de bir yeter (menüde her karede: fareyle üstüne gelince renk anında düzelsin)
            if (ShipStatus.Instance == null || Time.unscaledTime - _sonKoruma >= 0.2f) { _sonKoruma = Time.unscaledTime; long k = Olcum.Basla(); ButonYazilariniKoru(); Olcum.Bitir(k, 6); }
            if (_testYazi != null && Time.time > _testYaziBitis) { Destroy(_testYazi.gameObject); _testYazi = null; }
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning("Özel gün hata: " + ex.Message);
        }
        finally { Olcum.Bitir(olc, 0); }
    }

    private GameObject _galeri;

    /// <summary>TEST: F9 altı pozu uzay ekranında yan yana sabit gösterir.</summary>
    private void PozGalerisi()
    {
        if (_galeri != null) { Destroy(_galeri); _galeri = null; return; }
        var ornek = FindObjectOfType<PlayerParticle>();
        var ekran = EkranSinir();
        if (ornek == null || ornek.myRend == null || ekran == null) return;
        var e = ekran.Value;
        _galeri = new GameObject("PozGalerisi");
        var adlar = new[] { "Asset 5", "Asset 6", "Asset 9", "Asset 11", "Asset 13", "Asset 15" };
        var hepsi = Resources.FindObjectsOfTypeAll<Sprite>();
        for (int i = 0; i < adlar.Length; i++)
        {
            Sprite sp = null;
            foreach (var x in hepsi) if (x != null && x.name == adlar[i] && Mathf.Abs(x.rect.height - 333f) < 1f) { sp = x; break; }
            if (sp == null) continue;
            var go = new GameObject(adlar[i]);
            go.transform.SetParent(_galeri.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sharedMaterial = ornek.myRend.sharedMaterial;
            sr.sortingLayerID = ornek.myRend.sortingLayerID; sr.sortingOrder = ornek.myRend.sortingOrder;
            sr.maskInteraction = ornek.myRend.maskInteraction;
            float sc = e.size.y * 0.2f / sp.bounds.size.y;
            go.transform.localScale = new Vector3(sc, sc, 1f);
            go.transform.position = new Vector3(e.min.x + e.size.x * (0.17f + 0.3f * (i % 3)), e.center.y + (i < 3 ? 0.2f : -0.2f) * e.size.y, ornek.transform.position.z);
            Susle(sr);
        }
    }

    private void TestTusu() { } // test tuşları (F8/F9/F10) yayında kapalı

    private void SahneKontrol()
    {
        bool menu = _menuNesne != null;
        bool lobi = LobbyBehaviour.Instance != null && HudManager.InstanceExists;
        var t = Simdi;
        var gun = GunuBul(t);

        bool tema = Plugin.KirmiziTemaAktif;
        if (gun != _aktif || menu != _menuVar || lobi != _lobiVar || tema != _tema || (_menuKok == null && _menuVar && AltYazi(gun, t) != null))
        {
            Temizle();
            _aktif = gun; _menuVar = menu; _lobiVar = lobi; _tema = tema;
            if (menu) MenuKur(gun, t);
        }

        // kırmızı tema: menü ve menüden açılan ekranlar (Oyna, Çevrimiçi, Oyun Bul, filtreler ...); lobi ve oyun hariç
        bool oyunda = LobbyBehaviour.Instance != null || ShipStatus.Instance != null;
        _temaAktif = (tema || MilliBayram(gun)) && gun != OzelGun.Anma && gun != OzelGun.Yas;
        _oyunda = oyunda;
        if (_temaAktif)
        {
            // Yeni açılan ekranlar tıklama (HizliTara) ve sahne değişimiyle hemen boyanır; bu zamanlayıcı yalnızca yedek.
            // Sık tutmak her seferinde tüm sahneyi taradığı için telefonda düzenli takılmaya yol açıyordu.
            float aralik = !oyunda ? 5f : (ShipStatus.Instance != null ? float.MaxValue : 5f);
            if (_hemenTara || Time.time - _sonOyunTarama > aralik)
            {
                bool periyodik = !_hemenTara;
                _hemenTara = false; _sonOyunTarama = Time.time;
                if (periyodik && !oyunda) DilimliTaramaBaslat(); // menü yedeği: birkaç kareye yayılır, takılma yapmaz
                else { long k = Olcum.Basla(); TemaUygula(periyodik); Olcum.Uzun(k, "TemaUygula"); }
            }
        }
        else if (_degisenSprite.Count + _degisenRenk.Count + _degisenYazi.Count > 0) TemaGeriAl();
    }

    private void Temizle()
    {
        if (_logo != null)
        {
            _logo.color = _logoRenk;
            if (_logoSprite != null) _logo.sprite = _logoSprite;
            _logo.transform.localPosition = _logoPos;
            _logo.transform.localScale = _logoOlcek;
        }
        _logo = null; _logoSprite = null;
        if (_menuKok != null) Destroy(_menuKok);
        _menuKok = null; _bayrakSeritleri.Clear();
        if (KarakterModu) { KarakterModu = false; MevcutKarakterleriBoya(); }
        _aktif = OzelGun.Yok;
    }

    // ------------------------------------------------------------------ ana menü
    private void MenuKur(OzelGun gun, DateTime t)
    {

        foreach (var sr in FindObjectsOfType<SpriteRenderer>(true))
        {
            if (sr != null && sr.sprite != null && (sr.sprite.name == "LOGO-AU-TR" || sr.sprite.name == "LOGO-AU")) { _logo = sr; break; }
        }
        if (_logo == null) return;
        _logoRenk = _logo.color;
        _logoPos = _logo.transform.localPosition;
        _logoOlcek = _logo.transform.localScale;

        // 10 Kasım ve milli yas: yalnızca logo değişir (siyah logo + yas kurdelesi)
        if (gun == OzelGun.Anma || gun == OzelGun.Yas)
        {
            var yas = YasLogosu(_logo.sprite);
            if (yas != null) { _logoSprite = _logo.sprite; _logo.sprite = yas; _logo.color = Color.white; }
            return;
        }

        // kırmızı tema: yamanın varsayılan menü rengi (ayardan kapatılabilir); milli bayramda her zaman açık

        string yazi = AltYazi(gun, t);
        if (yazi == null) return;

        // milli bayram: logo kırmızı, biraz küçülüp sola kayar, sağına dalgalanan bayrak (direksiz)
        var b0 = GorunurSinir(_logo);
        // kırmızı arka planda logo beyaz kalır (bayrak renkleri)
        const float kucul = 0.84f;
        _logo.transform.localScale = _logoOlcek * kucul;
        var b1 = GorunurSinir(_logo);
        _logo.transform.position += new Vector3(b0.min.x - b1.min.x - b0.size.y * 0.4f, b0.center.y - b1.center.y, 0f);
        var b = GorunurSinir(_logo);
        float h = b0.size.y;

        _menuKok = new GameObject("AutOzelGun");
        _menuKok.transform.SetParent(_logo.transform.parent, true);
        _menuKok.transform.position = new Vector3(b.center.x, b.center.y, _logo.transform.position.z - 0.01f);
        int katman = _logo.sortingLayerID, sira = _logo.sortingOrder;

        float bosluk = h * 0.15f;
        float bayrakH = h * 0.8f;
        var ekran0 = EkranSinir();
        if (ekran0.HasValue)
        {
            float yer = ekran0.Value.min.x - h * 0.5f - (b.max.x + bosluk);
            if (yer > 0f) bayrakH = Mathf.Min(bayrakH, yer / 1.5f);
        }
        BayrakKur(b.max.x + bosluk - b.center.x, bayrakH, katman, sira);
        MilliBayramSon(gun, t, yazi, b, h, katman, sira);
    }

    /// <summary>Ana menü arka planını ve butonlarını mavi-yeşilden kırmızıya döndürür; doku ve gölgeler aynı kalır.</summary>
    private void TemaGeriAl()
    {
        foreach (var (sr, asil) in _degisenSprite) if (sr != null) sr.sprite = asil;
        foreach (var (sr, asil) in _degisenRenk) if (sr != null) sr.color = asil;
        foreach (var (t, asil) in _degisenYazi) if (t != null) t.color = asil;
        _degisenSprite.Clear(); _degisenRenk.Clear(); _degisenYazi.Clear(); _islenen.Clear(); _bakilan.Clear(); _temaGorulen.Clear(); _rolloverGorulen.Clear();
    }

    /// <summary>Sahnedeki mavi-yeşil arayüz parçalarını kırmızıya döndürür (yeni açılan ekranlar dahil; tekrar çağrılabilir).</summary>
    private void TemaTara() => TemaTara(FindObjectsOfType<SpriteRenderer>(true), FindObjectsOfType<TMP_Text>(true));

    private void TemaTara(IEnumerable<SpriteRenderer> rendererlar, IEnumerable<TMP_Text> yazilar)
    {
        foreach (var sr in rendererlar)
        {
            if (sr == null) continue;
            var sp0 = sr.sprite;
            if (sp0 == null) continue;
            // Bu renderer bu sprite'la daha önce incelendiyse adını (pahalı) yeniden okuma; yalnızca rengine bak.
            long anahtar = ((long)sr.GetInstanceID() << 32) ^ (uint)sp0.GetInstanceID();
            if (!_temaGorulen.Add(anahtar))
            {
                if (MaviYesil(sr.color) && !OyuncuParcasi(sr) && !OzelEkran(sr))
                {
                    if (_islenen.Add(sr.GetInstanceID())) _degisenRenk.Add((sr, sr.color));
                    sr.color = RenkDondur(sr.color);
                }
                continue;
            }
            string ad = sp0.name;
            bool secici = SeciciParca(ad);
            if (KirmiziAtlas.Destek && (KirmiziParcalar.Contains(ad) || secici) && !KirmiziAtlas.Boyandi(sr.sprite) && !Haberde(sr))
            {
                if (!_kirmiziSpriteler.TryGetValue(ad, out var yeni) || yeni == null)
                {
                    yeni = TonDondur(sr.sprite, secici);
                    if (yeni == null) continue;
                    _kirmiziSpriteler[ad] = yeni;
                }
                _degisenSprite.Add((sr, sr.sprite));
                sr.sprite = yeni;
            }
            if (MaviYesil(sr.color) && !OyuncuParcasi(sr) && !OzelEkran(sr))
            {
                if (_islenen.Add(sr.GetInstanceID())) _degisenRenk.Add((sr, sr.color));
                sr.color = RenkDondur(sr.color);
            }
        }
        foreach (var t in yazilar)
        {
            if (t == null || !MaviYesil(t.color)) continue;
            if (OzelEkran(t)) continue;
            if (_oyunda && t.GetComponentInParent<PlayerControl>() != null) continue; // oyuncu isimleri
            if (_islenen.Add(t.GetInstanceID())) _degisenYazi.Add((t, t.color));
            t.color = RenkDondur(t.color);
        }
    }

    private static bool MaviYesil(Color c)
    {
        // Color.RGBToHSV ile aynı sonuç, oyun motoruna çağrı yapmadan (her karede çok kez çağrılıyor).
        float r = c.r, g = c.g, b = c.b;
        float mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b));
        if (mx <= 0f) return false;
        float d = mx - mn;
        if (d / mx < 0.15f || d <= 0f) return false;
        float h;
        if (mx == r) h = (g - b) / d / 6f;
        else if (mx == g) h = (2f + (b - r) / d) / 6f;
        else h = (4f + (r - g) / d) / 6f;
        if (h < 0f) h += 1f;
        return h >= 0.35f && h <= 0.6f;
    }

    /// <summary>Fare üstüne gelince oyun rengi yeniden mavi-yeşile çeker; izlenen parçaları her karede düzelt.</summary>
    private void ButonYazilariniKoru()
    {
        if (!_temaAktif) return;
        // Her karede hepsine bakmak yerine sırayla ~30'ar tane (tam tur birkaç karede tamamlanır).
        int n = _degisenRenk.Count + _degisenYazi.Count;
        if (n == 0) return;
        int adim = Math.Min(n, 30);
        for (int j = 0; j < adim; j++)
        {
            int i = (_koruSira + j) % n;
            if (i < _degisenRenk.Count)
            {
                var sr = _degisenRenk[i].sr;
                if (sr != null && MaviYesil(sr.color)) sr.color = RenkDondur(sr.color);
            }
            else
            {
                var t = _degisenYazi[i - _degisenRenk.Count].t;
                if (t != null && MaviYesil(t.color)) t.color = RenkDondur(t.color);
            }
        }
        _koruSira = (_koruSira + adim) % n;
    }

    private static Color RenkDondur(Color c)
    {
        Color.RGBToHSV(c, out float hh, out float ss, out float vv);
        if (ss < 0.05f) return c;
        var n = Color.HSVToRGB(0.965f, Mathf.Min(1f, ss * 1.7f), Mathf.Min(1f, vv * 1.08f));
        n.a = c.a;
        return n;
    }

    /// <summary>Resimli parçalar: yalnızca mavi-yeşil pikseller döner (çizimin geri kalanı bozulmaz).</summary>
    private static bool SeciciParca(string ad) =>
        ad == "BackArrow" || ad.StartsWith("IMAGE-CreateLobby") || ad.StartsWith("IMAGE-EnterCode") || ad.StartsWith("IMAGE-FindGame");

    private static readonly Dictionary<int, Texture2D> _atlaslar = new();

    /// <summary>Atlası bir kez okunabilir kopyaya çevirir (her sprite için yeniden okumamak için).</summary>
    private static Texture2D AtlasOku(Texture2D src)
    {
        int id = src.GetInstanceID();
        if (_atlaslar.TryGetValue(id, out var t) && t != null) return t;
        var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(src, rt);
        var onceki = RenderTexture.active;
        RenderTexture.active = rt;
        t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
        t.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
        t.Apply(false, false);
        RenderTexture.active = onceki;
        RenderTexture.ReleaseTemporary(rt);
        t.hideFlags = HideFlags.HideAndDontSave;
        _atlaslar[id] = t;
        return t;
    }

    /// <summary>Kırmızı kopya üretir; seçici modda hiç mavi-yeşil piksel yoksa null döner.</summary>
    private static Sprite TonDondur(Sprite asil, bool secici = false)
    {
        var src = asil.texture;
        var tr = asil.textureRect;
        int x0 = (int)tr.x, y0 = (int)tr.y, w = (int)tr.width, h = (int)tr.height;
        if (w <= 0 || h <= 0) return null;
        var atlas = AtlasOku(src);
        var px = atlas.GetPixels(x0, y0, w, h);
        bool kart = asil.name.StartsWith("IMAGE-CreateLobby") || asil.name.StartsWith("IMAGE-EnterCode") || asil.name.StartsWith("IMAGE-FindGame");
        int bantSiniri = secici && kart ? (int)(h * 0.3f) : 0;
        int degisen = 0;
        // arka plan: sıkıştırma bloklarındaki renk gürültüsü büyümesin diye ton/doygunluk sabit, yalnızca parlaklık korunur
        bool duz = asil.name == "IMAGE-ShipBG";
        float ortHue = 0f, ortSat = 0f;
        if (duz)
        {
            double sx = 0, sy = 0, st = 0; int n0 = 0;
            foreach (var c0 in px)
            {
                if (c0.a < 0.02f) continue;
                Color.RGBToHSV(c0, out float h0, out float s0, out _);
                float hd = Mathf.Repeat(h0 + 0.495f, 1f) * Mathf.PI * 2f;
                sx += System.Math.Cos(hd) * s0; sy += System.Math.Sin(hd) * s0; st += s0; n0++;
            }
            ortHue = Mathf.Repeat((float)(System.Math.Atan2(sy, sx) / (System.Math.PI * 2)), 1f);
            ortSat = n0 > 0 ? Mathf.Min(1f, (float)(st / n0) * 1.7f) : 0.6f;
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                if (c.a < 0.02f) continue;
                float lum = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                var n = Color.HSVToRGB(ortHue, ortSat, Mathf.Min(1f, lum * 1.08f));
                n.a = c.a; px[i] = n; degisen++;
            }
        }
        else
        for (int i = 0; i < px.Length; i++)
        {
            var c = px[i];
            if (c.a < 0.02f) continue;
            Color.RGBToHSV(c, out float hh, out float ss, out float vv);
            if (ss < 0.05f) continue;
            if (secici && (ss < 0.08f || hh < 0.38f || hh > 0.58f)) continue;
            if (bantSiniri > 0 && i / w > bantSiniri) continue; // resimli kart: yalnızca alttaki yazı bandı
            var n = Color.HSVToRGB(Mathf.Repeat(hh + 0.495f, 1f), Mathf.Min(1f, ss * 1.7f), Mathf.Min(1f, vv * 1.08f));
            n.a = c.a;
            px[i] = n;
            degisen++;
        }
        if (secici && degisen < 4) return null;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.Apply(false, false);
        tex.filterMode = src.filterMode;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.hideFlags = HideFlags.HideAndDontSave;
        var pv = new Vector2(asil.pivot.x / asil.rect.width, asil.pivot.y / asil.rect.height);
        var yeni = Sprite.Create(tex, new Rect(0, 0, w, h), pv, asil.pixelsPerUnit, 0u, SpriteMeshType.FullRect, asil.border); // 9-slice köşeleri korunur
        yeni.name = asil.name + "-Kirmizi";
        yeni.hideFlags = HideFlags.HideAndDontSave;
        return yeni;
    }

    private static Sprite _yasLogo;

    private static Sprite YasLogosu(Sprite asil)
    {
        if (_yasLogo != null) return _yasLogo;
        var asm = typeof(OzelGunlerDavranis).Assembly;
        using var st = asm.GetManifestResourceStream("AUTurkishTranslations.Resources.LOGO-AU-yas.png");
        if (st == null || asil == null) return null;
        var ms = new System.IO.MemoryStream(); st.CopyTo(ms);
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!ImageConversion.LoadImage(tex, ms.ToArray(), false)) return null;
        tex.filterMode = FilterMode.Bilinear;
        tex.hideFlags = HideFlags.HideAndDontSave;
        var r = asil.rect;
        var pv = new Vector2(asil.pivot.x / r.width, asil.pivot.y / r.height);
        float ppu = asil.pixelsPerUnit * tex.width / r.width;
        _yasLogo = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pv, ppu);
        _yasLogo.name = "LOGO-AU-YAS";
        _yasLogo.hideFlags = HideFlags.HideAndDontSave;
        return _yasLogo;
    }

    private void MilliBayramSon(OzelGun gun, DateTime t, string yazi, Bounds b, float h, int katman, int sira)
    {
        var renk = Color.white;
        var ekran = EkranSinir();
        TextMeshPro tm;
        if (ekran.HasValue)
        {
            // sağdaki uzay ekranının sol alt köşesi
            var e = ekran.Value;
            float pay = e.size.y * 0.045f;
            var dunya = new Vector3(e.min.x + pay * 1.3f, e.min.y + pay, _logo.transform.position.z - 0.5f);
            tm = Yazi(_menuKok.transform, yazi, _menuKok.transform.InverseTransformPoint(dunya), e.size.y * 0.55f, renk, 0, 500);
            tm.alignment = TextAlignmentOptions.BottomLeft;
            tm.rectTransform.pivot = new Vector2(0f, 0f);
            tm.rectTransform.sizeDelta = new Vector2(e.size.x * 0.9f, e.size.y * 0.12f);
            tm.enableAutoSizing = true;
            tm.fontSizeMin = 0.5f;
            tm.fontSizeMax = e.size.y * 0.55f;
        }
        else
        {
            tm = Yazi(_menuKok.transform, yazi, new Vector3(b.min.x - b.center.x, -h * 0.5f - h * 0.1f, 0f), h * 2.3f, renk, katman, sira + 2);
            tm.alignment = TextAlignmentOptions.TopLeft;
            tm.rectTransform.pivot = new Vector2(0f, 1f);
            tm.rectTransform.sizeDelta = new Vector2(b.size.x * 1.25f, h * 0.6f);
            tm.enableAutoSizing = true;
            tm.fontSizeMin = 0.5f;
            tm.fontSizeMax = h * 2.3f;
        }

        if (MilliBayram(gun)) { KarakterModu = true; MevcutKarakterleriBoya(); }
    }

    /// <summary>Ana menüdeki uzay ekranı: karakterlerin içinde uçtuğu maskenin sınırları.</summary>
    private static Bounds? EkranSinir()
    {
        Bounds? en = null;
        foreach (var m in FindObjectsOfType<SpriteMask>())
        {
            if (m == null || !m.gameObject.activeInHierarchy) continue;
            var bb = m.bounds;
            if (en == null || bb.size.x * bb.size.y > en.Value.size.x * en.Value.size.y) en = bb;
        }
        return en;
    }

    // ------------------------------------------------------------------ uçan karakterler
    internal static bool KarakterModu;
    /// <summary>
    /// Uçan karakter pozları: elin yeri (sprite pikseli, sol üstten), sopanın yatıklığı ve bayrağın açıldığı yön.
    /// Her poz ayrı ayrı incelendi: karakter hangi yöne bakıyorsa bayrak o yöne, yüzü kapatmadan.
    /// </summary>
    private static readonly Dictionary<string, (Vector2 el, float yatik, bool sola)> Pozlar = new()
    {
        ["Asset 5"] = (new Vector2(35, 175), 20f, true),    // ayakta, sola bakıyor: önde, sol elinde
        ["Asset 6"] = (new Vector2(208, 212), 12f, false),  // ayakta, bize bakıyor: yanında, sağ elinde
        ["Asset 9"] = (new Vector2(135, 222), 25f, true),   // oturmuş, sola bakıyor: eli dizinde
        ["Asset 11"] = (new Vector2(215, 255), 25f, false), // oturmuş, sağa bakıyor: eli dizinde
        ["Asset 13"] = (new Vector2(95, 195), 25f, true),   // çömelmiş, sola bakıyor: göğsünün önünde
        ["Asset 15"] = (new Vector2(210, 222), 28f, false), // sağa bakıyor, kolu karnının önünde
    };
    private const string BayrakAdi = "AutElBayragi";

    internal static void KarakteriSusle(PlayerParticle p)
    {
        if (p == null || p.myRend == null) return;
        Susle(p.myRend);
    }

    private static void Susle(SpriteRenderer rend)
    {
        var mevcut = rend.transform.Find(BayrakAdi);
        if (!KarakterModu)
        {
            if (mevcut != null) UnityEngine.Object.Destroy(mevcut.gameObject);
            return;
        }
        PlayerMaterial.SetColors(0, rend); // kırmızı
        string ad = rend.sprite != null ? rend.sprite.name : "";
        if (mevcut != null)
        {
            if (mevcut.childCount > 0 && mevcut.GetChild(0).name == ad) return; // aynı poz
            mevcut.name = "silinecek"; UnityEngine.Object.Destroy(mevcut.gameObject);
        }

        var sb = rend.sprite != null ? rend.sprite.bounds : new Bounds(Vector3.zero, Vector3.one);
        float boy = sb.size.y;
        var kok = new GameObject(BayrakAdi);
        kok.transform.SetParent(rend.transform, false);
        new GameObject(ad).transform.SetParent(kok.transform, false); // poz etiketi

        // pozun elinin bulunduğu nokta (sprite pikseli, üstten)
        Vector3 el; float aci; bool ayna;
        if (Pozlar.TryGetValue(ad, out var poz) && rend.sprite != null)
        {
            var r = rend.sprite.rect; var pv = rend.sprite.pivot;
            float ppu = r.width / sb.size.x;
            el = new Vector3((poz.el.x - pv.x) / ppu, (r.height - poz.el.y - pv.y) / ppu, 0f);
            ayna = poz.sola;
            if (rend.flipX) { el.x = -el.x; ayna = !ayna; }
            aci = ayna ? poz.yatik : -poz.yatik;
        }
        else
        {
            el = new Vector3(sb.center.x + sb.size.x * 0.36f, sb.center.y, 0f);
            ayna = false; aci = -15f;
        }
        kok.transform.localPosition = el;
        kok.transform.localRotation = Quaternion.Euler(0, 0, aci);
        kok.transform.localScale = new Vector3(ayna ? -1f : 1f, 1f, 1f);

        var direk = new GameObject("direk");
        direk.transform.SetParent(kok.transform, false);
        var dsr = direk.AddComponent<SpriteRenderer>();
        dsr.sprite = Kare(); dsr.color = new Color(0.55f, 0.36f, 0.2f);
        dsr.sortingLayerID = rend.sortingLayerID; dsr.sortingOrder = rend.sortingOrder;
        dsr.maskInteraction = rend.maskInteraction;
        float k = Kare().bounds.size.x;
        direk.transform.localScale = new Vector3(boy * 0.035f / k, boy * 1.05f / k, 1f);
        direk.transform.localPosition = new Vector3(0f, boy * 0.25f, -0.001f);

        var tex = BayrakDokusu();
        float bh = boy * 0.36f;
        var bayrak = new GameObject("bayrak");
        bayrak.transform.SetParent(kok.transform, false);
        var bsr = bayrak.AddComponent<SpriteRenderer>();
        bsr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0f, 1f), tex.height / bh);
        bsr.sortingLayerID = rend.sortingLayerID; bsr.sortingOrder = rend.sortingOrder;
        bsr.maskInteraction = rend.maskInteraction;
        bayrak.transform.localPosition = new Vector3(boy * 0.018f, boy * 0.77f, -0.001f);

        // sopayı kavrayan el (gövdenin önünde)
        var elGo = new GameObject("el");
        elGo.transform.SetParent(kok.transform, false);
        var esr = elGo.AddComponent<SpriteRenderer>();
        esr.sprite = El();
        esr.sortingLayerID = rend.sortingLayerID; esr.sortingOrder = rend.sortingOrder;
        esr.maskInteraction = rend.maskInteraction;
        float es = boy * 0.27f / El().bounds.size.y;
        elGo.transform.localScale = new Vector3(es, es, 1f);
        elGo.transform.localPosition = new Vector3(0f, 0f, -0.002f);
    }

    private static Sprite _el;

    /// <summary>Oyunun kendi "kavrayan el" çizimi (SG_hands_R), kırmızıya boyanmış.</summary>
    private static Sprite El()
    {
        if (_el != null) return _el;
        var asm = typeof(OzelGunlerDavranis).Assembly;
        using var st = asm.GetManifestResourceStream("AUTurkishTranslations.Resources.el_yumruk.png");
        var ms = new System.IO.MemoryStream(); st!.CopyTo(ms);
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        ImageConversion.LoadImage(tex, ms.ToArray(), false);
        tex.filterMode = FilterMode.Bilinear;
        tex.hideFlags = HideFlags.HideAndDontSave;
        // pivot: kıvrık parmakların içi (sopanın geçtiği yer)
        _el = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        _el.hideFlags = HideFlags.HideAndDontSave;
        return _el;
    }

    private static void MevcutKarakterleriBoya()
    {
        foreach (var p in FindObjectsOfType<PlayerParticle>())
        {
            if (p == null) continue;
            if (!KarakterModu) { var m = p.transform.Find(BayrakAdi); if (m != null) Destroy(m.gameObject); }
            KarakteriSusle(p);
            if (!KarakterModu && p.myRend != null) PlayerMaterial.SetColors(UnityEngine.Random.Range(0, 12), p.myRend);
        }
    }

    private static Bounds? _gorunurOran;

    /// <summary>Logonun şeffaf kenarları hariç görünen kısmının dünya sınırları.</summary>
    private static Bounds GorunurSinir(SpriteRenderer sr)
    {
        var b = sr.bounds;
        try
        {
            if (_gorunurOran == null)
            {
                var sp = sr.sprite; var tex = sp.texture; var r = sp.textureRect;
                var px = tex.GetPixels32();
                int tw = tex.width;
                int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
                for (int y = (int)r.y; y < (int)(r.y + r.height); y += 2)
                    for (int x = (int)r.x; x < (int)(r.x + r.width); x += 2)
                        if (px[y * tw + x].a > 40) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
                if (x1 < 0) return b;
                float u0 = (x0 - r.x) / r.width, u1 = (x1 - r.x) / r.width, v0 = (y0 - r.y) / r.height, v1 = (y1 - r.y) / r.height;
                _gorunurOran = new Bounds(new Vector3((u0 + u1) / 2f, (v0 + v1) / 2f, 0f), new Vector3(u1 - u0, v1 - v0, 0f));
            }
            var o = _gorunurOran.Value;
            var c = new Vector3(b.min.x + o.center.x * b.size.x, b.min.y + o.center.y * b.size.y, b.center.z);
            return new Bounds(c, new Vector3(o.size.x * b.size.x, o.size.y * b.size.y, b.size.z));
        }
        catch { return b; }
    }

    private void BayrakKur(float solX, float bayrakH, int katman, int sira)
    {
        var tex = BayrakDokusu();
        float ppu = tex.height / bayrakH;
        _yariya = false;
        _bayrakAltY = 0f;
        const int serit = 60;
        int sw = tex.width / serit;
        for (int i = 0; i < serit; i++)
        {
            var go = new GameObject("bayrak" + i);
            go.transform.SetParent(_menuKok.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(i * sw, 0, sw + (i < serit - 1 ? 1 : 0), tex.height), new Vector2(0f, 0.5f), ppu);
            sr.sortingLayerID = katman; sr.sortingOrder = sira + 1;
            go.transform.localPosition = new Vector3(solX + i * sw / ppu, _bayrakAltY, 0f);
            _bayrakSeritleri.Add(sr);
        }
    }

    private void BayrakDalgala()
    {
        if (_bayrakSeritleri.Count == 0 || _bayrakSeritleri[0] == null) return;
        float t = Time.time;
        int n = _bayrakSeritleri.Count;
        float genlik = _yariya ? 0.006f : 0.016f;
        float hiz = _yariya ? 1.4f : 3.2f;
        for (int i = 0; i < n; i++)
        {
            var sr = _bayrakSeritleri[i];
            if (sr == null) continue;
            float k = (float)i / n;
            float dalga = Mathf.Sin(t * hiz - i * 0.16f);
            var p = sr.transform.localPosition;
            p.y = _bayrakAltY + dalga * genlik * k * 3f;
            sr.transform.localPosition = p;
            float isik = 0.9f + 0.1f * Mathf.Sin(t * hiz - i * 0.16f + 1.2f);
            sr.color = new Color(isik, isik, isik, 1f);
        }
    }

    // ------------------------------------------------------------------ yardımcılar
    private void TestYazisi(string s)
    {
        var cam = Camera.main;
        if (cam == null) return;
        if (_testYazi != null) Destroy(_testYazi.gameObject);
        _testYazi = Yazi(cam.transform, s, new Vector3(0f, -cam.orthographicSize + 0.5f, 5f), 2.2f, new Color(1f, 0.9f, 0.3f), 0, 990);
        _testYazi.alignment = TextAlignmentOptions.Center;
        _testYazi.rectTransform.sizeDelta = new Vector2(10f, 0.5f);
        _testYaziBitis = Time.time + 3f;
    }

    private static TextMeshPro Yazi(Transform parent, string text, Vector3 pos, float size, Color c, int katman, int sira)
    {
        var go = new GameObject("yazi");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var t = go.AddComponent<TextMeshPro>();
        var f = Font();
        if (f != null) t.font = f;
        t.fontSize = size;
        t.enableWordWrapping = false;
        t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta = new Vector2(8f, 0.6f);
        t.color = c;
        t.outlineWidth = 0.22f;
        t.outlineColor = new Color32(0, 0, 0, 255);
        t.text = text;
        var mr = t.GetComponent<MeshRenderer>();
        if (mr != null) { mr.sortingLayerID = katman; mr.sortingOrder = sira; }
        return t;
    }

    private static TMP_FontAsset Font()
    {
        if (_font != null) return _font;
        foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_FontAsset>()))
        {
            var f = o?.TryCast<TMP_FontAsset>();
            if (f == null) continue;
            if (f.name == "Barlow-Bold SDF") { _font = f; break; }
            if (_font == null && f.name == "Barlow-SemiBold SDF") _font = f;
        }
        if (_font != null) TurkishFontLoader.AttachToFont(_font);
        return _font;
    }

    private static Texture2D YeniDoku(int w, int h, Func<float, float, Color32> renk, int ss = 3)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Il2CppStructArray<Color32>(w * h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int r = 0, g = 0, b = 0, a = 0;
                for (int sy = 0; sy < ss; sy++)
                    for (int sx = 0; sx < ss; sx++)
                    {
                        var c = renk((x + (sx + 0.5f) / ss) / w, (y + (sy + 0.5f) / ss) / h);
                        r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a;
                    }
                int n = ss * ss;
                px[y * w + x] = a == 0 ? new Color32(255, 255, 255, 0)
                    : new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / n));
            }
        tex.SetPixels32(px);
        tex.Apply();
        tex.hideFlags = HideFlags.HideAndDontSave;
        return tex;
    }

    private static Texture2D BayrakDokusu()
    {
        if (_bayrakTex != null) return _bayrakTex;
        // Wikipedia ölçüleri (1200x800): dış ay (425,400,r200), iç (475,400,r160), yıldız merkezi (583.33+100, 400), r=100
        var kirmizi = new Color32(227, 10, 23, 255);
        var beyaz = new Color32(255, 255, 255, 255);
        _bayrakTex = YeniDoku(360, 240, (u, v) =>
        {
            float x = u * 1200f, y = v * 800f;
            float d1 = (x - 425) * (x - 425) + (y - 400) * (y - 400);
            float d2 = (x - 475) * (x - 475) + (y - 400) * (y - 400);
            if (d1 <= 200 * 200 && d2 > 160 * 160) return beyaz;
            if (Yildiz(x - 683.33f, y - 400f, 100f)) return beyaz;
            return kirmizi;
        }, 3);
        return _bayrakTex;
    }

    private static bool Yildiz(float x, float y, float R)
    {
        // sola bakan beş köşeli yıldız
        float r = R * 0.382f;
        var pts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI + i * Mathf.PI / 5f;
            float rr = i % 2 == 0 ? R : r;
            pts[i] = new Vector2(rr * Mathf.Cos(a), rr * Mathf.Sin(a));
        }
        bool ic = false;
        for (int i = 0, j = 9; i < 10; j = i++)
        {
            if ((pts[i].y > y) != (pts[j].y > y) && x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                ic = !ic;
        }
        return ic;
    }

    private static Sprite Yuvarlak()
    {
        if (_yuvarlak != null) return _yuvarlak;
        var tex = YeniDoku(32, 32, (u, v) =>
        {
            float d = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
            byte a = (byte)(Mathf.Clamp01((1f - d) * 2.2f) * 255);
            return new Color32(255, 255, 255, a);
        }, 2);
        _yuvarlak = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100f);
        _yuvarlak.hideFlags = HideFlags.HideAndDontSave;
        return _yuvarlak;
    }

    private static Sprite Kare()
    {
        if (_kare != null) return _kare;
        var tex = YeniDoku(8, 8, (u, v) => new Color32(255, 255, 255, 255), 1);
        _kare = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 100f);
        _kare.hideFlags = HideFlags.HideAndDontSave;
        return _kare;
    }
}

[HarmonyLib.HarmonyPatch(typeof(PlayerParticles), nameof(PlayerParticles.PlacePlayer))]
[HarmonyLib.HarmonyPatch(typeof(ButtonRolloverHandler))]
internal static class OzelGunButonUzerinePatch
{
    [HarmonyLib.HarmonyPostfix, HarmonyLib.HarmonyPatch(nameof(ButtonRolloverHandler.DoMouseOver))]
    public static void Over(ButtonRolloverHandler __instance) { try { OzelGunlerDavranis.Ornek?.ButonuBoya(__instance.transform); } catch { } }

    [HarmonyLib.HarmonyPostfix, HarmonyLib.HarmonyPatch(nameof(ButtonRolloverHandler.DoMouseClick))]
    public static void Click() { if (OzelGunlerDavranis.Ornek != null) OzelGunlerDavranis.Ornek.HizliTara = 1; TurkYaziDavranis.Tetikle(); }

    [HarmonyLib.HarmonyPostfix, HarmonyLib.HarmonyPatch(nameof(ButtonRolloverHandler.DoMouseOut))]
    public static void Out(ButtonRolloverHandler __instance) { try { OzelGunlerDavranis.Ornek?.ButonuBoya(__instance.transform); } catch { } }
}

internal static class OzelGunKarakterPatch
{
    public static void Postfix(PlayerParticle part)
    {
        try { OzelGunlerDavranis.KarakteriSusle(part); } catch { }
    }
}
