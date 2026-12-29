using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StardewQol.Core;
using Xunit;

public sealed class TempMods : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "oms-tests-" + Guid.NewGuid().ToString("N"));

    public TempMods() => Directory.CreateDirectory(this.Root);

    public string Add(string relative, string id, string version = "1.0.0")
    {
        string dir = Path.Combine(this.Root, relative);
        Directory.CreateDirectory(dir);
        File.WriteAllText(
            Path.Combine(dir, "manifest.json"),
            $"{{\n // comment\n \"Name\": \"{Path.GetFileName(dir)}\", \"UniqueID\": \"{id}\", \"Version\": \"{version}\",\n}}");
        return dir;
    }

    public void Dispose() => Directory.Delete(this.Root, recursive: true);
}

public class VersionTests
{
    [Theory]
    [InlineData("1.0", "1.0.0", 0)]
    [InlineData("1.2.10", "1.2.9", 1)]
    [InlineData("1.0.0-beta", "1.0.0", -1)]
    [InlineData("1.0.0-alpha", "1.0.0-beta", -1)]
    [InlineData("2.0.0+build5", "2.0.0", 0)]
    [InlineData("1.0.0.1", "1.0.0", 1)]
    public void Compare_orders_versions(string a, string b, int expected)
    {
        Assert.Equal(expected, Math.Sign(SemVersion.TryParse(a)!.CompareTo(SemVersion.TryParse(b))));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1.x")]
    [InlineData("1.0.0-")]
    public void TryParse_rejects_invalid(string text) => Assert.Null(SemVersion.TryParse(text));

    [Theory]
    [InlineData("~", "9.9.9", true)]
    [InlineData("~1.0.4", "1.0.4", true)]
    [InlineData("~1.0.4", "1.0.5", false)]
    [InlineData("1.2~", "1.1.9", false)]
    [InlineData("1.2~1.5", "1.3", true)]
    [InlineData("1.2.0", "1.2", true)]
    public void Range_contains(string range, string version, bool expected)
    {
        Assert.Equal(expected, VersionRange.TryParse(range)!.Contains(SemVersion.TryParse(version)));
    }

    [Fact]
    public void Bounded_range_does_not_match_unknown_version()
    {
        Assert.False(VersionRange.TryParse("~1.0")!.Contains(null));
        Assert.True(VersionRange.Any.Contains(null));
    }
}

public class ModDatabaseTests
{
    private static readonly ModDatabase Real = ModDatabase.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "smapi-metadata.json")));

    [Fact]
    public void Parses_real_smapi_metadata()
    {
        Assert.True(Real.Records.Count > 100);
        var (status, reason) = Real.GetStatus("smapi.errorhandler", SemVersion.TryParse("1.0.0"));
        Assert.Equal(ModStatus.Obsolete, status);
        Assert.Equal("Error Handler", Real.Find("smapi.errorhandler")!.DisplayName);
        Assert.Contains("Stardew Valley 1.6", reason);
    }

    [Fact]
    public void Versioned_obsolete_only_applies_in_range()
    {
        Assert.Equal(ModStatus.Obsolete, Real.GetStatus("aedenthorn.ExtraMapLayers", SemVersion.TryParse("0.3.10")).Status);
        Assert.Equal(ModStatus.Ok, Real.GetStatus("aedenthorn.ExtraMapLayers", SemVersion.TryParse("0.4.0")).Status);
    }

    [Fact]
    public void Unknown_mod_is_ok() => Assert.Equal(ModStatus.Ok, Real.GetStatus("someone.Unknown", null).Status);

    [Fact]
    public void Field_keys_with_default_and_range_parse()
    {
        var field = ModDatabase.ParseField("~1.1 | Default | Name", "X")!;
        Assert.Equal("Name", field.Name);
        Assert.True(field.Range.Contains(SemVersion.TryParse("1.0")));
        Assert.False(field.Range.Contains(SemVersion.TryParse("1.2")));
        Assert.Null(ModDatabase.ParseField("nonsense | Status", "Obsolete"));
    }

    [Fact]
    public void Most_specific_range_wins_regardless_of_order()
    {
        ModDatabase db = ModDatabase.Parse("""
        {
          "ModData": {
            "Range": {
              "Id": "a.Range",
              "~ | Status": "Obsolete",
              "1.5 | Status": "AssumeCompatible",
              "~ | StatusReasonPhrase": "generic reason",
              "1.0~2.0 | StatusReasonPhrase": "range reason"
            }
          }
        }
        """);

        Assert.Equal(ModStatus.Obsolete, db.GetStatus("a.Range", SemVersion.TryParse("1.2")).Status);
        Assert.Equal("range reason", db.GetStatus("a.Range", SemVersion.TryParse("1.2")).Reason);
        Assert.Equal(ModStatus.Ok, db.GetStatus("a.Range", SemVersion.TryParse("1.5")).Status);
        Assert.Equal(ModStatus.Obsolete, db.GetStatus("a.Range", SemVersion.TryParse("3.0")).Status);
        Assert.Equal("generic reason", db.GetStatus("a.Range", SemVersion.TryParse("3.0")).Reason);
    }

    [Fact]
    public void Blank_status_phrase_falls_back_to_details()
    {
        ModDatabase db = ModDatabase.Parse("""
        {
          "ModData": {
            "Blank": {
              "Id": "a.Blank",
              "~ | Status": "Obsolete",
              "~ | StatusReasonPhrase": "   ",
              "~ | StatusReasonDetails": "details reason"
            }
          }
        }
        """);
        Assert.Equal("details reason", db.GetStatus("a.Blank", SemVersion.TryParse("1.0")).Reason);
    }

    [Fact]
    public void Assume_compatible_status_is_ok()
    {
        ModDatabase db = ModDatabase.Parse("""
        { "ModData": { "Fine": { "Id": "a.Fine", "~ | Status": "AssumeCompatible" } } }
        """);
        Assert.Equal(ModStatus.Ok, db.GetStatus("a.Fine", SemVersion.TryParse("1.0")).Status);
    }
}

