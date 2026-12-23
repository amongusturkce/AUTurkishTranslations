using System;
using HarmonyLib;
using UnityEngine;

namespace AUTurkishTranslations.Patches;

/// <summary>
/// İstanbul sunucusunda bir lobiye girince, sohbete yazmadan alttaki bildirim balonunda
/// kısa bir hoş geldin mesajı gösterir. Her oda için bir kez çıkar.
/// </summary>
internal static class IstanbulWelcome
{
    private const string Baslik = "<color=#2ECC71>Sunucu Mesajı</color>";
    private const string Mesaj = "Sunucumuza hoş geldin, iyi eğlenceler!";
    private const float Gecikme = 2.5f;

    private static int _gosterilenOda = int.MinValue;
    private static float _zaman = -1f;

    public static void OnLobbyStart()
    {
        try
        {
            if (!LanguageLabelHelper.IsIstanbulSelected() || AmongUsClient.Instance == null) return;
            int oda = AmongUsClient.Instance.GameId;
            if (oda == _gosterilenOda) return;
            _gosterilenOda = oda;
            _zaman = Time.time + Gecikme;
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning("Istanbul welcome failed: " + ex.Message);
        }
    }

    public static void Tick(HudManager hud)
    {
        if (_zaman < 0f || Time.time < _zaman) return;
        _zaman = -1f;
        if (LobbyBehaviour.Instance == null) return;
        Bildir(hud, Baslik, Mesaj);
    }

    /// <summary>Sohbete yazmadan alttaki bildirim balonunu verilen başlık ve mesajla gösterir.</summary>
    public static bool Bildir(HudManager hud, string baslik, string mesaj, float sure = 6f)
    {
        try
        {
            if (hud == null || hud.Chat == null || PlayerControl.LocalPlayer == null) return false;
            var bildirim = hud.Chat.chatNotification;
            if (bildirim == null) return false;

            bildirim.SetUp(PlayerControl.LocalPlayer, mesaj);
            bildirim.gameObject.SetActive(true);
            if (bildirim.player != null) bildirim.player.gameObject.SetActive(false);
            if (bildirim.playerNameText != null) bildirim.playerNameText.text = baslik;
            if (bildirim.playerColorText != null) bildirim.playerColorText.text = "";
            if (bildirim.timeOnScreen < sure) bildirim.timeOnScreen = sure;
            return true;
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning("Notification show failed: " + ex.Message);
            return false;
        }
    }

    /// <summary>Normal sohbet bildirimi geldiğinde gizlediğimiz oyuncu simgesini geri aç.</summary>
    public static void RestorePlayerIcon(ChatNotification n)
    {
        if (n != null && n.player != null) n.player.gameObject.SetActive(true);
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
internal static class IstanbulWelcomeLobbyPatch
{
    public static void Postfix()
    {
        try
        {
            IstanbulWelcome.OnLobbyStart();
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(IstanbulWelcomeLobbyPatch), ex); }
    }
}

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
internal static class IstanbulWelcomeHudPatch
{
    public static void Postfix(HudManager __instance)
    {
        try
        {
            IstanbulWelcome.Tick(__instance);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(IstanbulWelcomeHudPatch), ex); }
    }
}

[HarmonyPatch(typeof(ChatNotification), nameof(ChatNotification.SetUp))]
internal static class IstanbulWelcomeRestorePatch
{
    public static void Prefix(ChatNotification __instance)
    {
        try
        {
            IstanbulWelcome.RestorePlayerIcon(__instance);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(IstanbulWelcomeRestorePatch), ex); }
    }
}
