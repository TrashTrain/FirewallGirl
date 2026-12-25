using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면 위에 저해상도 랜덤 노이즈(TV 정전기 느낌)를 오버레이한다.
/// 챕터4 [프레임 드랍] 15스택 이상 구간에서 활성화되는 연출 전용 — 실제 렌더 파이프라인에는 영향 없음.
/// GraphicOverloadManager가 배틀 Canvas에 런타임으로 부착한다.
/// </summary>
public class ScreenNoiseEffect : MonoBehaviour
{
    private const int NoiseTexSize = 48;
    private const float RefreshInterval = 0.05f;

    private RawImage _overlay;
    private Texture2D _noiseTex;
    private Color32[] _pixels;
    private Coroutine _refreshCo;

    public bool IsActive { get; private set; }

    private void EnsureOverlay()
    {
        if (_overlay != null) return;

        var go = new GameObject("ScreenNoiseOverlay", typeof(RectTransform));
        go.transform.SetParent(transform, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        _noiseTex = new Texture2D(NoiseTexSize, NoiseTexSize, TextureFormat.RGBA32, false);
        _noiseTex.filterMode = FilterMode.Point;
        _noiseTex.wrapMode = TextureWrapMode.Repeat;
        _pixels = new Color32[NoiseTexSize * NoiseTexSize];

        _overlay = go.AddComponent<RawImage>();
        _overlay.texture = _noiseTex;
        _overlay.raycastTarget = false;
        go.transform.SetAsLastSibling();
        go.SetActive(false);
    }

    /// <summary>노이즈 연출 on/off. intensity(0~1)로 오버레이 알파를 조절한다.</summary>
    public void SetActive(bool on, float intensity = 0.25f)
    {
        EnsureOverlay();

        if (on)
        {
            _overlay.color = new Color(1f, 1f, 1f, Mathf.Clamp01(intensity));
            _overlay.transform.SetAsLastSibling();
            _overlay.gameObject.SetActive(true);
            if (_refreshCo == null) _refreshCo = StartCoroutine(CoRefresh());
            IsActive = true;
        }
        else
        {
            if (_refreshCo != null) { StopCoroutine(_refreshCo); _refreshCo = null; }
            if (_overlay != null) _overlay.gameObject.SetActive(false);
            IsActive = false;
        }
    }

    private IEnumerator CoRefresh()
    {
        var wait = new WaitForSeconds(RefreshInterval);
        while (true)
        {
            for (int i = 0; i < _pixels.Length; i++)
            {
                byte v = (byte)Random.Range(0, 256);
                _pixels[i] = new Color32(v, v, v, 255);
            }
            _noiseTex.SetPixels32(_pixels);
            _noiseTex.Apply(false);
            yield return wait;
        }
    }

    private void OnDestroy()
    {
        if (_refreshCo != null) StopCoroutine(_refreshCo);
        if (_noiseTex != null) { Destroy(_noiseTex); _noiseTex = null; }
    }
}
