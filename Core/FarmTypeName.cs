namespace StardewQol.Core;

/// <summary>Resolves farm type display names, including custom farm types from other mods.</summary>
public static class FarmTypeName
{
    /// <summary>Split a farm type tooltip path in the form <c>{asset name}:{key}</c>.</summary>
    public static bool TryParseTooltipPath(string? path, out string assetName, out string entryKey)
    {
        assetName = "";
        entryKey = "";
        if (string.IsNullOrWhiteSpace(path))
            return false;
        var separator = path.IndexOf(':');
        if (separator <= 0 || separator == path.Length - 1)
            return false;
        assetName = path.Substring(0, separator).Trim();
        entryKey = path.Substring(separator + 1).Trim();
        return assetName.Length > 0 && entryKey.Length > 0;
    }

    /// <summary>Get the farm type name from a tooltip in the form <c>{name}_{description}</c>.</summary>
    public static string FromTooltip(string? tooltip, string fallback)
    {
        if (string.IsNullOrWhiteSpace(tooltip))
            return fallback;
        var separator = tooltip.IndexOf('_');
        var name = (separator >= 0 ? tooltip.Substring(0, separator) : tooltip).Trim();
        return name.Length > 0 ? name : fallback;
    }
}
