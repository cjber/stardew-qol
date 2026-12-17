using System;
using System.Collections.Generic;

namespace StardewQol.Core;

/// <summary>Matches and normalises the config list of mods the player asked to leave alone.</summary>
public static class IgnoredMods
{
    public static string Normalize(string target) => target.Trim().Replace('\\', '/').TrimEnd('/');

    public static bool IsIgnored(InstalledMod mod, IEnumerable<string> targets)
    {
        string relativePath = Normalize(mod.RelativePath);
        foreach (string raw in targets)
        {
            string target = Normalize(raw);
            if (target.Length == 0)
                continue;

            if (relativePath.Equals(target, StringComparison.OrdinalIgnoreCase))
                return true;
            if (!string.IsNullOrEmpty(mod.UniqueId) && mod.UniqueId.Equals(target, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    public static List<string> With(IEnumerable<string> targets, string target)
    {
        string value = Normalize(target);
        List<string> result = Distinct(targets);
        if (value.Length > 0 && !result.Exists(r => r.Equals(value, StringComparison.OrdinalIgnoreCase)))
            result.Add(value);
        return result;
    }

    private static List<string> Distinct(IEnumerable<string> targets)
    {
        var result = new List<string>();
        foreach (string raw in targets)
        {
            string normalized = Normalize(raw);
            if (normalized.Length > 0 && !result.Exists(r => r.Equals(normalized, StringComparison.OrdinalIgnoreCase)))
                result.Add(normalized);
        }

        return result;
    }
}
