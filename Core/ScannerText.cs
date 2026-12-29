using System.Collections.Generic;

namespace StardewQol.Core;

/// <summary>Translation keys used by the obsolete mod scanner window and settings.</summary>
public static class ScannerText
{
    public const string PathUnavailable = "scanner.path-unavailable";
    public const string MetadataUnavailable = "scanner.metadata-unavailable";
    public const string CommandScanDescription = "scanner.command.scan.description";
    public const string CommandRemoveDescription = "scanner.command.remove.description";
    public const string CommandRestoreDescription = "scanner.command.restore.description";
    public const string CommandIgnoreDescription = "scanner.command.ignore.description";
    public const string CommandUnignoreDescription = "scanner.command.unignore.description";
    public const string MenuPlural = "scanner.menu.plural";
    public const string ReasonObsolete = "scanner.reason.obsolete";
    public const string ReasonReplaced = "scanner.reason.replaced";
    public const string CommandMove = "scanner.command.move";
    public const string CommandFailed = "scanner.command.failed";
    public const string CommandEmpty = "scanner.command.empty";
    public const string CommandCount = "scanner.command.count";
    public const string CommandUsage = "scanner.command.usage";
    public const string CommandUnmatched = "scanner.command.unmatched";
    public const string CommandMoved = "scanner.command.moved";
    public const string CommandNoRemoved = "scanner.command.no.removed";
    public const string CommandRemoved = "scanner.command.removed";
    public const string CommandNoMatch = "scanner.command.no.match";
    public const string CommandRestored = "scanner.command.restored";
    public const string CommandRestoreFailed = "scanner.command.restore.failed";
    public const string CommandIgnoreUsage = "scanner.command.ignore.usage";
    public const string CommandIgnoredList = "scanner.command.ignored.list";
    public const string CommandNotInstalled = "scanner.command.not.installed";
    public const string CommandIgnoring = "scanner.command.ignoring";
    public const string CommandUnignoreUsage = "scanner.command.unignore.usage";
    public const string CommandNotIgnored = "scanner.command.not.ignored";
    public const string CommandUnignored = "scanner.command.unignored";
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
        PathUnavailable,
        MetadataUnavailable,
        CommandScanDescription,
        CommandRemoveDescription,
        CommandRestoreDescription,
        CommandIgnoreDescription,
        CommandUnignoreDescription,
        MenuPlural,
        ReasonObsolete,
        ReasonReplaced,
        CommandMove,
        CommandFailed,
        CommandEmpty,
        CommandCount,
        CommandUsage,
        CommandUnmatched,
        CommandMoved,
        CommandNoRemoved,
        CommandRemoved,
        CommandNoMatch,
        CommandRestored,
        CommandRestoreFailed,
        CommandIgnoreUsage,
        CommandIgnoredList,
        CommandNotInstalled,
        CommandIgnoring,
        CommandUnignoreUsage,
        CommandNotIgnored,
        CommandUnignored,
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
