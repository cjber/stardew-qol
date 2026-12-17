using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace StardewQol.Core;

/// <summary>What SMAPI's metadata says about a mod version.</summary>
public enum ModStatus
{
    Ok,

    /// <summary>The mod should no longer be used, usually because the game or SMAPI now does what it did.</summary>
    Obsolete,
}

/// <summary>One entry in SMAPI's <c>smapi-internal/metadata.json</c>.</summary>
public sealed class ModRecord
{
    public string DisplayName { get; init; } = "";
    public string? Id { get; init; }
    public IReadOnlyList<string> FormerIds { get; init; } = Array.Empty<string>();
    public IReadOnlyList<VersionedField> Fields { get; init; } = Array.Empty<VersionedField>();

    public bool HasId(string id) =>
        string.Equals(this.Id, id, StringComparison.OrdinalIgnoreCase)
        || this.FormerIds.Any(f => string.Equals(f, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>The value of the most specific field whose version range contains the version.</summary>
    public string? GetField(string name, SemVersion? version) =>
        this.Fields
            .Where(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase) && f.Range.Contains(version))
            .OrderByDescending(f => f.Range.Specificity)
            .Select(f => f.Value)
            .FirstOrDefault();
}

public sealed record VersionedField(string Name, VersionRange Range, string Value);

/// <summary>SMAPI's compatibility metadata, read from the same file SMAPI uses so the scanner never needs its own mod list.</summary>
public sealed class ModDatabase
{
    private readonly List<ModRecord> records;

    public ModDatabase(IEnumerable<ModRecord> records)
    {
        this.records = records.ToList();
    }

    public IReadOnlyList<ModRecord> Records => this.records;

    public static ModDatabase Parse(string json)
    {
        JObject root = JsonText.ParseObject(json);
        var records = new List<ModRecord>();
        if (root.GetValue("ModData", StringComparison.OrdinalIgnoreCase) is not JObject data)
            return new ModDatabase(records);

        foreach (JProperty entry in data.Properties())
        {
            if (entry.Value is not JObject obj)
                continue;

            string? id = null;
            var formerIds = new List<string>();
            var fields = new List<VersionedField>();
            foreach (JProperty prop in obj.Properties())
            {
                string key = prop.Name.Trim();
                if (key.Equals("ID", StringComparison.OrdinalIgnoreCase))
                {
                    id = prop.Value.Type == JTokenType.String ? prop.Value.Value<string>() : null;
                    continue;
                }
                if (key.Equals("FormerIds", StringComparison.OrdinalIgnoreCase))
                {
                    formerIds.AddRange((prop.Value.Value<string>() ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
                    continue;
                }
                if (prop.Value.Type != JTokenType.String)
                    continue;

                VersionedField? field = ParseField(key, prop.Value.Value<string>() ?? "");
                if (field is not null)
                    fields.Add(field);
            }

            records.Add(new ModRecord { DisplayName = entry.Name, Id = id, FormerIds = formerIds, Fields = fields });
        }

        return new ModDatabase(records);
    }

    /// <summary>Parse a key like "~1.0.4 | Default | Status" into its field name and version range.</summary>
    internal static VersionedField? ParseField(string key, string value)
    {
        string[] parts = key.Split('|', StringSplitOptions.TrimEntries);
        string name = parts[^1];
        VersionRange range = VersionRange.Any;
        foreach (string part in parts[..^1])
        {
            if (part.Equals("Default", StringComparison.OrdinalIgnoreCase))
                continue;

            VersionRange? parsed = VersionRange.TryParse(part);
            if (parsed is null)
                return null;
            range = parsed;
        }

        return new VersionedField(name, range, value);
    }

    public ModRecord? Find(string id) => this.records.FirstOrDefault(r => r.HasId(id));

    /// <summary>The status SMAPI applies to this mod version, with the player-facing reason if any.</summary>
    public (ModStatus Status, string? Reason) GetStatus(string id, SemVersion? version)
    {
        ModRecord? record = this.Find(id);
        if (record is null)
            return (ModStatus.Ok, null);

        string? status = record.GetField("Status", version);
        ModStatus parsed = status?.Trim().ToLowerInvariant() switch
        {
            "obsolete" => ModStatus.Obsolete,
            _ => ModStatus.Ok,
        };
        if (parsed == ModStatus.Ok)
            return (ModStatus.Ok, null);

        string? reason = NonEmpty(record.GetField("StatusReasonPhrase", version))
            ?? NonEmpty(record.GetField("StatusReasonDetails", version));
        return (parsed, reason);
    }

    private static string? NonEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
