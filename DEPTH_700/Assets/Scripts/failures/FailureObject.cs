using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Shared network state, player checks, and held-item requirement for failures.
/// Concrete failures provide the network repair request entry point.
/// </summary>
public abstract class FailureObject : NetworkBehaviour, IInteractable
{
    [SerializeField] private bool startBroken = true;
    [SerializeField, Min(0.1f)] private float repairDistance = 3f;
    [SerializeField] private string requiredItemId = "Fuse";
    [SerializeField, Min(0f)] private float damagePerSecond = 0.5f;

    private readonly NetworkVariable<bool> isBroken = new(
        true,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public string InteractionName => gameObject.name;
    public bool IsBroken => isBroken.Value;
    public float DamagePerSecond => damagePerSecond;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
            isBroken.Value = startBroken;
    }

    public void Interact(PlayerInteraction player)
    {
        if (player == null || !player.IsOwner || !IsSpawned)
            return;

        SendRepairRequest();
    }

    /// <summary>Allows a server-side manager to activate or clear this failure.</summary>
    public virtual void SetBrokenOnServer(bool broken)
    {
        if (IsServer)
            isBroken.Value = broken;
    }

    /// <summary>
    /// Confirms that the RPC sender has a spawned player object, is close enough,
    /// and this failure is still active.
    /// </summary>
    protected bool TryGetRepairingPlayer(ulong senderClientId, out NetworkObject playerObject)
    {
        playerObject = null;

        if (!IsServer || !isBroken.Value)
        {
            if (IsServer)
                Debug.Log($"{gameObject.name} is already repaired.", this);
            return false;
        }

        if (!NetworkManager.ConnectedClients.TryGetValue(senderClientId, out NetworkClient client) ||
            client.PlayerObject == null)
            return false;

        playerObject = client.PlayerObject;
        if (Vector3.Distance(playerObject.transform.position, transform.position) <= repairDistance)
            return true;

        Debug.LogWarning($"{gameObject.name}: player is too far away to repair it.", this);
        playerObject = null;
        return false;
    }

    /// <summary>Marks this failure repaired after its specific repair action succeeds.</summary>
    protected void CompleteRepairOnServer(ulong senderClientId)
    {
        if (!IsServer || !isBroken.Value)
            return;

        isBroken.Value = false;
        Debug.Log($"{gameObject.name} repaired by client {senderClientId}.", this);
    }

    /// <summary>
    /// Shared server repair flow. Leave Required Item Id empty for a failure
    /// that does not consume an item.
    /// </summary>
    protected bool TryRepairOnServer(ulong senderClientId)
    {
        if (!TryGetRepairingPlayer(senderClientId, out NetworkObject playerObject))
            return false;

        string itemId = GetRequiredItemId();
        if (!string.IsNullOrWhiteSpace(itemId))
        {
            PlayerInventory inventory = playerObject.GetComponent<PlayerInventory>();
            if (inventory == null || !inventory.TryConsumeHeldItemOnServer(itemId))
            {
                Debug.Log($"{gameObject.name}: hold a {itemId} to repair it.", this);
                return false;
            }
        }

        CompleteRepairOnServer(senderClientId);
        return true;
    }

    protected virtual string GetRequiredItemId() => requiredItemId;

    protected abstract void SendRepairRequest();
}