public class DetectorTests
{
    private static readonly ModDatabase Db = ModDatabase.Parse("""
    {
      "ModData": {
        /* comment */
        "Old Fix": { "Id": "a.OldFix", "~ | Status": "Obsolete", "~ | StatusReasonPhrase": "it was fixed in the game. You can delete this mod." },
        "Range Fix": { "Id": "a.Range", "~1.0 | Status": "Obsolete" },
        "New Name": { "Id": "a.NewName", "FormerIds": "a.OldName|legacy-id" },
      }
    }
    """);

    private static string Translate(string key, object? tokens)
    {
        string text = TestStrings.Default.Get(key);
        if (tokens != null)
            foreach (var field in tokens.GetType().GetProperties())
                text = text.Replace("{{" + field.Name + "}}", field.GetValue(tokens)?.ToString());
        return text;
    }

    private static List<Finding> Detect(TempMods mods) => ObsoleteDetector.Detect(ModsFolderScanner.Scan(mods.Root), Db, Translate);

    [Fact]
    public void Flags_obsolete_with_smapi_reason()
    {
        using var mods = new TempMods();
        mods.Add("OldFix", "a.oldfix");
        mods.Add("Fine", "a.Fine");
        Finding f = Assert.Single(Detect(mods));
        Assert.Equal(FindingKind.Obsolete, f.Kind);
        Assert.Equal("It was fixed in the game. You can delete this mod.", f.Reason);
    }

    [Fact]
    public void Obsolete_range_respects_version()
    {
        using var mods = new TempMods();
        mods.Add("RangeOld", "a.Range", "0.9");
        Assert.Equal(FindingKind.Obsolete, Assert.Single(Detect(mods)).Kind);

        using var newer = new TempMods();
        newer.Add("RangeNew", "a.Range", "1.1");
        Assert.Empty(Detect(newer));
    }

    [Fact]
    public void Flags_mod_replaced_by_installed_successor()
    {
        using var mods = new TempMods();
        mods.Add("Legacy", "legacy-id");
        mods.Add("NewName", "a.NewName", "3.0.0");
        Finding f = Assert.Single(Detect(mods));
        Assert.Equal(FindingKind.Replaced, f.Kind);
        Assert.Equal("Legacy", f.Mod.Name);
        Assert.Contains("NewName 3.0.0", f.Reason);
    }

