using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Server-simulated water level for one submarine section. Sections with open
/// ladder shafts can be marked exempt until connected-volume flooding is built.
/// </summary>
public sealed class FloodableSection : NetworkBehaviour
{
    [Header("Section")]
    [SerializeField] private bool exemptForLadderOpening;
    [SerializeField] private Collider sectionBounds;

    [Header("Leak and pump")]
    [SerializeField] private PipeBreachFailure pipeBreach;
    [SerializeField] private PumpFailure pumpFailure;
    [SerializeField] private FuseBoxFailure fuseBox;
    [SerializeField, Min(0f)] private float leakRate = 0.04f;
    [SerializeField] private bool pumpOperational = true;
    [SerializeField, Min(0f)] private float pumpDrainRate = 0.015f;

    [Header("Flood thresholds")]
    [SerializeField, Range(0.1f, 1f)] private float warningWaterLevel = 0.4f;
    [SerializeField, Range(0.1f, 1f)] private float doorSealLevel = 0.7f;
    [SerializeField, Range(0.1f, 1f)] private float lethalWaterLevel = 0.98f;
    [SerializeField, Range(0f, 0.5f)] private float doorReopenHysteresis = 0.1f;

    [Header("Presentation")]
    [SerializeField] private Transform waterSurface;
    [SerializeField] private float drySurfaceLocalY;
    [SerializeField] private float floodedSurfaceLocalY = 2f;
    [SerializeField] private GameObject warningIndicator;
    [SerializeField] private GameObject criticalIndicator;
    [SerializeField] private FloodSealDoor[] doors;

    private readonly NetworkVariable<float> waterLevel = new(
        0f,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private const float SimulationStep = 0.1f;
    private float simulationAccumulator;
    private float deathCheckAccumulator;
    private bool doorsSealed;

    public float WaterLevel => waterLevel.Value;
    public bool IsLadderExempt => exemptForLadderOpening;
    public bool IsPumpOperational => pumpOperational &&
        (pumpFailure == null || !pumpFailure.IsBroken) &&
        (fuseBox == null || fuseBox.HasPower);

    public override void OnNetworkSpawn()
    {
        waterLevel.OnValueChanged += OnWaterLevelChanged;
        if (IsServer)
            waterLevel.Value = 0f;

        ApplyWaterState(waterLevel.Value);
    }

    public override void OnNetworkDespawn()
    {
        waterLevel.OnValueChanged -= OnWaterLevelChanged;
    }

    private void Update()
    {
        if (!IsSpawned)
            return;

        ApplyWaterVisual(waterLevel.Value);

        if (!IsServer)
            return;

        simulationAccumulator += Time.deltaTime;
        if (simulationAccumulator < SimulationStep)
            return;

        float deltaTime = simulationAccumulator;
        simulationAccumulator = 0f;
        SimulateWater(deltaTime);

        deathCheckAccumulator += deltaTime;
        if (waterLevel.Value >= lethalWaterLevel && deathCheckAccumulator >= 0.5f)
        {
            deathCheckAccumulator = 0f;
            KillPlayersInsideSection();
        }
    }

    /// <summary>Allows server-side gameplay logic to enable or disable this pump.</summary>
    public void SetPumpOperationalOnServer(bool operational)
    {
        if (IsServer)
            pumpOperational = operational;
    }

    private void SimulateWater(float deltaTime)
    {
        if (exemptForLadderOpening)
        {
            if (waterLevel.Value != 0f)
                waterLevel.Value = 0f;
            return;
        }

        bool leaking = pipeBreach != null && pipeBreach.IsSpawned && pipeBreach.IsBroken;
        float inflow = leaking ? leakRate : 0f;
        float outflow = IsPumpOperational ? pumpDrainRate : 0f;
        float updatedLevel = Mathf.Clamp01(waterLevel.Value + (inflow - outflow) * deltaTime);

        if (!Mathf.Approximately(updatedLevel, waterLevel.Value))
            waterLevel.Value = updatedLevel;
    }

    private void KillPlayersInsideSection()
    {
        if (exemptForLadderOpening || sectionBounds == null || NetworkManager == null)
            return;

        foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
        {
            NetworkObject playerObject = client.PlayerObject;
            if (playerObject == null || !sectionBounds.bounds.Contains(playerObject.transform.position))
                continue;

            PlayerFloodDeath death = playerObject.GetComponent<PlayerFloodDeath>();
            if (death != null)
                death.KillOnServer();
        }
    }

    private void OnWaterLevelChanged(float previousValue, float newValue)
    {
        ApplyWaterState(newValue);
    }

    private void ApplyWaterState(float level)
    {
        ApplyWaterVisual(level);
        SetActiveIfChanged(warningIndicator, !exemptForLadderOpening && level >= warningWaterLevel);

        if (exemptForLadderOpening)
        {
            SetActiveIfChanged(criticalIndicator, false);
            SetDoorsSealed(false);
            return;
        }

        if (!doorsSealed && level >= doorSealLevel)
            SetDoorsSealed(true);
        else if (doorsSealed && level <= Mathf.Max(0f, doorSealLevel - doorReopenHysteresis))
            SetDoorsSealed(false);

        SetActiveIfChanged(criticalIndicator, doorsSealed);
    }

    private void ApplyWaterVisual(float level)
    {
        if (waterSurface == null)
            return;

        Vector3 localPosition = waterSurface.localPosition;
        localPosition.y = Mathf.Lerp(drySurfaceLocalY, floodedSurfaceLocalY, level);
        waterSurface.localPosition = localPosition;
    }

    private void SetDoorsSealed(bool sealedState)
    {
        doorsSealed = sealedState;
        if (doors == null)
            return;

        foreach (FloodSealDoor door in doors)
        {
            if (door != null)
                door.SetSealed(sealedState);
        }
    }

    private static void SetActiveIfChanged(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active)
            target.SetActive(active);
    }
}
