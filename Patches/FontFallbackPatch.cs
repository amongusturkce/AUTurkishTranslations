using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace AUTurkishTranslations.Patches;

internal sealed class GlyphEntry
{
    public uint Unicode;
    public int X, Y, W, H;
    public float Mw, Mh, Bx, By, Adv, Scale;
    public float PointSize, LineHeight, AscentLine, DescentLine, CapLine, MeanLine;
    public int Pad;
}

internal static class TurkishFontLoader
{
    private static bool _dataLoaded;
    private static int _atlasW = 1024;
    private static int _atlasH = 1024;
    private static Texture2D _atlasTex;
    private static readonly Dictionary<string, List<GlyphEntry>> _glyphsByFont = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, List<GlyphEntry>> _glyphsByFontPad = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<IntPtr, TMP_FontAsset> _fallbacks = new();
    private static readonly HashSet<IntPtr> _checkedFonts = new();

    private static void EnsureData()
    {
        if (_dataLoaded) return;
        _dataLoaded = true;

        var asm = Assembly.GetExecutingAssembly();
        using var stream = asm.GetManifestResourceStream("AUTurkishTranslations.Resources.tr_glyphs.tsv");
        if (stream == null) return;

        using var reader = new StreamReader(stream, Encoding.UTF8);
        string line;
        while ((line = reader.ReadLine()) != null)
        {
            var parts = line.Split('\t');
            if (parts.Length < 3) continue;
            if (parts[0] == "#ATLAS")
            {
                _atlasW = int.Parse(parts[1], CultureInfo.InvariantCulture);
                _atlasH = int.Parse(parts[2], CultureInfo.InvariantCulture);
                continue;
            }
            if (parts.Length < 19) continue;

            string fontName = parts[0];
            int pad = int.Parse(parts[13], CultureInfo.InvariantCulture);
            var entry = new GlyphEntry
            {
                Unicode = uint.Parse(parts[1], CultureInfo.InvariantCulture),
                X = int.Parse(parts[2], CultureInfo.InvariantCulture),
                Y = int.Parse(parts[3], CultureInfo.InvariantCulture),
                W = int.Parse(parts[4], CultureInfo.InvariantCulture),
                H = int.Parse(parts[5], CultureInfo.InvariantCulture),
                Mw = float.Parse(parts[6], CultureInfo.InvariantCulture),
                Mh = float.Parse(parts[7], CultureInfo.InvariantCulture),
                Bx = float.Parse(parts[8], CultureInfo.InvariantCulture),
                By = float.Parse(parts[9], CultureInfo.InvariantCulture),
                Adv = float.Parse(parts[10], CultureInfo.InvariantCulture),
                Scale = float.Parse(parts[11], CultureInfo.InvariantCulture),
                PointSize = float.Parse(parts[12], CultureInfo.InvariantCulture),
                Pad = pad,
                LineHeight = float.Parse(parts[14], CultureInfo.InvariantCulture),
                AscentLine = float.Parse(parts[15], CultureInfo.InvariantCulture),
                DescentLine = float.Parse(parts[16], CultureInfo.InvariantCulture),
                CapLine = float.Parse(parts[17], CultureInfo.InvariantCulture),
                MeanLine = float.Parse(parts[18], CultureInfo.InvariantCulture)
            };

            string padKey = fontName + "|" + pad;
            if (!_glyphsByFontPad.TryGetValue(padKey, out var padList))
            {
                padList = new List<GlyphEntry>();
                _glyphsByFontPad[padKey] = padList;
            }
            padList.Add(entry);

            if (!_glyphsByFont.TryGetValue(fontName, out var list))
            {
                list = new List<GlyphEntry>();
                _glyphsByFont[fontName] = list;
            }
            if (list.Count == 0 || list[0].Pad == pad)
                list.Add(entry);
        }
    }

