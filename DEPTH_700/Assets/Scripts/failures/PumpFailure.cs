using Unity.Netcode;
using UnityEngine;

public sealed class PumpFailure : FailureObject
{
    [SerializeField] private Transform repairCameraPoint;
    [SerializeField] private GameObject[] bolts = new GameObject[4];
    [SerializeField] private GameObject frontPanel;
    [SerializeField] private GameObject brokenGear;
    [SerializeField] private GameObject installedGear;
    [SerializeField] private string wrenchItemId = "Wrench";
    [SerializeField] private string gearItemId = "Gear";

    private readonly NetworkVariable<int> removedBolts = new(
        0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<bool> panelRemoved = new(
        false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<bool> brokenGearRemoved = new(
        false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    protected override void SendRepairRequest()
    {
        if (!IsBroken)
            return;

        if (RepairViewController.Local != null)
            RepairViewController.Local.Open(this, repairCameraPoint);
        else
            Debug.LogWarning("Add RepairViewController to the Main Camera.", this);
    }

    public override void SetBrokenOnServer(bool broken)
    {
        if (!IsServer)
            return;

        if (broken && !IsBroken)
        {
            removedBolts.Value = 0;
            panelRemoved.Value = false;
            brokenGearRemoved.Value = false;
        }

        base.SetBrokenOnServer(broken);
    }

    public void RequestPart(PumpRepairPart.PartType type, int index)
    {
        if (IsSpawned && IsBroken)
            RepairPartServerRpc((int)type, index);
    }

    [ServerRpc(RequireOwnership = false)]
    private void RepairPartServerRpc(int type, int index, ServerRpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        if (!TryGetRepairingPlayer(clientId, out NetworkObject player))
            return;

        PlayerInventory inventory = player.GetComponent<PlayerInventory>();
        if (inventory == null)
            return;

        if (type == (int)PumpRepairPart.PartType.Bolt)
        {
            if (panelRemoved.Value || index < 0 || index >= 4)
                return;

            if (!inventory.IsHoldingItemOnServer(wrenchItemId))
            {
                Debug.Log($"Hold {wrenchItemId} to remove a bolt.", this);
                return;
            }

            removedBolts.Value |= 1 << index;
        }
        else if (type == (int)PumpRepairPart.PartType.Panel)
        {
            if (removedBolts.Value == 15)
                panelRemoved.Value = true;
        }
        else if (type == (int)PumpRepairPart.PartType.BrokenGear)
        {
            if (panelRemoved.Value)
                brokenGearRemoved.Value = true;
        }
        else if (type == (int)PumpRepairPart.PartType.Socket)
        {
            if (!panelRemoved.Value || !brokenGearRemoved.Value)
                return;

            if (!inventory.TryConsumeHeldItemOnServer(gearItemId))
            {
                Debug.Log($"Hold {gearItemId} to install it.", this);
                return;
            }

            CompleteRepairOnServer(clientId);
        }
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        ApplyVisuals();
    }

    private void Update()
    {
        if (IsSpawned)
            ApplyVisuals();
    }

    private void ApplyVisuals()
    {
        // After repair, the cover is back on and the replacement gear is inside.
        bool broken = IsBroken;
        if (bolts != null)
        {
            for (int i = 0; i < bolts.Length; i++)
                SetVisible(bolts[i], !broken || (removedBolts.Value & (1 << i)) == 0);
        }

        SetVisible(frontPanel, !broken || !panelRemoved.Value);
        SetVisible(brokenGear, broken && !brokenGearRemoved.Value);
        SetVisible(installedGear, !broken);
    }

    private static void SetVisible(GameObject target, bool visible)
    {
        if (target != null && target.activeSelf != visible)
            target.SetActive(visible);
    }
}
