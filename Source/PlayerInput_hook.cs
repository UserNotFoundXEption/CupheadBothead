namespace CupheadBothead.Source;

public static class PlayerInput_hook
{
    public static void Init()
    {
        On.PlayerInput.GetAxisInt += GetAxisInt;
        On.PlayerInput.GetAxis += GetAxis;
        On.LevelPlayerMotor.HandleJumping += HandleJumping;
        On.LevelPlayerMotor.HandleDash += HandleDash;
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

    private static bool ControlsMotor(LevelPlayerMotor self)
    {
        return enabled && self == Main.motor && Main.player != null
            && !Main.player.IsDead && Level.Current != null;
    }

    private static void HandleJumping(On.LevelPlayerMotor.orig_HandleJumping orig,
        LevelPlayerMotor self)
    {
        if (!ControlsMotor(self) || !currentInput.jump || !self.allowJumping)
        {
            orig(self);
            return;
        }

        var j = self.jumpManager;
        bool start = self.Grounded && j.state == LevelPlayerMotor.JumpManager.State.Ready;
        if (start) self.BufferInput(LevelPlayerMotor.BufferedInput.Jump);
        if (!start && j.state != LevelPlayerMotor.JumpManager.State.Hold)
        {
            orig(self);
            return;
        }

        // BufferInput daje tylko naciśnięcie. W trakcie Hold odłóż test
        // puszczenia do limitu gry, zachowując kontrolę sufitu i jumpHoldMax.
        var p = self.properties;
        float oldMin = p.jumpHoldMin;
        try
        {
            p.jumpHoldMin = p.jumpHoldMax;
            orig(self);
        }
        finally { p.jumpHoldMin = oldMin; }
        if (start) Plugin.Log($"Jump result: state={j.state} ground={self.Grounded} rawY={self.velocityManager.y}");
    }

    private static bool HandleDash(On.LevelPlayerMotor.orig_HandleDash orig,
        LevelPlayerMotor self)
    {
        var d = self.dashManager;
        bool start = ControlsMotor(self) && currentInput.dash
            && d.state == LevelPlayerMotor.DashManager.State.Ready
            && (!self.Grounded || d.timeSinceGroundDash > .1f);
        if (start) self.BufferInput(LevelPlayerMotor.BufferedInput.Dash);
        bool result = orig(self);
        if (start) Plugin.Log($"Dash result: state={d.state} direction={d.direction}");
        return result;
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