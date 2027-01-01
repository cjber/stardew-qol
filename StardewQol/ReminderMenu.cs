using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewQol.Core;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;

namespace StardewQol;

/// <summary>In-game menu to add, view and delete reminders.</summary>
internal sealed class ReminderMenu : IClickableMenu
{
    private const int MenuWidth = 1100;
    private const int MenuHeight = 660;
    private const int RowsPerPage = 4;
    private const int RowHeight = 56;

    private static readonly Rectangle LeftArrowSource = new(352, 495, 12, 11);
    private static readonly Rectangle RightArrowSource = new(365, 495, 12, 11);
    private static readonly Rectangle UpArrowSource = new(421, 459, 11, 12);
    private static readonly Rectangle DownArrowSource = new(421, 472, 11, 12);
    private static readonly Rectangle DeleteSource = new(337, 494, 12, 12);

    private readonly ModEntry mod;
    private readonly TextBox textBox;

    private int season;
    private int day;
    private int year;
    private int repeatIndex;
    private int scroll;
    private string status = "";
    private bool statusIsError;

    private readonly List<(ClickableTextureComponent Button, Action Step)> steppers = new();
    private readonly ClickableTextureComponent addButton;
    private readonly ClickableTextureComponent scrollUp;
    private readonly ClickableTextureComponent scrollDown;
    private readonly List<ClickableTextureComponent> deleteButtons = new();
    private List<(Reminder Reminder, GameDate Next)> upcoming = new();

    private const int StepperSpan = 200;
    private const int LabelInset = 60;
    private readonly int repeatX;
    private readonly int repeatSpan;
    private int SeasonX => xPositionOnScreen + 200;
    private int DayX => xPositionOnScreen + 480;
    private int YearX => xPositionOnScreen + 760;
    private int DateRowY => yPositionOnScreen + 195;
    private int RepeatRowY => yPositionOnScreen + 265;
    private int ListTop => yPositionOnScreen + 380;

    public ReminderMenu(ModEntry mod)
        : base(
            Game1.uiViewport.Width / 2 - MenuWidth / 2,
            Game1.uiViewport.Height / 2 - MenuHeight / 2,
            MenuWidth,
            MenuHeight,
            showUpperRightCloseButton: true)
    {
        this.mod = mod;
        GameDate today = ModEntry.Today;
        season = today.SeasonIndex;
        day = today.Day;
        year = today.Year;

        textBox = new TextBox(Game1.content.Load<Texture2D>("LooseSprites\\textBox"), null, Game1.smallFont, Game1.textColor)
        {
            X = xPositionOnScreen + 200,
            Y = yPositionOnScreen + 120,
            Width = 800,
            limitWidth = false,
            textLimit = ReminderBook.MaxTextLength,
            Text = "",
        };
        textBox.SelectMe();

        AddStepper(SeasonX, DateRowY, d => season = (season + d + 4) % 4);
        AddStepper(DayX, DateRowY, d => day = (day - 1 + d + GameDate.DaysPerSeason) % GameDate.DaysPerSeason + 1);
        AddStepper(YearX, DateRowY, d => year = Math.Max(today.Year, year + d));
        float repeatWidth = Game1.dialogueFont.MeasureString(mod.T("menu.repeat")).X;
        repeatX = MenuLayout.RepeatArrowX(xPositionOnScreen + LabelInset, repeatWidth, SeasonX);
        repeatSpan = MenuLayout.RepeatSpan(RepeatOptions.Steps.Max(days => Game1.dialogueFont.MeasureString(mod.Reminders.FormatRepeatLabel(days)).X));
        AddStepper(repeatX, RepeatRowY, d => repeatIndex = Math.Clamp(repeatIndex + d, 0, RepeatOptions.Steps.Count - 1), repeatSpan);

        // Sit the close button on the box corner rather than above the title scroll.
        upperRightCloseButton.bounds.Y = yPositionOnScreen + 72;

        addButton = new ClickableTextureComponent(
            new Rectangle(xPositionOnScreen + width - 160, RepeatRowY - 8, 64, 64),
            Game1.mouseCursors,
            Game1.getSourceRectForStandardTileSheet(Game1.mouseCursors, 46),
            1f);
        scrollUp = new ClickableTextureComponent(new Rectangle(xPositionOnScreen + width - 90, ListTop, 44, 48), Game1.mouseCursors, UpArrowSource, 4f);
        scrollDown = new ClickableTextureComponent(new Rectangle(xPositionOnScreen + width - 90, ListTop + RowHeight * RowsPerPage - 48, 44, 48), Game1.mouseCursors, DownArrowSource, 4f);

        Refresh();
    }

