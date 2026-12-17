namespace StardewQol.Core;

public enum ReminderErrorCode
{
    EmptyText,
    TextTooLong,
    InvalidDate,
    DatePassed,
    RepeatOutOfRange,
}

/// <summary>Why a reminder was rejected, with the values needed to explain it in the player's language.</summary>
public sealed record ReminderError(ReminderErrorCode Code, int Number = 0, GameDate? Date = null, GameDate? Today = null);
