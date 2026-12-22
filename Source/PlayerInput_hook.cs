namespace CupheadBothead.Source;

public static class PlayerInput_hook
{
    public static void Init()
    {
        On.PlayerInput.GetAxisInt += GetAxisInt;
        On.PlayerInput.GetAxis += GetAxis;
        On.PlayerInput.GetButton += GetButton;
    }

    private static int GetAxisInt(
        On.PlayerInput.orig_GetAxisInt orig,
        PlayerInput self,
        PlayerInput.Axis axis,
        bool crampedDiagonal,
        bool duckMod)
    {
        if (IsControlled(self) && axis == PlayerInput.Axis.X)
        {
            return currentInput.x;
        }

        return orig(self, axis, crampedDiagonal, duckMod);
    }

    private static float GetAxis(
        On.PlayerInput.orig_GetAxis orig,
        PlayerInput self,
        PlayerInput.Axis axis)
    {
        if (IsControlled(self) && axis == PlayerInput.Axis.X)
        {
            return currentInput.x;
        }

        return orig(self, axis);
    }

    private static bool GetButton(
        On.PlayerInput.orig_GetButton orig,
        PlayerInput self,
        CupheadButton button)
    {
        if (IsControlled(self))
        {
            switch (button)
            {
                case CupheadButton.Jump:
                    return currentInput.jump;

                case CupheadButton.Dash:
                    return currentInput.dash;
            }
        }

        return orig(self, button);
    }

    private static bool IsControlled(PlayerInput self)
    {
        return enabled
            && self.playerId == PlayerId.PlayerOne
            && self.player != null
            && !self.IsDead
            && Level.Current != null;
    }

    public static Input currentInput;
    public static bool enabled = false;
}