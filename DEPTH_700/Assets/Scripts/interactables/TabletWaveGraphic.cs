using UnityEngine;
using UnityEngine.UI;

public sealed class TabletWaveGraphic : MaskableGraphic
{
    private float phase;

    public void SetPhase(float value)
    {
        if (Mathf.Approximately(phase, value))
            return;
        phase = value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        const int steps = 160;
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float x = Mathf.Lerp(r.xMin, r.xMax, t);
            float y = r.center.y + Mathf.Sin(t * Mathf.PI * 4f + (phase - 0.5f) * Mathf.PI * 2f) * r.height * 0.32f;
            int n = mesh.currentVertCount;
            mesh.AddVert(new Vector3(x - 1.5f, y - 1.5f), color, Vector2.zero);
            mesh.AddVert(new Vector3(x - 1.5f, y + 1.5f), color, Vector2.zero);
            mesh.AddVert(new Vector3(x + 1.5f, y + 1.5f), color, Vector2.zero);
            mesh.AddVert(new Vector3(x + 1.5f, y - 1.5f), color, Vector2.zero);
            mesh.AddTriangle(n, n + 1, n + 2);
            mesh.AddTriangle(n, n + 2, n + 3);
        }
    }
}
