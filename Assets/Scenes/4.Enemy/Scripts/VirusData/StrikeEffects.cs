using System.Collections;
using UnityEngine;

/// <summary>돌진 궤적과 명중 이펙트를 공격자의 위치와 분리해 월드 좌표에서 재생한다.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public sealed class StrikeEffects : MonoBehaviour
{
    [System.Serializable]
    private struct BurstVariant
    {
        public Sprite[] frames;
    }

    [SerializeField] private Sprite[] burst;
    [Tooltip("언렌더드의 코뿔소, 호랑이, 고릴라 순서. 기본 효과는 인간형에 사용한다.")]
    [SerializeField] private BurstVariant[] variants;
    private SpriteRenderer body;
    private float nextEcho;

    private void Awake() => body = GetComponent<SpriteRenderer>();

    public void Trail(Color tint)
    {
        if (!isActiveAndEnabled || !body.sprite || Time.time < nextEcho) return;
        // 타격 직전의 늘어난 그림에는 잔상을 겹치지 않는다.
        if (body.sprite.name.EndsWith("_Smear", System.StringComparison.Ordinal)) return;
        nextEcho = Time.time + .033f;
        StartCoroutine(Echo(tint));
    }

    public void Ignite(Vector3 point, int index)
    {
        var frames = index > 0 && variants != null && index <= variants.Length
            ? variants[index - 1].frames : burst;
        if (isActiveAndEnabled && frames != null && frames.Length > 0)
            StartCoroutine(Burst(point, frames));
    }

    private SpriteRenderer Layer(string label, Vector3 point, int order, float life)
    {
        var go = new GameObject(label);
        go.layer = gameObject.layer;
        go.transform.SetPositionAndRotation(point, transform.rotation);
        var layer = go.AddComponent<SpriteRenderer>();
        layer.sharedMaterial = body.sharedMaterial;
        layer.sortingLayerID = body.sortingLayerID;
        layer.sortingOrder = body.sortingOrder + order;
        // 본체가 사라져 코루틴이 중단돼도 잔상이 남지 않는다.
        Destroy(go, life);
        return layer;
    }

    private IEnumerator Echo(Color tint)
    {
        const float life = .11f;
        var echo = Layer("Dash echo", transform.position, -1, life);
        echo.sprite = body.sprite;
        echo.transform.localScale = transform.lossyScale;
        for (float t = 0f; t < life && echo; t += Time.deltaTime)
        {
            tint.a = .52f * (1f - t / life);
            echo.color = tint;
            yield return null;
        }
        if (echo) Destroy(echo.gameObject);
    }

    private IEnumerator Burst(Vector3 point, Sprite[] frames)
    {
        const float life = .36f;
        var fire = Layer("Strike burst", point, 9, life);
        // 작은 분신의 폭발도 몸집에 맞게 줄인다.
        float scale = Mathf.Abs(transform.lossyScale.x) * .78f;
        for (float t = 0f; t < life && fire; t += Time.deltaTime)
        {
            // 첫 두 장은 빠르게 번쩍이고, 바깥 고리가 부서지면서 잔불이 길게 남는다.
            int frame = t < .038f ? 0 : t < .093f ? 1 : t < .143f ? 2
                      : t < .20f ? 3 : t < .27f ? 4 : 5;
            fire.sprite = frames[Mathf.Min(frame, frames.Length - 1)];
            float radius = 1f - t / life;
            fire.transform.localScale = Vector3.one * (scale * (1.18f - .58f * radius * radius));
            fire.color = new Color(1f, 1f, 1f, 1f - Mathf.InverseLerp(.20f, life, t));
            yield return null;
        }
        if (fire) Destroy(fire.gameObject);
    }
}
