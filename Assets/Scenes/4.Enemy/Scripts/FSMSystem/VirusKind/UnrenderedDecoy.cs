using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 언렌더드.RAW 1~3페이즈 분신 — '그래픽-혼란' 디코이
/// 히트박스 1기 + 비히트박스 4기로 구성.
/// 히트박스: 같은 그림에서 채도만 높다 (hitboxMaterial의 Saturation으로 세기 조절)
/// 비히트박스: 기본 색상
/// 매 보스 턴 히트박스 이동. 턴 종료 시 CleanupAllDecoys()로 전체 파괴.
/// </summary>
public class UnrenderedDecoy : MonoBehaviour
{
    // 히트박스 여부
    public bool IsHitbox { get; private set; }

    private BossUnrendered _boss;
    private SpriteRenderer _sr;

    [SerializeField] private Material hitboxMaterial;
    private Material _plainMaterial;

    public void Setup(BossUnrendered boss, bool isHitbox, Sprite sprite = null)
    {
        _boss    = boss;
        IsHitbox = isHitbox;
        _sr      = GetComponent<SpriteRenderer>();

        if (_sr != null)
        {
            if (sprite != null) _sr.sprite = sprite;
            _plainMaterial = _sr.sharedMaterial;
            ShowHitbox();
        }

        // OnMouseDown 작동에 Collider 필요 — 없으면 자동 추가
        if (GetComponent<Collider2D>() == null && GetComponent<Collider>() == null)
        {
            if (_sr != null)
            {
                var col = gameObject.AddComponent<BoxCollider2D>();
                col.size = _sr.bounds.size;
            }
            else
            {
                gameObject.AddComponent<BoxCollider2D>();
            }
        }
    }

    /// <summary>비히트박스로 전환 (히트박스 이동 시 기존 히트박스 호출)</summary>
    public void SetAsNonHitbox()
    {
        IsHitbox = false;
        ShowHitbox();
    }

    /// <summary>히트박스로 전환</summary>
    public void SetAsHitbox()
    {
        IsHitbox = true;
        ShowHitbox();
    }

    private void ShowHitbox()
    {
        if (_sr != null) _sr.sharedMaterial = IsHitbox ? hitboxMaterial : _plainMaterial;
    }

    private void OnMouseDown()
    {
        if (_boss != null)
            _boss.OnDecoyClicked(this, IsHitbox);
    }
}
