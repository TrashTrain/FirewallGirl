using UnityEngine;
using UnityEngine.UI;

/// <summary>디스크의 부채꼴 한 칸. 부모의 가운데를 중심으로 그리고, 보이는 모양만 눌린다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class RingSector : MaskableGraphic, ICanvasRaycastFilter
{
    public float inner, outer, center, sweep;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        int steps = Mathf.Max(2, Mathf.CeilToInt(sweep / 3));
        for (int i = 0; i <= steps; i++)
        {
            float angle = (center - sweep / 2 + sweep * i / steps) * Mathf.Deg2Rad;
            var way = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
            mesh.AddVert(way * inner, color, Vector2.zero);
            mesh.AddVert(way * outer, color, Vector2.zero);
            if (i == 0) continue;
            int n = i * 2;
            mesh.AddTriangle(n - 2, n - 1, n + 1);
            mesh.AddTriangle(n - 2, n + 1, n);
        }
    }

    public bool IsRaycastLocationValid(Vector2 screen, Camera view)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, view, out Vector2 point)) return false;
        float angle = Mathf.Atan2(point.y, point.x) * Mathf.Rad2Deg;
        return point.magnitude >= inner && point.magnitude <= outer && Mathf.Abs(Mathf.DeltaAngle(angle, center)) <= sweep / 2;
    }
}
