using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using StardewModdingAPI;
using StardewQol.CaptureShared;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Network;

namespace StardewQol.WeddingCapture;

/// <summary>Test-only SMAPI mod that drives a two-instance LAN co-op wedding and saves real frames on Xvfb.</summary>
public sealed class CaptureMod : Mod
{
    private readonly string role = Environment.GetEnvironmentVariable("SQ_WEDDING_ROLE") ?? "host";
    private readonly string outDir = Environment.GetEnvironmentVariable("SQ_WEDDING_OUT") ?? Path.Combine(Environment.CurrentDirectory, "docs", "screenshots");
    private readonly string spouseNpc = Environment.GetEnvironmentVariable("SQ_WEDDING_SPOUSE") ?? "Abigail";
    private const string FarmhandName = "Bo";

    private bool started;
    private bool windowPositioned;
    private bool hardwareCursorSet;
    private bool saveLoaded;
    private bool farmhandJoined;
    private int hostPhase;
    private int phaseTicks;
    private int eventTicks;
    private int lastCommand = -1;
    private int seatedPauseTicks;
    private bool weddingStarted;
    private bool completeLogged;
    private string? pendingCapture;
    private readonly HashSet<string> captured = new();

    public override void Entry(IModHelper helper)
    {
        Directory.CreateDirectory(this.outDir);
        helper.Events.GameLoop.UpdateTicked += (_, e) => this.OnUpdateTicked(e);
        helper.Events.Multiplayer.ModMessageReceived += (_, e) =>
        {
            if (e.FromModID == this.ModManifest.UniqueID && e.Type == "wed")
                this.StartWedding(e.ReadAs<long>());
        };
    }

    /// <summary>Fills in the new-farmhand screen with an invented character and confirms it.</summary>
    private void CreateFarmhand(CharacterCustomization menu)
    {
        this.Helper.Reflection.GetField<TextBox>(menu, "nameBox").GetValue().Text = FarmhandName;
        this.Helper.Reflection.GetField<TextBox>(menu, "favThingBox").GetValue().Text = "Tea";
        Game1.player.farmName.Value = Game1.MasterPlayer.farmName.Value;
        this.Monitor.Log("creating the farmhand", LogLevel.Info);
        this.Helper.Reflection.GetMethod(menu, "optionButtonClick").Invoke("OK");
    }

    private void StartWedding(long who)
    {
        this.Monitor.Log($"starting wedding of {who} as {this.role}", LogLevel.Info);
        Game1.weddingsToday.Add(who);
        Game1.currentLocation.checkForEvents();
    }

