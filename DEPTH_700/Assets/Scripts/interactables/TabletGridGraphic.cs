using UnityEngine;
using UnityEngine.UI;

public class TabletGridGraphic : MaskableGraphic
{
    [SerializeField, Min(1)] private int columns = 8;
    [SerializeField, Min(1)] private int rows = 4;
    [SerializeField, Min(0.1f)] private float thickness = 1f;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();

        Rect r = rectTransform.rect;
        float half = thickness * 0.5f;

        // Вертикальные линии
        for (int i = 1; i < columns; i++)
        {
            float x = Mathf.Lerp(r.xMin, r.xMax, i / (float)columns);

            AddLine(mesh, x - half, r.yMin, x + half, r.yMax);
        }

        // Горизонтальные линии
        for (int i = 1; i < rows; i++)
        {
            float y = Mathf.Lerp(r.yMin, r.yMax, i / (float)rows);

            AddLine(mesh, r.xMin, y - half, r.xMax, y + half);
        }
    }

    private void AddLine(
        VertexHelper mesh, float x1, float y1, float x2, float y2)
    {
        int index = mesh.currentVertCount;

        mesh.AddVert(new Vector3(x1, y1, 0), color, Vector2.zero);
        mesh.AddVert(new Vector3(x1, y2, 0), color, Vector2.zero);
        mesh.AddVert(new Vector3(x2, y2, 0), color, Vector2.zero);
        mesh.AddVert(new Vector3(x2, y1, 0), color, Vector2.zero);

        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }
}