namespace StardewQol.Core;

/// <summary>Parses <c>reminder_remove &lt;id&gt;</c> arguments.</summary>
public static class RemoveCommand
{
    /// <summary>Accepts one reminder ID, with an optional leading <c>#</c>.</summary>
    public static bool TryParse(string[] args, out int id)
    {
        id = 0;
        return args.Length == 1 && int.TryParse(args[0].TrimStart('#'), out id);
    }
}
