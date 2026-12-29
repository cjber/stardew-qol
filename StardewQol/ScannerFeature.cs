using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewQol.Core;
using StardewValley;
using StardewValley.Menus;

namespace StardewQol;

/// <summary>Finds installed mods SMAPI marks obsolete or that a newer installed mod replaced, and moves them aside so the removal can be undone.</summary>
internal sealed class ScannerFeature
{
    private readonly ModEntry mod;
    private readonly string modsPath;
    private readonly ModRemover remover;
    private List<Finding> findings = new();
    private bool scanned;
    private bool shownOnTitle;

    public ScannerFeature(ModEntry mod)
    {
        this.mod = mod;
        modsPath = FindModsPath(mod.Helper);
        remover = new ModRemover(modsPath);
    }

    private ObsoleteScannerConfig Config => mod.Config.ObsoleteScanner;

    internal IReadOnlyList<Finding> Findings => findings;

    internal void RegisterEvents()
    {
        var helper = mod.Helper;
        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.Input.ButtonsChanged += OnButtonsChanged;

        helper.ConsoleCommands.Add("obsolete_scan", mod.T(ScannerText.CommandScanDescription), (_, _) =>
        {
            if (!RequireEnabled())
                return;
            Rescan();
            LogFindings(LogLevel.Info);
        });
        helper.ConsoleCommands.Add("obsolete_remove", mod.T(ScannerText.CommandRemoveDescription), (_, args) =>
        {
            if (RequireEnabled())
                RemoveCommand(args);
        });
        helper.ConsoleCommands.Add("obsolete_restore", mod.T(ScannerText.CommandRestoreDescription), (_, args) =>
        {
            if (RequireEnabled())
                RestoreCommand(args);
        });
        helper.ConsoleCommands.Add("obsolete_ignore", mod.T(ScannerText.CommandIgnoreDescription), (_, args) =>
        {
            if (RequireEnabled())
                IgnoreCommand(args);
        });
        helper.ConsoleCommands.Add("obsolete_unignore", mod.T(ScannerText.CommandUnignoreDescription), (_, args) =>
        {
            if (RequireEnabled())
                UnignoreCommand(args);
        });
    }

    /// <summary>Scans the first time the switch is on, so a game with the scanner off never reads the Mods folder.</summary>
    internal void OnEnabledChanged()
    {
        if (Config.Enabled && !scanned)
            Rescan();
    }

    internal string Translate(string key, object? tokens = null) => mod.T(key, tokens);

    private bool RequireEnabled()
    {
        if (Config.Enabled)
            return true;
        mod.Monitor.Log(mod.T("feature.disabled", new { feature = mod.T("feature.scanner") }), LogLevel.Warn);
        return false;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        if (Config.Enabled && Config.LogFindingsOnLaunch)
            LogFindings(LogLevel.Warn);
    }

    private void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        if (Config.Enabled && Config.OpenMenuKey.JustPressed())
            OpenMenu();
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (shownOnTitle || !Config.Enabled || !Config.OpenOnTitleWhenFound || Game1.activeClickableMenu is not TitleMenu || TitleMenu.subMenu is not null)
            return;

