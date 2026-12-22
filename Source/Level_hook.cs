using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CupheadBothead.Source;

public static class Level_hook
{
    public static void Init()
    {
        On.Level.Awake += Awake;
    }

    private static void Awake(On.Level.orig_Awake orig, Level self)
    {
        PlayerInput_hook.enabled = false;
        PlayerInput_hook.currentInput = default;

        orig(self);

        self.StartCoroutine(Main.MainLoop_cr(self));
        self.StartCoroutine(Utils.Timer_cr());
    }
}
