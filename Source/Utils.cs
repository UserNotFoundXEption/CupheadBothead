using System;
using System.Collections;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CupheadBothead.Source;

public class Utils
{
    public static IEnumerator Timer_cr()
    {
        time = 0f;
        while (true)
        {
            time += CupheadTime.delta;
            yield return null;
        }
    }

    public static float time;
}
