using Unity.Netcode;
using UnityEngine;

// Fictional cooling calibration for the game.
public sealed class CoolingFailure : FailureObject
{
    [SerializeField] private string tabletItemId = "DiagnosticTablet";
    [SerializeField, Range(0.01f, 0.1f)] private float matchTolerance = 0.035f;
    [SerializeField, Min(0f)] private float heatingPerSecond = 0.01f;
    [SerializeField, Min(0f)] private float coolingPerSecond = 0.02f;

    private readonly NetworkVariable<float> referenceOffset = new(
        0.5f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<float> temperature = new(
        0.25f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private float simulationTime;

    public float ReferenceOffset => referenceOffset.Value;
    public float Temperature => temperature.Value;
    public float MatchTolerance => matchTolerance;
    public string TabletItemId => tabletItemId;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        if (IsServer)
        {
            referenceOffset.Value = Random.Range(0.12f, 0.88f);
            temperature.Value = 0.25f;
        }
    }

    public override void SetBrokenOnServer(bool broken)
    {
        if (!IsServer)
            return;

        if (broken && !IsBroken)
            referenceOffset.Value = Random.Range(0.12f, 0.88f);
        base.SetBrokenOnServer(broken);
    }

    protected override void SendRepairRequest()
    {
        if (IsSpawned && IsBroken)
            OpenRequestServerRpc();
    }

    [ServerRpc(RequireOwnership = false)]
    private void OpenRequestServerRpc(ServerRpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        if (!TryGetRepairingPlayer(clientId, out NetworkObject player))
            return;

        PlayerInventory inventory = player.GetComponent<PlayerInventory>();
        if (inventory == null || !inventory.IsHoldingItemOnServer(tabletItemId))
        {
            TabletRequiredClientRpc(TargetClient(clientId));
            return;
        }

        OpenViewClientRpc(TargetClient(clientId));
    }

    private static ClientRpcParams TargetClient(ulong clientId)
    {
        return new ClientRpcParams
        {
            Send = new ClientRpcSendParams { TargetClientIds = new[] { clientId } }
        };
    }

    [ClientRpc]
    private void TabletRequiredClientRpc(ClientRpcParams rpcParams = default)
    {
        Debug.Log($"Hold {tabletItemId} to calibrate cooling.", this);
    }

    [ClientRpc]
    private void OpenViewClientRpc(ClientRpcParams rpcParams = default)
    {
        if (IsBroken && RepairViewController.Local != null)
            RepairViewController.Local.Open(this, null);
    }

    public void RequestCalibration(float offset)
    {
        if (IsSpawned && IsBroken)
            CalibrateServerRpc(offset);
    }

    [ServerRpc(RequireOwnership = false)]
    private void CalibrateServerRpc(float offset, ServerRpcParams rpcParams = default)
    {
        if (float.IsNaN(offset) || float.IsInfinity(offset) || offset < 0f || offset > 1f)
            return;

        ulong clientId = rpcParams.Receive.SenderClientId;
        if (!TryGetRepairingPlayer(clientId, out NetworkObject player))
            return;

        PlayerInventory inventory = player.GetComponent<PlayerInventory>();
        if (inventory == null || !inventory.IsHoldingItemOnServer(tabletItemId))
            return;

        if (Mathf.Abs(offset - referenceOffset.Value) <= matchTolerance)
            CompleteRepairOnServer(clientId);
    }

    private void Update()
    {
        if (!IsServer || !IsSpawned)
            return;

        simulationTime += Time.deltaTime;
        if (simulationTime < 0.25f)
            return;

        float delta = simulationTime;
        simulationTime = 0f;
        float rate = IsBroken ? heatingPerSecond : -coolingPerSecond;
        temperature.Value = Mathf.Clamp01(temperature.Value + rate * delta);
    }
}
