using System;
using System.Linq;

namespace StardewQol.Core;

/// <summary>A mod version as SMAPI writes it: 1 to 4 numeric parts, an optional -prerelease tag and +build metadata.</summary>
public sealed class SemVersion : IComparable<SemVersion>
{
    private readonly int[] parts;

    public string? PreRelease { get; }

    private SemVersion(int[] parts, string? preRelease)
    {
        this.parts = parts;
        this.PreRelease = preRelease;
    }

    public static SemVersion? TryParse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        string value = text.Trim();
        int plus = value.IndexOf('+');
        if (plus >= 0)
            value = value[..plus];

        string? pre = null;
        int dash = value.IndexOf('-');
        if (dash >= 0)
        {
            pre = value[(dash + 1)..];
            value = value[..dash];
            if (pre.Length == 0)
                return null;
        }

        string[] raw = value.Split('.');
        if (raw.Length is < 1 or > 4)
            return null;

        var nums = new int[4];
        for (int i = 0; i < raw.Length; i++)
        {
            if (!int.TryParse(raw[i], out nums[i]) || nums[i] < 0)
                return null;
        }

        return new SemVersion(nums, pre);
    }

    public int CompareTo(SemVersion? other)
    {
        if (other is null)
            return 1;

        for (int i = 0; i < 4; i++)
        {
            int c = this.parts[i].CompareTo(other.parts[i]);
            if (c != 0)
                return c;
        }

        // A release sorts after any prerelease of the same version.
        if (this.PreRelease is null || other.PreRelease is null)
            return (this.PreRelease is null ? 1 : 0) - (other.PreRelease is null ? 1 : 0);

        return string.Compare(this.PreRelease, other.PreRelease, StringComparison.OrdinalIgnoreCase);
    }

    public override string ToString()
    {
        int count = this.parts[3] != 0 ? 4 : 3;
        string core = string.Join(".", this.parts.Take(count));
        return this.PreRelease is null ? core : $"{core}-{this.PreRelease}";
    }
}

/// <summary>A version range in SMAPI's metadata format: "~" (any), "min~max" with either side optional, or one exact version.</summary>
public sealed class VersionRange
{
    private readonly SemVersion? min;
    private readonly SemVersion? max;

    private VersionRange(SemVersion? min, SemVersion? max)
    {
        this.min = min;
        this.max = max;
    }

    public static VersionRange Any { get; } = new(null, null);

    public static VersionRange? TryParse(string text)
    {
        string value = text.Trim();
        int tilde = value.IndexOf('~');
        if (tilde < 0)
        {
            SemVersion? exact = SemVersion.TryParse(value);
            return exact is null ? null : new VersionRange(exact, exact);
        }

        string left = value[..tilde].Trim();
        string right = value[(tilde + 1)..].Trim();
        SemVersion? min = left.Length == 0 ? null : SemVersion.TryParse(left);
        SemVersion? max = right.Length == 0 ? null : SemVersion.TryParse(right);
        if ((left.Length > 0 && min is null) || (right.Length > 0 && max is null))
            return null;

        return new VersionRange(min, max);
    }

    /// <summary>How specific the range is, used to prefer a narrow override over a broad default.</summary>
    public int Specificity => (this.min, this.max) switch
    {
        (null, null) => 0,
        (SemVersion a, SemVersion b) when a.CompareTo(b) == 0 => 3,
        (SemVersion, SemVersion) => 2,
        _ => 1,
    };

    /// <summary>Whether the version is in range. An unknown version only matches an unbounded range.</summary>
    public bool Contains(SemVersion? version)
    {
        if (version is null)
            return this.min is null && this.max is null;

        return (this.min is null || version.CompareTo(this.min) >= 0)
            && (this.max is null || version.CompareTo(this.max) <= 0);
    }
}
