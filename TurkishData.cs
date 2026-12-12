using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace AUTurkishTranslations;

internal static class TurkishData
{
    public static Dictionary<string, string> Strings { get; private set; } = new(StringComparer.Ordinal);
    public static Dictionary<string, string> Cosmicubes { get; private set; } = new(StringComparer.Ordinal);

    public static readonly Dictionary<string, string> EnglishRoles = new(StringComparer.Ordinal)
    {
        ["EngineerRole"] = "Engineer",
        ["ScientistRole"] = "Scientist",
        ["GuardianAngelRole"] = "Guardian Angel",
        ["NoisemakerRole"] = "Noisemaker",
        ["TrackerRole"] = "Tracker",
        ["DetectiveRole"] = "Detective",
        ["ShapeshifterRole"] = "Shapeshifter",
        ["PhantomRole"] = "Phantom",
        ["ViperRole"] = "Viper",
    };

    public static void Load()
    {
        Strings = ReadTsv("AUTurkishTranslations.Resources.tr_strings.tsv");
        Cosmicubes = ReadTsv("AUTurkishTranslations.Resources.tr_cosmicubes.tsv");
    }

    private static Dictionary<string, string> ReadTsv(string resourceName)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        var asm = Assembly.GetExecutingAssembly();
        using var stream = asm.GetManifestResourceStream(resourceName);
        if (stream == null)
        {
            Plugin.Logger?.LogWarning($"Missing embedded resource: {resourceName}");
            return map;
        }

        using var reader = new StreamReader(stream, Encoding.UTF8);
        string line;
        while ((line = reader.ReadLine()) != null)
        {
            int tab = line.IndexOf('\t');
            if (tab <= 0) continue;

            string key = line.Substring(0, tab);
            string val = line.Substring(tab + 1).Replace("\\n", "\n");
            map[key] = val;
        }

        return map;
    }
}
