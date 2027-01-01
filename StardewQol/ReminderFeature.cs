using System.Collections.Generic;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewQol.Core;
using StardewValley;

namespace StardewQol;

/// <summary>The dated reminders menu, pop-ups and console commands.</summary>
internal sealed class ReminderFeature
{
    private readonly ModEntry mod;
    /// <summary>Reminders waiting to pop up, per split-screen player.</summary>
    private readonly PerScreen<PendingQueue> pending = new(() => new PendingQueue());

    public ReminderFeature(ModEntry mod)
    {
        this.mod = mod;
    }

    private ModConfig Config => mod.Config;

    internal void RegisterEvents()
    {
        var helper = mod.Helper;
        helper.Events.GameLoop.DayStarted += (_, _) => DeliverDueToday();
        helper.Events.GameLoop.SaveLoaded += (_, _) => DeliverDueToday();
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => pending.ResetAllScreens();
        helper.Events.Input.ButtonsChanged += OnButtonsChanged;

        helper.ConsoleCommands.Add(
            "reminder_add",
            $"{mod.T("command.add.description")}\n\nUsage:\n{mod.T("command.add.usage")}",
            OnAddCommand);
        helper.ConsoleCommands.Add("reminder_list", mod.T("command.list.description"), OnListCommand);
        helper.ConsoleCommands.Add(
            "reminder_remove",
            $"{mod.T("command.remove.description")}\n\nUsage: {mod.T("command.remove.usage")}",
            OnRemoveCommand);
        helper.ConsoleCommands.Add("reminder_menu", mod.T("command.menu.description"), (_, _) => OpenMenu());
    }

    internal void OnEnabledChanged()
    {
        if (!Config.Reminders.Enabled)
            pending.ResetAllScreens();
    }

    internal string FormatDate(GameDate date) =>
        mod.T("date.format", new { season = FormatSeason(date.SeasonIndex), day = date.Day, year = date.Year });

    internal string FormatSeason(int seasonIndex) => mod.T(GameDate.SeasonKey(seasonIndex));

    internal string FormatRepeatLabel(int days) => mod.T(RepeatOptions.LabelKey(days), new { days });

    internal string FormatRepeatPhrase(int days) => mod.T(RepeatOptions.PhraseKey(days), new { days });

    internal string DescribeSchedule(Reminder reminder) => reminder.Repeats
        ? mod.T("reminder.schedule.repeating", new { date = FormatDate(reminder.Start), repeat = FormatRepeatPhrase(reminder.RepeatEveryDays) })
        : mod.T("reminder.schedule.once", new { date = FormatDate(reminder.Start) });

    internal ReminderBook LoadBook()
    {
        var data = Game1.player.modData;
        if (data.TryGetValue(StorageKeys.Reminders, out string? json))
            return ReminderBook.Deserialize(json);
        if (data.TryGetValue(StorageKeys.LegacyReminders, out string? legacy))
            return ReminderBook.Deserialize(legacy);
        return new ReminderBook();
    }

    internal void SaveBook(ReminderBook book) => Game1.player.modData[StorageKeys.Reminders] = book.Serialize();

