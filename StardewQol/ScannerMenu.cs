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

/// <summary>Lists flagged mods with a Remove button for each and one for all of them.</summary>
internal sealed class ScannerMenu : IClickableMenu
{
    private const int RowHeight = 144;
    private const int RowsTop = 136;
    private const int ArrowColumn = 56;
    private const int Pad = 40;

    private readonly ScannerFeature scanner;
    private readonly bool onTitle;
    private readonly Dictionary<Finding, bool> results = new();
    private List<Finding> findings;
    private int scroll;
    private string status = "";

    private readonly List<(Rectangle Bounds, Finding Finding)> removeButtons = new();
    private Rectangle removeAllButton;
    private Rectangle rescanButton;
    private ClickableTextureComponent upArrow = null!;
    private ClickableTextureComponent downArrow = null!;

    public ScannerMenu(ScannerFeature scanner, bool onTitle)
    {
        this.scanner = scanner;
        this.onTitle = onTitle;
        this.findings = scanner.Findings.ToList();
        this.Layout();
    }

    private int VisibleRows => Math.Max(1, (this.height - RowsTop - 100) / RowHeight);

    private void Layout()
    {
        // TitleMenu builds its 66 px Back sign, 16 px from the edge, only after resizing this menu, so its bounds cannot be read here.
        int? backLeft = this.onTitle ? Game1.uiViewport.Width - (66 + 16) * TitleMenu.pixelZoom : null;
        (int x, int w) = MenuLayout.ScannerPanel(Game1.uiViewport.Width, backLeft);
        int h = Math.Min(840, Game1.uiViewport.Height - 64);
        this.initialize(x, (Game1.uiViewport.Height - h) / 2, w, h, showUpperRightCloseButton: true);
        int arrowX = this.xPositionOnScreen + w - Pad - 44;
        this.upArrow = new ClickableTextureComponent(new Rectangle(arrowX, this.yPositionOnScreen + RowsTop + 8, 44, 48), Game1.mouseCursors, new Rectangle(421, 459, 11, 12), 4f);
        this.downArrow = new ClickableTextureComponent(new Rectangle(arrowX, this.yPositionOnScreen + RowsTop + this.VisibleRows * RowHeight - 64, 44, 48), Game1.mouseCursors, new Rectangle(421, 472, 11, 12), 4f);

        int by = this.yPositionOnScreen + h - 92;
        float labelWidth = Game1.smallFont.MeasureString(this.scanner.Translate(ScannerText.ButtonRescan)).X;
        this.rescanButton = new Rectangle(this.xPositionOnScreen + Pad, by, MenuLayout.RescanWidth(labelWidth), 64);
        this.removeAllButton = new Rectangle(this.rescanButton.Right + 20, by, 240, 64);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) => this.Layout();

