using Unity.Netcode;
using UnityEngine;

// Game pressure control. Values are normalized for the minigame.
public sealed class PressureValveFailure : FailureObject
{
    [SerializeField] private Transform repairCameraPoint;
    [SerializeField] private Transform gaugeNeedle;
    [SerializeField] private Transform valveWheel;
    [SerializeField] private bool invertWheelDrag;
    [SerializeField] private float needleMinAngle = -120f;
    [SerializeField] private float needleMaxAngle = 120f;
    [SerializeField, Min(0.01f)] private float adjustmentStep = 0.05f;

    [Header("Optional pipe consequence")]
    [SerializeField] private PipeBreachFailure pipeAtRisk;
    [SerializeField, Min(1f)] private float secondsUntilLeak = 20f;

    private readonly NetworkVariable<float> pressure = new(
        0.5f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private Quaternion needleBase;
    private Quaternion wheelBase;
    private float lastAdjustmentTime = float.NegativeInfinity;
    private float highPressureTime;
    private bool consequenceTriggered;
    public float Pressure => pressure.Value;
    public Transform WheelTransform => valveWheel;
    public bool InvertWheelDrag => invertWheelDrag;
    public float DegreesPerStep => Mathf.Max(1f, adjustmentStep * 540f);

    public bool IsWheelHit(Transform hit)
    {
        return valveWheel != null && hit != null &&
            (hit == valveWheel || hit.IsChildOf(valveWheel));
    }

    private void Awake()
    {
        if (gaugeNeedle != null) needleBase = gaugeNeedle.localRotation;
        if (valveWheel != null) wheelBase = valveWheel.localRotation;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        if (IsServer)
            ResetPressure(IsBroken);
    }

    public override void SetBrokenOnServer(bool broken)
    {
        if (!IsServer)
            return;

        if (broken != IsBroken)
            ResetPressure(broken);
        base.SetBrokenOnServer(broken);
    }

    private void ResetPressure(bool broken)
    {
        pressure.Value = broken ? (Random.value < 0.5f ? 0.2f : 0.8f) : 0.5f;
        lastAdjustmentTime = float.NegativeInfinity;
        highPressureTime = 0f;
        consequenceTriggered = false;
    }

    protected override void SendRepairRequest()
    {
        if (!IsBroken)
            return;

        if (RepairViewController.Local != null)
            RepairViewController.Local.Open(this, repairCameraPoint);
        else
            Debug.LogWarning("Add RepairViewController to the Main Camera.", this);
    }

    public void RequestAdjustment(int direction)
    {
        if (IsSpawned && IsBroken && direction != 0)
            AdjustServerRpc(direction > 0 ? 1 : -1);
    }

    [ServerRpc(RequireOwnership = false)]
    private void AdjustServerRpc(int direction, ServerRpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        if (!TryGetRepairingPlayer(clientId, out NetworkObject player))
            return;

        if (Time.time - lastAdjustmentTime < 0.08f || (direction != 1 && direction != -1))
            return;

        lastAdjustmentTime = Time.time;
        pressure.Value = Mathf.Clamp01(pressure.Value + direction * adjustmentStep);
        if (Mathf.Abs(pressure.Value - 0.5f) <= 0.0501f)
            CompleteRepairOnServer(clientId);
    }

    private void Update()
    {
        if (!IsSpawned)
            return;

        if (IsServer && IsBroken && pipeAtRisk != null && pipeAtRisk.IsSpawned && !consequenceTriggered)
        {
            if (pressure.Value >= 0.7f)
            {
                highPressureTime += Time.deltaTime;
                if (highPressureTime >= secondsUntilLeak)
                {
                    if (!pipeAtRisk.IsBroken)
                        pipeAtRisk.SetBrokenOnServer(true);
                    consequenceTriggered = true;
                }
            }
            else
                highPressureTime = 0f;
        }

        if (gaugeNeedle != null)
            gaugeNeedle.localRotation = needleBase * Quaternion.AngleAxis(
                Mathf.Lerp(needleMinAngle, needleMaxAngle, pressure.Value), Vector3.forward);
        if (valveWheel != null)
            valveWheel.localRotation = wheelBase * Quaternion.AngleAxis(
                (pressure.Value - 0.5f) * 540f, Vector3.forward);
    }
}