    /// <summary>Queues reminders due today that have not shown yet, including ones due when loading or joining a save mid-day.</summary>
    private void DeliverDueToday()
    {
        if (!Config.Reminders.Enabled || !Context.IsWorldReady)
            return;
        ReminderBook book = LoadBook();
        int pruned = book.PruneExpired(ModEntry.Today);
        List<Reminder> due = book.TakeDue(ModEntry.Today);
        SaveBook(book);
        if (pruned > 0)
            mod.Monitor.Log(mod.T("log.pruned_expired", new { count = pruned }), LogLevel.Debug);
        foreach (Reminder r in due)
        {
            mod.Monitor.Log(mod.T("log.reminder_due", new { id = r.Id, text = r.Text }), LogLevel.Debug);
            pending.Value.Enqueue(r, ModEntry.Today);
        }
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Config.Reminders.Enabled)
            return;
        if (pending.Value.Count == 0 || !Context.IsPlayerFree || Game1.activeClickableMenu is not null)
            return;
        if (!pending.Value.TryDequeue(ModEntry.Today, out Reminder? r) || r is null)
            return;
        if (Config.Reminders.PlaySound)
            Game1.playSound("newRecipe");
        Game1.drawObjectDialogue(mod.T("dialogue.reminder", new { text = r.Text }));
        if (Config.Reminders.AlsoShowHudMessage)
            Game1.addHUDMessage(new HUDMessage(r.Text, HUDMessage.newQuest_type));
    }

    private void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        if (!Config.Reminders.Enabled || !Context.IsPlayerFree || !Config.Reminders.OpenMenuKey.JustPressed())
            return;
        OpenMenu();
    }

    internal void OpenMenu()
    {
        if (RequireReady())
            Game1.activeClickableMenu = new ReminderMenu(mod);
    }

    private bool RequireReady()
    {
        if (!Config.Reminders.Enabled)
        {
            mod.Monitor.Log(mod.T("feature.disabled", new { feature = mod.T("feature.reminders") }), LogLevel.Warn);
            return false;
        }
        if (Context.IsWorldReady)
            return true;
        mod.Monitor.Log(mod.T("log.load_save_first"), LogLevel.Warn);
        return false;
    }

    private void OnAddCommand(string name, string[] args)
    {
        if (!RequireReady())
            return;
        AddCommandError? error = AddCommand.TryParse(args, ModEntry.Today, out AddCommand.Parsed? parsed);
        if (error is not null)
        {
            mod.Monitor.Log(mod.T("log.add_error", new { error = TranslateCommandError(error), usage = mod.T("command.add.usage") }), LogLevel.Error);
            return;
        }
        bool added = Add(parsed!.Text, parsed.Start, parsed.RepeatEveryDays, out string message);
        mod.Monitor.Log(message, added ? LogLevel.Info : LogLevel.Error);
    }

    /// <summary>Adds a reminder for the current player and returns whether it was added, with a message for the player.</summary>
    internal bool Add(string text, GameDate start, int repeatEveryDays, out string message)
    {
        ReminderBook book = LoadBook();
        ReminderError? error = book.TryAdd(text, start, repeatEveryDays, ModEntry.Today, out Reminder? added, pending.Value.Ids);
        if (error is not null)
        {
            message = TranslateReminderError(error);
            return false;
        }
        // A reminder set for today has missed this morning's check, so show it now.
        List<Reminder> dueToday = added!.IsDueOn(ModEntry.Today) ? book.TakeDue(ModEntry.Today) : new List<Reminder>();
        SaveBook(book);
        foreach (Reminder r in dueToday)
            pending.Value.Enqueue(r, ModEntry.Today);
        message = mod.T("log.reminder_added", new { id = added.Id, schedule = DescribeSchedule(added), text = added.Text });
        return true;
    }

    /// <summary>Deletes a reminder for the current player, including one still waiting to pop up today.</summary>
    internal bool RemoveReminder(int id)
    {
        ReminderBook book = LoadBook();
        if (!book.Remove(id))
            return false;
        SaveBook(book);
        pending.Value.Remove(id);
        return true;
    }

    private void OnListCommand(string name, string[] args)
    {
        if (!RequireReady())
            return;
        var upcoming = LoadBook().Upcoming(ModEntry.Today);
        if (upcoming.Count == 0)
        {
            mod.Monitor.Log(mod.T("log.no_reminders", new { key = Config.Reminders.OpenMenuKey }), LogLevel.Info);
            return;
        }
        var lines = new List<string> { mod.T("log.list_header", new { today = FormatDate(ModEntry.Today) }) };
        foreach (var (r, next) in upcoming)
            lines.Add(mod.T("log.list_row", new { id = r.Id, next = FormatDate(next), schedule = DescribeSchedule(r), text = r.Text }));
        mod.Monitor.Log(string.Join("\n", lines), LogLevel.Info);
    }

    private void OnRemoveCommand(string name, string[] args)
    {
        if (!RequireReady())
            return;
        if (!RemoveCommand.TryParse(args, out int id))
        {
            mod.Monitor.Log(mod.T("log.remove_error", new { error = mod.T("error.command.remove_usage"), usage = mod.T("command.remove.usage") }), LogLevel.Error);
            return;
        }
        if (!RemoveReminder(id))
        {
            mod.Monitor.Log(mod.T("log.no_such_reminder", new { id }), LogLevel.Error);
            return;
        }
        mod.Monitor.Log(mod.T("log.reminder_removed", new { id }), LogLevel.Info);
    }

    private string TranslateReminderError(ReminderError error) => error.Code switch
    {
        ReminderErrorCode.EmptyText => mod.T("error.reminder.empty_text"),
        ReminderErrorCode.TextTooLong => mod.T("error.reminder.text_too_long", new { max = error.Number }),
        ReminderErrorCode.InvalidDate => mod.T("error.reminder.invalid_date"),
        ReminderErrorCode.DatePassed => mod.T("error.reminder.date_passed", new { date = FormatDate(error.Date!.Value), today = FormatDate(error.Today!.Value) }),
        ReminderErrorCode.RepeatOutOfRange => mod.T("error.reminder.repeat_out_of_range", new { max = error.Number }),
        _ => error.Code.ToString(),
    };

    private string TranslateCommandError(AddCommandError error) => error.Code switch
    {
        AddCommandErrorCode.NeedSeasonAndDay => mod.T("error.command.need_season_and_day"),
        AddCommandErrorCode.BadSeason => mod.T("error.command.bad_season", new { value = error.Argument }),
        AddCommandErrorCode.BadDay => mod.T("error.command.bad_day", new { value = error.Argument, max = GameDate.DaysPerSeason }),
        AddCommandErrorCode.BadYear => mod.T("error.command.bad_year"),
        AddCommandErrorCode.BadInDays => mod.T("error.command.bad_in_days", new { value = error.Argument }),
        AddCommandErrorCode.BadEvery => mod.T("error.command.bad_every"),
        AddCommandErrorCode.MissingText => mod.T("error.command.missing_text"),
        _ => error.Code.ToString(),
    };
}