    private static Texture2D EnsureAtlasTexture()
    {
        if (_atlasTex != null) return _atlasTex;

        var asm = Assembly.GetExecutingAssembly();
        using var stream = asm.GetManifestResourceStream("AUTurkishTranslations.Resources.tr_sdf_atlas.png");
        if (stream == null) return null;

        byte[] bytes = new byte[stream.Length];
        int read = 0;
        while (read < bytes.Length)
        {
            int n = stream.Read(bytes, read, bytes.Length - read);
            if (n <= 0) break;
            read += n;
        }

        var tmp = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!ImageConversion.LoadImage(tmp, bytes, false))
        {
            UnityEngine.Object.Destroy(tmp);
            return null;
        }

        int w = tmp.width;
        int h = tmp.height;
        var pixels = tmp.GetPixels32();
        var alpha = new Il2CppStructArray<byte>(w * h);
        for (int i = 0; i < alpha.Length; i++)
            alpha[i] = pixels[i].a;
        UnityEngine.Object.Destroy(tmp);

        var tex = new Texture2D(w, h, TextureFormat.Alpha8, false);
        tex.name = "AUTurkishSdfAtlas";
        tex.LoadRawTextureData(alpha);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply(false, true);
        UnityEngine.Object.DontDestroyOnLoad(tex);
        _atlasTex = tex;
        return tex;
    }

    private static List<GlyphEntry> FindEntries(string fontName, int pad)
    {
        if (string.IsNullOrEmpty(fontName)) return null;
        if (_glyphsByFontPad.TryGetValue(fontName + "|" + pad, out var exactPad)) return exactPad;

        if (fontName.IndexOf("Barlow-Regular", StringComparison.OrdinalIgnoreCase) >= 0 &&
            fontName.IndexOf("Outline", StringComparison.OrdinalIgnoreCase) >= 0 &&
            _glyphsByFont.TryGetValue("Barlow-Medium SDF", out var barlowOutline))
            return barlowOutline;

        if (_glyphsByFont.TryGetValue(fontName, out var exact)) return exact;

        foreach (var kv in _glyphsByFont)
        {
            if (fontName.IndexOf(kv.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                return kv.Value;
        }

        if (fontName.IndexOf("Brook", StringComparison.OrdinalIgnoreCase) >= 0 &&
            _glyphsByFont.TryGetValue("Brook SDF", out var brook))
            return brook;

        if (fontName.IndexOf("VCR", StringComparison.OrdinalIgnoreCase) >= 0 &&
            _glyphsByFont.TryGetValue("VCR SDF", out var vcr))
            return vcr;

        if (fontName.IndexOf("Barlow-Bold", StringComparison.OrdinalIgnoreCase) >= 0 &&
            _glyphsByFont.TryGetValue("Barlow-Bold SDF", out var barlowBold))
            return barlowBold;

        if (fontName.IndexOf("Barlow-Medium", StringComparison.OrdinalIgnoreCase) >= 0 &&
            _glyphsByFont.TryGetValue("Barlow-Medium SDF", out var barlowMed))
            return barlowMed;

        if (fontName.IndexOf("Barlow-Italic", StringComparison.OrdinalIgnoreCase) >= 0 &&
            _glyphsByFont.TryGetValue("Barlow-Italic SDF", out var barlowItalic))
            return barlowItalic;

        if (fontName.IndexOf("Barlow", StringComparison.OrdinalIgnoreCase) >= 0 &&
            _glyphsByFont.TryGetValue("Barlow-Regular SDF", out var barlow))
            return barlow;

        return _glyphsByFont.TryGetValue("LiberationSans SDF", out var lib) ? lib : null;
    }

    // VCR yalnızca büyük harf çizer; kendi ı'sı bulanık/ince: ı -> I, i -> İ
    private static void VcrNoktasizI(TMP_FontAsset font)
    {
        try
        {
            if (font.name == null) return;
            bool vcr = font.name.IndexOf("VCR", StringComparison.OrdinalIgnoreCase) >= 0;
            bool dijital = font.name.IndexOf("digital-7", StringComparison.OrdinalIgnoreCase) >= 0; // kart okutma ekranı
            if (!vcr && !dijital) return;
            var tablo = font.characterLookupTable;
            if (tablo == null || !tablo.ContainsKey(73u)) return;
            var I = tablo[73u];
            var yeni = new TMP_Character(305u, font, I.glyph);
            font.characterTable.Add(yeni);
            tablo[305u] = yeni;
            if (vcr && tablo.ContainsKey(304u))
            {
                var buyuk = new TMP_Character(105u, font, tablo[304u].glyph);
                font.characterTable.Add(buyuk);
                tablo[105u] = buyuk;
            }
            Plugin.Logger.LogInfo("VCR: ı -> I eslendi (" + font.name + ")");
        }
        catch (Exception ex) { Plugin.Logger.LogWarning("VCR ı: " + ex.Message); }
    }

    public static void AttachToFont(TMP_FontAsset font)
    {
        if (font == null) return;
        if (!_checkedFonts.Add(font.Pointer)) return;
        if (font.name != null && font.name.EndsWith(" TR", StringComparison.Ordinal)) return;

        if (font.fontWeightTable != null)
        {
            for (int i = 0; i < font.fontWeightTable.Length; i++)
            {
                var pair = font.fontWeightTable[i];
                if (pair.regularTypeface != null) AttachToFont(pair.regularTypeface);
                if (pair.italicTypeface != null) AttachToFont(pair.italicTypeface);
            }
        }

        EnsureData();
        VcrNoktasizI(font);
        if (font.HasCharacter('Ş', false, false) && font.HasCharacter('Ğ', false, false))
        return;

        var entries = FindEntries(font.name, font.atlasPadding);
        if (entries == null || entries.Count == 0) return;

        var atlasTex = EnsureAtlasTexture();
        if (atlasTex == null || font.material == null) return;

        try
        {
            var e0 = entries[0];
            bool isBrook = font.name != null && font.name.IndexOf("Brook", StringComparison.OrdinalIgnoreCase) >= 0;

            if (!isBrook &&
                font.atlasWidth == _atlasW &&
                font.atlasHeight == _atlasH &&
                font.atlasPadding == e0.Pad &&
                font.atlasTextures != null &&
                font.atlasTextures.Length > 0 &&
                font.glyphTable != null &&
                font.characterTable != null)
            {
                int newAtlasIdx = font.atlasTextures.Length;
                var newAtlases = new Il2CppReferenceArray<Texture2D>(newAtlasIdx + 1);
                for (int i = 0; i < newAtlasIdx; i++)
                    newAtlases[i] = font.atlasTextures[i];
                newAtlases[newAtlasIdx] = atlasTex;
                font.atlasTextures = newAtlases;
                font.isMultiAtlasTexturesEnabled = true;

                uint maxIdx = 0;
                for (int i = 0; i < font.glyphTable.Count; i++)
                {
                    if (font.glyphTable[i].index > maxIdx)
                        maxIdx = font.glyphTable[i].index;
                }

                uint nextIdx = maxIdx + 1;
                foreach (var e in entries)
                {
                    var metrics = new GlyphMetrics(e.Mw, e.Mh, e.Bx, e.By, e.Adv);
                    var rect = new GlyphRect(e.X, e.Y, e.W, e.H);
                    var glyph = new Glyph(nextIdx, metrics, rect, e.Scale, newAtlasIdx);
                    font.glyphTable.Add(glyph);
                    if (font.glyphLookupTable != null)
                        font.glyphLookupTable[nextIdx] = glyph;

                    var ch = new TMP_Character(e.Unicode, font, glyph);
                    font.characterTable.Add(ch);
                    if (font.characterLookupTable != null)
                        font.characterLookupTable[e.Unicode] = ch;
                    nextIdx++;
                }
                // VCR (kart okutma ekranı vb.) büyük harfli piksel yazı: çizilmiş ı ince/bulanık duruyor, yazı tipinin kendi I'sı kullanılır
                if (font.name != null && font.name.IndexOf("VCR", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    font.characterLookupTable != null && font.characterLookupTable.ContainsKey(73u))
                {
                    var buyukI = font.characterLookupTable[73u];
                    var ch305 = new TMP_Character(305u, font, buyukI.glyph);
                    font.characterTable.Add(ch305);
                    font.characterLookupTable[305u] = ch305;
                    Plugin.Logger.LogInfo("VCR: ı -> I glifi");
                }
                return;
            }

            int effectivePad = e0.Pad > 0 ? e0.Pad : font.atlasPadding;

            var mat = new Material(font.material);
            mat.name = font.name + " TR Mat";
            mat.SetTexture("_MainTex", atlasTex);
            mat.SetFloat("_TextureWidth", _atlasW);
            mat.SetFloat("_TextureHeight", _atlasH);
            mat.SetFloat("_GradientScale", effectivePad + 1f);
            ShaderUtilities.UpdateShaderRatios(mat);
            UnityEngine.Object.DontDestroyOnLoad(mat);

            var fi = font.faceInfo;
            fi.pointSize = (int)Math.Round(e0.PointSize);
            fi.lineHeight = e0.LineHeight;
            fi.ascentLine = e0.AscentLine;
            fi.descentLine = e0.DescentLine;
            fi.capLine = e0.CapLine;
            fi.meanLine = e0.MeanLine;

            var fb = ScriptableObject.CreateInstance<TMP_FontAsset>();
            fb.name = font.name + " TR";
            fb.version = "1.1.0";
            fb.hashCode = TMP_TextUtilities.GetSimpleHashCode(fb.name);
            fb.materialHashCode = TMP_TextUtilities.GetSimpleHashCode(mat.name);
            fb.atlasPopulationMode = AtlasPopulationMode.Static;
            fb.atlasRenderMode = UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA;
            fb.atlasWidth = _atlasW;
            fb.atlasHeight = _atlasH;
            fb.atlasPadding = effectivePad;
            fb.atlasTextures = new Il2CppReferenceArray<Texture2D>(new[] { atlasTex });
            fb.material = mat;
            fb.faceInfo = fi;
            fb.normalStyle = font.normalStyle;
            fb.normalSpacingOffset = font.normalSpacingOffset;
            fb.boldStyle = font.boldStyle;
            fb.boldSpacing = font.boldSpacing;
            fb.italicStyle = font.italicStyle;
            fb.fontFeatureTable = new TMP_FontFeatureTable();

            uint idx = 1;
            bool hasLowerI = false;
            Glyph upperIGlyph = null;
            foreach (var e in entries)
            {
                var metrics = new GlyphMetrics(e.Mw, e.Mh, e.Bx, e.By, e.Adv);
                var rect = new GlyphRect(e.X, e.Y, e.W, e.H);
                var glyph = new Glyph(idx, metrics, rect, e.Scale, 0);
                fb.glyphTable.Add(glyph);
                fb.characterTable.Add(new TMP_Character(e.Unicode, fb, glyph));
                if (e.Unicode == (uint)'İ') upperIGlyph = glyph;
                if (e.Unicode == (uint)'i') hasLowerI = true;
                if (font.characterLookupTable != null && font.characterLookupTable.ContainsKey(e.Unicode))
                    font.characterLookupTable.Remove(e.Unicode);
                idx++;
            }

            // Brook ve VCR yalnızca büyük harf çizer: i -> İ, ı -> yazı tipinin kendi I'sı
            bool isVcr = font.name != null && font.name.IndexOf("VCR", StringComparison.OrdinalIgnoreCase) >= 0;
            if (isBrook || isVcr)
            {
                if (!hasLowerI && upperIGlyph != null)
                {
                    fb.characterTable.Add(new TMP_Character((uint)'i', fb, upperIGlyph));
                    if (font.characterLookupTable != null)
                        font.characterLookupTable.Remove((uint)'i');
                }

                // Brook is all-caps: map lowercase dotless 'ı' directly to Brook's own uppercase 'I'.
                if (font.characterLookupTable != null &&
                    !font.characterLookupTable.ContainsKey((uint)'ı') &&
                    font.characterLookupTable.ContainsKey((uint)'I'))
                {
                    var upperIChar = font.characterLookupTable[(uint)'I'];
                    if (upperIChar != null && upperIChar.glyph != null)
                    {
                        var dotlessChar = new TMP_Character((uint)'ı', font, upperIChar.glyph);
                        font.characterTable.Add(dotlessChar);
                        font.characterLookupTable[(uint)'ı'] = dotlessChar;
                    }
                }
            }

            fb.ReadFontAssetDefinition();
            UnityEngine.Object.DontDestroyOnLoad(fb);
            _fallbacks[font.Pointer] = fb;

            if (font.fallbackFontAssetTable == null)
            {
                font.fallbackFontAssetTable = new Il2CppSystem.Collections.Generic.List<TMP_FontAsset>();
            }
            font.fallbackFontAssetTable.Insert(0, fb);
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning($"Font patch skipped for {font.name}: {ex.Message}");
        }
    }


    public static void PatchAllLoadedFonts()
    {
        EnsureData();
        try
        {
            var allFonts = Resources.FindObjectsOfTypeAll(Il2CppType.Of<TMP_FontAsset>());
            if (allFonts != null)
            {
                foreach (var obj in allFonts)
                {
                    var font = obj?.TryCast<TMP_FontAsset>();
                    if (font != null) AttachToFont(font);
                }
            }

            var texts = UnityEngine.Object.FindObjectsOfType<TMP_Text>(true);
            if (texts != null)
            {
                foreach (var t in texts)
                {
                    if (t == null) continue;
                    if (t.font != null) AttachToFont(t.font);
                    t.ForceMeshUpdate(true, true);
                }
            }
        }
        catch { }
    }
}

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
internal static class TurkishFontMainMenuPatch
{
    public static void Postfix()
    {
        TurkishFontLoader.PatchAllLoadedFonts();
    }
}

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Start))]
internal static class TurkishFontHudPatch
{
    public static void Postfix()
    {
        TurkishFontLoader.PatchAllLoadedFonts();
    }
}

