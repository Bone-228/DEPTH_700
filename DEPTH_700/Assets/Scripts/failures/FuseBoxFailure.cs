using Unity.Netcode;
using UnityEngine;

/// <summary>
/// First networked repairable fault. The server owns the fault state and
/// consumes a Fuse from the interacting player's inventory when repaired.
/// </summary>
public class FuseBoxFailure : FailureObject
{
    public const int SlotCount = 6;

    private readonly NetworkVariable<int> brokenSlot = new(
        -1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public bool HasPower => IsSpawned && !IsBroken;
    public bool IsSlotEmpty(int index) => IsBroken && index == brokenSlot.Value;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        if (IsServer)
            brokenSlot.Value = IsBroken ? Random.Range(0, SlotCount) : -1;
    }

    public override void SetBrokenOnServer(bool broken)
    {
        if (!IsServer)
            return;

        if (broken && !IsBroken)
            brokenSlot.Value = Random.Range(0, SlotCount);
        else if (!broken)
            brokenSlot.Value = -1;

        base.SetBrokenOnServer(broken);
    }

    protected override void SendRepairRequest()
    {
        Debug.Log("Select the empty fuse slot to repair this box.", this);
    }

    public void RequestSlotRepair(int index)
    {
        if (IsSpawned && IsSlotEmpty(index))
            RequestRepairServerRpc(index);
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestRepairServerRpc(int index, ServerRpcParams rpcParams = default)
    {
        ulong senderClientId = rpcParams.Receive.SenderClientId;
        if (!IsSlotEmpty(index))
            return;

        if (TryRepairOnServer(senderClientId))
            brokenSlot.Value = -1;
    }
}
