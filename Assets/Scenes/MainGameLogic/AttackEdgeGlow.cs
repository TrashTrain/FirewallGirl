using UnityEngine;
using UnityEngine.UI;

/// <summary>전투 Canvas의 가장자리만 잠시 붉게 밝힌다. 클릭과 드래그는 통과한다.</summary>
public sealed class AttackEdgeGlow : Graphic
{
    public static void Flash(EnemyUIController source)
    {
        Canvas canvas = source.GetComponentInParent<Canvas>()?.rootCanvas;
        if (!canvas) return;

        var glow = canvas.GetComponentInChildren<AttackEdgeGlow>(true);
        if (!glow)
        {
            var go = new GameObject("AttackEdgeGlow", typeof(RectTransform), typeof(CanvasRenderer));
            go.layer = canvas.gameObject.layer;
            go.transform.SetParent(canvas.transform, false);
            glow = go.AddComponent<AttackEdgeGlow>();
            glow.raycastTarget = false;
            glow.color = new Color(1f, 0.055f, 0.075f, 0.58f);
            var area = glow.rectTransform;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = area.offsetMax = Vector2.zero;
        }

        glow.transform.SetAsLastSibling();
        glow.canvasRenderer.SetAlpha(1f);
        glow.CrossFadeAlpha(0f, 0.30f, true);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        float width = Mathf.Min(r.width, r.height) * 0.15f;
        if (width <= 0f) return;

        Vector2 bl = r.min, tr = r.max;
        Vector2 tl = new Vector2(bl.x, tr.y), br = new Vector2(tr.x, bl.y);
        Edge(bl, tl, Vector2.right);
        Edge(tl, tr, Vector2.down);
        Edge(tr, br, Vector2.left);
        Edge(br, bl, Vector2.up);

        // 네 변의 그라데이션이 모서리에서 자연스럽게 겹친다.
        void Edge(Vector2 a, Vector2 b, Vector2 inward)
        {
            const int steps = 8;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                Vector2 offset = inward * (width * t);
                Color tint = color;
                tint.a *= (1f - t) * (1f - t);
                int n = mesh.currentVertCount;
                mesh.AddVert(a + offset, tint, Vector2.zero);
                mesh.AddVert(b + offset, tint, Vector2.zero);
                if (i == 0) continue;
                mesh.AddTriangle(n - 2, n - 1, n);
                mesh.AddTriangle(n, n - 1, n + 1);
            }
        }
    }
}
