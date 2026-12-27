using UnityEngine;

// Local visual copy only. The networked pickup stays in the player's hands.
public sealed class CoolingTabletView
{
    private readonly GameObject rig;
    private readonly WorldPickup source;
    private readonly CoolingFailure cooling;
    private readonly Renderer[] sourceRenderers;
    private readonly bool[] previousHidden;
    private readonly Canvas[] sourceCanvases;
    private readonly bool[] previousCanvasEnabled;
    private readonly CoolingTabletCanvas tabletCanvas;
    private readonly Vector3 destination;
    private readonly Quaternion destinationRotation;
    private readonly float viewScale;
    private bool disposed;

    public bool IsValid => !disposed && source != null && source.IsSpawned && source.IsHeld && cooling != null && tabletCanvas != null;

    public CoolingTabletView(Camera camera, WorldPickup source, DiagnosticTabletScreen anchor,
        CoolingFailure cooling, Vector3 position, Vector3 angles, float scale)
    {
        this.source = source;
        this.cooling = cooling;
        destination = position;
        destinationRotation = Quaternion.Euler(angles);
        viewScale = scale;

        rig = new GameObject("Local Cooling Tablet");
        rig.transform.SetParent(camera.transform, false);
        CopyMeshes(source.transform, anchor.transform, rig.transform);

        CoolingTabletCanvas original = source.GetComponentInChildren<CoolingTabletCanvas>(true);
        Transform originalTransform = original.transform;
        GameObject screenCopy = Object.Instantiate(original.gameObject, rig.transform, false);
        Transform copyTransform = screenCopy.transform;
        copyTransform.localPosition = anchor.transform.InverseTransformPoint(originalTransform.position);
        copyTransform.localRotation = Quaternion.Inverse(anchor.transform.rotation) * originalTransform.rotation;
        Vector3 a = anchor.transform.lossyScale;
        Vector3 s = originalTransform.lossyScale;
        copyTransform.localScale = new Vector3(s.x / a.x, s.y / a.y, s.z / a.z);
        screenCopy.SetActive(true);
        foreach (Canvas canvas in screenCopy.GetComponentsInChildren<Canvas>(true))
        {
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            canvas.enabled = true;
        }
        tabletCanvas = screenCopy.GetComponent<CoolingTabletCanvas>();
        tabletCanvas.Initialize(camera);

        sourceRenderers = source.GetComponentsInChildren<Renderer>(true);
        previousHidden = new bool[sourceRenderers.Length];
        for (int i = 0; i < sourceRenderers.Length; i++)
        {
            previousHidden[i] = sourceRenderers[i].forceRenderingOff;
            sourceRenderers[i].forceRenderingOff = true;
        }
        sourceCanvases = source.GetComponentsInChildren<Canvas>(true);
        previousCanvasEnabled = new bool[sourceCanvases.Length];
        for (int i = 0; i < sourceCanvases.Length; i++)
        {
            previousCanvasEnabled[i] = sourceCanvases[i].enabled;
            sourceCanvases[i].enabled = false;
        }
        SetProgress(0f);
    }

    public void SetProgress(float t)
    {
        t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        rig.transform.localPosition = Vector3.Lerp(destination + new Vector3(0f, -0.45f, 0.12f), destination, t);
        rig.transform.localRotation = Quaternion.Slerp(
            destinationRotation * Quaternion.Euler(22f, 0f, -10f), destinationRotation, t);
        rig.transform.localScale = Vector3.one * viewScale;
    }

    public void Refresh()
    {
        if (IsValid)
            tabletCanvas.Refresh(cooling);
    }

    private static void CopyMeshes(Transform source, Transform anchor, Transform parent)
    {
        foreach (MeshRenderer renderer in source.GetComponentsInChildren<MeshRenderer>(true))
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null || !renderer.gameObject.activeInHierarchy)
                continue;

            GameObject copy = new(renderer.name, typeof(MeshFilter), typeof(MeshRenderer));
            Transform t = copy.transform;
            t.SetParent(parent, false);
            t.localPosition = anchor.InverseTransformPoint(renderer.transform.position);
            t.localRotation = Quaternion.Inverse(anchor.rotation) * renderer.transform.rotation;
            Vector3 a = anchor.lossyScale;
            Vector3 s = renderer.transform.lossyScale;
            t.localScale = new Vector3(s.x / a.x, s.y / a.y, s.z / a.z);
            copy.GetComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            copy.GetComponent<MeshRenderer>().sharedMaterials = renderer.sharedMaterials;
        }
    }

    public void Dispose()
    {
        if (disposed)
            return;
        disposed = true;
        for (int i = 0; i < sourceRenderers.Length; i++)
            if (sourceRenderers[i] != null) sourceRenderers[i].forceRenderingOff = previousHidden[i];
        for (int i = 0; i < sourceCanvases.Length; i++)
            if (sourceCanvases[i] != null) sourceCanvases[i].enabled = previousCanvasEnabled[i];
        if (rig != null) Object.Destroy(rig);
    }
}