        shownOnTitle = true;
        if (findings.Count > 0)
            OpenMenu();
    }

    private void OpenMenu()
    {
        if (Game1.activeClickableMenu is TitleMenu)
        {
            if (TitleMenu.subMenu is null)
                TitleMenu.subMenu = new ScannerMenu(this, onTitle: true);
            return;
        }

        if (Context.IsWorldReady && Context.IsPlayerFree)
            Game1.activeClickableMenu = new ScannerMenu(this, onTitle: false);
    }

    /// <summary>
    /// SMAPI keeps the active Mods folder (which --mods-path can change) in an internal property, so read it by
    /// reflection because the public API only exposes this mod's own folder. If a SMAPI version renames it, fall
    /// back to the folder holding this mod, which is the Mods folder unless the player nested this mod in a subfolder.
    /// </summary>
    private string FindModsPath(IModHelper helper)
    {
        PropertyInfo? prop = typeof(Constants).GetProperty("ModsPath", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (prop?.GetValue(null) is string path && Directory.Exists(path))
            return path;

        string fallback = Path.GetDirectoryName(helper.DirectoryPath)!;
        mod.Monitor.Log(mod.T(ScannerText.PathUnavailable, new { path = fallback }), LogLevel.Warn);
        return fallback;
    }

    internal void Rescan()
    {
        ModDatabase database;
        string metadataPath = Path.Combine(Constants.GamePath, "smapi-internal", "metadata.json");
        try
        {
            database = ModDatabase.Parse(File.ReadAllText(metadataPath));
        }
        catch (Exception ex)
        {
            mod.Monitor.Log(mod.T(ScannerText.MetadataUnavailable, new { path = metadataPath, error = ex.Message }), LogLevel.Warn);
            database = new ModDatabase(Array.Empty<ModRecord>());
        }

        List<InstalledMod> mods = ModsFolderScanner.Scan(modsPath);
        findings = ObsoleteDetector.Detect(mods, database, Translate, Config.IgnoredMods ?? Array.Empty<string>());
        scanned = true;
        mod.Monitor.Log($"Scanned {mods.Count} mod folders against {database.Records.Count} SMAPI metadata records: {findings.Count} can be removed.");
    }

    /// <summary>Move a flagged mod out of the load path. Returns an error message, or null on success.</summary>
    internal string? Remove(Finding finding)
    {
        try
        {
            string target = remover.Remove(finding.Mod, finding);
            mod.Monitor.Log(mod.T(ScannerText.CommandMove, new { name = finding.Mod.Label, path = finding.Mod.RelativePath, target }), LogLevel.Info);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            mod.Monitor.Log(mod.T(ScannerText.CommandFailed, new { path = finding.Mod.RelativePath, error = ex.Message }), LogLevel.Error);
            return ex.Message;
        }
    }

    private void LogFindings(LogLevel level)
    {
        if (findings.Count == 0)
        {
            mod.Monitor.Log(mod.T(ScannerText.CommandEmpty), LogLevel.Info);
            return;
        }

        mod.Monitor.Log(mod.T(ScannerText.CommandCount, new { count = findings.Count, key = Config.OpenMenuKey }), level);
        foreach (Finding f in findings)
            mod.Monitor.Log($"  [{KindLabel(f.Kind)}] {f.Mod.Label} (Mods/{f.Mod.RelativePath}): {f.Reason}", level);
    }

    private void RemoveCommand(string[] args)
    {
        if (args.Length == 0)
        {
            mod.Monitor.Log(mod.T(ScannerText.CommandUsage), LogLevel.Info);
            return;
        }

        Rescan();
        string target = string.Join(" ", args).Trim();
        List<Finding> chosen = FindingSelection.Select(findings, target);

        if (chosen.Count == 0)
        {
            mod.Monitor.Log(mod.T(ScannerText.CommandUnmatched, new { target }), LogLevel.Info);
            return;
        }

        int moved = chosen.Count(f => Remove(f) is null);
        Rescan();
        mod.Monitor.Log(mod.T(ScannerText.CommandMoved, new { moved, count = chosen.Count, removedFolder = ModRemover.RemovedFolderName }), LogLevel.Info);
    }

    private void RestoreCommand(string[] args)
    {
        IReadOnlyList<RemovedMod> removed = remover.ListRemoved();
        if (args.Length == 0)
        {
            mod.Monitor.Log(removed.Count == 0
                ? mod.T(ScannerText.CommandNoRemoved)
                : mod.T(ScannerText.CommandRemoved) + "\n  " + string.Join("\n  ", removed.Select(FormatRemoved)), LogLevel.Info);
            return;
        }

        string target = string.Join(" ", args).Trim();
        IReadOnlyList<RemovedMod> matches = remover.FindRemoved(target);
        if (matches.Count == 0)
        {
            mod.Monitor.Log(mod.T(ScannerText.CommandNoMatch, new { target }), LogLevel.Info);
            return;
        }

        int restored = 0;
        foreach (RemovedMod entry in matches)
        {
            try
            {
                string path = remover.Restore(entry);
                restored++;
                mod.Monitor.Log(mod.T(ScannerText.CommandRestored, new { name = entry.Label, path }), LogLevel.Info);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                mod.Monitor.Log(mod.T(ScannerText.CommandRestoreFailed, new { name = entry.Label, error = ex.Message }), LogLevel.Error);
            }
        }

        if (restored > 0)
            Rescan();
    }

    internal string KindLabel(FindingKind kind) =>
        mod.T(kind == FindingKind.Obsolete ? ScannerText.KindObsolete : ScannerText.KindReplaced);

    private string FormatRemoved(RemovedMod removed)
    {
        string id = string.IsNullOrEmpty(removed.UniqueId) ? removed.FolderName : removed.UniqueId;
        string kind = Enum.TryParse(removed.Kind, out FindingKind parsed) ? $" [{KindLabel(parsed)}]" : "";
        return $"{removed.Label} ({id}){kind}";
    }

    private void IgnoreCommand(string[] args)
    {
        string[] current = Config.IgnoredMods ?? Array.Empty<string>();
        if (args.Length == 0)
        {
            mod.Monitor.Log(current.Length == 0
                ? mod.T(ScannerText.CommandIgnoreUsage)
                : mod.T(ScannerText.CommandIgnoredList) + "\n  " + string.Join("\n  ", current), LogLevel.Info);
            return;
        }

        string raw = string.Join(" ", args).Trim();
        InstalledMod? match = FindInstalledMod(raw);
        if (match is null)
        {
            mod.Monitor.Log(mod.T(ScannerText.CommandNotInstalled, new { target = raw }), LogLevel.Info);
            return;
        }

        string target = string.IsNullOrEmpty(match.UniqueId) ? match.RelativePath : match.UniqueId;
        Config.IgnoredMods = IgnoredMods.With(current, target).ToArray();
        mod.Helper.WriteConfig(mod.Config);
        Rescan();
        mod.Monitor.Log(mod.T(ScannerText.CommandIgnoring, new { target, count = findings.Count }), LogLevel.Info);
    }

    private void UnignoreCommand(string[] args)
    {
        if (args.Length == 0)
        {
            mod.Monitor.Log(mod.T(ScannerText.CommandUnignoreUsage), LogLevel.Info);
            return;
        }

        string raw = IgnoredMods.Normalize(string.Join(" ", args));
        InstalledMod? match = FindInstalledMod(raw);
        string? canonical = match is null ? null : (string.IsNullOrEmpty(match.UniqueId) ? match.RelativePath : match.UniqueId);
        string[] current = Config.IgnoredMods ?? Array.Empty<string>();
        bool Matches(string entry)
        {
            string value = IgnoredMods.Normalize(entry);
            return value.Equals(raw, StringComparison.OrdinalIgnoreCase)
                || (canonical is not null && value.Equals(canonical, StringComparison.OrdinalIgnoreCase));
        }

        if (!current.Any(Matches))
        {
            mod.Monitor.Log(mod.T(ScannerText.CommandNotIgnored, new { target = raw }), LogLevel.Info);
            return;
        }

        Config.IgnoredMods = current.Where(e => !Matches(e)).ToArray();
        mod.Helper.WriteConfig(mod.Config);
        Rescan();
        mod.Monitor.Log(mod.T(ScannerText.CommandUnignored, new { target = canonical ?? raw }), LogLevel.Info);
    }

    private InstalledMod? FindInstalledMod(string target)
    {
        string normalized = IgnoredMods.Normalize(target);
        return ModsFolderScanner.Scan(modsPath).FirstOrDefault(m =>
            IgnoredMods.Normalize(m.RelativePath).Equals(normalized, StringComparison.OrdinalIgnoreCase)
            || (!string.IsNullOrEmpty(m.UniqueId) && m.UniqueId.Equals(normalized, StringComparison.OrdinalIgnoreCase)));
    }
}
