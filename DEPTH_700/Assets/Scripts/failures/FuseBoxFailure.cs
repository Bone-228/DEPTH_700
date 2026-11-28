using Unity.Netcode;
using UnityEngine;

/// <summary>
/// First networked repairable fault. The server owns the fault state and
/// consumes a Fuse from the interacting player's inventory when repaired.
/// </summary>
public class FuseBoxFailure : NetworkBehaviour, IInteractable
{
    private const string RequiredItemId = "Fuse";

    [SerializeField] private bool startBroken = true;
    [SerializeField, Min(0.1f)] private float repairDistance = 3f;

    private readonly NetworkVariable<bool> isBroken = new(
        true,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public string InteractionName => gameObject.name;
    public bool IsBroken => isBroken.Value;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
            isBroken.Value = startBroken;
    }

    public void Interact(PlayerInteraction player)
    {
        if (player == null || !player.IsOwner || !IsSpawned)
            return;

        RequestRepairServerRpc();
    }

    /// <summary>Allows a future server-side failure manager to trigger this fault.</summary>
    public void SetBrokenOnServer(bool broken)
    {
        if (IsServer)
            isBroken.Value = broken;
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestRepairServerRpc(ServerRpcParams rpcParams = default)
    {
        if (!isBroken.Value)
        {
            Debug.Log($"{gameObject.name} is already repaired.", this);
            return;
        }

        ulong senderClientId = rpcParams.Receive.SenderClientId;
        if (!NetworkManager.ConnectedClients.TryGetValue(senderClientId, out NetworkClient client) ||
            client.PlayerObject == null)
            return;

        NetworkObject playerObject = client.PlayerObject;
        if (Vector3.Distance(playerObject.transform.position, transform.position) > repairDistance)
        {
            Debug.LogWarning($"{gameObject.name}: player is too far away to repair it.", this);
            return;
        }

        PlayerInventory inventory = playerObject.GetComponent<PlayerInventory>();
        if (inventory == null || !inventory.TryConsumeHeldItemOnServer(RequiredItemId))
        {
            Debug.Log($"{gameObject.name}: hold a {RequiredItemId} to repair it.", this);
            return;
        }

        isBroken.Value = false;
        Debug.Log($"{gameObject.name} repaired by client {senderClientId}.", this);
    }
}
