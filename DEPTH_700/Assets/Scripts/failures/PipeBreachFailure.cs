using Unity.Netcode;
using UnityEngine;

/// <summary>Repairable pipe rupture; its broken state drives a FloodableSection.</summary>
public sealed class PipeBreachFailure : FailureObject
{
    private const string WelderItemId = "Welder";
    [SerializeField, Min(0.1f)] private float weldingDuration = 3f;

    private bool welding;
    private ulong weldingClientId;
    private float weldingTime;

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
}
