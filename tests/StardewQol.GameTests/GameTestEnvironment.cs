using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Netcode;
using StardewValley;
using StardewValley.Audio;
using StardewValley.Menus;
using StardewValley.Network;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace StardewQol.GameTests;

internal static class GameAssemblyInit
{
    [ModuleInitializer]
    internal static void RegisterResolvers()
    {
        string gamePath = typeof(GameAssemblyInit).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .First(a => a.Key == "GamePath")
            .Value!;

        AssemblyLoadContext.Default.Resolving += (context, name) =>
            new[] { gamePath, Path.Combine(gamePath, "smapi-internal") }
                .Select(dir => Path.Combine(dir, name.Name + ".dll"))
                .Where(File.Exists)
                .Select(context.LoadFromAssemblyPath)
                .FirstOrDefault();

        AssemblyLoadContext.Default.ResolvingUnmanagedDll += (_, name) =>
        {
            foreach (string candidate in new[] { name, "lib" + name + ".so", name + ".so" })
            {
                string fullPath = Path.Combine(gamePath, candidate);
                if (File.Exists(fullPath))
                    return NativeLibrary.Load(fullPath);
            }
            return IntPtr.Zero;
        };

        UseNullSdk();
    }

    /// <summary>Keeps the tests away from Steam. Not inlined, so the game types load only after the resolvers are registered.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void UseNullSdk()
    {
        FieldInfo sdkField = AccessTools.Field(typeof(Program), "_sdk")!;
        Type nullSdkType = typeof(Game1).Assembly.GetTypes().First(t => t.Name == "NullSDKHelper");
        sdkField.SetValue(null, Activator.CreateInstance(nullSdkType, nonPublic: true));
    }
}

/// <summary>Fakes the parts of the game's static state the tests touch, without starting the game.</summary>
internal static class GameTestEnvironment
{
    private const BindingFlags AllFlags =
        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;

    private static readonly FieldInfo PlayerField = typeof(Game1).GetField("_player", AllFlags)!;
    private static readonly FieldInfo ActiveMenuField = typeof(Game1).GetField("_activeClickableMenu", AllFlags)!;

    internal static T Raw<T>() where T : class => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    internal static Farmer CreateFarmer(long multiplayerId = 1)
    {
        Farmer farmer = Raw<Farmer>();
        AccessTools.Field(typeof(Farmer), "uniqueMultiplayerID").SetValue(farmer, new NetLong(multiplayerId));
        AccessTools.Field(typeof(Character), "facingDirection").SetValue(farmer, new NetDirection());
        AccessTools.Field(typeof(Character), "simpleNonVillagerNPC").SetValue(farmer, new NetBool());
        farmer.CanMove = true;
        FieldInfo spriteField = AccessTools.Field(typeof(Character), "sprite");
        spriteField.SetValue(farmer, Activator.CreateInstance(spriteField.FieldType));
        return farmer;
    }

    internal static Game1 CreateScreen(int instanceId)
    {
        Game1 screen = Raw<Game1>();
        screen.instanceId = instanceId;
        return screen;
    }

    internal static void UseScreen(Game1 screen, Farmer farmer)
    {
        Game1.game1 = screen;
        PlayerField.SetValue(null, farmer);
    }

    internal static void SetActiveMenu(IClickableMenu? menu) => ActiveMenuField.SetValue(null, menu);

    internal static FakeInputState SetupMenuEnvironment()
    {
        Game1 screen = CreateScreen(0);
        screen.zoomModifier = 1f;
        Farmer farmer = CreateFarmer();
        UseScreen(screen, farmer);

        FakeInputState input = new();
        Game1.input = input;
        Game1.keyboardDispatcher = Raw<KeyboardDispatcher>();
        Game1.sounds = new NullSoundsHelper();

        Options options = Raw<Options>();
        options.baseUIScale = 1f;
        options.baseZoomLevel = 1f;
        options.menuButton = new[]
        {
            new InputButton(Keys.E),
            new InputButton(Keys.Escape),
        };
        Game1.options = options;
        SetActiveMenu(null);
        return input;
    }

    internal sealed class FakeInputState : InputState
    {
        public int MouseX { get; set; }
        public int MouseY { get; set; }

        public override MouseState GetMouseState() =>
            new(MouseX, MouseY, 0, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);
    }

    private sealed class NullSoundsHelper : SoundsHelper
    {
        public override bool PlayLocal(string cueName, GameLocation? location, Vector2? position, int? pitch, SoundContext context, out ICue cue)
        {
            cue = new DummyCue();
            return false;
        }
    }
}
