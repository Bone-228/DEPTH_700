using UnityEngine;

/// <summary>Local visual and collision barrier used when a flooded section seals.</summary>
public sealed class FloodSealDoor : MonoBehaviour
{
    [SerializeField] private GameObject sealedDoorVisual;
    [SerializeField] private Collider sealedDoorCollider;

    public void SetSealed(bool sealedState)
    {
        if (sealedDoorVisual != null && sealedDoorVisual.activeSelf != sealedState)
            sealedDoorVisual.SetActive(sealedState);

        if (sealedDoorCollider != null && sealedDoorCollider.enabled != sealedState)
            sealedDoorCollider.enabled = sealedState;
    }
}
