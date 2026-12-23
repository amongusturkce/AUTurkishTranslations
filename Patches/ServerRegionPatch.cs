using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace AUTurkishTranslations.Patches;

internal static class IstanbulServer
{
    private const string RegionName = "İstanbul (Beta)";
    private const string LegacyRegionName = "İstanbul";
    private const string RegionHost = "auturkce.duckdns.org";
    private const string RegionUrl = "https://auturkce.duckdns.org";
    private const ushort RegionPort = 443;

    private static bool _logged;

    private static IRegionInfo CreateRegion()
    {
        var servers = new Il2CppReferenceArray<ServerInfo>(new[]
        {
            new ServerInfo("Http-1", RegionUrl, RegionPort, false)
        });

        var region = new StaticHttpRegionInfo(
            RegionName,
            GuncelSabit.NoTranslation,
            RegionHost,
            servers);

        return region.Cast<IRegionInfo>();
    }

    public static bool IsIstanbulName(string name) =>
        string.Equals(name, RegionName, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, LegacyRegionName, StringComparison.OrdinalIgnoreCase);

    private static Il2CppReferenceArray<IRegionInfo> DropLegacy(Il2CppReferenceArray<IRegionInfo> regions)
    {
        if (regions == null) return regions;
        bool has = false;
        for (int i = 0; i < regions.Length; i++)
            if (regions[i] != null && string.Equals(regions[i].Name, LegacyRegionName, StringComparison.OrdinalIgnoreCase)) { has = true; break; }
        if (!has) return regions;
        var list = new List<IRegionInfo>();
        for (int i = 0; i < regions.Length; i++)
            if (regions[i] != null && !string.Equals(regions[i].Name, LegacyRegionName, StringComparison.OrdinalIgnoreCase))
                list.Add(regions[i]);
        return new Il2CppReferenceArray<IRegionInfo>(list.ToArray());
    }

    private static bool ContainsIstanbul(Il2CppReferenceArray<IRegionInfo> regions)
    {
        if (regions == null) return false;
        for (int i = 0; i < regions.Length; i++)
        {
            if (regions[i] != null && string.Equals(regions[i].Name, RegionName, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static Il2CppReferenceArray<IRegionInfo> AppendRegion(Il2CppReferenceArray<IRegionInfo> regions, IRegionInfo region)
    {
        var list = new List<IRegionInfo>((regions?.Length ?? 0) + 1);
        if (regions != null)
        {
            for (int i = 0; i < regions.Length; i++)
            {
                if (regions[i] != null)
                    list.Add(regions[i]);
            }
        }
        list.Add(region);
        return new Il2CppReferenceArray<IRegionInfo>(list.ToArray());
    }

    public static void EnsureRegistered(ServerManager sm)
    {
        if (sm == null) return;

        try
        {
            var istanbul = CreateRegion();
            ServerManager.DefaultRegions = DropLegacy(ServerManager.DefaultRegions);
            sm.AvailableRegions = DropLegacy(sm.AvailableRegions);

            if (!ContainsIstanbul(ServerManager.DefaultRegions))
                ServerManager.DefaultRegions = AppendRegion(ServerManager.DefaultRegions, istanbul);

            if (!ContainsIstanbul(sm.AvailableRegions))
            {
                sm.AvailableRegions = AppendRegion(sm.AvailableRegions, istanbul);
                sm.SaveServers();
            }

            if (!_logged)
            {
                _logged = true;
                Plugin.Logger.LogInfo($"Istanbul server active (total regions: {sm.AvailableRegions?.Length ?? 0})");
            }
        }
        catch (Exception ex)
        {
            Plugin.Logger.LogWarning($"Failed to register Istanbul server region: {ex.Message}");
        }
    }
}

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
internal static class MainMenuServerRegionPatch
{
    public static void Postfix()
    {
        try
        {
            if (ServerManager.InstanceExists)
                IstanbulServer.EnsureRegistered(ServerManager.Instance);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(MainMenuServerRegionPatch), ex); }
    }
}

[HarmonyPatch(typeof(ServerDropdown), nameof(ServerDropdown.FillServerOptions))]
internal static class ServerDropdownRegionPatch
{
    public static void Prefix()
    {
        try
        {
            if (ServerManager.InstanceExists)
                IstanbulServer.EnsureRegistered(ServerManager.Instance);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(RegionMenuPatch), ex); }
    }
}

[HarmonyPatch(typeof(RegionMenu), nameof(RegionMenu.OnEnable))]
internal static class RegionMenuPatch
{
    public static void Prefix()
    {
        try
        {
            if (ServerManager.InstanceExists)
                IstanbulServer.EnsureRegistered(ServerManager.Instance);
        }
        catch (System.Exception ex) { Guvenli.Hata(nameof(RegionMenuPatch), ex); }
    }
}