    private void OnUpdateTicked(UpdateTickedEventArgs e)
    {
        if (this.pendingCapture is not null)
            this.TakeScreenshot();

        if (!this.windowPositioned && e.Ticks > 30)
        {
            Game1.options.hardwareCursor = true;
            Game1.game1.IsMouseVisible = true;
            this.PositionWindow();
        }

        if (!this.started && Game1.activeClickableMenu is TitleMenu && e.Ticks > 120)
        {
            this.started = true;
            if (this.role == "host")
            {
                this.Monitor.Log("hosting a new co-op game", LogLevel.Info);
                NewWorld.TryCreate(coop: true);
            }
            else
            {
                this.Monitor.Log("joining 127.0.0.1", LogLevel.Info);
                var multiplayer = this.Helper.Reflection.GetField<Multiplayer>(typeof(Game1), "multiplayer").GetValue();
                TitleMenu.subMenu = new FarmhandMenu(multiplayer.InitClient(new LidgrenClient("127.0.0.1")));
            }
        }

        if (this.role != "host" && !this.farmhandJoined)
        {
            if (TitleMenu.subMenu is FarmhandMenu menu && e.IsMultipleOf(60))
            {
                // The host's starting cabin is the one slot with no farmer made yet.
                var slot = menu.MenuSlots.OfType<FarmhandMenu.FarmhandSlot>().FirstOrDefault(x => x.Farmer is { isCustomized.Value: false });
                if (slot != null)
                {
                    this.farmhandJoined = true;
                    this.Monitor.Log("activating the empty cabin slot", LogLevel.Info);
                    slot.Activate();
                }
            }
        }

        if (this.role != "host" && this.farmhandJoined && Game1.activeClickableMenu is CharacterCustomization creation && !Game1.player.isCustomized.Value)
            this.CreateFarmhand(creation);

        if (this.role != "host" || !Context.IsWorldReady || Game1.activeClickableMenu is not null)
            return;

        if (!this.saveLoaded)
        {
            this.saveLoaded = true;
            CaptureDisplay.Fill();
            this.Monitor.Log($"hosted world ready; location={Game1.currentLocation?.NameOrUniqueName} tile={Game1.player.TilePoint.X},{Game1.player.TilePoint.Y}", LogLevel.Info);
        }

        if (!this.hardwareCursorSet)
        {
            Game1.options.hardwareCursor = true;
            Game1.game1.IsMouseVisible = true;
            this.hardwareCursorSet = true;
        }

        switch (this.hostPhase)
        {
            case 0:
                if (Game1.otherFarmers.Count > 0)
                {
                    Game1.timeOfDay = 1000;
                    this.Monitor.Log($"other farmer online: {string.Join(", ", Game1.getOnlineFarmers().Select(f => f.Name))}; time set to {Game1.timeOfDay}", LogLevel.Info);
                    this.hostPhase = 1;
                    this.phaseTicks = 0;
                }
                break;
            case 1:
                this.phaseTicks++;
                if (this.phaseTicks >= 780)
                {
                    this.StageBeforeWedding();
                    this.hostPhase = 2;
                    this.phaseTicks = 0;
                }
                break;
            case 2:
                this.phaseTicks++;
                if (this.phaseTicks >= 150)
                {
                    if (Game1.chatBox is { } chat)
                    {
                        chat.messages.Clear();
                        chat.clickAway();
                    }
                    long id = Game1.player.UniqueMultiplayerID;
                    this.Helper.Multiplayer.SendMessage(id, "wed", new[] { this.ModManifest.UniqueID });
                    this.StartWedding(id);
                    this.hostPhase = 3;
                    this.phaseTicks = 0;
                }
                break;
            case 3:
                if (Game1.CurrentEvent is { isWedding: true })
                    this.weddingStarted = true;
                else if (this.weddingStarted && !this.completeLogged && this.eventTicks > 200 && !Game1.eventUp)
                {
                    this.Monitor.Log("wedding ended before all captures", LogLevel.Error);
                    this.hostPhase = 4;
                }
                this.HandleWedding();
                break;
        }
    }

    private void StageBeforeWedding()
    {
        Game1.timeOfDay = 1000;
        Game1.isRaining = false;
        Game1.isSnowing = false;
        // The default house lacks the marriage map, so use the upgraded house.
        Game1.player.HouseUpgradeLevel = 1;
        Game1.player.spouse = this.spouseNpc;
        Game1.player.friendshipData[this.spouseNpc] = new Friendship(2500)
        {
            Status = FriendshipStatus.Married,
            WeddingDate = new WorldDate(Game1.Date)
        };
        this.Monitor.Log($"staged wedding of {Game1.player.Name} and {this.spouseNpc}", LogLevel.Info);
    }

