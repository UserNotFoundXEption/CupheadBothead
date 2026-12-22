using Rewired;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CupheadBothead.Source;

public class Main
{
    public static void Init()
    {
    }

    public static IEnumerator MainLoop_cr(MonoBehaviour mono)
    {
        Plugin.Log("Main loop started");
        predictionDic = [];
        currentStep = 0;
        pathFinder = new();
        currentInput = default;

        yield return CupheadTime.WaitForSeconds(mono, 2f);

        while (true)
        {
            FindNewColliders();
            RemoveDestroyedColliders();

            if(currentStep > 0)
            {
                GetPredictionErrors();
                UpdateNetworkWeights();
                RemoveOldPredictions();
            }

            PredictObjectsMovement();
            GetBestMove();
            Move();

            currentStep++;
            yield return CupheadTime.WaitForSeconds(mono, stepLength);
        }
    }

    private static void FindNewColliders()
    {
        Collider2D[] allColliders = Resources.FindObjectsOfTypeAll<Collider2D>();
        foreach(Collider2D col in allColliders)
        {
            bool hasRightTag = col.CompareTag("EnemyProjectile")
                || col.CompareTag("Enemy");
            bool isActive = col.isActiveAndEnabled;

            if (hasRightTag && isActive)
            {
                if (!predictionDic.Keys.Contains(col))
                {
                    predictionDic[col] = [];
                    Plugin.Log($"Added {col.name}");
                }
            }
        }
    }

    private static void RemoveDestroyedColliders()
    {
        List<Collider2D> collidersToRemove = [];
        foreach (Collider2D col in predictionDic.Keys)
        {
            if(col == null
                || col.gameObject == null)
            {
                collidersToRemove.Add(col);
            }
        }

        foreach(Collider2D collider in collidersToRemove)
        {
            predictionDic.Remove(collider);
        }
    }

    private static void GetPredictionErrors()
    {
        foreach(Collider2D collider in predictionDic.Keys)
        {
            if (predictionDic[collider].TryGetValue(
                currentStep, 
                out List<ColliderPrediction> predictions))
            {
                Vector2 actualPos = collider.transform.position;

                for (int i = 0; i < predictions.Count; i++)
                {
                    ColliderPrediction prediction = predictions[i];
                    prediction.error = (prediction.position - actualPos).magnitude;
                    predictions[i] = prediction;
                }
            }
        }
    }
    private static void RemoveOldPredictions()
    {
        foreach (Collider2D col in predictionDic.Keys)
        {
            predictionDic[col].Remove(currentStep);
        }
    }

    private static void UpdateNetworkWeights()
    {
        //TODO
    }

    private static void PredictObjectsMovement()
    {
        foreach(Collider2D col in predictionDic.Keys)
        {
            for (int i = 1; i <= predictionStepsMax; i++)
            {
                int targetStep = currentStep + i;

                Vector2 predictedPos = col.transform.position;//TODO

                if (!predictionDic[col].ContainsKey(targetStep))
                {
                    predictionDic[col][targetStep] = [];
                }
                predictionDic[col][targetStep].Add(new(predictedPos, currentStep));
            }
        }
    }

    private static void GetBestMove()
    {
        AbstractPlayerController player = PlayerManager.GetPlayer(PlayerId.PlayerOne);
        LevelPlayerMotor motor = player.GetComponent<LevelPlayerMotor>();
        state = new()
        {
            pos = player.transform.position,
            velY = motor.velocityManager.y,
            jumpRemaining = motor.properties.jumpHoldMax - motor.jumpManager.timeInAir,
            dashRemaining = motor.properties.dashTime - motor.dashManager.timer,
            direction = motor.LookDirection.x > 0f ? Direction.Right : Direction.Left,
            isGrounded = motor.Grounded,
            isDashUsed = motor.dashManager.state != LevelPlayerMotor.DashManager.State.Ready
        };

        if((currentInput.dash && state.isDashUsed)
            || (currentInput.jump && !state.isGrounded))
        {
            return;
        }

        Vector2 halfSize = player.GetComponent<BoxCollider2D>().size / 2f;
        currentInput = pathFinder.Plan(state, halfSize, predictionDic.Keys)[0];
    }

    private static void Move()
    {
        PlayerInput_hook.currentInput = currentInput;
        PlayerInput_hook.enabled = true;
    }

    private static Dictionary<Collider2D, Dictionary<int, List<ColliderPrediction>>> predictionDic;
    private static int currentStep;
    private static PathFinder pathFinder;
    private static PathFinder.State state;
    private static Input currentInput;

    private static readonly float stepLength = 0.05f;
    private static readonly int predictionStepsMax = 20;
}
