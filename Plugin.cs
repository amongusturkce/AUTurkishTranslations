using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace AUTurkishTranslations;

[BepInPlugin(Id, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Id = "com.draxen.auturkishtranslations";
    public const string Name = "AUTurkishTranslations";
    public const string Version = "1.0.3";

    internal static ManualLogSource Logger { get; private set; }
    internal static ConfigEntry<bool> EnglishRoleNames { get; private set; }
    internal static ConfigEntry<bool> KirmiziTema { get; private set; }
    /// <summary>Açılıştaki tema; ayar değişince oyun yeniden başlatılana kadar bu kullanılır.</summary>
    internal static bool KirmiziTemaAktif { get; private set; } = true;

    private Harmony _harmony;

    // Eski (dosya yamasi donemi) eklentileri bu DLL'in yerine gectigi icin siler. Eski bir
    // kurucu betikle DLL'in uzerine kopyalandiginda ikisi birlikte calismasin diye.
    private static void RemoveLegacyPlugins()
    {
        try
        {
            var dir = System.IO.Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
            foreach (var name in new[] { "AutModDamga.dll", "AutCeviriDuzeltme.dll" })
            {
                var p = System.IO.Path.Combine(dir, name);
                if (System.IO.File.Exists(p))
                {
                    try { System.IO.File.Delete(p); Logger.LogInfo("Eski eklenti silindi: " + name); }
                    catch (System.Exception e) { Logger.LogWarning("Eski eklenti silinemedi (" + name + "): " + e.Message); }
                }
            }
        }
        catch { }
    }

    public override void Load()
    {
        Logger = Log;
        EnglishRoleNames = Config.Bind("General", "EnglishRoleNames", false,
            "Keep role names in English while using Turkish UI.");
        KirmiziTema = Config.Bind("General", "KirmiziTema", true,
            "Ana menü rengi: true = kırmızı (yamanın varsayılanı), false = oyunun orijinal rengi.");
        KirmiziTemaAktif = KirmiziTema.Value;

        TurkishData.Load();
        Guvenli.Dene("Haberler", () => Patches.NewsLoader.Start());
        Guvenli.Dene("Uzak ayarlar", () => Remote.Start());
        RemoveLegacyPlugins();

        _harmony = new Harmony(Id);
        Guvenli.HepsiniKur(_harmony);
        Guvenli.Dene("İstanbul", () => Patches.IstanbulKeywords.Apply(_harmony));
        Guvenli.Dene("Tema", () => AddComponent<Patches.OzelGunlerDavranis>());
        Guvenli.Dene("Mod damgası", () => AddComponent<Patches.ModDamgaDavranis>());
        Guvenli.Dene("Eski eklenti", () => AddComponent<Patches.EskiEklentiSusturucu>());
        Guvenli.Dene("Oyun güncellendi uyarısı", () => AddComponent<Patches.OyunGuncellendiUyarisi>());
        Guvenli.Dene("TÜRK yazısı", () => AddComponent<Patches.TurkYaziDavranis>());

        Logger.LogInfo($"{Name} {Version} loaded ({TurkishData.Strings.Count} strings, {TurkishData.Cosmicubes.Count} cosmicubes).");
    }

    public override bool Unload()
    {
        _harmony?.UnpatchSelf();
        return base.Unload();
    }
}