    private void HandleWedding()
    {
        if (Game1.CurrentEvent is not { isWedding: true } ev)
            return;

        this.eventTicks++;
        if (ev.CurrentCommand != this.lastCommand)
        {
            this.lastCommand = ev.CurrentCommand;
            this.Monitor.Log(
                $"event t={this.eventTicks} cmd={ev.CurrentCommand}: {ev.GetCurrentCommand()} actors: {this.DescribeActors(ev)}",
                LogLevel.Info);
        }

        if (this.eventTicks % 90 == 0 && Game1.activeClickableMenu is DialogueBox dialogue)
            dialogue.receiveLeftClick(0, 0);

        List<Farmer> guestActors = ev.farmerActors
            .Where(a => a.UniqueMultiplayerID != ev.farmer.UniqueMultiplayerID)
            .ToList();

        // The guest stands at the first seat while the script waits at the arch before the vows.
        string command = ev.GetCurrentCommand() ?? "";
        bool atInitialPause = ev.CurrentCommand < 20
            && command.StartsWith("pause 4000", StringComparison.Ordinal)
            && guestActors.Any(a => a.TilePoint.X == 29 && a.TilePoint.Y == 64);
        if (atInitialPause && !this.captured.Contains("wedding-guests"))
        {
            this.seatedPauseTicks++;
            if (this.seatedPauseTicks == 140)
            {
                this.Monitor.Log($"seating frame at t={this.eventTicks}: {this.DescribeActors(ev)}", LogLevel.Info);
                this.pendingCapture = "wedding-guests";
            }
        }

        if (!this.completeLogged && this.captured.Contains("wedding-guests"))
        {
            this.completeLogged = true;
            this.Monitor.Log("capture complete", LogLevel.Info);
        }
    }

    private string DescribeActors(Event ev)
    {
        return string.Join(", ", ev.farmerActors.Select(a =>
            $"{a.Name}@{a.TilePoint.X},{a.TilePoint.Y} emote={(a.IsEmoting ? a.CurrentEmote.ToString() : "-")} jump={a.yJumpOffset:0.0}"));
    }

    private void PositionWindow()
    {
        try
        {
            using var find = Process.Start(new ProcessStartInfo
            {
                FileName = "xdotool",
                ArgumentList = { "search", "--name", "Stardew Valley" },
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            if (find is null)
            {
                this.Monitor.Log("could not start xdotool", LogLevel.Error);
                this.windowPositioned = true;
                return;
            }
            string output = find.StandardOutput.ReadToEnd();
            find.WaitForExit(5000);
            string? id = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (string.IsNullOrWhiteSpace(id))
                return;
            this.windowPositioned = true;
            this.RunXdotool("windowmove", id, "0", "0");
            this.RunXdotool("windowsize", id, "1600", "900");
            this.RunXdotool("windowfocus", id);
            this.Monitor.Log($"positioned game window {id} at 0,0 1600x900", LogLevel.Info);
        }
        catch (Exception ex)
        {
            this.windowPositioned = true;
            this.Monitor.Log($"could not position game window: {ex.Message}", LogLevel.Warn);
        }
    }

    private void RunXdotool(params string[] args)
    {
        var info = new ProcessStartInfo
        {
            FileName = "xdotool",
            UseShellExecute = false,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        foreach (string arg in args)
            info.ArgumentList.Add(arg);
        using var process = Process.Start(info);
        process?.WaitForExit(5000);
    }

    private void TakeScreenshot()
    {
        string? name = this.pendingCapture;
        this.pendingCapture = null;
        if (name is null)
            return;
        try
        {
            Directory.CreateDirectory(this.outDir);
            string path = Path.Combine(this.outDir, name + ".png");
            CaptureDisplay.ValidateScreenshot();
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "import",
                ArgumentList = { "-window", "root", path },
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            });
            if (process is null)
            {
                this.Monitor.Log("failed to start import", LogLevel.Error);
                return;
            }
            process.WaitForExit(10000);
            if (process.ExitCode == 0)
            {
                this.captured.Add(name);
                this.Monitor.Log($"saved screenshot {path} activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"}", LogLevel.Info);
            }
            else
            {
                this.Monitor.Log($"import failed: {process.StandardError.ReadToEnd()}", LogLevel.Error);
            }
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"screenshot {name} failed: {ex}", LogLevel.Error);
        }
    }
}