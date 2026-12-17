using System.Collections.Generic;

namespace StardewQol.Core;

/// <summary>Translation keys used by the obsolete mod scanner window and settings.</summary>
public static class ScannerText
{
    public const string MenuTitle = "scanner.menu.title";
    public const string MenuSummaryEmpty = "scanner.menu.summary.empty";
    public const string MenuSummaryCount = "scanner.menu.summary.count";
    public const string ButtonRemove = "scanner.menu.button.remove";
    public const string ButtonRemoveAll = "scanner.menu.button.remove-all";
    public const string ButtonRescan = "scanner.menu.button.rescan";
    public const string ResultMoved = "scanner.menu.result.moved";
    public const string ResultFailed = "scanner.menu.result.failed";
    public const string StatusRescanned = "scanner.menu.status.rescanned";
    public const string StatusMoved = "scanner.menu.status.moved";
    public const string StatusFailed = "scanner.menu.status.failed";

    public const string KindObsolete = "scanner.kind.obsolete";
    public const string KindReplaced = "scanner.kind.replaced";

    public const string ConfigOpenMenuKeyName = "scanner.config.open-menu-key.name";
    public const string ConfigOpenMenuKeyTooltip = "scanner.config.open-menu-key.tooltip";
    public const string ConfigLogFindingsName = "scanner.config.log-findings.name";
    public const string ConfigLogFindingsTooltip = "scanner.config.log-findings.tooltip";
    public const string ConfigOpenOnTitleName = "scanner.config.open-on-title.name";
    public const string ConfigOpenOnTitleTooltip = "scanner.config.open-on-title.tooltip";

    public static IReadOnlyList<string> TranslationKeys { get; } = new[]
    {
        MenuTitle,
        MenuSummaryEmpty,
        MenuSummaryCount,
        ButtonRemove,
        ButtonRemoveAll,
        ButtonRescan,
        ResultMoved,
        ResultFailed,
        StatusRescanned,
        StatusMoved,
        StatusFailed,
        KindObsolete,
        KindReplaced,
        ConfigOpenMenuKeyName,
        ConfigOpenMenuKeyTooltip,
        ConfigLogFindingsName,
        ConfigLogFindingsTooltip,
        ConfigOpenOnTitleName,
        ConfigOpenOnTitleTooltip,
    };
}
