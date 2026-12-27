using UnityEngine;
using UnityEngine.UI;

public sealed class HudReticleGraphic : MaskableGraphic
{
    [SerializeField] private Color ringTrack = new(.56f, .67f, .68f, .55f);
    [SerializeField] private Color ringFill = new(1f, .68f, .32f, 1f);

    private bool showRing;
    private float progress;

    public void SetHold(bool visible, float value)
    {
        value = Mathf.Clamp01(value);
        if (showRing == visible && Mathf.Approximately(progress, value)) return;
        showRing = visible;
        progress = value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Vector2 center = rectTransform.rect.center;
        Quad(mesh, center.x - 10, center.y - .6f, center.x + 10, center.y + .6f, color);
        Quad(mesh, center.x - .6f, center.y - 10, center.x + .6f, center.y + 10, color);
        if (!showRing) return;

        Arc(mesh, center, 1f, ringTrack);
        if (progress > 0f) Arc(mesh, center, progress, ringFill);
    }

    private static void Arc(VertexHelper mesh, Vector2 center, float amount, Color tint)
    {
        const int steps = 96;
        const float inner = 27f;
        const float outer = 29f;
        int segments = Mathf.CeilToInt(amount * steps);
        for (int i = 0; i < segments; i++)
        {
            float start = i / (float)steps;
            float end = Mathf.Min((i + 1f) / steps, amount);
            float a = Mathf.PI * .5f - start * Mathf.PI * 2f;
            float b = Mathf.PI * .5f - end * Mathf.PI * 2f;
            Vector2 da = new(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 db = new(Mathf.Cos(b), Mathf.Sin(b));
            int n = mesh.currentVertCount;
            mesh.AddVert(center + da * inner, tint, Vector2.zero);
            mesh.AddVert(center + da * outer, tint, Vector2.zero);
            mesh.AddVert(center + db * outer, tint, Vector2.zero);
            mesh.AddVert(center + db * inner, tint, Vector2.zero);
            mesh.AddTriangle(n, n+1, n+2);
            mesh.AddTriangle(n, n+2, n+3);
        }
    }

    private static void Quad(VertexHelper m, float x1, float y1, float x2, float y2, Color c)
    {
        int n = m.currentVertCount;
        m.AddVert(new Vector3(x1,y1), c, Vector2.zero);
        m.AddVert(new Vector3(x1,y2), c, Vector2.zero);
        m.AddVert(new Vector3(x2,y2), c, Vector2.zero);
        m.AddVert(new Vector3(x2,y1), c, Vector2.zero);
        m.AddTriangle(n,n+1,n+2);
        m.AddTriangle(n,n+2,n+3);
    }
}

