using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using StardewQol.Core;
using Xunit;

namespace StardewQol.Tests;

public class BundleConfigTests
{
    [Fact]
    public void DefaultsMatchTheDocumentedValues()
    {
        Assert.Equal("F7", ConfigDefaults.RemindersMenuKey);
        Assert.Equal("F8", ConfigDefaults.FacingToggleKey);
        Assert.Equal("F6", ConfigDefaults.AlmanacOpenKey);
        Assert.Equal("F9", ConfigDefaults.AlmanacCopyKey);
        Assert.True(ConfigDefaults.RemindersEnabled);
        Assert.True(ConfigDefaults.FacingLockEnabled);
        Assert.True(ConfigDefaults.WorldAlmanacEnabled);
        Assert.False(ConfigDefaults.AlsoShowHudMessage);
        Assert.True(ConfigDefaults.PlaySound);
        Assert.Equal("LeftStick", ConfigDefaults.FacingControllerToggleKey);
        Assert.True(ConfigDefaults.ShowFacingIndicator);
        Assert.True(ConfigDefaults.ShowFacingHudMessages);
        Assert.True(ConfigDefaults.ShowSeedOnLoad);
        Assert.True(ConfigDefaults.TeachAlmanacRecipe);
    }

    [Fact]
    public void FeatureDefaultsAreDistinctKeys()
    {
        Assert.NotEqual(ConfigDefaults.RemindersMenuKey, ConfigDefaults.AlmanacOpenKey);
        Assert.NotEqual(ConfigDefaults.FacingToggleKey, ConfigDefaults.AlmanacCopyKey);
        Assert.NotEqual(ConfigDefaults.RemindersMenuKey, ConfigDefaults.FacingToggleKey);
    }

    [Fact]
    public void StorageKeysPointAtTheNewModAndTheReplacedMods()
    {
        Assert.Equal("cjber.StardewQol/Reminders", StorageKeys.Reminders);
        Assert.Equal("cjber.ScheduledReminders/Reminders", StorageKeys.LegacyReminders);
        Assert.Equal("cjber.StardewQol/", RecordedOptions.Prefix);
        Assert.Equal("cjber.WorldSeedDisplay/", RecordedOptions.LegacyPrefix);
    }
}

