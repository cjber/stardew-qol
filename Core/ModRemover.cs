using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace StardewQol.Core;

/// <summary>Moves mod folders into a dot-folder inside Mods, which SMAPI ignores, so a removal can be undone.</summary>
public sealed class ModRemover
{
    public const string RemovedFolderName = ".obsolete-mod-scanner-removed";
    internal const string JournalFileName = "removed.json";

    private readonly string modsPath;

    public ModRemover(string modsPath)
    {
        this.modsPath = Path.GetFullPath(modsPath);
    }

    public string RemovedPath => Path.Combine(this.modsPath, RemovedFolderName);

    /// <summary>Move a mod folder out of the load path. Returns the new location.</summary>
    public string Remove(InstalledMod mod, Finding? finding = null)
    {
        string source = Path.GetFullPath(mod.FolderPath);
        if (!IsInside(source, this.modsPath) || IsInside(source, this.RemovedPath))
            throw new InvalidOperationException($"{source} is not a mod folder under {this.modsPath}.");
        if (!Directory.Exists(source))
            throw new DirectoryNotFoundException($"{source} no longer exists.");

        Directory.CreateDirectory(this.RemovedPath);
        string target = UniquePath(Path.Combine(this.RemovedPath, mod.RelativePath.Replace('/', '_').Replace('\\', '_')));
        string folderName = Path.GetFileName(target)!;
        List<RemovedMod> entries = this.ListRemoved()
            .Where(e => !string.Equals(e.FolderName, folderName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        Directory.Move(source, target);
        entries.Add(new RemovedMod
        {
            FolderName = folderName,
            Name = mod.Name,
            UniqueId = mod.UniqueId,
            VersionText = mod.VersionText,
            RelativePath = mod.RelativePath,
            Kind = finding?.KindLabel,
            Reason = finding?.Reason,
        });
        this.SaveJournal(entries);
        return target;
    }

    /// <summary>The mod folders currently held in the removed folder, with journal details where known.</summary>
    public IReadOnlyList<RemovedMod> ListRemoved()
    {
        if (!Directory.Exists(this.RemovedPath))
            return Array.Empty<RemovedMod>();

        List<string> folders = Directory.EnumerateDirectories(this.RemovedPath)
            .Select(d => Path.GetFileName(d)!)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (folders.Count == 0)
            return Array.Empty<RemovedMod>();

        Dictionary<string, RemovedMod> journal = ReadJournal()
            .Where(e => !string.IsNullOrEmpty(e.FolderName))
            .GroupBy(e => e.FolderName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var entries = new List<RemovedMod>();
        foreach (string folder in folders)
        {
            if (journal.TryGetValue(folder, out RemovedMod? entry))
            {
                entry.FolderName = folder;
                entries.Add(entry);
            }
            else
            {
                entries.Add(new RemovedMod { FolderName = folder, Name = folder, RelativePath = folder });
            }
        }

        return entries;
    }

    /// <summary>Find removed mods by folder name, original folder path, unique ID, display name, or "all".</summary>
    public IReadOnlyList<RemovedMod> FindRemoved(string target)
    {
        string value = target.Trim();
        if (value.Length == 0)
            return Array.Empty<RemovedMod>();

        IReadOnlyList<RemovedMod> all = this.ListRemoved();
        if (value.Equals("all", StringComparison.OrdinalIgnoreCase))
            return all;

        string normalized = value.Replace('\\', '/').TrimEnd('/');
        return all.Where(e =>
                e.FolderName.Equals(normalized, StringComparison.OrdinalIgnoreCase)
                || NormalizePath(e.RelativePath).Equals(normalized, StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrEmpty(e.UniqueId) && e.UniqueId.Equals(normalized, StringComparison.OrdinalIgnoreCase))
                || e.Name.Equals(normalized, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    /// <summary>Move a removed folder back to the top of the Mods folder. Returns the new location.</summary>
    public string Restore(RemovedMod removed)
    {
        ValidateFolderName(removed.FolderName);
        string source = Path.Combine(this.RemovedPath, removed.FolderName);
        if (!Directory.Exists(source))
            throw new DirectoryNotFoundException($"No removed folder named '{removed.FolderName}'.");

        string target = UniquePath(Path.Combine(this.modsPath, removed.FolderName));
        Directory.Move(source, target);
        List<RemovedMod> remaining = this.ListRemoved()
            .Where(e => !string.Equals(e.FolderName, removed.FolderName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        this.SaveJournal(remaining);
        return target;
    }

    private List<RemovedMod> ReadJournal()
    {
        string path = Path.Combine(this.RemovedPath, JournalFileName);
        if (!File.Exists(path))
            return new List<RemovedMod>();

        try
        {
            return JsonConvert.DeserializeObject<List<RemovedMod>>(File.ReadAllText(path)) ?? new List<RemovedMod>();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return new List<RemovedMod>();
        }
    }

    private void SaveJournal(List<RemovedMod> entries)
    {
        try
        {
            Directory.CreateDirectory(this.RemovedPath);
            string json = JsonConvert.SerializeObject(entries.OrderBy(e => e.FolderName, StringComparer.OrdinalIgnoreCase).ToList(), Formatting.Indented);
            File.WriteAllText(Path.Combine(this.RemovedPath, JournalFileName), json);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The folder itself is still in the removed directory, so restore by folder name keeps working.
        }
    }

    private static string NormalizePath(string path) => path.Replace('\\', '/').TrimEnd('/');

    private static void ValidateFolderName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)
            || name.Contains('/')
            || name.Contains('\\')
            || name is "." or ".."
            || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new ArgumentException($"'{name}' is not a folder name.");
        }
    }

    private static string UniquePath(string path)
    {
        string candidate = path;
        for (int i = 2; Directory.Exists(candidate) || File.Exists(candidate); i++)
            candidate = $"{path} ({i})";
        return candidate;
    }

    private static bool IsInside(string path, string parent)
    {
        string rel = Path.GetRelativePath(parent, path);
        return rel != "." && rel != ".." && !rel.StartsWith(".." + Path.DirectorySeparatorChar) && !Path.IsPathRooted(rel);
    }
}
