using System.Collections.Generic;
using UnityEngine;

/// <summary>행동 결과가 확정될 때 대상의 전투 좌표에 짧은 상태 표시를 그린다.</summary>
public sealed class StatusPulse : MonoBehaviour
{
    enum Kind { Power, Guard, Heal, Weaken }
    const float Duration = .48f;
    readonly List<Vector3> vertices = new(640);
    readonly List<Color32> colors = new(640);
    readonly List<int> triangles = new(960);
    Mesh mesh;
    Kind kind;
    Color tint;
    float start;

    public static void Power(Virus target) => Play(target, Kind.Power, new Color32(255, 178, 22, 255));
    public static void Guard(Virus target) => Play(target, Kind.Guard, new Color32(39, 202, 255, 255));
    public static void Heal(Virus target) => Play(target, Kind.Heal, new Color32(29, 246, 157, 255));
    public static void Weaken(Component target) => Play(target, Kind.Weaken, new Color32(255, 47, 112, 255));

    static void Play(Component target, Kind type, Color color)
    {
        if (!target || !target.gameObject.activeInHierarchy || !target.TryGetComponent(out SpriteRenderer body)
            || !body.enabled || !body.sharedMaterial) return;
        GameAudio.Play(type switch { Kind.Power => "buff", Kind.Guard => "guard", Kind.Heal => "heal", _ => "debuff" });
        var go = new GameObject("Status " + type, typeof(MeshFilter), typeof(MeshRenderer));
        go.layer = body.gameObject.layer;
        go.transform.SetParent(body.transform, false);
        var layer = go.GetComponent<MeshRenderer>();
        layer.sortingLayerID = body.sortingLayerID;
        layer.sortingOrder = Mathf.Max(body.sortingOrder + 6, 5); // 뒤쪽에 선 적의 표시도 HUD 앞에 나온다.
        layer.sharedMaterial = body.sharedMaterial;
        var pulse = go.AddComponent<StatusPulse>();
        pulse.mesh = new Mesh { name = "Status pulse" };
        pulse.mesh.MarkDynamic();
        go.GetComponent<MeshFilter>().sharedMesh = pulse.mesh;
        pulse.kind = type;
        pulse.tint = color;
        pulse.start = Time.time;
        pulse.Draw(0f);
        Destroy(go, Duration);
    }

    void OnDestroy()
    {
        if (mesh) Destroy(mesh);
    }

    void Update() => Draw(Mathf.Clamp01((Time.time - start) / Duration));

    void Draw(float t)
    {
        vertices.Clear();
        colors.Clear();
        triangles.Clear();
        float fade = 1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.54f, 1f, t));
        float rise = 1f - (1f - t) * (1f - t);
        float sign = kind == Kind.Weaken ? -1f : 1f;
        Color edge = tint, core = Color.Lerp(tint, Color.white, .86f);
        edge.a = core.a = fade;
        Color glow = edge;
        glow.a *= .22f;

        // 강화는 바닥에서 올라오고 약화는 머리 위에서 아래로 스캔한다.
        float radius = .34f + .48f * (1f - Mathf.Pow(1f - t, 5));
        float level = sign * (-.57f + .28f * rise);
        for (int i = 0; i < 48; i++)
        {
            float angle = (i + t * 9 * sign) * Mathf.PI / 24;
            float next = angle + Mathf.PI / 24;
            Vector2 a = new Vector2(Mathf.Cos(angle) * radius, level + .15f * Mathf.Sin(angle));
            Vector2 b = new Vector2(Mathf.Cos(next) * radius, level + .15f * Mathf.Sin(next));
            Line(a, b, .054f, glow);
            if (i % 8 < 6) Line(a, b, .015f, i % 8 < 2 ? core : edge);
            if (i % 4 == 0)
            {
                Vector2 ray = Vector2.up * (sign * (.25f + .44f * Mathf.Abs(Mathf.Cos(angle * 3))) * fade);
                Line(a, a + ray, .042f, glow);
                Line(a, a + ray * .58f, .008f, edge);
            }
        }

        // 얼굴과 손이 보이도록 아이콘을 양옆에 배치한다.
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 center = new Vector2(side * (.41f + .19f * rise), sign * (-.28f + .92f * rise));
            Symbol(center, .072f, new Color(.04f, .04f, .14f, .8f * fade), sign);
            Symbol(center, .051f, edge, sign);
            Symbol(center, .018f, core, sign);
            for (int i = 0; i < 8; i++)
            {
                float u = Mathf.Clamp01(t * 1.36f - .05f * i);
                float x = side * (.28f + .54f * ((i * 5) % 8) / 7f);
                Vector2 p = new Vector2(x, sign * (-.49f + u * (1.08f + .26f * (i % 3))));
                float s = (.018f + .025f * (i % 3)) * Mathf.Sin(Mathf.PI * u);
                Vector2 h = Vector2.right * s, v = Vector2.up * s;
                if (kind == Kind.Weaken) h *= 2.2f;
                Line(p - h, p + h, .032f, edge);
                if (kind != Kind.Weaken) Line(p - v, p + v, .023f, core);
            }
        }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
    }

    void Symbol(Vector2 p, float width, Color color, float direction)
    {
        Vector2 x = Vector2.right * .115f;
        Vector2 y = Vector2.up * (.115f * direction);
        if (kind == Kind.Heal)
        {
            Line(p - x, p + x, width, color);
            Line(p - y, p + y, width, color);
        }
        else if (kind == Kind.Guard)
        {
            Vector2 top = p + y, tip = p - y * 1.45f;
            Line(top - x, top + x, width, color);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector2 corner = p + x * i - y * .45f;
                Line(top + x * i, corner, width, color);
                Line(corner, tip, width, color);
            }
        }
        else
        {
            for (int i = 0; i < 2; i++)
            {
                Vector2 apex = p + y * (1 - i);
                Line(apex - x - y * .7f, apex, width, color);
                Line(apex, apex + x - y * .7f, width, color);
            }
        }
    }

    void Line(Vector2 a, Vector2 b, float width, Color color)
    {
        Vector2 normal = Vector2.Perpendicular(b - a).normalized * (width * .5f);
        int n = vertices.Count;
        vertices.Add(a + normal);
        vertices.Add(b + normal);
        vertices.Add(b - normal);
        vertices.Add(a - normal);
        for (int i = 0; i < 4; i++) colors.Add(color);
        triangles.Add(n); triangles.Add(n + 1); triangles.Add(n + 2);
        triangles.Add(n); triangles.Add(n + 2); triangles.Add(n + 3);
    }
}
