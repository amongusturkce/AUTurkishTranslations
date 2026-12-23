using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace AUTurkishTranslations.Patches;

internal static class VisualLoader
{
    private static bool _indexLoaded;
    private static Sprite _logoSprite;
    private static readonly Dictionary<string, string> _texMap = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Texture2D> _loadedTextures = new(StringComparer.Ordinal);

    private static void EnsureIndex()
    {
        if (_indexLoaded) return;
        _indexLoaded = true;

        var asm = Assembly.GetExecutingAssembly();
        using var stream = asm.GetManifestResourceStream("AUTurkishTranslations.Resources.textures.tsv");
        if (stream == null) return;

        using var reader = new StreamReader(stream, Encoding.UTF8);
        string line;
        while ((line = reader.ReadLine()) != null)
        {
            var p = line.Split('\t');
            if (p.Length < 4) continue;
            string key = $"{p[0]}|{p[1]}x{p[2]}";
            _texMap[key] = "AUTurkishTranslations.Resources.Textures." + p[3].Trim();
        }
    }

    internal static Texture2D LoadEmbeddedTexture(string resourceName)
    {
        if (_loadedTextures.TryGetValue(resourceName, out var cached) && cached != null)
            return cached;

        var asm = Assembly.GetExecutingAssembly();
        using var stream = asm.GetManifestResourceStream(resourceName);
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
        tex.name = resourceName;
        if (!ImageConversion.LoadImage(tex, bytes, false))
            return null;

        tex.filterMode = FilterMode.Bilinear;
        UnityEngine.Object.DontDestroyOnLoad(tex);
        _loadedTextures[resourceName] = tex;
        return tex;
    }

    public static Sprite GetLogoSprite(float pixelsPerUnit)
    {
        if (_logoSprite != null) return _logoSprite;
        var tex = LoadEmbeddedTexture("AUTurkishTranslations.Resources.Textures.LOGO-AU.png");
        if (tex == null) return null;

        var sprite = Sprite.Create(
            tex,
            new Rect(0, 0, tex.width, tex.height),
            new Vector2(0.5f, 0.5f),
            pixelsPerUnit > 0 ? pixelsPerUnit : 100f);
        sprite.name = "LOGO-AU-TR";
        UnityEngine.Object.DontDestroyOnLoad(sprite);
        _logoSprite = sprite;
        return sprite;
    }

    public static void PatchSpritesIn(GameObject root)
    {
        if (root == null) return;
        EnsureIndex();

        try
        {
            var renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            if (renderers == null) return;

            var mpb = new MaterialPropertyBlock();
            foreach (var sr in renderers)
            {
                if (sr == null || sr.sprite == null) continue;
                var origTex = sr.sprite.texture;
                if (origTex == null) continue;

                string key = $"{origTex.name}|{origTex.width}x{origTex.height}";
                if (!_texMap.TryGetValue(key, out var resName)) continue;

                var newTex = LoadEmbeddedTexture(resName);
                if (newTex == null) continue;

                sr.GetPropertyBlock(mpb);
                mpb.SetTexture("_MainTex", newTex);
                sr.SetPropertyBlock(mpb);
            }
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning($"Sprite patch skipped: {ex.Message}");
        }
    }
}

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
internal static class MainMenuLogoPatch
{
    public static void Postfix()
    {
        try
        {
            var renderers = UnityEngine.Object.FindObjectsOfType<SpriteRenderer>(true);
            if (renderers == null) return;

            foreach (var sr in renderers)
            {
                if (sr == null || sr.sprite == null) continue;
                if (sr.sprite.name == "LOGO-AU")
                {
                    var trSprite = VisualLoader.GetLogoSprite(sr.sprite.pixelsPerUnit);
                    if (trSprite != null) sr.sprite = trSprite;
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning($"Logo replacement skipped: {ex.Message}");
        }
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.OnEnable))]
internal static class ShipVisualPatch
{
    public static void Postfix(ShipStatus __instance)
    {
        try
        {
            if (__instance != null) VisualLoader.PatchSpritesIn(__instance.gameObject);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(ShipVisualPatch), ex); }
    }
}

[HarmonyPatch(typeof(Minigame), nameof(Minigame.Begin))]
internal static class MinigameVisualPatch
{
    public static void Postfix(Minigame __instance)
    {
        try
        {
            if (__instance != null) VisualLoader.PatchSpritesIn(__instance.gameObject);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(MinigameVisualPatch), ex); }
    }
}
