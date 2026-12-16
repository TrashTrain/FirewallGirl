using UnityEngine;

/// <summary>전투 HUD를 월드 스프라이트에 맞춘다. 간격은 Canvas 기준 단위다.</summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class BattleStatusFollow : MonoBehaviour
{
    [Header("씬별 위치 조정")]
    [Tooltip("스프라이트 아래쪽 중앙에서 체력 바 중심까지의 거리. 공격력과 방어력도 함께 이동합니다.")]
    [SerializeField] private Vector2 statsOffset = new Vector2(0f, -28f);
    [Tooltip("스프라이트 위쪽 중앙에서 다음 행동 아이콘까지의 거리입니다.")]
    [SerializeField] private Vector2 actionOffset = new Vector2(0f, 36f);

    [Header("상태 UI 연결")]
    [SerializeField] private bool followPlayer;
    [SerializeField] private RectTransform enemyPanel;
    [SerializeField] private RectTransform health;
    [SerializeField] private RectTransform attack;
    [SerializeField] private RectTransform defense;
    [SerializeField] private RectTransform actionIcon;
    [SerializeField] private RectTransform actionTooltip;

    private SpriteRenderer target;
    private Camera worldCamera;
    private Canvas canvas;
    private Vector2 tooltipOffset;
    private Vector2 attackSpacing;
    private Vector2 defenseSpacing;

    private void Awake()
    {
        // 프리팹과 씬에서 정한 체력 바 양옆의 간격은 유지한다.
        if (actionTooltip) tooltipOffset = actionTooltip.anchoredPosition;
        attackSpacing = attack.anchoredPosition - health.anchoredPosition;
        defenseSpacing = defense.anchoredPosition - health.anchoredPosition;
    }

    public void Bind(SpriteRenderer sprite)
    {
        target = sprite;
    }

    private void LateUpdate()
    {
        if (followPlayer && !target && PlayerManager.instance)
            target = PlayerManager.instance.GetComponent<SpriteRenderer>();

        if (!target || !target.sprite || (enemyPanel && !enemyPanel.gameObject.activeInHierarchy))
            return;

        if (!worldCamera || !worldCamera.isActiveAndEnabled)
            worldCamera = Camera.main;
        if (!canvas)
            canvas = GetComponentInParent<Canvas>()?.rootCanvas;
        if (!worldCamera || !canvas) return;

        Bounds bounds = target.bounds;
        Vector3 extent = Vector3.up * bounds.extents.y;
        if (!Project(bounds.center - extent, out Vector2 bottom) ||
            !Project(bounds.center + extent, out Vector2 top)) return;

        // 적은 투명한 클릭 영역까지 따라간다. 플레이어는 코스트가 있는 부모를 움직이지 않는다.
        Vector2 origin = Vector2.zero;
        if (enemyPanel)
        {
            origin = (bottom + top) * .5f;
            Place(enemyPanel, origin);
        }

        Vector2 row = bottom + statsOffset - origin;
        Place(health, row);
        Place(attack, row + attackSpacing);
        Place(defense, row + defenseSpacing);
        if (actionIcon)
        {
            Vector2 icon = top + actionOffset;
            Place(actionIcon, icon - origin);
            if (actionTooltip && actionTooltip.gameObject.activeInHierarchy)
                FitTooltip(icon);
        }
    }

    // 큰 보스 위에 설명창이 들어갈 공간이 없으면 아이콘 아래에 표시한다.
    private void FitTooltip(Vector2 icon)
    {
        Vector2 halfCanvas = ((RectTransform)canvas.transform).rect.size * .5f;
        Vector2 limit = Vector2.Max(Vector2.zero, halfCanvas - actionTooltip.rect.size * .5f);
        Vector2 center = icon + tooltipOffset;
        if (center.y > limit.y)
            center.y = icon.y - Mathf.Abs(tooltipOffset.y);
        center.x = Mathf.Clamp(center.x, -limit.x, limit.x);
        center.y = Mathf.Clamp(center.y, -limit.y, limit.y);
        Place(actionTooltip, center - icon);
    }

    private bool Project(Vector3 worldPoint, out Vector2 centered)
    {
        // 두 상태 프리팹은 모두 중앙 앵커다. FlipRoot의 반전 효과는 변환 후 그대로 적용한다.
        var rect = (RectTransform)canvas.transform;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector3 screen = worldCamera.WorldToScreenPoint(worldPoint);
        bool valid = RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screen, uiCamera, out centered);
        centered -= rect.rect.center;
        return valid && screen.z > 0f;
    }

    private static void Place(RectTransform element, Vector2 position)
    {
        if ((element.anchoredPosition - position).sqrMagnitude > .0001f)
            element.anchoredPosition = position;
    }
}
