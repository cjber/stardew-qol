using System;
using System.Collections.Generic;
using System.Linq;

namespace StardewQol.Core;

/// <summary>Picks the flagged mods named by a console command target.</summary>
public static class FindingSelection
{
    public static List<Finding> Select(IReadOnlyList<Finding> findings, string target)
    {
        string value = target.Trim();
        if (value.Equals("all", StringComparison.OrdinalIgnoreCase))
            return findings.ToList();

        string path = value.Replace('\\', '/').TrimEnd('/');
        return findings.Where(f =>
            f.Mod.RelativePath.Equals(path, StringComparison.OrdinalIgnoreCase)
            || string.Equals(f.Mod.UniqueId, value, StringComparison.OrdinalIgnoreCase)).ToList();
    }
}
