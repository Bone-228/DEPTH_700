using UnityEngine;

// Put this on each clickable collider under the PumpFailure object.
public sealed class PumpRepairPart : MonoBehaviour
{
    public enum PartType { Bolt, Panel, Socket, BrokenGear }

    [SerializeField] private PartType type;
    [SerializeField, Range(0, 3)] private int boltIndex;
    [SerializeField] private PumpFailure pump;

    private void Awake()
    {
        if (pump == null)
            pump = GetComponentInParent<PumpFailure>();
    }

    public void RequestRepair()
    {
        if (pump != null)
            pump.RequestPart(type, boltIndex);
    }

    public bool BelongsTo(PumpFailure target) => pump == target;
}
