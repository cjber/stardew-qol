using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewQol.Core;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Menus;

namespace StardewQol;

/// <summary>The farm briefing page.</summary>
internal sealed class BriefingMenu : IClickableMenu
{
    private const int MenuWidth = 1100;
    private const int MenuHeight = 700;
    private const int Gutter = 48;
    private const int MaxReminders = 3;

    private readonly ModEntry mod;
    private readonly BriefingFacts facts;

    public BriefingMenu(ModEntry mod, BriefingFacts facts)
        : base(
            Game1.uiViewport.Width / 2 - MenuWidth / 2,
            Game1.uiViewport.Height / 2 - MenuHeight / 2,
            MenuWidth,
            MenuHeight,
            showUpperRightCloseButton: true)
    {
        this.mod = mod;
        this.facts = facts;
        upperRightCloseButton.bounds.Y = yPositionOnScreen + 72;
        Game1.playSound("bigSelect");
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (upperRightCloseButton is not null && upperRightCloseButton.containsPoint(x, y))
        {
            if (playSound)
                Game1.playSound("bigDeSelect");
            exitThisMenu();
        }
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        xPositionOnScreen = Game1.uiViewport.Width / 2 - MenuWidth / 2;
        yPositionOnScreen = Game1.uiViewport.Height / 2 - MenuHeight / 2;
        upperRightCloseButton.bounds.X = xPositionOnScreen + width - 36;
        upperRightCloseButton.bounds.Y = yPositionOnScreen + 72;
    }

    /// <summary>A line with an optional item icon and a tone: 0 plain, 1 good, 2 warning.</summary>
    private readonly record struct Line(string Text, string? ItemId = null, int Tone = 0);

    public override void draw(SpriteBatch b)
    {
        b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.6f);
        Game1.drawDialogueBox(xPositionOnScreen, yPositionOnScreen, width, height, false, true);
        SpriteText.drawStringWithScrollCenteredAt(b, mod.T(BriefingText.Title), xPositionOnScreen + width / 2, yPositionOnScreen + 16);

        GameDate today = ModEntry.Today;
        string date = mod.T(BriefingText.Date, new
        {
            day = mod.T(BriefingText.DayName(BriefingRules.DayOfWeek(today))),
            season = mod.Reminders.FormatSeason(today.SeasonIndex),
            dayOfMonth = today.Day,
            year = today.Year,
        });
        Vector2 dateSize = Game1.smallFont.MeasureString(date);
        Utility.drawTextWithShadow(b, date, Game1.smallFont, new Vector2(xPositionOnScreen + (width - dateSize.X) / 2, yPositionOnScreen + 118), Game1.textColor);

        int left = xPositionOnScreen + Gutter + 16;
        int columnWidth = (width - Gutter * 2 - 32 - 40) / 2;
        int right = left + columnWidth + 40;
        int top = yPositionOnScreen + 168;

        int y = DrawSection(b, mod.T(BriefingText.SectionWeather), WeatherLines(), left, top, columnWidth);
        DrawSection(b, mod.T(BriefingText.SectionTown), TownLines(), left, y + 20, columnWidth);
        y = DrawSection(b, mod.T(BriefingText.SectionFarm), FarmLines(), right, top, columnWidth);
        DrawSection(b, mod.T(BriefingText.SectionReminders), ReminderLines(), right, y + 20, columnWidth);

