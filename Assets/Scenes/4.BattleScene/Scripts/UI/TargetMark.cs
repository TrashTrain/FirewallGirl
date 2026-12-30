using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>적을 눌러 먼저 공격할 대상을 고른다. 고른 적의 다음 행동 아이콘 옆에 체크 표시를 붙인다.</summary>
[DefaultExecutionOrder(200)] // 아이콘이 적을 따라간 뒤에 붙인다.
public sealed class TargetMark : MonoBehaviour
{
    private const float Size = 60, Gap = 6;
    private static readonly Color Chosen = Color.white, Hint = new(1, 1, 1, .45f);

    private readonly List<RaycastResult> hits = new();
    private Image chosen, hint;

    private void Update()
    {
        PlayerManager player = PlayerManager.instance;
        if (!player) return;
        Virus pointed = player.CanAim ? Pointed() : null;
        if (pointed && Input.GetMouseButtonDown(0)) player.Aim(pointed);
    }

    private void LateUpdate()
    {
        PlayerManager player = PlayerManager.instance;
        if (!player) return;
        Virus target = player.Target, pointed = player.CanAim ? Pointed() : null;
        Show(ref chosen, target, Chosen);
        Show(ref hint, pointed == target ? null : pointed, Hint);
    }

    /// <summary>마우스가 가리키는 적. 겹쳐 있으면 가운데가 가까운 쪽을 고른다.</summary>
    private Virus Pointed()
    {
        Camera view = Camera.main;
        if (!view || !EventSystem.current) return null;
        Vector2 mouse = Input.mousePosition;

        // 카드, 창, 버튼에 가려진 적은 고르지 않는다. 적의 체력 바와 아이콘은 적으로 본다.
        hits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = mouse }, hits);
        if (hits.Count > 0 && !hits[0].gameObject.GetComponentInParent<EnemyUIController>()) return null;

        // 언렌더드의 분신을 맞히는 클릭과 겹치지 않게 한다.
        Vector2 point = view.ScreenToWorldPoint(mouse);
        foreach (Collider2D found in Physics2D.OverlapPointAll(point))
            if (found.GetComponent<UnrenderedDecoy>()) return null;

        Virus nearest = null;
        float best = float.MaxValue;
        foreach (Virus foe in PlayerManager.instance.AliveFoes())
        {
            if (!foe.enemyUIController || !foe.TryGetComponent(out SpriteRenderer body) || !body.enabled) continue;
            Bounds bounds = foe.AttackHome ?? body.bounds;
            Vector2 away = point - (Vector2)bounds.center;
            if (Mathf.Abs(away.x) > bounds.extents.x || Mathf.Abs(away.y) > bounds.extents.y || away.sqrMagnitude >= best) continue;
            best = away.sqrMagnitude;
            nearest = foe;
        }
        return nearest;
    }

    // 적 UI들과 같은 부모에 두어, 화면이 뒤집히면 함께 뒤집히고 적 UI가 복제될 때 따라가지 않게 한다.
    private static void Show(ref Image mark, Virus foe, Color color)
    {
        var icon = foe && foe.enemyUIController ? (RectTransform)foe.enemyUIController.state.transform : null;
        if (!icon || !icon.gameObject.activeInHierarchy)
        {
            if (mark) mark.gameObject.SetActive(false);
            return;
        }
        Transform layer = foe.enemyUIController.transform.parent;
        if (!mark)
        {
            mark = StoryPlayer.Panel(layer, "Target", color);
            mark.sprite = Hud.Sprite("Target");
            mark.raycastTarget = false;
            mark.rectTransform.sizeDelta = new Vector2(Size, Size);
        }
        if (mark.transform.parent != layer) mark.transform.SetParent(layer, false);
        mark.transform.SetAsFirstSibling(); // 행동 설명창보다 아래
        mark.transform.position = icon.TransformPoint(icon.rect.center + Vector2.left * (icon.rect.width / 2 + Gap + Size / 2));
        mark.gameObject.SetActive(true);
    }
}
