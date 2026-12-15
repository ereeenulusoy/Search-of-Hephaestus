using UnityEngine;
using UnityEngine.UI;

// A chamfered brass bezel with a recessed enamel face, drawn at canvas resolution.
public sealed class ForgePlate : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        Octagon(mesh, r, 0, 14, new Color32(26, 16, 13, 240));
        Octagon(mesh, r, 2, 13, new Color32(147, 81, 40, 255));
        Octagon(mesh, r, 4, 12, new Color32(247, 192, 106, 255));
        Octagon(mesh, r, 5, 11, new Color32(43, 34, 29, 255));
        Octagon(mesh, r, 8, 10, new Color32(86, 63, 44, 255));
        Octagon(mesh, r, 9, 9, new Color32(18, 31, 36, 255));
        foreach (int side in new[] {-1, 1})
        {
            float x = r.center.x + side * (r.width * .5f - 15);
            Rect rivet = new Rect(x - 3, r.center.y - 3, 6, 6);
            Octagon(mesh, rivet, 0, 2, new Color32(153, 98, 52, 255));
            Octagon(mesh, rivet, 1, 1, new Color32(250, 198, 128, 255));
        }
    }

    private static void Octagon(VertexHelper mesh, Rect rect, float inset, float cut, Color32 color)
    {
        float l = rect.xMin + inset, r = rect.xMax - inset;
        float b = rect.yMin + inset, t = rect.yMax - inset;
        int first = mesh.currentVertCount;
        void Vertex(float x, float y) => mesh.AddVert(new Vector3(x, y), color, Vector2.zero);
        Vertex(l, b + cut); Vertex(l, t - cut); Vertex(l + cut, t); Vertex(r - cut, t);
        Vertex(r, t - cut); Vertex(r, b + cut); Vertex(r - cut, b); Vertex(l + cut, b);
        for (int i = 1; i <= 6; i++) mesh.AddTriangle(first, first + i, first + i + 1);
    }
}
