using Unity.Netcode;

/// <summary>
/// First networked repairable fault. The server owns the fault state and
/// consumes a Fuse from the interacting player's inventory when repaired.
/// </summary>
public class FuseBoxFailure : FailureObject
{
    protected override void SendRepairRequest()
    {
        RequestRepairServerRpc();
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestRepairServerRpc(ServerRpcParams rpcParams = default)
    {
        ulong senderClientId = rpcParams.Receive.SenderClientId;
        TryRepairOnServer(senderClientId);
    }
}
