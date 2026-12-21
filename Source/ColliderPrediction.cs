using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CupheadBothead.Source;

public class ColliderPrediction
{
    public ColliderPrediction(Vector2 position, int createdAtStep, float confidence = 1f)
    {
        this.position = position;
        this.confidence = confidence;
        this.error = -1f;
        this.createdAtStep = createdAtStep;
    }

    public Vector2 position;
    public float confidence;
    public float error;
    public int createdAtStep;
}
