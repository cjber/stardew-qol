using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StardewQol.Core;
using StardewValley;
using StardewValley.Menus;
using Xunit;

namespace StardewQol.GameTests;

public class ReminderMenuTests
{
    private const BindingFlags InstanceNonPublic = BindingFlags.Instance | BindingFlags.NonPublic;

    private static (ReminderMenu Menu, TextBox Box) CreateMenu(Rectangle boxBounds)
    {
        ReminderMenu menu = GameTestEnvironment.Raw<ReminderMenu>();
        TextBox box = new(null, null, null!, Color.Black)
        {
            X = boxBounds.X,
            Y = boxBounds.Y,
            Width = boxBounds.Width,
            Height = boxBounds.Height,
        };
        SetField(menu, "textBox", box);
        SetField(menu, "steppers", new List<(ClickableTextureComponent Button, Action Step)>());
        SetField(menu, "addButton", new ClickableTextureComponent(Rectangle.Empty, null, Rectangle.Empty, 1f));
        SetField(menu, "scrollUp", new ClickableTextureComponent(Rectangle.Empty, null, Rectangle.Empty, 1f));
        SetField(menu, "scrollDown", new ClickableTextureComponent(Rectangle.Empty, null, Rectangle.Empty, 1f));
        SetField(menu, "deleteButtons", new List<ClickableTextureComponent>());
        SetField(menu, "upcoming", new List<(Reminder Reminder, GameDate Next)>());
        return (menu, box);
    }

    private static void SetField(object target, string name, object value) =>
        typeof(ReminderMenu).GetField(name, InstanceNonPublic)!.SetValue(target, value);

    [Fact]
    public void FocusSurvivesUpdateWhenPointerIsAwayFromTextBox()
    {
        var input = GameTestEnvironment.SetupMenuEnvironment();
        input.MouseX = 0;
        input.MouseY = 0;
        var (menu, box) = CreateMenu(new Rectangle(500, 500, 800, 48));

        box.SelectMe();
        Assert.True(box.Selected);

        menu.update(new GameTime());
        Assert.True(box.Selected);
    }

    [Fact]
    public void LeftClickSelectsInsideAndDeselectsOutsideTextBox()
    {
        var input = GameTestEnvironment.SetupMenuEnvironment();
        var (menu, box) = CreateMenu(new Rectangle(500, 500, 800, 48));
        Assert.False(box.Selected);

        input.MouseX = 550;
        input.MouseY = 520;
        menu.receiveLeftClick(550, 520, playSound: false);
        Assert.True(box.Selected);

        input.MouseX = 10;
        input.MouseY = 10;
        menu.receiveLeftClick(10, 10, playSound: false);
        Assert.False(box.Selected);
    }

    [Fact]
    public void TypingMenuKeyWhileSelectedKeepsMenuOpen()
    {
        GameTestEnvironment.SetupMenuEnvironment();
        var (menu, box) = CreateMenu(new Rectangle(500, 500, 800, 48));
        GameTestEnvironment.SetActiveMenu(menu);
        box.SelectMe();

        menu.receiveKeyPress(Keys.E);

        Assert.True(box.Selected);
        Assert.Same(menu, Game1.activeClickableMenu);
    }

    [Fact]
    public void EscapeWhileSelectedDeselectsAndClosesMenuInOnePress()
    {
        GameTestEnvironment.SetupMenuEnvironment();
        var (menu, box) = CreateMenu(new Rectangle(500, 500, 800, 48));
        GameTestEnvironment.SetActiveMenu(menu);
        box.SelectMe();

        menu.receiveKeyPress(Keys.Escape);

        Assert.False(box.Selected);
        Assert.Null(Game1.activeClickableMenu);
    }

    [Fact]
    public void GamePadCloseButtonsDeselectSoMappedMenuKeyClosesMenu()
    {
        foreach (Buttons button in new[] { Buttons.B, Buttons.Y, Buttons.Start })
        {
            GameTestEnvironment.SetupMenuEnvironment();
            var (menu, box) = CreateMenu(new Rectangle(500, 500, 800, 48));
            GameTestEnvironment.SetActiveMenu(menu);
            box.SelectMe();

            menu.receiveGamePadButton(button);
            Assert.False(box.Selected);

            Keys mapped = Utility.mapGamePadButtonToKey(button);
            Assert.Equal(Keys.E, mapped);
            menu.receiveKeyPress(mapped);
            Assert.Null(Game1.activeClickableMenu);
        }
    }
}