    [Fact]
    public void Former_id_alone_is_not_replaced()
    {
        using var mods = new TempMods();
        mods.Add("Legacy", "legacy-id");
        Assert.Empty(Detect(mods));
    }

    [Fact]
    public void A_mod_is_flagged_once_with_the_strongest_reason()
    {
        using var mods = new TempMods();
        mods.Add("Old1", "a.OldFix", "1.0");
        mods.Add("Old2", "a.OldFix", "2.0");
        List<Finding> found = Detect(mods);
        Assert.Equal(2, found.Count);
        Assert.All(found, f => Assert.Equal(FindingKind.Obsolete, f.Kind));
    }

    [Fact]
    public void Bad_manifest_is_never_flagged()
    {
        using var mods = new TempMods();
        Directory.CreateDirectory(Path.Combine(mods.Root, "Bad"));
        File.WriteAllText(Path.Combine(mods.Root, "Bad", "manifest.json"), "{ not json");
        List<InstalledMod> scanned = ModsFolderScanner.Scan(mods.Root);
        Assert.NotNull(Assert.Single(scanned).ManifestError);
        Assert.Empty(ObsoleteDetector.Detect(scanned, Db, Translate));
    }

    [Fact]
    public void Manifest_without_unique_id_is_never_flagged()
    {
        using var mods = new TempMods();
        Directory.CreateDirectory(Path.Combine(mods.Root, "NoId"));
        File.WriteAllText(Path.Combine(mods.Root, "NoId", "manifest.json"), "{\"Name\": \"NoId\", \"Version\": \"1.0.0\"}");
        List<InstalledMod> scanned = ModsFolderScanner.Scan(mods.Root);
        Assert.Null(Assert.Single(scanned).ManifestError);
        Assert.Empty(ObsoleteDetector.Detect(scanned, Db, Translate));
    }

    [Fact]
    public void Missing_mods_folder_scans_as_empty()
    {
        string missing = Path.Combine(Path.GetTempPath(), "oms-missing-" + Guid.NewGuid().ToString("N"));
        Assert.Empty(ModsFolderScanner.Scan(missing));
    }

    [Theory]
    [InlineData("a.oldfix")]
    [InlineData("A.OLDFIX")]
    [InlineData("Group/OldFix")]
    [InlineData("group\\oldfix/")]
    public void Ignored_mod_is_not_flagged(string target)
    {
        using var mods = new TempMods();
        mods.Add("Group/OldFix", "a.oldfix");
        List<Finding> found = ObsoleteDetector.Detect(
            ModsFolderScanner.Scan(mods.Root),
            Db,
            Translate,
            new[] { target });
        Assert.Empty(found);
    }
}

public class IgnoredModsTests
{
    private static readonly InstalledMod Tool = new() { FolderPath = "/m/Group/Tool", RelativePath = "Group/Tool", Name = "Tool", UniqueId = "x.Tool" };

    [Theory]
    [InlineData(" Group\\Tool/ ", "Group/Tool")]
    [InlineData("x.Tool", "x.Tool")]
    [InlineData("", "")]
    public void Normalize_trims_and_uses_forward_slashes(string input, string expected) =>
        Assert.Equal(expected, IgnoredMods.Normalize(input));

    [Theory]
    [InlineData("x.Tool")]
    [InlineData("X.TOOL")]
    [InlineData("group/tool")]
    [InlineData("Group\\Tool/")]
    public void Matches_by_id_or_path_case_insensitively(string target) =>
        Assert.True(IgnoredMods.IsIgnored(Tool, new[] { target }));

    [Fact]
    public void Does_not_match_other_mod_or_blank_targets()
    {
        Assert.False(IgnoredMods.IsIgnored(Tool, new[] { "x.Other", "", "  " }));
    }

    [Fact]
    public void With_normalises_dedupes_and_skips_blanks()
    {
        List<string> list = IgnoredMods.With(new[] { "x.One", " X.ONE ", "", "Group\\Two/" }, "group/two");
        Assert.Equal(new[] { "x.One", "Group/Two" }, list);
    }
}

