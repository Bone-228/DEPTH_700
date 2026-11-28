using Unity.Netcode;
using UnityEngine;
/// <summary>
/// First networked repairable fault. The server owns the fault state and
/// consumes a Fuse from the interacting player's inventory when repaired.
/// </summary>
public class FuseBoxFailure : FailureObject
{
    private const string RequiredItemId = "Fuse";

    protected override void SendRepairRequest()
    {
        RequestRepairServerRpc();
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestRepairServerRpc(ServerRpcParams rpcParams = default)
    {
        ulong senderClientId = rpcParams.Receive.SenderClientId;
        if (!TryGetRepairingPlayer(senderClientId, out NetworkObject playerObject))
            return;

        PlayerInventory inventory = playerObject.GetComponent<PlayerInventory>();
        if (inventory == null || !inventory.TryConsumeHeldItemOnServer(RequiredItemId))
        {
            Debug.Log($"{gameObject.name}: hold a {RequiredItemId} to repair it.", this);
            return;
        }

        CompleteRepairOnServer(senderClientId);
    }
}
