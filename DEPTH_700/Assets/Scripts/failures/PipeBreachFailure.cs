using Unity.Netcode;
using UnityEngine;

/// <summary>Repairable pipe rupture; its broken state drives a FloodableSection.</summary>
public sealed class PipeBreachFailure : FailureObject
{
    [SerializeField] private GameObject intactVisual;
    [SerializeField] private GameObject brokenVisual;
    [SerializeField] private GameObject leakEffect;

    private bool visualStateInitialized;
    private bool lastBrokenState;

    private void Update()
    {
        if (!IsSpawned)
            return;

        bool broken = IsBroken;
        if (visualStateInitialized && broken == lastBrokenState)
            return;

        visualStateInitialized = true;
        lastBrokenState = broken;
        SetActiveIfChanged(intactVisual, !broken);
        SetActiveIfChanged(brokenVisual, broken);
        SetActiveIfChanged(leakEffect, broken);
    }

    protected override void SendRepairRequest()
    {
        RequestRepairServerRpc();
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestRepairServerRpc(ServerRpcParams rpcParams = default)
    {
        TryRepairOnServer(rpcParams.Receive.SenderClientId);
    }

    private static void SetActiveIfChanged(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active)
            target.SetActive(active);
    }
}