    /// <summary>Adds a left and right arrow pair starting at <paramref name="x"/>; the value is drawn between them by <see cref="DrawStepperValue"/>.</summary>
    private void AddStepper(int x, int y, Action<int> step, int span = StepperSpan)
    {
        steppers.Add((new ClickableTextureComponent(new Rectangle(x, y, MenuLayout.ArrowWidth, 44), Game1.mouseCursors, LeftArrowSource, 4f), () => step(-1)));
        steppers.Add((new ClickableTextureComponent(new Rectangle(x + span, y, MenuLayout.ArrowWidth, 44), Game1.mouseCursors, RightArrowSource, 4f), () => step(1)));
    }

    private static void DrawStepperValue(SpriteBatch b, string text, int x, int y, int span = StepperSpan)
    {
        Vector2 size = Game1.dialogueFont.MeasureString(text);
        float centerX = x + (span + MenuLayout.ArrowWidth) / 2f;
        Utility.drawTextWithShadow(b, text, Game1.dialogueFont, new Vector2(centerX - size.X / 2, y - 4), Game1.textColor);
    }

    private void Refresh()
    {
        upcoming = mod.Reminders.LoadBook().Upcoming(ModEntry.Today);
        scroll = Math.Clamp(scroll, 0, Math.Max(0, upcoming.Count - RowsPerPage));
        deleteButtons.Clear();
        for (int i = 0; i < RowsPerPage; i++)
        {
            deleteButtons.Add(new ClickableTextureComponent(
                new Rectangle(xPositionOnScreen + width - 150, ListTop + i * RowHeight + 4, 48, 48),
                Game1.mouseCursors, DeleteSource, 4f));
        }
    }

    private void SetStatus(string message, bool isError)
    {
        status = message;
        statusIsError = isError;
    }

    private void TryAdd()
    {
        GameDate date = new(year, season, day);
        bool added = mod.Reminders.Add(textBox.Text, date, RepeatOptions.Steps[repeatIndex], out string message);
        SetStatus(added ? mod.T(date == ModEntry.Today ? "menu.status.added_today" : "menu.status.added") : message, !added);
        if (added)
        {
            Game1.playSound("coin");
            textBox.Text = "";
            Refresh();
        }
        else
            Game1.playSound("cancel");
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        base.receiveLeftClick(x, y, playSound);
        // Update selects or deselects from the pointer, so calling it every tick would drop focus when the pointer moves away.
        // It opens the controller's on-screen keyboard only on a new selection.
        textBox.Selected = false;
        textBox.Update();
        if (textBox.Selected)
            return;

        foreach (var (button, step) in steppers)
        {
            if (button.containsPoint(x, y))
            {
                step();
                Game1.playSound("shwip");
                return;
            }
        }
        if (addButton.containsPoint(x, y))
        {
            TryAdd();
            return;
        }
        if (scrollUp.containsPoint(x, y))
            receiveScrollWheelAction(1);
        else if (scrollDown.containsPoint(x, y))
            receiveScrollWheelAction(-1);

        for (int i = 0; i < deleteButtons.Count && scroll + i < upcoming.Count; i++)
        {
            if (!deleteButtons[i].containsPoint(x, y))
                continue;
            int id = upcoming[scroll + i].Reminder.Id;
            mod.Reminders.RemoveReminder(id);
            Game1.playSound("trashcan");
            SetStatus(mod.T("menu.status.deleted", new { id }), false);
            Refresh();
            return;
        }
    }

    public override void receiveScrollWheelAction(int direction)
    {
        int max = Math.Max(0, upcoming.Count - RowsPerPage);
        int next = Math.Clamp(scroll + (direction > 0 ? -1 : 1), 0, max);
        if (next != scroll)
        {
            scroll = next;
            Game1.playSound("shiny4");
        }
    }

    public override void receiveGamePadButton(Buttons button)
    {
        base.receiveGamePadButton(button);
        // The game maps these buttons to the first menu key, E by default, which a selected text box would keep as typing.
        if (button is Buttons.B or Buttons.Y or Buttons.Start)
            textBox.Selected = false;
    }