public class FindingSelectionTests
{
    private static readonly List<Finding> Findings = new()
    {
        new Finding(new InstalledMod { FolderPath = "/m/A", RelativePath = "Group/Tool", Name = "Tool", UniqueId = "x.Tool" }, FindingKind.Obsolete, "old"),
        new Finding(new InstalledMod { FolderPath = "/m/B", RelativePath = "Other", Name = "Other", UniqueId = "x.Other" }, FindingKind.Replaced, "replaced"),
    };

    [Fact]
    public void All_selects_every_finding() =>
        Assert.Equal(2, FindingSelection.Select(Findings, "all").Count);

    [Theory]
    [InlineData("Group/Tool")]
    [InlineData("group/tool")]
    [InlineData("Group\\Tool/")]
    [InlineData("x.Tool")]
    [InlineData("X.TOOL")]
    public void Selects_by_folder_or_unique_id(string target)
    {
        Finding f = Assert.Single(FindingSelection.Select(Findings, target));
        Assert.Equal("x.Tool", f.Mod.UniqueId);
    }

    [Fact]
    public void Unknown_target_selects_nothing() =>
        Assert.Empty(FindingSelection.Select(Findings, "missing.Mod"));
}

public class ScannerAndRemoverTests
{
    [Fact]
    public void Scan_finds_nested_mods_and_skips_dot_folders()
    {
        using var mods = new TempMods();
        mods.Add("Group/Inner", "x.Inner");
        mods.Add("Top", "x.Top");
        mods.Add(".hidden/Mod", "x.Hidden");
        mods.Add("Top/Sub", "x.NotScanned");
        Assert.Equal(new[] { "Group/Inner", "Top" }, ModsFolderScanner.Scan(mods.Root).Select(m => m.RelativePath));
    }

    [Fact]
    public void Remove_moves_into_ignored_folder_and_restore_brings_it_back()
    {
        using var mods = new TempMods();
        string dir = mods.Add("Group/Old", "x.Old");
        File.WriteAllText(Path.Combine(dir, "marker.txt"), "kept");
        var remover = new ModRemover(mods.Root);
        InstalledMod mod = ModsFolderScanner.Scan(mods.Root).Single();

        string moved = remover.Remove(mod);
        Assert.Equal(Path.Combine(mods.Root, ModRemover.RemovedFolderName, "Group_Old"), moved);
        Assert.True(File.Exists(Path.Combine(moved, "marker.txt")));
        Assert.Empty(ModsFolderScanner.Scan(mods.Root));
        Assert.Equal(new[] { "Group_Old" }, remover.ListRemoved().Select(m => m.FolderName));

        string restored = remover.Restore(remover.FindRemoved("Group_Old").Single());
        Assert.Equal(Path.Combine(mods.Root, "Group_Old"), restored);
        Assert.True(File.Exists(Path.Combine(restored, "marker.txt")));
        Assert.Equal("x.Old", ModsFolderScanner.Scan(mods.Root).Single().UniqueId);
        Assert.Empty(remover.ListRemoved());
    }

    [Fact]
    public void Restore_never_overwrites_an_existing_mod_folder()
    {
        using var mods = new TempMods();
        var remover = new ModRemover(mods.Root);
        mods.Add("Old", "x.Old", "1.0");
        remover.Remove(ModsFolderScanner.Scan(mods.Root).Single());
        mods.Add("Old", "x.Old", "2.0");

        string restored = remover.Restore(remover.FindRemoved("Old").Single());
        Assert.Equal(Path.Combine(mods.Root, "Old (2)"), restored);
        Assert.Equal(new[] { "Old", "Old (2)" }, ModsFolderScanner.Scan(mods.Root).Select(m => m.RelativePath).OrderBy(p => p));
    }

    [Fact]
    public void Restore_unknown_name_fails()
    {
        using var mods = new TempMods();
        var remover = new ModRemover(mods.Root);
        Assert.Empty(remover.FindRemoved("Missing"));
        Assert.Throws<DirectoryNotFoundException>(() => remover.Restore(new RemovedMod { FolderName = "Missing" }));
    }

