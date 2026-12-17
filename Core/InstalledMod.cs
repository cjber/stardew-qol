using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace StardewQol.Core;

/// <summary>A mod folder found under the Mods folder, read from its manifest.json.</summary>
public sealed class InstalledMod
{
    public string FolderPath { get; init; } = "";

    /// <summary>The folder path relative to the Mods folder, with forward slashes.</summary>
    public string RelativePath { get; init; } = "";

    public string Name { get; init; } = "";
    public string? UniqueId { get; init; }
    public string? VersionText { get; init; }
    public SemVersion? Version => SemVersion.TryParse(this.VersionText);

    /// <summary>Set when manifest.json could not be read; such folders are listed but never flagged.</summary>
    public string? ManifestError { get; init; }

    public string Label => this.VersionText is null ? this.Name : $"{this.Name} {this.VersionText}";

    public static InstalledMod FromManifest(string folderPath, string relativePath, string json)
    {
        JObject manifest;
        try
        {
            manifest = JsonText.ParseObject(json);
        }
        catch (JsonException ex)
        {
            return Unreadable(folderPath, relativePath, ex.Message);
        }

        string? name = Str(manifest, "Name");
        return new InstalledMod
        {
            FolderPath = folderPath,
            RelativePath = relativePath,
            Name = string.IsNullOrEmpty(name) ? Path.GetFileName(folderPath) : name,
            UniqueId = Str(manifest, "UniqueID"),
            VersionText = Str(manifest, "Version"),
        };
    }

    private static string? Str(JObject obj, string key) =>
        obj.GetValue(key, StringComparison.OrdinalIgnoreCase) is JValue { Type: JTokenType.String } v ? v.Value<string>()?.Trim() : null;

    public static InstalledMod Unreadable(string folderPath, string relativePath, string error) =>
        new() { FolderPath = folderPath, RelativePath = relativePath, Name = Path.GetFileName(folderPath), ManifestError = error };
}

/// <summary>Finds mod folders the way SMAPI does: a folder with manifest.json is a mod, other folders are searched, and folders starting with a dot are ignored.</summary>
public static class ModsFolderScanner
{
    public static List<InstalledMod> Scan(string modsPath)
    {
        var found = new List<InstalledMod>();
        if (Directory.Exists(modsPath))
            Walk(new DirectoryInfo(modsPath), modsPath, found);
        return found.OrderBy(m => m.RelativePath, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static void Walk(DirectoryInfo dir, string root, List<InstalledMod> found)
    {
        foreach (DirectoryInfo child in dir.EnumerateDirectories().OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (child.Name.StartsWith('.'))
                continue;

            string relative = Path.GetRelativePath(root, child.FullName).Replace('\\', '/');
            string manifestPath = Path.Combine(child.FullName, "manifest.json");
            if (File.Exists(manifestPath))
            {
                try
                {
                    found.Add(InstalledMod.FromManifest(child.FullName, relative, File.ReadAllText(manifestPath)));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    found.Add(InstalledMod.Unreadable(child.FullName, relative, ex.Message));
                }
            }
            else
            {
                Walk(child, root, found);
            }
        }
    }
}
