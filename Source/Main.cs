using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CupheadBothead.Source;

public class Main
{
    public void Init()
    {

    }

    public static IEnumerator MainLoop_cr(MonoBehaviour mono)
    {
        predictionDic = [];
        currentStep = 0;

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
        foreach(Collider2D collider in allColliders)
        {
            bool hasRightTag = collider.CompareTag("EnemyProjectile")
                || collider.CompareTag("Enemy");
            bool isActive = collider.isActiveAndEnabled;

            if (hasRightTag && isActive)
            {
                if (!predictionDic.Keys.Contains(collider))
                {
                    predictionDic[collider] = [];
                }
            }
        }
    }

    private static void RemoveDestroyedColliders()
    {
        List<Collider2D> collidersToRemove = [];
        foreach (Collider2D collider in predictionDic.Keys)
        {
            if(collider == null
                || collider.gameObject == null)
            {
                collidersToRemove.Add(collider);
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
        foreach (Collider2D collider in predictionDic.Keys)
        {
            predictionDic[collider].Remove(currentStep);
        }
    }

    private static void UpdateNetworkWeights()
    {
        //TODO
    }

    private static void PredictObjectsMovement()
    {
        foreach(Collider2D collider in predictionDic.Keys)
        {
            for (int i = 1; i <= predictionStepsMax; i++)
            {
                int targetStep = currentStep + i;

                Vector2 predictedPos = collider.transform.position;//TODO

                if (!predictionDic[collider].ContainsKey(targetStep))
                {
                    predictionDic[collider][targetStep] = [];
                }
                predictionDic[collider][targetStep].Add(new(predictedPos, currentStep));
            }
        }
    }

    private static void GetBestMove()
    {
        //TODO
    }

    private static void Move()
    {
        //TODO
    }

    private static Dictionary<Collider2D, Dictionary<int, List<ColliderPrediction>>> predictionDic;
    private static int currentStep;

    private static readonly float stepLength = 0.05f;
    private static readonly int predictionStepsMax = 20;
}
