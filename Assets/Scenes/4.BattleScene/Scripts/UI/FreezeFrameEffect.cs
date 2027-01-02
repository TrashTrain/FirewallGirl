using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화면을 실제로 멈추지 않고, 현재 프레임을 캡처해 짧게 고정 재생하는 '끊김' 연출.
/// 실제 FPS/성능에는 영향 없음 — 챕터4 [프레임 드랍] 기믹 전용 시뮬레이션.
/// GraphicOverloadManager가 배틀 Canvas에 런타임으로 부착한다.
/// </summary>
public class FreezeFrameEffect : MonoBehaviour
{
    private RawImage _overlay;
    private RenderTexture _captureTex;
    private Coroutine _freezeCo;

    public bool IsFreezing { get; private set; }

    private void EnsureOverlay()
    {
        if (_overlay != null) return;

        var go = new GameObject("FreezeFrameOverlay", typeof(RectTransform));
        go.transform.SetParent(transform, false);

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        _overlay = go.AddComponent<RawImage>();
        _overlay.raycastTarget = false;
        go.transform.SetAsLastSibling();
        go.SetActive(false);
    }

    /// <summary>현재 화면을 캡처해 duration초 동안 정지 프레임처럼 보여준다.</summary>
    public void TriggerFreeze(float duration)
    {
        if (IsFreezing || duration <= 0f) return;
        EnsureOverlay();
        if (_freezeCo != null) StopCoroutine(_freezeCo);
        _freezeCo = StartCoroutine(CoFreeze(duration));
    }

    private IEnumerator CoFreeze(float duration)
    {
        yield return new WaitForEndOfFrame();

        int w = Mathf.Max(1, Screen.width);
        int h = Mathf.Max(1, Screen.height);
        if (_captureTex == null || _captureTex.width != w || _captureTex.height != h)
        {
            if (_captureTex != null) _captureTex.Release();
            _captureTex = new RenderTexture(w, h, 0);
            _captureTex.Create();
        }
        ScreenCapture.CaptureScreenshotIntoRenderTexture(_captureTex);

        _overlay.texture = _captureTex;
        _overlay.transform.SetAsLastSibling(); // 다른 UI가 런타임에 추가로 쌓여도 항상 최상단에 보이도록 보정
        _overlay.gameObject.SetActive(true);
        IsFreezing = true;

        yield return new WaitForSecondsRealtime(duration);

        if (_overlay != null) _overlay.gameObject.SetActive(false);
        IsFreezing = false;
        _freezeCo = null;
    }

    private void OnDestroy()
    {
        if (_captureTex != null) { _captureTex.Release(); _captureTex = null; }
    }
}
