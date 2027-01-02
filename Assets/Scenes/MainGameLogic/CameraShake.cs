using System.Collections;
using UnityEngine;

public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance;

    private Vector3 _originalPos;
    private Coroutine _shakeCo;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void OnDisable()
    {
        if (_shakeCo == null) return;
        StopCoroutine(_shakeCo);
        transform.localPosition = _originalPos;
        _shakeCo = null;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Shake(float duration, float magnitude) => BeginShake(duration, magnitude, false);

    public void ShakeImpact() => BeginShake(0.16f, 0.05f, true);

    private void BeginShake(float duration, float magnitude, bool impact)
    {
        if (!isActiveAndEnabled || duration <= 0f) return;
        if (_shakeCo != null) StopCoroutine(_shakeCo);
        else _originalPos = transform.localPosition;
        _shakeCo = StartCoroutine(CoShake(duration, magnitude, impact));
    }

    private IEnumerator CoShake(float duration, float magnitude, bool impact)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += impact ? Time.unscaledDeltaTime : Time.deltaTime)
        {
            float t = elapsed / duration;
            // 짧은 타격 연출은 전투 행동을 결정하는 난수 상태를 바꾸지 않는다.
            Vector3 direction = impact
                ? new Vector3(Mathf.Cos(t * 5f * Mathf.PI), 0.55f * Mathf.Sin(t * 4f * Mathf.PI), 0f)
                : new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f);
            transform.localPosition = _originalPos + direction * (magnitude * (1f - t));
            yield return null;
        }

        transform.localPosition = _originalPos;
        _shakeCo = null;
    }
}
