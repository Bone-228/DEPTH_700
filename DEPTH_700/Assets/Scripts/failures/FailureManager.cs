using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Starts registered failures on the server after configurable delays.
/// Failure state itself is synchronized by each FailureObject.
/// </summary>
public sealed class FailureManager : MonoBehaviour
{
    [SerializeField] private FailureObject[] failures;
    [SerializeField, Min(0f)] private float firstFailureDelay = 30f;
    [SerializeField, Min(0.1f)] private float minimumInterval = 60f;
    [SerializeField, Min(0.1f)] private float maximumInterval = 120f;
    [SerializeField, Min(0.1f)] private float retryDelayWhenFull = 10f;
    [SerializeField, Min(1)] private int maxActiveFailures = 1;

    private readonly List<FailureObject> availableFailures = new();
    private float nextFailureTime;
    private bool isScheduling;
    private bool warnedNoAvailableFailures;
    private GameLossManager gameLossManager;

    private void Start()
    {
        if (failures == null || failures.Length == 0)
            failures = FindObjectsByType<FailureObject>(FindObjectsSortMode.None);

        gameLossManager = FindFirstObjectByType<GameLossManager>();
    }

    private void Update()
    {
        NetworkManager networkManager = NetworkManager.Singleton;
        if (networkManager == null || !networkManager.IsListening || !networkManager.IsServer)
        {
            isScheduling = false;
            return;
        }

        if (gameLossManager != null && gameLossManager.IsGameOver)
            return;

        if (!isScheduling)
        {
            ScheduleNextFailure(firstFailureDelay);
            isScheduling = true;
            return;
        }

        if (Time.time < nextFailureTime)
            return;

        if (CountActiveFailures() >= Mathf.Max(1, maxActiveFailures))
        {
            ScheduleNextFailure(retryDelayWhenFull);
            return;
        }

        availableFailures.Clear();
        foreach (FailureObject failure in failures)
        {
            if (failure != null && failure.IsSpawned && !failure.IsBroken)
                availableFailures.Add(failure);
        }

        if (availableFailures.Count == 0)
        {
            if (!warnedNoAvailableFailures)
            {
                Debug.LogWarning(
                    "FailureManager has no available failures. Assign spawned FailureObjects and make sure they start repaired.",
                    this
                );
                warnedNoAvailableFailures = true;
            }

            ScheduleNextFailure(retryDelayWhenFull);
            return;
        }

        FailureObject selectedFailure = availableFailures[Random.Range(0, availableFailures.Count)];
        selectedFailure.SetBrokenOnServer(true);
        warnedNoAvailableFailures = false;
        Debug.Log($"FailureManager started a failure on {selectedFailure.gameObject.name}.", selectedFailure);

        ScheduleRandomInterval();
    }

    private int CountActiveFailures()
    {
        int count = 0;
        foreach (FailureObject failure in failures)
        {
            if (failure != null && failure.IsSpawned && failure.IsBroken)
                count++;
        }

        return count;
    }

    private void ScheduleRandomInterval()
    {
        float lowerBound = Mathf.Max(0.1f, minimumInterval);
        float upperBound = Mathf.Max(lowerBound, maximumInterval);
        ScheduleNextFailure(Random.Range(lowerBound, upperBound));
    }

    private void ScheduleNextFailure(float delay)
    {
        nextFailureTime = Time.time + Mathf.Max(0f, delay);
    }
}
