using System.Collections.Generic;
using UnityEngine;

/// <summary>전투 스프라이트와 같은 월드 공간에 사선, 파편, 방어 육각형을 그린다.</summary>
public sealed class CombatImpact : MonoBehaviour
{
    const float Lifetime = .20f;
    readonly List<Vector3> vertices = new(96);
    readonly List<Color32> colors = new(96);
    readonly List<int> indices = new(144);
    Mesh mesh;
    Color accent;
    bool blocked;
    Vector2? muzzle;
    float start;
    AiShotEffects shot;
    SpriteRenderer flash, burst;
    const float BurstLifetime = .34f;

    public static void Shot(SpriteRenderer source, Vector3 from, Vector3 to, bool blocked, AiShotEffects art)
    {
        Play(source, to, new Color32(36, 126, 255, 255), blocked, from, art);
    }

    public static void Play(SpriteRenderer source, Vector3 at, Color tint, bool blocked,
                            Vector3? from = null, AiShotEffects art = null)
    {
        if (art) GameAudio.Play("shoot");
        GameAudio.Play(blocked ? "block" : art ? "hit" : "hurt");
        if (!source || !source.sharedMaterial) return;
        var go = new GameObject("CombatImpact", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.position = at;
        go.layer = source.gameObject.layer;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = source.sharedMaterial;
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder + 10;
        var fx = go.AddComponent<CombatImpact>();
        fx.mesh = new Mesh { name = "Combat impact" };
        fx.mesh.MarkDynamic();
        go.GetComponent<MeshFilter>().sharedMesh = fx.mesh;
        fx.start = Time.time;
        fx.accent = blocked ? new Color32(41, 229, 244, 255) : tint;
        fx.blocked = blocked;
        if (from.HasValue) fx.muzzle = from.Value - at;
        if (art && from.HasValue)
        {
            fx.shot = art;
            float scale = Mathf.Abs(source.transform.lossyScale.x);
            if (art.muzzle != null && art.muzzle.Length > 0)
            {
                Vector3 direction = (at - from.Value).normalized;
                // 총구 시트의 섬광 시작점은 셀 중심에서 왼쪽 80픽셀이다.
                fx.flash = fx.Layer(source, "Ai muzzle", from.Value + direction * (.8f * scale), scale);
                fx.flash.transform.right = direction;
            }
            if (!blocked && art.impact != null && art.impact.Length > 0)
                fx.burst = fx.Layer(source, "Ai impact", at, scale);
            fx.AnimateShot(0f);
        }
        fx.Draw(0f);
    }

    SpriteRenderer Layer(SpriteRenderer source, string label, Vector3 at, float scale)
    {
        var go = new GameObject(label);
        go.layer = gameObject.layer;
        go.transform.SetParent(transform, false);
        go.transform.position = at;
        go.transform.localScale = Vector3.one * scale;
        var sprite = go.AddComponent<SpriteRenderer>();
        sprite.sharedMaterial = source.sharedMaterial;
        sprite.sortingLayerID = source.sortingLayerID;
        sprite.sortingOrder = source.sortingOrder + 11;
        return sprite;
    }

    void AnimateShot(float elapsed)
    {
        if (flash)
        {
            flash.enabled = elapsed < .21f;
            int frame = Mathf.FloorToInt(elapsed * 30f + .001f);
            flash.sprite = shot.muzzle[Mathf.Min(frame, shot.muzzle.Length - 1)];
        }
        if (burst)
        {
            int frame = elapsed < .038f ? 0 : elapsed < .078f ? 1 : elapsed < .138f ? 2
                      : elapsed < .194f ? 3 : elapsed < .26f ? 4 : 5;
            burst.sprite = shot.impact[Mathf.Min(frame, shot.impact.Length - 1)];
            float fade = 1f - Mathf.InverseLerp(.18f, BurstLifetime, elapsed);
            burst.color = new Color(1, 1, 1, fade);
        }
    }

    void Update()
    {
        float elapsed = Time.time - start;
        if (elapsed >= (burst ? BurstLifetime : flash ? .21f : Lifetime))
        {
            Destroy(gameObject);
            return;
        }
        if (shot) AnimateShot(elapsed);
        if (elapsed < Lifetime) Draw(elapsed / Lifetime);
        else if (mesh.vertexCount > 0) mesh.Clear();
    }

    void OnDestroy()
    {
        if (mesh) Destroy(mesh);
    }

    void Draw(float t)
    {
        vertices.Clear();
        colors.Clear();
        indices.Clear();
        float fade = 1f - t;
        Color edge = accent;
        edge.a = fade;
        Color core = Color.white;
        core.a = fade;
        if (muzzle.HasValue && t < .5f)
        {
            Vector2 tail = muzzle.Value * (1f - 4f * t * t);
            Stroke(tail, Vector2.zero, .066f * fade, edge);
            Stroke(tail, Vector2.zero, .022f * fade, core);
        }

        if (blocked)
        {
            for (int i = 0; i < 6; i++)
            {
                float radius = .4f + .22f * (1f - fade * fade);
                Vector2 a = Direction(i * 60) * radius;
                Vector2 b = Direction((i + 1) * 60) * radius;
                Stroke(a, b, .075f * fade, edge);
                Stroke(a, b, .025f * fade, core);
            }
        }
        else if (!burst)
        {
            // 앞부분은 짧고 밝게, 뒤에는 타격 방향으로 길게 날리는 파편만 남긴다.
            float sign = muzzle.HasValue ? 1f : -1f;
            for (int i = 0; i < 9; i++)
            {
                Vector2 ray = Direction(i * 40 + 12);
                ray.x = sign * (ray.x + .28f);
                float reach = i % 3 == 0 ? 1.24f : .86f;
                Vector2 a = ray * (reach * (1f - fade * fade));
                Vector2 b = ray * (reach * (1f - .36f * fade * fade));
                Stroke(a, b, .098f * fade, edge);
                Stroke(a, Vector2.Lerp(a, b, .64f), .033f * fade, core);
            }
            if (t < .45f)
            {
                float size = .55f * (1f - t / .45f);
                Stroke(Vector2.down * size, Vector2.up * size, size * .47f, core);
                Stroke(Vector2.left * size, Vector2.right * size, size * .34f, core);
            }
        }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(indices, 0);
    }

    static Vector2 Direction(float degrees)
    {
        float angle = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
    }

    void Stroke(Vector2 a, Vector2 b, float width, Color32 tint)
    {
        Vector2 normal = Vector2.Perpendicular(b - a).normalized * width;
        Vector2 center = Vector2.Lerp(a, b, .36f);
        int n = vertices.Count;
        vertices.Add(a);
        vertices.Add(center + normal);
        vertices.Add(b);
        vertices.Add(center - normal);
        for (int i = 0; i < 4; i++) colors.Add(tint);
        indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
        indices.Add(n); indices.Add(n + 2); indices.Add(n + 3);
    }
}
