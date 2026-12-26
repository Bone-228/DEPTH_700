using UnityEngine;

// Keep this object and its click collider active even when the fuse is missing.
public sealed class FuseBoxSlot : MonoBehaviour, IInteractable
{
    [SerializeField] private FuseBoxFailure fuseBox;
    [SerializeField, Range(0, FuseBoxFailure.SlotCount - 1)] private int slotIndex;
    [SerializeField] private GameObject fuseVisual;

    public string InteractionName => $"Fuse slot {slotIndex + 1}";

    private void Awake()
    {
        if (fuseBox == null)
            fuseBox = GetComponentInParent<FuseBoxFailure>();
    }

    private void Update()
    {
        if (fuseBox == null || !fuseBox.IsSpawned || fuseVisual == null)
            return;

        bool visible = !fuseBox.IsSlotEmpty(slotIndex);
        if (fuseVisual.activeSelf != visible)
            fuseVisual.SetActive(visible);
    }

    public void Interact(PlayerInteraction player)
    {
        if (player != null && player.IsOwner && fuseBox != null)
            fuseBox.RequestSlotRepair(slotIndex);
    }
}
