namespace StardewQol.Core;

public enum FacingCommand
{
    Toggle,
    Enable,
    Disable,
    Status,
    EnableDirection,
    Invalid,
}

/// <summary>Parses arguments for the lockfacing console command.</summary>
public static class FacingCommands
{
    public static FacingCommand Parse(string[] args)
    {
        string action = args.Length > 0 ? args[0].Trim().ToLowerInvariant() : "toggle";
        return action switch
        {
            "toggle" => FacingCommand.Toggle,
            "on" => FacingCommand.Enable,
            "off" => FacingCommand.Disable,
            "status" => FacingCommand.Status,
            "up" or "right" or "down" or "left" => FacingCommand.EnableDirection,
            _ => FacingCommand.Invalid,
        };
    }

    public static bool TryParseDirection(string token, out int facing)
    {
        switch (token.Trim().ToLowerInvariant())
        {
            case "up":
                facing = FacingDirections.Up;
                return true;
            case "right":
                facing = FacingDirections.Right;
                return true;
            case "down":
                facing = FacingDirections.Down;
                return true;
            case "left":
                facing = FacingDirections.Left;
                return true;
            default:
                facing = FacingDirections.Down;
                return false;
        }
    }
}
