using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CupheadBothead.Source;

public class Level_hook
{
    public void Init()
    {

    }

    private void Awake(On.Level.orig_Awake orig, Level self)
    {
        orig(self);
        self.StartCoroutine(Main.MainLoop_cr(self));
        self.StartCoroutine(Utils.Timer_cr());
    }
}
