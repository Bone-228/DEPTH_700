using UnityEngine;
using UnityEngine.Events;

// Place on an always-active object. Only presentation objects are switched off.
public sealed class ElectricalConsumer : MonoBehaviour
{
    [SerializeField] private FuseBoxFailure fuseBox;
    [SerializeField] private Light[] lights;
    [SerializeField] private GameObject[] poweredVisuals;
    [SerializeField] private UnityEvent<bool> onPowerChanged;

    public bool HasPower => fuseBox != null && fuseBox.HasPower;

    private bool initialized;
    private bool previousPower;

    private void OnEnable()
    {
        initialized = false;
        ApplyPower();
    }

    private void Update()
    {
        ApplyPower();
    }

    private void ApplyPower()
    {
        bool powered = HasPower;
        if (initialized && powered == previousPower)
            return;

        initialized = true;
        previousPower = powered;

        if (lights != null)
            foreach (Light lightSource in lights)
                if (lightSource != null)
                    lightSource.enabled = powered;

        if (poweredVisuals != null)
            foreach (GameObject visual in poweredVisuals)
                if (visual != null && visual != gameObject && !transform.IsChildOf(visual.transform))
                    visual.SetActive(powered);

        onPowerChanged?.Invoke(powered);
    }
}