    private IEnumerable<Finding> Pending => this.findings.Where(f => !this.results.ContainsKey(f));

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.upperRightCloseButton.containsPoint(x, y))
        {
            this.Close();
            return;
        }
        if (this.upArrow.containsPoint(x, y))
        {
            this.Scroll(-1);
            return;
        }
        if (this.downArrow.containsPoint(x, y))
        {
            this.Scroll(1);
            return;
        }
        if (this.rescanButton.Contains(x, y))
        {
            this.scanner.Rescan();
            this.findings = this.scanner.Findings.ToList();
            this.results.Clear();
            this.scroll = 0;
            this.status = this.scanner.Translate(ScannerText.StatusRescanned, new { count = this.findings.Count });
            Game1.playSound("drumkit6");
            return;
        }
        if (this.removeAllButton.Contains(x, y) && this.Pending.Any())
        {
            foreach (Finding f in this.Pending.ToList())
                this.RemoveOne(f);
            return;
        }

        foreach (var (bounds, finding) in this.removeButtons)
        {
            if (bounds.Contains(x, y) && !this.results.ContainsKey(finding))
            {
                this.RemoveOne(finding);
                return;
            }
        }
    }

    private void RemoveOne(Finding finding)
    {
        string? error = this.scanner.Remove(finding);
        this.results[finding] = error is null;
        int moved = this.results.Values.Count(m => m);
        this.status = error is null
            ? this.scanner.Translate(ScannerText.StatusMoved, new { count = moved })
            : this.scanner.Translate(ScannerText.StatusFailed, new { name = finding.Mod.Name });
        Game1.playSound(error is null ? "trashcan" : "cancel");
    }

    public override void receiveScrollWheelAction(int direction) => this.Scroll(direction > 0 ? -1 : 1);

    private void Scroll(int delta)
    {
        int max = Math.Max(0, this.findings.Count - this.VisibleRows);
        int next = Math.Clamp(this.scroll + delta, 0, max);
        if (next != this.scroll)
        {
            this.scroll = next;
            Game1.playSound("shiny4");
        }
    }

    public override void receiveKeyPress(Keys key)
    {
        if (key == Keys.Escape || Game1.options.doesInputListContain(Game1.options.menuButton, key))
            this.Close();
    }

    private void Close()
    {
        Game1.playSound("bigDeSelect");
        if (this.onTitle)
            TitleMenu.subMenu = null;
        else
            this.exitThisMenu(playSound: false);
    }

    public override void draw(SpriteBatch b)
    {
        if (!this.onTitle)
            b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.6f);

        int x = this.xPositionOnScreen, y = this.yPositionOnScreen, w = this.width;
        drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), x, y, w, this.height, Color.White);
        SpriteText.drawStringHorizontallyCenteredAt(b, this.scanner.Translate(ScannerText.MenuTitle), x + w / 2, y + 36);

        string summary = this.findings.Count == 0
            ? this.scanner.Translate(ScannerText.MenuSummaryEmpty)
            : this.scanner.Translate(
                ScannerText.MenuSummaryCount,
                new
                {
                    count = this.findings.Count,
                    plural = this.findings.Count == 1 ? "" : this.scanner.Translate(ScannerText.MenuPlural),
                    removedFolder = ModRemover.RemovedFolderName,
                });
        Utility.drawTextWithShadow(b, Fit(summary, w - Pad * 2), Game1.smallFont, new Vector2(x + Pad, y + 92), Game1.textColor);

        this.removeButtons.Clear();
        int rowY = y + RowsTop;
        int rowLeft = x + Pad;
        int rowW = w - Pad * 2 - ArrowColumn;
        string removeLabel = this.scanner.Translate(ScannerText.ButtonRemove);
        string movedLabel = this.scanner.Translate(ScannerText.ResultMoved);
        string failedLabel = this.scanner.Translate(ScannerText.ResultFailed);
        int buttonW = MenuLayout.ScannerRowButtonWidth(
            Game1.smallFont.MeasureString(removeLabel).X,
            Game1.smallFont.MeasureString(movedLabel).X,
            Game1.smallFont.MeasureString(failedLabel).X);
        int buttonX = MenuLayout.ScannerRowButtonX(rowLeft, rowW, buttonW);
        int textW = MenuLayout.ScannerRowTextWidth(rowW, buttonW);
        Finding? hovered = null;
        foreach (Finding f in this.findings.Skip(this.scroll).Take(this.VisibleRows))
        {
            if (new Rectangle(rowLeft, rowY, textW, RowHeight - 8).Contains(Game1.getMouseX(), Game1.getMouseY()))
                hovered = f;
            drawTextureBox(b, Game1.mouseCursors, new Rectangle(384, 373, 18, 18), rowLeft - 12, rowY, rowW + 12, RowHeight - 8, Color.White, 4f, drawShadow: false);

            string kindLabel = this.scanner.KindLabel(f.Kind);
            string tag = $"[{kindLabel}]";
            Utility.drawTextWithShadow(b, tag, Game1.smallFont, new Vector2(rowLeft + 16, rowY + 20), KindColor(f.Kind));
            float tagW = Game1.smallFont.MeasureString(tag + " ").X;
            string title = Fit($"{f.Mod.Label}  (Mods/{f.Mod.RelativePath})", textW - (int)tagW);
            Utility.drawTextWithShadow(b, title, Game1.smallFont, new Vector2(rowLeft + 16 + tagW, rowY + 20), Game1.textColor);
            // The reason wraps onto two lines so SMAPI's full sentence stays readable; Fit only trims a third line.
            string[] reason = Game1.parseText(f.Reason, Game1.smallFont, textW).Split('\n', StringSplitOptions.RemoveEmptyEntries);
            for (int line = 0; line < Math.Min(2, reason.Length); line++)
            {
                string text = line == 1 && reason.Length > 2 ? Fit(string.Join(" ", reason.Skip(1)), textW) : reason[line];
                Utility.drawTextWithShadow(b, text, Game1.smallFont, new Vector2(rowLeft + 16, rowY + 52 + line * 30), Game1.textColor * 0.8f);
            }

            var button = new Rectangle(buttonX, rowY + 38, buttonW, 60);
            bool done = this.results.TryGetValue(f, out bool movedOk);
            string buttonLabel = done ? (movedOk ? movedLabel : failedLabel) : removeLabel;
            DrawButton(b, button, buttonLabel, enabled: !done);
            if (!done)
                this.removeButtons.Add((button, f));
            rowY += RowHeight;
        }

        if (this.scroll > 0)
            this.upArrow.draw(b);
        if (this.scroll + this.VisibleRows < this.findings.Count)
            this.downArrow.draw(b);

        int statusX = this.removeAllButton.Right + 24;
        Utility.drawTextWithShadow(b, Fit(this.status, x + w - Pad - statusX), Game1.smallFont, new Vector2(statusX, this.removeAllButton.Y + 16), Game1.textColor);
        DrawButton(b, this.rescanButton, this.scanner.Translate(ScannerText.ButtonRescan), enabled: true);
        DrawButton(b, this.removeAllButton, this.scanner.Translate(ScannerText.ButtonRemoveAll), enabled: this.Pending.Any());

        base.draw(b);
        if (hovered is not null)
            drawHoverText(b, Game1.parseText($"Mods/{hovered.Mod.RelativePath}\n{hovered.Reason}", Game1.smallFont, 640), Game1.smallFont);
        this.drawMouse(b);
    }

    private static void DrawButton(SpriteBatch b, Rectangle bounds, string label, bool enabled)
    {
        bool hover = enabled && bounds.Contains(Game1.getMouseX(), Game1.getMouseY());
        drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9), bounds.X, bounds.Y, bounds.Width, bounds.Height, (hover ? Color.Wheat : Color.White) * (enabled ? 1f : 0.5f), 4f, drawShadow: false);
        Vector2 size = Game1.smallFont.MeasureString(label);
        Utility.drawTextWithShadow(b, label, Game1.smallFont, new Vector2(bounds.Center.X - size.X / 2, bounds.Center.Y - size.Y / 2 + 2), Game1.textColor * (enabled ? 1f : 0.6f));
    }

    private static Color KindColor(FindingKind kind) => kind switch
    {
        FindingKind.Obsolete => new Color(160, 30, 30),
        _ => new Color(170, 90, 0),
    };

    /// <summary>Trim text to one line of the given pixel width.</summary>
    private static string Fit(string text, int maxWidth)
    {
        if (Game1.smallFont.MeasureString(text).X <= maxWidth)
            return text;
        while (text.Length > 1 && Game1.smallFont.MeasureString(text + "...").X > maxWidth)
            text = text[..^1];
        return text.TrimEnd() + "...";
    }
}
