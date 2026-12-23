using System;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace AUTurkishTranslations.Patches;

/// <summary>
/// Oyun, yamanın hazırlandığı sürümden yeniyse ana menüde her açılışta bir kez "Yama güncel değil" penceresi açar.
/// Harmony yaması değildir: oyun güncellenince yamaların bir kısmı atlanmış olabilir.
/// </summary>
public class OyunGuncellendiUyarisi : MonoBehaviour
{
    public OyunGuncellendiUyarisi(IntPtr p) : base(p) { }

    /// <summary>Yamanın hazırlandığı en yeni oyun sürümü. paket_308.py bunu manifestle karşılaştırır.</summary>
    internal const string DestekliOyun = "2026.12.1";

    private const string Yazi =
        "<b><size=125%>Yama güncel değil</size></b>\n\n" +
        "Among Us güncellendi, Türkçe yama henüz bu sürüme hazır değil. En kısa sürede güncellenecek.\n\n" +
        "O zamana kadar oyunun bazı yerleri İngilizce görünebilir.";

    /// <summary>Asıl pencere açılamazsa kullanılan küçük pencere için.</summary>
    private const string KisaYazi = "Yama güncel değil.\nEn kısa sürede güncellenecek.";

    private float _sonraki, _menuden = -1f;
    private bool _acik;
    private int _deneme;

    private void Start()
    {
        Plugin.Logger.LogInfo($"[SURUM] oyun {Application.version}, yama {DestekliOyun} için hazırlandı.");
        if (!Gerekli()) enabled = false;
    }

    private static bool Gerekli()
        => Version.TryParse(Application.version, out var oyun) &&
           DahaYeni(oyun, DestekliOyun) && Remote.DestekliOyunlar.All(s => DahaYeni(oyun, s));

    private static bool DahaYeni(Version oyun, string destekli)
        => !Version.TryParse(destekli, out var d) || oyun > d;

    private void Update()
    {
        if (Time.unscaledTime < _sonraki) return;
        _sonraki = Time.unscaledTime + 0.5f;
        try
        {
            if (_acik)
            {
                // Pencere başka yoldan kapanırsa da menü tıklamaları geri gelsin
                if (!LanguageWarning.EnsureMenuClicks()) return;
                // Hesap girişi bitince oyun bu pencereyi kendisi kapatabiliyor; o zaman yeniden aç
                if (!LanguageWarning.UserClosed && _deneme < 3) { _acik = false; _menuden = -1f; return; }
                enabled = false;
                return;
            }
            if (!GirisBitti() && Time.unscaledTime < 30f) return; // internet yoksa sonsuza dek bekleme
            if (!MenuBos()) { _menuden = -1f; return; }
            if (_menuden < 0f) { _menuden = Time.unscaledTime; return; }
            if (Time.unscaledTime - _menuden < 2f) return;
            if (!Gerekli()) { enabled = false; return; } // site bu sürümü bu arada desteklenen saymış olabilir
            if (!LanguageWarning.ShowInfo(Yazi, true, KisaYazi)) { enabled = false; return; }
            _acik = true;
            _deneme++;
            Plugin.Logger.LogInfo($"[SURUM] uyarı açıldı ({_deneme}. kez, {Time.unscaledTime:0.0} sn).");
        }
        catch (Exception ex) { enabled = false; Guvenli.Hata(nameof(OyunGuncellendiUyarisi), ex); }
    }

    /// <summary>Hesap girişi bitti; giriş sürerken oyun açık pencereleri kapatıyor.</summary>
    private static bool GirisBitti()
    {
        try { return GirisDurumu(); }
        catch (Exception ex) { Guvenli.Hata("GirisBitti", ex); return true; }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool GirisDurumu() => EOSManager.InstanceExists && EOSManager.Instance.HasFinishedLoginFlow();

    /// <summary>Ana menü açık ve üstünde haber ya da başka bir bildirim yok.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool MenuBos()
        => FindObjectOfType<MainMenuManager>() != null &&
           FindObjectOfType<AnnouncementPopUp>() == null &&
           FindObjectOfType<DisconnectPopup>() == null;
}
