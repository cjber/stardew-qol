using System.Collections.Generic;

namespace StardewQol.Core;

/// <summary>Translation keys used for every player-facing message and setting label of the facing lock.</summary>
public static class FacingText
{
    public const string StatusLocked = "facing.status.locked";
    public const string StatusUnlocked = "facing.status.unlocked";
    public const string DirectionUp = "facing.direction.up";
    public const string DirectionRight = "facing.direction.right";
    public const string DirectionDown = "facing.direction.down";
    public const string DirectionLeft = "facing.direction.left";
    public const string CommandDescription = "facing.command.description";
    public const string CommandLoadFirst = "facing.command.load-first";
    public const string CommandUsage = "facing.command.usage";
    public const string CommandStatus = "facing.command.status";
    public const string ConfigToggleKeyName = "facing.config.toggle-key.name";
    public const string ConfigToggleKeyTooltip = "facing.config.toggle-key.tooltip";
    public const string ConfigControllerToggleKeyName = "facing.config.controller-toggle-key.name";
    public const string ConfigControllerToggleKeyTooltip = "facing.config.controller-toggle-key.tooltip";
    public const string ConfigShowIndicatorName = "facing.config.show-indicator.name";
    public const string ConfigShowIndicatorTooltip = "facing.config.show-indicator.tooltip";
    public const string ConfigShowHudMessagesName = "facing.config.show-hud-messages.name";
    public const string ConfigShowHudMessagesTooltip = "facing.config.show-hud-messages.tooltip";

    public static IReadOnlyList<string> TranslationKeys { get; } = new[]
    {
        StatusLocked,
        StatusUnlocked,
        DirectionUp,
        DirectionRight,
        DirectionDown,
        DirectionLeft,
        CommandDescription,
        CommandLoadFirst,
        CommandUsage,
        CommandStatus,
        ConfigToggleKeyName,
        ConfigToggleKeyTooltip,
        ConfigControllerToggleKeyName,
        ConfigControllerToggleKeyTooltip,
        ConfigShowIndicatorName,
        ConfigShowIndicatorTooltip,
        ConfigShowHudMessagesName,
        ConfigShowHudMessagesTooltip,
    };

    public static string StatusKey(bool locked) => locked ? StatusLocked : StatusUnlocked;

    public static string DirectionKey(int facing) => FacingDirections.Normalize(facing) switch
    {
        FacingDirections.Up => DirectionUp,
        FacingDirections.Right => DirectionRight,
        FacingDirections.Down => DirectionDown,
        _ => DirectionLeft,
    };
}
