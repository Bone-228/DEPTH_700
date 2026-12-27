using Unity.Netcode;
using UnityEngine;

/// <summary>Repairable pipe rupture; its broken state drives a FloodableSection.</summary>
public sealed class PipeBreachFailure : FailureObject
{
    public const string WelderItemId = "Welder";
    [SerializeField, Min(0.1f)] private float weldingDuration = 3f;

    public float WeldingDuration => weldingDuration;

    [Header("Pipe visuals")]
    [SerializeField] private GameObject intactVisual;
    [SerializeField] private GameObject brokenVisual;

    private bool welding;
    private ulong weldingClientId;
    private float weldingTime;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        ApplyPipeVisuals();
    }

    protected override void SendRepairRequest()
    {
        RequestRepairServerRpc();
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestRepairServerRpc(ServerRpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        if (welding || !CanWeldOnServer(clientId))
            return;

        welding = true;
        weldingClientId = clientId;
        weldingTime = 0f;
    }

    public void RequestStopWelding()
    {
        if (IsSpawned)
            StopWeldingServerRpc();
    }

    [ServerRpc(RequireOwnership = false)]
    private void StopWeldingServerRpc(ServerRpcParams rpcParams = default)
    {
        if (welding && weldingClientId == rpcParams.Receive.SenderClientId)
            ResetWelding();
    }

    private void Update()
    {
        if (IsSpawned)
            ApplyPipeVisuals();

        if (!IsServer || !IsSpawned || !welding)
            return;

        if (!CanWeldOnServer(weldingClientId))
        {
            ResetWelding();
            return;
        }

        weldingTime += Time.deltaTime;
        if (weldingTime >= weldingDuration)
        {
            CompleteRepairOnServer(weldingClientId);
            ResetWelding();
        }
    }

    private bool CanWeldOnServer(ulong clientId)
    {
        if (!TryGetRepairingPlayer(clientId, out NetworkObject player))
            return false;

        PlayerInventory inventory = player.GetComponent<PlayerInventory>();
        if (inventory != null && inventory.IsHoldingItemOnServer(WelderItemId))
            return true;

        if (!welding)
            Debug.Log($"{name}: hold a {WelderItemId} to weld the pipe.", this);
        return false;
    }

    private void ResetWelding()
    {
        welding = false;
        weldingTime = 0f;
    }

    private void ApplyPipeVisuals()
    {
        SetVisual(intactVisual, !IsBroken);
        SetVisual(brokenVisual, IsBroken);
    }

    private void SetVisual(GameObject visual, bool visible)
    {
        // Never disable the network root or one of its parents.
        if (visual == null || visual == gameObject || transform.IsChildOf(visual.transform))
            return;

        if (visual.activeSelf != visible)
            visual.SetActive(visible);
    }
}


