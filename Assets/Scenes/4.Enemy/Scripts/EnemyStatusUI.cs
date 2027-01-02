using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 보스 등 개별 적 유닛의 자체 상태 효과(버프/디버프)를 표시하는 UI.
/// EnemyUIController에 optional 참조로 붙이고,
/// 보스가 RegisterEffect로 효과를 등록하면 UpdateData() 호출 시 자동 갱신된다.
/// </summary>
public class EnemyStatusUI : MonoBehaviour
{
    [Header("UI Icons (HP바 하단 패널)")]
    public Image buffIcon;
    public Image debuffIcon;


    [Header("Default Icons")]
    public Sprite defaultBuffIconSprite;
    public Sprite defaultDebuffIconSprite;

    private readonly List<ActiveEffect> _registeredEffects = new List<ActiveEffect>();

    private readonly List<StatusInfo> _states = new List<StatusInfo>();
    private StatusChips _chips;

    /// <summary>상태 칸이 없는 일반 몬스터에게 처음 상태가 걸릴 때 만든다.</summary>
    public static EnemyStatusUI Attach(EnemyUIController owner)
    {
        var ui = owner.gameObject.AddComponent<EnemyStatusUI>();
        var icons = PlayerStatusUI.instance;
        ui._chips = StatusChips.Attach(owner.healthBar.transform,
            icons ? icons.defaultBuffIconSprite : null, icons ? icons.defaultDebuffIconSprite : null);
        return ui;
    }

    private void Start()
    {
        if (debuffIcon != null) debuffIcon.gameObject.SetActive(false);
        if (buffIcon == null) return;
        buffIcon.gameObject.SetActive(false);
        _chips = StatusChips.Attach(buffIcon.GetComponentInParent<EnemyHPControl>(true).transform, defaultBuffIconSprite, defaultDebuffIconSprite);
        RefreshStatusUI();
    }

    // ─── 효과 등록/해제 ──────────────────────────────────────

    public void RegisterEffect(ActiveEffect effect)   => _registeredEffects.Add(effect);
    public void UnregisterEffect(ActiveEffect effect) => _registeredEffects.Remove(effect);

    /// <summary>
    /// 등록된 모든 상태 효과를 제거하고 아이콘을 숨긴다 (강제 재부팅 카드 등에서 사용).
    /// 보스 내부 상태 플래그 자체는 되돌리지 않고 UI 표시만 정리한다.
    /// </summary>
    public void ClearAllEffects()
    {
        _registeredEffects.Clear();
        RefreshStatusUI();
    }

    // ─── UI 갱신 (UpdateData 등에서 호출) ───────────────────

    public void RefreshStatusUI()
    {
        if (!_chips) return;
        _states.Clear();
        foreach (var effect in _registeredEffects)
            if (effect.isActive())
                _states.Add(new StatusInfo(effect.icon, effect.getText(), effect.isBuff, effect.getCount?.Invoke() ?? 0));
        _chips.Show(_states);
    }
}
