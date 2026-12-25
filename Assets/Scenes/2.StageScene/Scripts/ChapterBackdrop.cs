using UnityEngine;
using UnityEngine.UI;

// StageMgr restores the saved chapter during Start.
[DefaultExecutionOrder(100)]
public sealed class ChapterBackdrop : MonoBehaviour
{
    [SerializeField] private Sprite[] chapters;
    private SpriteRenderer sceneArt;
    private Camera battleCamera;
    private float lastAspect;
    private float lastSize;

    private void Start()
    {
        sceneArt = GetComponent<SpriteRenderer>();
        int index = ChapterManager.instance.CurrentChapterId - 1;
        if (chapters != null && index >= 0 && index < chapters.Length && chapters[index])
        {
            if (sceneArt) sceneArt.sprite = chapters[index];
            else if (TryGetComponent(out Image map)) map.sprite = chapters[index];
        }

        // The stage map fills its canvas using RectTransform anchors.
        battleCamera = sceneArt ? Camera.main : null;
        enabled = sceneArt && sceneArt.sprite && battleCamera && battleCamera.orthographic;
        if (enabled) LateUpdate();
    }

    private void LateUpdate()
    {
        if (!battleCamera || !sceneArt.sprite) return;
        if (lastAspect == battleCamera.aspect && lastSize == battleCamera.orthographicSize) return;
        lastAspect = battleCamera.aspect;
        lastSize = battleCamera.orthographicSize;
        Vector2 size = sceneArt.sprite.bounds.size;
        float scale = 2f * lastSize * Mathf.Max(lastAspect / size.x, 1f / size.y);
        transform.localScale = new Vector3(scale, scale, 1f);
    }
}
