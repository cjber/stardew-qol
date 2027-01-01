using System;
using HarmonyLib;
using StardewModdingAPI;
using StardewQol.Core;
using StardewValley;
using Xunit;

namespace StardewQol.GameTests;

public class FacingFeatureTests
{
    private static void RunWithFeature(Action<FacingFeature> body)
    {
        var mod = GameTestEnvironment.Raw<ModEntry>();
        var feature = new FacingFeature(mod);
        var harmony = new Harmony($"StardewQol.GameTests.Facing.{Guid.NewGuid():N}");
        feature.Register(harmony);
        try
        {
            body(feature);
        }
        finally
        {
            harmony.UnpatchAll(harmony.Id);
            FacingPatch.State = null;
        }
    }

    [Theory]
    [InlineData(FacingDirections.Up)]
    [InlineData(FacingDirections.Right)]
    [InlineData(FacingDirections.Down)]
    [InlineData(FacingDirections.Left)]
    public void LockDirectionTurnsAndLocksFarmerFromUnlocked(int direction)
    {
        RunWithFeature(feature =>
        {
            Game1 screen = GameTestEnvironment.CreateScreen(0);
            Farmer farmer = GameTestEnvironment.CreateFarmer();
            GameTestEnvironment.UseScreen(screen, farmer);

            int initial = (direction + 2) % 4;
            farmer.faceDirection(initial);
            Assert.Equal(initial, farmer.FacingDirection);

            feature.LockDirection(direction);
            Assert.Equal(direction, farmer.FacingDirection);

            farmer.faceDirection((direction + 1) % 4);
            Assert.Equal(direction, farmer.FacingDirection);
            farmer.FacingDirection = (direction + 3) % 4;
            Assert.Equal(direction, farmer.FacingDirection);
        });
    }

    [Theory]
    [InlineData(FacingDirections.Up)]
    [InlineData(FacingDirections.Right)]
    [InlineData(FacingDirections.Down)]
    [InlineData(FacingDirections.Left)]
    public void LockDirectionTurnsAndLocksFarmerWhenAlreadyLocked(int direction)
    {
        RunWithFeature(feature =>
        {
            Game1 screen = GameTestEnvironment.CreateScreen(0);
            Farmer farmer = GameTestEnvironment.CreateFarmer();
            GameTestEnvironment.UseScreen(screen, farmer);

            int previous = (direction + 1) % 4;
            feature.LockDirection(previous);
            Assert.Equal(previous, farmer.FacingDirection);

            feature.LockDirection(direction);
            Assert.Equal(direction, farmer.FacingDirection);

            farmer.faceDirection((direction + 2) % 4);
            Assert.Equal(direction, farmer.FacingDirection);
            farmer.FacingDirection = previous;
            Assert.Equal(direction, farmer.FacingDirection);
        });
    }

    [Fact]
    public void LockDirectionLeavesARunningAnimationAlone()
    {
        RunWithFeature(feature =>
        {
            Farmer farmer = GameTestEnvironment.CreateFarmer();
            RecordingSprite sprite = GameTestEnvironment.Raw<RecordingSprite>();
            farmer.Sprite = sprite;
            GameTestEnvironment.UseScreen(GameTestEnvironment.CreateScreen(0), farmer);

            farmer.CanMove = false;
            feature.LockDirection(FacingDirections.Left);
            Assert.Equal(FacingDirections.Left, farmer.FacingDirection);
            Assert.Equal(0, sprite.Turns);

            farmer.CanMove = true;
            feature.LockDirection(FacingDirections.Right);
            Assert.Equal(1, sprite.Turns);
        });
    }

    private sealed class RecordingSprite : FarmerSprite
    {
        internal int Turns;

        public override void faceDirection(int direction) => Turns++;
    }

    [Fact]
    public void SplitScreenLockIsIsolatedPerScreen()
    {
        RunWithFeature(feature =>
        {
            Game1 screen0 = GameTestEnvironment.CreateScreen(0);
            Game1 screen1 = GameTestEnvironment.CreateScreen(1);
            Farmer farmer0 = GameTestEnvironment.CreateFarmer(1);
            Farmer farmer1 = GameTestEnvironment.CreateFarmer(2);

            GameTestEnvironment.UseScreen(screen0, farmer0);
            Assert.Equal(0, Context.ScreenId);
            feature.LockDirection(FacingDirections.Right);
            farmer0.faceDirection(FacingDirections.Up);
            Assert.Equal(FacingDirections.Right, farmer0.FacingDirection);

            GameTestEnvironment.UseScreen(screen1, farmer1);
            Assert.Equal(1, Context.ScreenId);
            farmer1.faceDirection(FacingDirections.Left);
            Assert.Equal(FacingDirections.Left, farmer1.FacingDirection);
            farmer1.faceDirection(FacingDirections.Up);
            Assert.Equal(FacingDirections.Up, farmer1.FacingDirection);

            GameTestEnvironment.UseScreen(screen0, farmer0);
            FacingPatch.State!.Value.Disable();

            GameTestEnvironment.UseScreen(screen1, farmer1);
            feature.LockDirection(FacingDirections.Down);
            farmer1.faceDirection(FacingDirections.Right);
            Assert.Equal(FacingDirections.Down, farmer1.FacingDirection);

            GameTestEnvironment.UseScreen(screen0, farmer0);
            farmer0.faceDirection(FacingDirections.Up);
            Assert.Equal(FacingDirections.Up, farmer0.FacingDirection);
            farmer0.faceDirection(FacingDirections.Left);
            Assert.Equal(FacingDirections.Left, farmer0.FacingDirection);
        });
    }
}