        base.draw(b);
        drawMouse(b);
    }

    private string Weather(string id) => mod.T(BriefingRules.WeatherKey(id));

    private IEnumerable<Line> WeatherLines()
    {
        yield return new Line(mod.T(BriefingText.WeatherToday, new { weather = Weather(facts.WeatherToday) }));
        yield return new Line(mod.T(BriefingText.WeatherTomorrow, new { weather = Weather(facts.WeatherTomorrow) }));
    }

    private IEnumerable<Line> TownLines()
    {
        if (facts.Birthdays.Count == 0 && facts.Festivals.Count == 0)
        {
            yield return new Line(mod.T(BriefingText.TownNothing));
            yield break;
        }
        foreach (FestivalEntry f in facts.Festivals)
            yield return new Line(mod.T(BriefingText.Countdown("festival", f.DaysAway), new { name = f.Name, days = f.DaysAway }), "(O)376", f.DaysAway == 0 ? 2 : 0);
        foreach (BirthdayEntry birthday in facts.Birthdays)
            yield return new Line(mod.T(BriefingText.Countdown("birthday", birthday.DaysAway), new { name = birthday.Name, days = birthday.DaysAway }), "(O)221", birthday.DaysAway == 0 ? 2 : 0);
    }

    private IEnumerable<Line> FarmLines()
    {
        if (facts.CropsRipe + facts.CropsWithering + facts.CropsToWater + facts.MachinesReady == 0)
        {
            yield return new Line(mod.T(BriefingText.FarmNothing));
            yield break;
        }
        if (facts.CropsRipe > 0)
            yield return new Line(mod.T(BriefingText.FarmRipe, new { count = facts.CropsRipe }), "(O)24", 1);
        if (facts.CropsWithering > 0)
            yield return new Line(mod.T(BriefingText.FarmWithering, new { count = facts.CropsWithering }), "(O)771", 2);
        if (facts.CropsToWater > 0)
            yield return new Line(mod.T(BriefingText.FarmWater, new { count = facts.CropsToWater }), "(T)WateringCan");
        if (facts.MachinesReady > 0)
            yield return new Line(mod.T(BriefingText.FarmMachines, new { count = facts.MachinesReady }), "(BC)12", 1);
    }

    private IEnumerable<Line> ReminderLines()
    {
        if (facts.Reminders.Count == 0)
        {
            yield return new Line(mod.T(BriefingText.RemindersNothing));
            yield break;
        }
        GameDate today = ModEntry.Today;
        foreach (var (reminder, next) in facts.Reminders.Take(MaxReminders))
        {
            string text = next == today
                ? mod.T(BriefingText.ReminderToday, new { text = reminder.Text })
                : mod.T(BriefingText.ReminderLater, new { date = mod.T("date.short", new { season = mod.Reminders.FormatSeason(next.SeasonIndex), day = next.Day }), text = reminder.Text });
            yield return new Line(text, null, next == today ? 2 : 0);
        }
    }

    /// <summary>Draws a heading, a rule and the lines under it; returns the y below the last line.</summary>
    private int DrawSection(SpriteBatch b, string heading, IEnumerable<Line> lines, int x, int y, int columnWidth)
    {
        Utility.drawTextWithShadow(b, heading, Game1.dialogueFont, new Vector2(x, y), Game1.textColor);
        y += 52;
        b.Draw(Game1.staminaRect, new Rectangle(x, y, columnWidth, 3), Game1.textColor * 0.35f);
        y += 14;
        foreach (Line line in lines)
        {
            int textX = x;
            if (line.ItemId is not null)
            {
                DrawItem(b, line.ItemId, x, y - 2);
                textX += 44;
            }
            string wrapped = Game1.parseText(line.Text, Game1.smallFont, columnWidth - (textX - x));
            if (y + (int)Game1.smallFont.MeasureString(wrapped).Y > yPositionOnScreen + height - Gutter)
                break;
            Color color = line.Tone switch { 1 => Color.DarkGreen, 2 => new Color(150, 40, 20), _ => Game1.textColor };
            b.DrawString(Game1.smallFont, wrapped, new Vector2(textX, y + 2), color);
            y += System.Math.Max(40, (int)Game1.smallFont.MeasureString(wrapped).Y + 10);
        }
        return y;
    }

    private static void DrawItem(SpriteBatch b, string qualifiedId, int x, int y)
    {
        ParsedItemData data = ItemRegistry.GetDataOrErrorItem(qualifiedId);
        Rectangle source = data.GetSourceRect();
        // Keep the sprite's proportions: tall items such as the keg fit the box by height, not squashed into a square.
        float scale = 36f / System.Math.Max(source.Width, source.Height);
        var target = new Rectangle(x + (int)((36 - source.Width * scale) / 2), y, (int)(source.Width * scale), (int)(source.Height * scale));
        b.Draw(data.GetTexture(), target, source, Color.White);
    }
}
