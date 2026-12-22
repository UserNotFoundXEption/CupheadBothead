using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CupheadBothead.Source;

public struct ColliderPrediction(Vector2 position, int createdAtStep, float confidence = 1f)
{
    public Vector2 position = position;
    public float confidence = confidence;
    public float error = -1f;
    public int createdAtStep = createdAtStep;
}
