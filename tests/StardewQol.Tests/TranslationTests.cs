using System;
using System.Linq;
using StardewQol.Core;
using Xunit;

public class TranslationTests
{
    [Fact]
    public void GermanRemixedValuesUseTheSameTerm()
    {
        var german = TestStrings.LoadValues("de");
        Assert.Equal("Neu gemischt", german[TranslationKeys.ValueRemixed]);
        Assert.Equal("Neu gemischt (erkannt)", german[TranslationKeys.ValueRemixedDetected]);
    }

    [Fact]
    public void DefaultFileDefinesEveryWorldTranslationKey()
    {
        foreach (var key in TranslationKeys.All)
            Assert.True(TestStrings.DefaultValues.ContainsKey(key), $"{key} is missing from default.json");
    }

    [Fact]
    public void EveryDefaultTranslationIsNotEmpty()
    {
        Assert.All(TestStrings.DefaultValues, pair =>
            Assert.False(string.IsNullOrWhiteSpace(pair.Value), $"{pair.Key} is empty"));
    }

    [Fact]
    public void PageSeedMessageAndCopyMessageUseTheProvidedLanguage()
    {
        var strings = TestStrings.With(
            ("line.seed", "Graine"),
            ("value.on", "Oui"),
            ("value.profit-percent", "{0} pour cent"),
            ("value.cabins-not-recorded", "Non enregistre ({0} maintenant)"),
            ("item.name", "Almanach"),
            ("page.missing-record-note", "Note manquante"),
            ("message.seed", "Graine : {0}"),
            ("message.copied", "Copie : {0}"),
            ("message.copy-failed", "Echec"));
        var facts = new WorldFacts("Willow", "Standard", 42UL, true, false, false, 0.75f, true, 2, null);

        var lines = WorldInfo.Lines(facts, strings);
        Assert.Equal("42", lines.Single(l => l.Label == "Graine").Value);
        Assert.Equal("75 pour cent", lines.Single(l => l.Label == "Profit margin").Value);
        Assert.Equal("Non enregistre (2 maintenant)", lines.Single(l => l.Label == "Starting cabins").Value);
        Assert.Equal("Oui", lines.Single(l => l.Label == "Legacy randomization").Value);

        var letter = WorldInfo.LetterText(facts, strings);
        Assert.StartsWith("Almanach^", letter);
        Assert.EndsWith("Note manquante", letter);

        Assert.Equal("Graine : 42", WorldInfo.SeedMessage(42UL, strings));
        Assert.Equal("Copie : 42", WorldInfo.CopyMessage(true, 42UL, strings));
        Assert.Equal("Echec", WorldInfo.CopyMessage(false, 42UL, strings));
    }
}