    [Fact]
    public void Remove_never_overwrites_an_earlier_removal()
    {
        using var mods = new TempMods();
        var remover = new ModRemover(mods.Root);
        mods.Add("Old", "x.Old", "1.0");
        remover.Remove(ModsFolderScanner.Scan(mods.Root).Single());
        mods.Add("Old", "x.Old", "2.0");
        string second = remover.Remove(ModsFolderScanner.Scan(mods.Root).Single());
        Assert.EndsWith("Old (2)", second);
        Assert.Equal(2, remover.ListRemoved().Count);
    }

    [Fact]
    public void Remove_refuses_folders_outside_mods()
    {
        using var mods = new TempMods();
        using var other = new TempMods();
        string dir = other.Add("Elsewhere", "x.E");
        var outside = new InstalledMod { FolderPath = dir, RelativePath = "Elsewhere", Name = "E" };
        Assert.Throws<InvalidOperationException>(() => new ModRemover(mods.Root).Remove(outside));
        Assert.True(Directory.Exists(dir));
    }

    [Theory]
    [InlineData("../x")]
    [InlineData("..")]
    [InlineData("a/b")]
    public void Restore_rejects_paths(string name)
    {
        using var mods = new TempMods();
        Assert.Throws<ArgumentException>(() => new ModRemover(mods.Root).Restore(new RemovedMod { FolderName = name }));
    }
}

public class RemovalJournalTests
{
    private static RemovedMod RemoveOne(TempMods mods, string relative, string id, string version, FindingKind kind = FindingKind.Obsolete, string? reason = "old")
    {
        string dir = mods.Add(relative, id, version);
        File.WriteAllText(Path.Combine(dir, "marker.txt"), "kept");
        var remover = new ModRemover(mods.Root);
        InstalledMod mod = ModsFolderScanner.Scan(mods.Root).Single(m => m.RelativePath == relative);
        remover.Remove(mod, new Finding(mod, kind, reason ?? ""));
        return new ModRemover(mods.Root).ListRemoved().Single(e => e.RelativePath == relative);
    }

    [Fact]
    public void Remove_records_details_and_persists_across_instances()
    {
        using var mods = new TempMods();
        RemovedMod entry = RemoveOne(mods, "Group/Legacy", "x.Legacy", "2.1.0", FindingKind.Obsolete, "old reason");

        Assert.Equal("Group_Legacy", entry.FolderName);
        Assert.Equal("Legacy", entry.Name);
        Assert.Equal("x.Legacy", entry.UniqueId);
        Assert.Equal("2.1.0", entry.VersionText);
        Assert.Equal("Group/Legacy", entry.RelativePath);
        Assert.Equal("Obsolete", entry.Kind);
        Assert.Equal("old reason", entry.Reason);
        Assert.Equal("Legacy 2.1.0", entry.Label);
    }

    [Fact]
    public void Find_removed_matches_folder_id_path_name_and_all()
    {
        using var mods = new TempMods();
        RemoveOne(mods, "Group/Legacy", "x.Legacy", "1.0.0");
        RemoveOne(mods, "Other", "x.Other", "2.0.0");
        var remover = new ModRemover(mods.Root);

        foreach (string target in new[] { "group_legacy", "X.LEGACY", "Group/Legacy", "Group\\Legacy/", "Legacy" })
            Assert.Equal("x.Legacy", Assert.Single(remover.FindRemoved(target)).UniqueId);

        Assert.Equal(2, remover.FindRemoved("all").Count);
        Assert.Empty(remover.FindRemoved("missing"));
    }

    [Fact]
    public void Restore_by_unique_id_moves_folder_back_and_clears_journal_entry()
    {
        using var mods = new TempMods();
        RemoveOne(mods, "Group/Legacy", "x.Legacy", "1.0.0");
        var remover = new ModRemover(mods.Root);
        RemovedMod entry = Assert.Single(remover.FindRemoved("X.LEGACY"));

        string restored = remover.Restore(entry);
        Assert.Equal(Path.Combine(mods.Root, "Group_Legacy"), restored);
        Assert.True(File.Exists(Path.Combine(restored, "marker.txt")));
        Assert.Empty(new ModRemover(mods.Root).ListRemoved());
    }

