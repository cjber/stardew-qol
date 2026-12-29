using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using StardewQol.Core;

internal sealed class TestStrings : IWorldStrings
{
    private readonly IReadOnlyDictionary<string, string> values;

    private TestStrings(IReadOnlyDictionary<string, string> values) => this.values = values;

    public static IReadOnlyDictionary<string, string> DefaultValues { get; } = LoadValues("default");

    public static TestStrings Default { get; } = new(DefaultValues);

    public static TestStrings With(params (string Key, string Value)[] overrides)
    {
        var map = new Dictionary<string, string>(DefaultValues);
        foreach (var (key, value) in overrides)
            map[key] = value;
        return new TestStrings(map);
    }

    public string Get(string key) => values.TryGetValue(key, out var value) ? value : $"({key})";

    public static IReadOnlyDictionary<string, string> LoadValues(string locale)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "i18n", locale + ".json");
        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)
            ?? throw new InvalidOperationException($"{locale}.json is empty");
    }
}
