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
        PlayerInput_hook.enabled = false;
        PlayerInput_hook.currentInput = default;
        yield return CupheadTime.WaitForSeconds(mono, 2f);

        predictionDic = [];
        currentStep = 0;
        currentInput = default;
        bool testStarted = false;
        player = PlayerManager.GetPlayer(PlayerId.PlayerOne);
        motor = player == null ? null : player.GetComponent<LevelPlayerMotor>();
        if (motor == null || player.IsDead || Level.Current == null)
        {
            Plugin.Log("Bot stopped: missing level, active player or motor.");
            yield break;
        }
        pathFinder = new();

        while (true)
        {
            if (player == null || motor == null || player.IsDead || Level.Current == null)
            {
                PlayerInput_hook.enabled = false;
                currentInput = default;
                PlayerInput_hook.currentInput = default;
                yield break;
            }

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
            // Opcjonalny jednorazowy test wejścia, niezależny od A*.
            if (testJump && !testStarted && motor.allowInput && motor.allowJumping
                && motor.Grounded && motor.jumpManager.state == LevelPlayerMotor.JumpManager.State.Ready
                && player.GetComponent<BoxCollider2D>() != null)
            {
                testStarted = true;
                currentInput = new Input(0, true);
                Plugin.Log("TEST: jump requested");
            }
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
                || !col.isActiveAndEnabled)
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
        var box = player.GetComponent<BoxCollider2D>();
        if (box == null || !box.isActiveAndEnabled)
        {
            currentInput = default;
            return;
        }

        var d = motor.dashManager;
        var j = motor.jumpManager;
        var p = motor.properties;
        Bounds bounds = box.bounds;
        bool active = d.IsDashing;
        bool ready = d.state == LevelPlayerMotor.DashManager.State.Ready;
        bool hold = j.state == LevelPlayerMotor.JumpManager.State.Hold;
        if (motor.Grounded) pathFinder.floorY = bounds.min.y;
        if (marginHeights > 0f)
            pathFinder.margin = Mathf.Max(1f, bounds.size.y * marginHeights);
        else
            pathFinder.margin = PathFinder.DefaultMargin;
        state = new()
        {
            pos = bounds.center,
            rawY = motor.velocityManager.y,
            jumpRemaining = hold ? Mathf.Max(0f, p.jumpHoldMax - j.timer) : 0f,
            dashRemaining = active ? Mathf.Max(CupheadTime.FixedDelta, p.dashTime - d.timer) : 0f,
            direction = pathFinder.IntToDirection(active ? d.direction : motor.TrueLookDirection.x),
            isGrounded = motor.Grounded,
            jumpReady = motor.allowJumping && j.state == LevelPlayerMotor.JumpManager.State.Ready,
            isDashUsed = !motor.Grounded && !ready,
            dashReady = ready && (!motor.Grounded || d.timeSinceGroundDash > .1f)
        };

        Input previous = currentInput;
        currentInput = pathFinder.Plan(state, bounds.extents, predictionDic.Keys)[0];
        if (currentStep % 10 == 0 || currentInput.jump != previous.jump || currentInput.dash)
            Plugin.Log($"step={currentStep} pos={state.pos} rawY={state.rawY} vy={motor.velocityManager.Total.y} " +
                $"ground={motor.Grounded} jumpState={j.state} dashState={d.state} " +
                $"x={currentInput.x} jump={currentInput.jump} dash={currentInput.dash}");
    }

    public static bool testJump = false;
    // 0 = stały margines 100. Ustaw 1.5f dla marginesu zależnego od hitboxa.
    public static float marginHeights = 0f;

    private static void Move()
    {
        PlayerInput_hook.currentInput = currentInput;
        PlayerInput_hook.enabled = true;
    }

    public static AbstractPlayerController player;
    public static LevelPlayerMotor motor;

    private static Dictionary<Collider2D, Dictionary<int, List<ColliderPrediction>>> predictionDic;
    private static int currentStep;
    private static PathFinder pathFinder;
    private static PathFinder.State state;
    private static Input currentInput;

    private static readonly float stepLength = 0.05f;
    private static readonly int predictionStepsMax = 40;
}
