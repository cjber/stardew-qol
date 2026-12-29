using System;
using System.Collections.Generic;
using System.Linq;

namespace StardewQol.Core;

public enum FindingKind
{
    /// <summary>SMAPI marks the mod obsolete: the game or SMAPI now does what it did.</summary>
    Obsolete,

    /// <summary>A newer mod that lists this mod's ID as a former ID is installed.</summary>
    Replaced,
}

public sealed record Finding(InstalledMod Mod, FindingKind Kind, string Reason)
{
    public string KindLabel => this.Kind.ToString();
}

/// <summary>Decides which installed mods are no longer needed, using only SMAPI's metadata and the installed manifests. SMAPI itself already reports duplicates, missing dependencies, missing DLLs and broken mods at launch.</summary>
public static class ObsoleteDetector
{
    /// <param name="ignoredMods">Unique IDs or Mods-relative folder paths to never flag.</param>
    public static List<Finding> Detect(IReadOnlyList<InstalledMod> mods, ModDatabase database, Func<string, object?, string> translate, IReadOnlyCollection<string>? ignoredMods = null)
    {
        ignoredMods ??= Array.Empty<string>();
        var findings = new List<Finding>();
        var flagged = new HashSet<InstalledMod>();
        void Add(InstalledMod mod, FindingKind kind, string reason)
        {
            if (IgnoredMods.IsIgnored(mod, ignoredMods))
                return;
            if (flagged.Add(mod))
                findings.Add(new Finding(mod, kind, reason));
        }

        List<InstalledMod> valid = mods.Where(m => m.ManifestError is null && !string.IsNullOrEmpty(m.UniqueId)).ToList();
        var installedIds = new HashSet<string>(valid.Select(m => m.UniqueId!), StringComparer.OrdinalIgnoreCase);

        foreach (InstalledMod mod in valid)
        {
            var (status, reason) = database.GetStatus(mod.UniqueId!, mod.Version);
            if (status == ModStatus.Obsolete)
                Add(mod, FindingKind.Obsolete, Sentence(reason) ?? translate(ScannerText.ReasonObsolete, null));
        }

        // Replaced: this ID is a former ID of a mod whose current ID is also installed.
        foreach (InstalledMod mod in valid)
        {
            ModRecord? successor = database.Records.FirstOrDefault(r =>
                r.Id is not null
                && !string.Equals(r.Id, mod.UniqueId, StringComparison.OrdinalIgnoreCase)
                && r.FormerIds.Any(f => string.Equals(f, mod.UniqueId, StringComparison.OrdinalIgnoreCase))
                && installedIds.Contains(r.Id));
            if (successor is not null)
            {
                InstalledMod current = valid.First(m => string.Equals(m.UniqueId, successor.Id, StringComparison.OrdinalIgnoreCase));
                Add(mod, FindingKind.Replaced, translate(ScannerText.ReasonReplaced, new { name = current.Label, path = current.RelativePath }));
            }
        }

        return findings.OrderBy(f => f.Kind).ThenBy(f => f.Mod.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>SMAPI's reason phrases are sentence fragments ("the bugs were fixed..."); capitalise them for display.</summary>
    private static string? Sentence(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        text = text.Trim();
        return char.ToUpperInvariant(text[0]) + text[1..];
    }
}