public class BundleTranslationTests
{
    [Fact]
    public void DefaultTranslationFileHasNoDuplicateKeys()
    {
        string path = Path.Combine(TestRepo.Root, "StardewQol", "i18n", "default.json");
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        var names = document.RootElement.EnumerateObject().Select(p => p.Name).ToList();
        Assert.Equal(names.Count, names.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void EveryBundleTranslationIsNotEmpty()
    {
        Assert.All(TestStrings.DefaultValues, pair =>
            Assert.False(string.IsNullOrWhiteSpace(pair.Value), $"{pair.Key} is empty"));
    }
}

public class BundleManifestAndDocsTests
{
    private static string Read(string relative) => File.ReadAllText(Path.Combine(TestRepo.Root, relative));

    [Fact]
    public void ManifestDescribesTheBundle()
    {
        using JsonDocument manifest = JsonDocument.Parse(Read("StardewQol/manifest.json"));
        JsonElement root = manifest.RootElement;
        Assert.Equal("Homestead Helper", root.GetProperty("Name").GetString());
        Assert.Equal("cjber", root.GetProperty("Author").GetString());
        Assert.Equal("1.0.0", root.GetProperty("Version").GetString());
        Assert.Equal("cjber.StardewQol", root.GetProperty("UniqueID").GetString());
        Assert.Equal("StardewQol.dll", root.GetProperty("EntryDll").GetString());
        Assert.Equal("4.5.2", root.GetProperty("MinimumApiVersion").GetString());
        Assert.Contains("facing", root.GetProperty("Description").GetString(), StringComparison.OrdinalIgnoreCase);
        bool optionalConfigMenu = root.GetProperty("Dependencies").EnumerateArray().Any(dependency =>
            dependency.GetProperty("UniqueID").GetString() == "spacechase0.GenericModConfigMenu"
            && !dependency.GetProperty("IsRequired").GetBoolean());
        Assert.True(optionalConfigMenu);
    }

    [Fact]
    public void ProjectBuildsAgainstTheGameAndLinksCore()
    {
        string csproj = Read("StardewQol/StardewQol.csproj");
        Assert.Contains("<TargetFramework>net6.0</TargetFramework>", csproj, StringComparison.Ordinal);
        Assert.Contains("<EnableModDeploy>false</EnableModDeploy>", csproj, StringComparison.Ordinal);
        Assert.Contains("Pathoschild.Stardew.ModBuildConfig\" Version=\"4.4.0\"", csproj, StringComparison.Ordinal);
        Assert.Contains("../Core/*.cs", csproj, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadmeCoversEveryFeatureCaptureAndLink()
    {
        string readme = Read("README.md");
        Assert.Contains("Homestead Helper", readme, StringComparison.Ordinal);
        Assert.Contains("SMAPI", readme, StringComparison.Ordinal);
        Assert.Contains("## Install", readme, StringComparison.Ordinal);
        Assert.Contains("## Usage", readme, StringComparison.Ordinal);
        Assert.Contains("CONTRIBUTING.md", readme, StringComparison.Ordinal);
        Assert.Contains("SECURITY.md", readme, StringComparison.Ordinal);
        foreach (string shot in new[] { "reminder-popup.png", "reminders-menu.png", "facing-lock.png", "world-almanac.png", "candy-hunt-hud.png", "candy-villager-wish.png", "candy-finale.png", "wedding-guests.png", "obsolete-scanner.png", "gmcm-settings.png" })
            Assert.Contains($"docs/screenshots/{shot}", readme, StringComparison.Ordinal);
    }

    [Fact]
    public void StoreDocsArePlayerFacingAndMatchTheManifest()
    {
        string store = Read("docs/store.md");
        Assert.Contains("1.6.15", store, StringComparison.Ordinal);
        Assert.Contains("SMAPI 4.5.2", store, StringComparison.Ordinal);
        Assert.Contains("screenshots/world-almanac.png", store, StringComparison.Ordinal);
        using JsonDocument json = JsonDocument.Parse(Read("docs/store.json"));
        JsonElement root = json.RootElement;
        Assert.Equal("Homestead Helper", root.GetProperty("name").GetString());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("summary").GetString()));
        Assert.True(root.GetProperty("categories").GetArrayLength() > 0);
        Assert.Contains("1.6.15", root.GetProperty("game_versions").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public void ChangelogHasUnreleasedAndVersionSections()
    {
        string changelog = Read("CHANGELOG.md");
        Assert.Contains("## [Unreleased]", changelog, StringComparison.Ordinal);
        Assert.Contains("## [1.0.0]", changelog, StringComparison.Ordinal);
    }

    [Fact]
    public void TextFilesUseNoEmOrEnDashesOrBom()
    {
        foreach (string path in new[]
        {
            "README.md",
            "CHANGELOG.md",
            "AGENTS.md",
            "THIRD_PARTY.md",
            "docs/store.md",
            "StardewQol/ModEntry.cs",
            "StardewQol/ModConfig.cs",
            "StardewQol/i18n/default.json",
            "StardewQol/manifest.json",
            "scripts/gate.sh",
            "scripts/package.sh",
            "scripts/capture.sh",
            "scripts/smoke.sh",
            "scripts/build-icon.py",
            ".github/workflows/ci.yml",
        })
        {
            string content = Read(path);
            Assert.DoesNotContain("\u2013", content);
            Assert.DoesNotContain("\u2014", content);
            Assert.True(content.Length == 0 || content[0] != '\uFEFF', $"{path} starts with a BOM");
        }
    }

    [Fact]
    public void IconAndCapturesAreRealSizedPngs()
    {
        Assert.Equal((400, 400), ReadPngSize("media/icon-400.png"));
        foreach (string shot in new[] { "reminder-popup.png", "reminders-menu.png", "facing-lock.png", "world-almanac.png", "candy-hunt-hud.png", "candy-villager-wish.png", "candy-finale.png", "wedding-guests.png", "obsolete-scanner.png", "gmcm-settings.png" })
        {
            (int width, int height) = ReadPngSize($"docs/screenshots/{shot}");
            Assert.True(width >= 1600 && height >= 900, $"{shot} is {width}x{height}");
        }
    }

    private static (int Width, int Height) ReadPngSize(string relative)
    {
        byte[] bytes = File.ReadAllBytes(Path.Combine(TestRepo.Root, relative));
        byte[] signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
        if (bytes.Length < 24 || !bytes.AsSpan(0, 8).SequenceEqual(signature))
            return (0, 0);
        int width = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4));
        int height = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4));
        return (width, height);
    }
}

internal static class TestRepo
{
    public static string Root { get; } = FindRoot();

    private static string FindRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null && !File.Exists(Path.Combine(current.FullName, "README.md")))
            current = current.Parent;
        return current?.FullName ?? throw new InvalidOperationException("repository root not found");
    }
}
