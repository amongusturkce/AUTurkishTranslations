using System;
using UnityEngine;

namespace AUTurkishTranslations.Patches;

/// <summary>
/// Among Us'ın kendi "MOD" damgasını açar (Innersloth mod politikası: ModManager.Instance.ShowModStamp()).
/// Eskiden ayrı AutModDamga.dll eklentisiydi; DLL moduna geçişte buraya taşındı.
/// Yeni görsel eklemez; oyunun kendi ModStamp'ini kullanır. ModManager yeniden oluşursa tekrar uygular.
/// </summary>
public class ModDamgaDavranis : MonoBehaviour
{
    public ModDamgaDavranis(IntPtr p) : base(p) { }

    private int _sonOrnek = int.MinValue;
    private float _sonrakiKontrol, _sonrakiZorlama;
    private int _zorlama;
    private bool _hata;

    private void Update()
    {
        float simdi = Time.unscaledTime;
        if (simdi < _sonrakiKontrol) return;
        _sonrakiKontrol = simdi + 0.5f;
        try
        {
            if (!ModManager.InstanceExists) { _sonOrnek = int.MinValue; return; }
            var y = ModManager.Instance;
            if (y == null || y.ModStamp == null) return;
            int id = y.GetInstanceID();
            bool yeni = id != _sonOrnek;
            bool gorunmuyor = !y.ModStamp.enabled || !y.ModStamp.gameObject.activeInHierarchy;
            if (!yeni && !gorunmuyor) return;
            if (!yeni)
            {
                if (_zorlama >= 30 || simdi < _sonrakiZorlama) return;
                _zorlama++; _sonrakiZorlama = simdi + 2f;
            }
            else { _zorlama = 0; _sonrakiZorlama = 0f; }
            y.ShowModStamp();
            _sonOrnek = id;
            if (yeni) Plugin.Logger.LogInfo("Mod damgasi gosterildi.");
        }
        catch (Exception e)
        {
            if (!_hata) { _hata = true; Plugin.Logger.LogWarning("Mod damgasi: " + e.Message); }
        }
    }
}