[HarmonyPatch(typeof(LobbyNotificationMessage), nameof(LobbyNotificationMessage.SetUp))]
internal static class TurkishFontLobbyNotifPatch
{
    public static void Prefix(LobbyNotificationMessage __instance)
    {
        if (__instance != null && __instance.Text != null && __instance.Text.font != null)
        {
            TurkishFontLoader.AttachToFont(__instance.Text.font);
        }
    }
}

[HarmonyPatch(typeof(TextMeshPro), nameof(TextMeshPro.OnEnable))]
internal static class TurkishFontTmpPatch
{
    public static void Prefix(TextMeshPro __instance)
    {
        if (__instance != null && __instance.font != null)
        {
            TurkishFontLoader.AttachToFont(__instance.font);
        }
    }
}

[HarmonyPatch(typeof(TextMeshProUGUI), nameof(TextMeshProUGUI.OnEnable))]
internal static class TurkishFontTmpUguiPatch
{
    public static void Prefix(TextMeshProUGUI __instance)
    {
        if (__instance != null && __instance.font != null)
        {
            TurkishFontLoader.AttachToFont(__instance.font);
        }
    }
}

[HarmonyPatch(typeof(TextTranslatorTMP), nameof(TextTranslatorTMP.ResetText))]
internal static class TurkishFontTranslatorPatch
{
    public static void Postfix(TextTranslatorTMP __instance)
    {
        if (__instance == null) return;
        var tmp = __instance.GetComponent<TMP_Text>();
        if (tmp != null && tmp.font != null)
        {
            TurkishFontLoader.AttachToFont(tmp.font);
        }
    }
}

[HarmonyPatch(typeof(TMP_Text), nameof(TMP_Text.text), MethodType.Setter)]
internal static class TurkishFontTextSetterPatch
{
    public static void Postfix(TMP_Text __instance)
    {
        long o = Olcum.Basla();
        if (__instance != null && __instance.font != null)
        {
            TurkishFontLoader.AttachToFont(__instance.font);
        }
        Olcum.Bitir(o, 5);
    }
}