    [Fact]
    public void Restore_all_brings_back_every_removed_mod()
    {
        using var mods = new TempMods();
        RemoveOne(mods, "A", "x.A", "1.0.0");
        RemoveOne(mods, "B", "x.B", "1.0.0");
        var remover = new ModRemover(mods.Root);

        foreach (RemovedMod entry in remover.FindRemoved("all"))
            remover.Restore(entry);

        Assert.Empty(new ModRemover(mods.Root).ListRemoved());
        Assert.Equal(new[] { "A", "B" }, ModsFolderScanner.Scan(mods.Root).Select(m => m.RelativePath));
    }

    [Fact]
    public void Corrupt_journal_falls_back_to_folder_names()
    {
        using var mods = new TempMods();
        RemoveOne(mods, "Group/Legacy", "x.Legacy", "1.0.0");
        File.WriteAllText(Path.Combine(mods.Root, ModRemover.RemovedFolderName, ModRemover.JournalFileName), "{ not json");

        var remover = new ModRemover(mods.Root);
        RemovedMod entry = Assert.Single(remover.ListRemoved());
        Assert.Equal("Group_Legacy", entry.FolderName);
        Assert.Equal("Group_Legacy", entry.Name);
        Assert.Null(entry.UniqueId);
        Assert.Null(Assert.Single(remover.FindRemoved("Group_Legacy")).UniqueId);
        string restored = remover.Restore(entry);
        Assert.True(Directory.Exists(restored));
    }

    [Fact]
    public void Remove_after_corrupt_journal_keeps_both_entries()
    {
        using var mods = new TempMods();
        RemoveOne(mods, "First", "x.First", "1.4.0");
        File.WriteAllText(Path.Combine(mods.Root, ModRemover.RemovedFolderName, ModRemover.JournalFileName), "broken");
        RemoveOne(mods, "Second", "x.Second", "1.0.0");

        IReadOnlyList<RemovedMod> entries = new ModRemover(mods.Root).ListRemoved();
        Assert.Equal(2, entries.Count);
        Assert.Equal("First", entries.Single(e => e.FolderName == "First").Name);
        Assert.Equal("x.Second", entries.Single(e => e.FolderName == "Second").UniqueId);
    }
}

public class ScannerTextTests
{
    [Fact]
    public void DefaultFileDefinesEveryScannerKey()
    {
        foreach (string key in ScannerText.TranslationKeys.Concat(new[] { "gmcm.section.scanner", "feature.scanner" }))
            Assert.True(TestStrings.DefaultValues.ContainsKey(key), $"{key} is missing from default.json");
    }

    [Fact]
    public void ScannerKeysUseTheScannerPrefixAndAreListedOnce()
    {
        Assert.All(ScannerText.TranslationKeys, key => Assert.StartsWith("scanner.", key));
        Assert.Equal(ScannerText.TranslationKeys.Count, ScannerText.TranslationKeys.Distinct().Count());
    }

    [Fact]
    public void PlaceholdersUseKnownTokens()
    {
        var allowed = new HashSet<string> { "count", "error", "key", "moved", "name", "path", "plural", "removedFolder", "target" };
        foreach (string key in ScannerText.TranslationKeys)
        {
            string text = TestStrings.DefaultValues[key];
            foreach (System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(text, @"\{\{([^}]*)\}\}"))
                Assert.Contains(match.Groups[1].Value, allowed);
        }
    }

    [Fact]
    public void ScannerIsOnAndOpensOnItsOwnKey()
    {
        Assert.True(ConfigDefaults.ObsoleteScannerEnabled);
        Assert.True(ConfigDefaults.ScannerLogFindingsOnLaunch);
        Assert.True(ConfigDefaults.ScannerOpenOnTitleWhenFound);
        Assert.Equal("F10", ConfigDefaults.ScannerOpenMenuKey);
        Assert.DoesNotContain(ConfigDefaults.ScannerOpenMenuKey, new[]
        {
            ConfigDefaults.RemindersMenuKey,
            ConfigDefaults.FacingToggleKey,
            ConfigDefaults.AlmanacOpenKey,
            ConfigDefaults.AlmanacCopyKey,
        });
    }
}