    public override void receiveKeyPress(Keys key)
    {
        if (textBox.Selected)
        {
            if (key == Keys.Escape)
                textBox.Selected = false;
            else
            {
                if (key == Keys.Enter)
                    TryAdd();
                return;
            }
        }
        base.receiveKeyPress(key);
    }

    protected override void cleanupBeforeExit()
    {
        textBox.Selected = false;
        base.cleanupBeforeExit();
    }

    public override void draw(SpriteBatch b)
    {
        b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.6f);
        Game1.drawDialogueBox(xPositionOnScreen, yPositionOnScreen, width, height, false, true);
        SpriteText.drawStringWithScrollCenteredAt(b, mod.T("menu.title"), xPositionOnScreen + width / 2, yPositionOnScreen + 16);

        int labelX = xPositionOnScreen + LabelInset;
        DrawLabel(b, mod.T("menu.text"), labelX, textBox.Y + 8);
        textBox.Draw(b);

        DrawLabel(b, mod.T("menu.date"), labelX, DateRowY + 4);
        DrawStepperValue(b, mod.Reminders.FormatSeason(season), SeasonX, DateRowY);
        DrawStepperValue(b, mod.T("menu.day", new { day }), DayX, DateRowY);
        DrawStepperValue(b, mod.T("menu.year", new { year }), YearX, DateRowY);

        DrawLabel(b, mod.T("menu.repeat"), labelX, RepeatRowY + 4);
        DrawStepperValue(b, mod.Reminders.FormatRepeatLabel(RepeatOptions.Steps[repeatIndex]), repeatX, RepeatRowY, repeatSpan);

        foreach (var (button, _) in steppers)
            button.draw(b);
        addButton.draw(b);
        string add = mod.T("menu.add");
        int addX = MenuLayout.AddLabelX(addButton.bounds.X, Game1.dialogueFont.MeasureString(add).X);
        DrawLabel(b, add, addX, addButton.bounds.Y + 12);

        string header = mod.T("menu.upcoming", new { count = upcoming.Count });
        DrawLabel(b, header, labelX, ListTop - 40);
        if (status.Length > 0)
        {
            int statusX = labelX + (int)Game1.dialogueFont.MeasureString(header).X + 32;
            b.DrawString(Game1.smallFont, Fit(status, xPositionOnScreen + width - 60 - statusX), new Vector2(statusX, ListTop - 40), statusIsError ? Color.Red : Color.DarkGreen);
        }
        if (upcoming.Count == 0)
            b.DrawString(Game1.smallFont, mod.T("menu.empty"), new Vector2(labelX, ListTop + 12), Game1.textColor * 0.7f);
        for (int i = 0; i < RowsPerPage && scroll + i < upcoming.Count; i++)
        {
            var (reminder, next) = upcoming[scroll + i];
            int rowY = ListTop + i * RowHeight;
            if (i > 0)
                b.Draw(Game1.staminaRect, new Rectangle(labelX, rowY, width - 200, 2), Game1.textColor * 0.2f);
            string when = reminder.Repeats
                ? mod.T("menu.row.repeating", new { date = mod.Reminders.FormatDate(next), repeat = mod.Reminders.FormatRepeatPhrase(reminder.RepeatEveryDays) })
                : mod.Reminders.FormatDate(next);
            b.DrawString(Game1.smallFont, when, new Vector2(labelX, rowY + 4), Game1.textColor * 0.75f);
            b.DrawString(Game1.smallFont, Fit(reminder.Text, width - 280), new Vector2(labelX, rowY + 28), Game1.textColor);
            deleteButtons[i].draw(b);
        }
        if (upcoming.Count > RowsPerPage)
        {
            scrollUp.draw(b);
            scrollDown.draw(b);
        }

        base.draw(b);
        drawMouse(b);
    }

    private static void DrawLabel(SpriteBatch b, string text, int x, int y) =>
        Utility.drawTextWithShadow(b, text, Game1.dialogueFont, new Vector2(x, y - 8), Game1.textColor);

    private static string Fit(string text, int maxWidth)
    {
        if (Game1.smallFont.MeasureString(text).X <= maxWidth)
            return text;
        while (text.Length > 1 && Game1.smallFont.MeasureString(text + "...").X > maxWidth)
            text = text[..^1];
        return text + "...";
    }
}
