using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CupheadBothead.Source;

public struct Input(int x, bool jump = false, bool dash = false)
{
    public int x = x;
    public bool jump = jump;
    public bool dash = dash;
}
