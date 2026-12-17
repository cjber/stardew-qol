namespace StardewQol.Core;

/// <summary>Direction values used by Stardew Valley's FacingDirection property.</summary>
public static class FacingDirections
{
    public const int Up = 0;
    public const int Right = 1;
    public const int Down = 2;
    public const int Left = 3;

    public static bool IsValid(int facing) => facing is >= Up and <= Left;

    public static int Normalize(int facing) => IsValid(facing) ? facing : Down;
}

/// <summary>
/// Tracks whether the local player's facing direction is locked and which direction is kept.
/// It has no game dependencies so the rules can be tested without launching the game.
/// </summary>
public sealed class FacingLockState
{
    public bool IsLocked { get; private set; }

    public int LockedFacing { get; private set; } = FacingDirections.Down;

    /// <summary>Toggle the lock, capturing <paramref name="currentFacing"/> when locking.</summary>
    /// <returns>The new lock state.</returns>
    public bool Toggle(int currentFacing)
    {
        if (IsLocked)
        {
            Disable();
            return false;
        }

        Enable(currentFacing);
        return true;
    }

    public void Enable(int currentFacing)
    {
        LockedFacing = FacingDirections.Normalize(currentFacing);
        IsLocked = true;
    }

    public void Disable()
    {
        IsLocked = false;
    }

    public void Reset()
    {
        IsLocked = false;
        LockedFacing = FacingDirections.Down;
    }

    /// <summary>Release the lock when a cutscene or event takes control of the farmer.</summary>
    /// <returns>True when this call released an active lock.</returns>
    public bool ReleaseIfInEvent(bool eventUp)
    {
        if (!eventUp || !IsLocked)
            return false;

        Disable();
        return true;
    }

    /// <summary>
    /// Resolve a game request to change facing. While locked the request is rejected and
    /// <paramref name="resolvedFacing"/> is the locked direction.
    /// </summary>
    /// <returns>True when the request may be applied, false when the lock suppresses it.</returns>
    public bool TryResolveFacing(int requestedFacing, out int resolvedFacing)
    {
        if (IsLocked)
        {
            resolvedFacing = LockedFacing;
            return false;
        }

        resolvedFacing = FacingDirections.Normalize(requestedFacing);
        return true;
    }
}
