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

        helper.ConsoleCommands.Add("obsolete_scan", "Scan the Mods folder and list mods that can be removed.", (_, _) =>
        {
            if (!RequireEnabled())
                return;
            Rescan();
            LogFindings(LogLevel.Info);
        });
        helper.ConsoleCommands.Add("obsolete_remove", "Move flagged mods out of the Mods folder.\n\nUsage: obsolete_remove <folder|unique ID|all>", (_, args) =>
        {
            if (RequireEnabled())
                RemoveCommand(args);
        });
        helper.ConsoleCommands.Add("obsolete_restore", "Move removed mods back into the Mods folder.\n\nUsage: obsolete_restore [folder|unique ID|name|all]  (no argument lists removed mods)", (_, args) =>
        {
            if (RequireEnabled())
                RestoreCommand(args);
        });
        helper.ConsoleCommands.Add("obsolete_ignore", "Stop flagging a mod.\n\nUsage: obsolete_ignore <folder|unique ID>  (no argument lists ignored mods)", (_, args) =>
        {
            if (RequireEnabled())
                IgnoreCommand(args);
        });
        helper.ConsoleCommands.Add("obsolete_unignore", "Flag an ignored mod again.\n\nUsage: obsolete_unignore <folder|unique ID>", (_, args) =>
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
        mod.Monitor.Log($"Could not read SMAPI's Mods folder path; scanning {fallback}.", LogLevel.Warn);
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
            mod.Monitor.Log($"Could not read SMAPI's metadata at {metadataPath}, so the obsolete checks are off: {ex.Message}", LogLevel.Warn);
            database = new ModDatabase(Array.Empty<ModRecord>());
        }

        List<InstalledMod> mods = ModsFolderScanner.Scan(modsPath);
        findings = ObsoleteDetector.Detect(mods, database, Config.IgnoredMods ?? Array.Empty<string>());
        scanned = true;
        mod.Monitor.Log($"Scanned {mods.Count} mod folders against {database.Records.Count} SMAPI metadata records: {findings.Count} can be removed.");
    }

    /// <summary>Move a flagged mod out of the load path. Returns an error message, or null on success.</summary>
    internal string? Remove(Finding finding)
    {
        try
        {
            string target = remover.Remove(finding.Mod, finding);
            mod.Monitor.Log($"Moved {finding.Mod.Label} from Mods/{finding.Mod.RelativePath} to {target}.", LogLevel.Info);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            mod.Monitor.Log($"Could not move {finding.Mod.RelativePath}: {ex.Message} Close the game and delete the folder by hand.", LogLevel.Error);
            return ex.Message;
        }
    }

    private void LogFindings(LogLevel level)
    {
        if (findings.Count == 0)
        {
            mod.Monitor.Log("No obsolete or replaced mods found.", LogLevel.Info);
            return;
        }

        mod.Monitor.Log($"{findings.Count} installed mods can be removed (press {Config.OpenMenuKey} or run obsolete_remove):", level);
        foreach (Finding f in findings)
            mod.Monitor.Log($"  [{f.KindLabel}] {f.Mod.Label} (Mods/{f.Mod.RelativePath}): {f.Reason}", level);
    }

    private void RemoveCommand(string[] args)
    {
        if (args.Length == 0)
        {
            mod.Monitor.Log("Usage: obsolete_remove <folder|unique ID|all>", LogLevel.Info);
            return;
        }

        Rescan();
        string target = string.Join(" ", args).Trim();
        List<Finding> chosen = FindingSelection.Select(findings, target);

        if (chosen.Count == 0)
        {
            mod.Monitor.Log($"No flagged mod matches '{target}'. Run obsolete_scan to list them.", LogLevel.Info);
            return;
        }

        int moved = chosen.Count(f => Remove(f) is null);
        Rescan();
        mod.Monitor.Log($"Moved {moved} of {chosen.Count} mods to Mods/{ModRemover.RemovedFolderName}. Restart the game to finish.", LogLevel.Info);
    }

    private void RestoreCommand(string[] args)
    {
        IReadOnlyList<RemovedMod> removed = remover.ListRemoved();
        if (args.Length == 0)
        {
            mod.Monitor.Log(removed.Count == 0
                ? "No removed mods."
                : "Removed mods (restore with obsolete_restore <name|unique ID|all>):\n  " + string.Join("\n  ", removed.Select(FormatRemoved)), LogLevel.Info);
            return;
        }

        string target = string.Join(" ", args).Trim();
        IReadOnlyList<RemovedMod> matches = remover.FindRemoved(target);
        if (matches.Count == 0)
        {
            mod.Monitor.Log($"No removed mod matches '{target}'. Run obsolete_restore to list them.", LogLevel.Info);
            return;
        }

        int restored = 0;
        foreach (RemovedMod entry in matches)
        {
            try
            {
                string path = remover.Restore(entry);
                restored++;
                mod.Monitor.Log($"Restored {entry.Label} to {path}. Restart the game to load it.", LogLevel.Info);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                mod.Monitor.Log($"Could not restore {entry.Label}: {ex.Message}", LogLevel.Error);
            }
        }

        if (restored > 0)
            Rescan();
    }

    private static string FormatRemoved(RemovedMod removed)
    {
        string id = string.IsNullOrEmpty(removed.UniqueId) ? removed.FolderName : removed.UniqueId;
        string kind = string.IsNullOrEmpty(removed.Kind) ? "" : $" [{removed.Kind}]";
        return $"{removed.Label} ({id}){kind}";
    }

    private void IgnoreCommand(string[] args)
    {
        string[] current = Config.IgnoredMods ?? Array.Empty<string>();
        if (args.Length == 0)
        {
            mod.Monitor.Log(current.Length == 0
                ? "Usage: obsolete_ignore <folder|unique ID> (nothing is ignored yet)"
                : "Ignored mods (flag again with obsolete_unignore <folder|unique ID>):\n  " + string.Join("\n  ", current), LogLevel.Info);
            return;
        }

        string raw = string.Join(" ", args).Trim();
        InstalledMod? match = FindInstalledMod(raw);
        if (match is null)
        {
            mod.Monitor.Log($"No installed mod matches '{raw}'. Run obsolete_scan or use its unique ID from manifest.json.", LogLevel.Info);
            return;
        }

        string target = string.IsNullOrEmpty(match.UniqueId) ? match.RelativePath : match.UniqueId;
        Config.IgnoredMods = IgnoredMods.With(current, target).ToArray();
        mod.Helper.WriteConfig(mod.Config);
        Rescan();
        mod.Monitor.Log($"Ignoring {target}. {findings.Count} mods can still be removed.", LogLevel.Info);
    }

    private void UnignoreCommand(string[] args)
    {
        if (args.Length == 0)
        {
            mod.Monitor.Log("Usage: obsolete_unignore <folder|unique ID>", LogLevel.Info);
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
            mod.Monitor.Log($"'{raw}' is not in the ignore list. Run obsolete_ignore with no arguments to list ignored mods.", LogLevel.Info);
            return;
        }

        Config.IgnoredMods = current.Where(e => !Matches(e)).ToArray();
        mod.Helper.WriteConfig(mod.Config);
        Rescan();
        mod.Monitor.Log($"Stopped ignoring {canonical ?? raw}.", LogLevel.Info);
    }

    private InstalledMod? FindInstalledMod(string target)
    {
        string normalized = IgnoredMods.Normalize(target);
        return ModsFolderScanner.Scan(modsPath).FirstOrDefault(m =>
            IgnoredMods.Normalize(m.RelativePath).Equals(normalized, StringComparison.OrdinalIgnoreCase)
            || (!string.IsNullOrEmpty(m.UniqueId) && m.UniqueId.Equals(normalized, StringComparison.OrdinalIgnoreCase)));
    }
}
