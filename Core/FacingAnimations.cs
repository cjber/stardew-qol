namespace StardewQol.Core;

/// <summary>
/// Maps the farmer's directional walk and run animation frames to another facing direction.
/// The game picks walk frames from the movement keys even when FacingDirection is unchanged.
/// </summary>
public static class FacingAnimations
{
    private static readonly int[] DirectionalAnimationBases = { 0, 32, 96, 128 };

    public static int MapToFacing(int frame, int lockedFacing)
    {
        foreach (int baseFrame in DirectionalAnimationBases)
        {
            int offset = frame - baseFrame;
            if (offset >= 0 && offset < 32 && offset % 8 == 0)
                return baseFrame + DirectionSlot(lockedFacing) * 8;
        }

        return frame;
    }

    private static int DirectionSlot(int facing) => FacingDirections.Normalize(facing) switch
    {
        FacingDirections.Right => 1,
        FacingDirections.Up => 2,
        FacingDirections.Left => 3,
        _ => 0,
    };
}
