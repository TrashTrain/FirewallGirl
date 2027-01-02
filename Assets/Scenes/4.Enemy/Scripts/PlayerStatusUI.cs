using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PlayerStatusUI : MonoBehaviour
{
    public static PlayerStatusUI instance;

    [Header("UI Icons (체력바 아래 패널)")]
    public Image buffIcon;      // Horizontal Layout Group 하위의 첫 번째
    public Image debuffIcon;    // Horizontal Layout Group 하위의 두 번째


    [Header("Default Status Icons (대표 아이콘 설정)")]
    // 각 카테고리의 상태가 1개라도 있을 때 띄울 대표 범용 아이콘
    public Sprite defaultBuffIconSprite;
    public Sprite defaultDebuffIconSprite;

    [Header("Specific Debuff Icons")]
    public Sprite iconDefenseBan;
    public Sprite iconLag;
    public Sprite iconDotDamage;


    private readonly List<StatusInfo> states = new List<StatusInfo>();
    private StatusChips chips;

    private void Awake()
    {
        instance = this; // 항상 현재 씬의 인스턴스 사용
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Start()
    {
        buffIcon.gameObject.SetActive(false);
        debuffIcon.gameObject.SetActive(false);
        chips = StatusChips.Attach(buffIcon.GetComponentInParent<HealthBar>(true).transform, defaultBuffIconSprite, defaultDebuffIconSprite);
        RefreshStatusUI();
    }

    public void RefreshStatusUI()
    {
        var player = PlayerManager.instance;
        if (!chips || !player) return;
        states.Clear();

        // 1. 개별 변수로 관리하는 상태
        if (player.cannotGainDefenseTurns > 0)
            Add(iconDefenseBan, Loc.F($"방어 불가\n({player.cannotGainDefenseTurns}턴 남음)"), false, player.cannotGainDefenseTurns);
        if (player.lagDebuffTurns > 0)
            Add(iconLag, Loc.F($"쿨타임 증가\n({player.lagDebuffTurns}턴 남음)"), false, player.lagDebuffTurns);
        if (player.currentDotDamage > 0)
            Add(iconDotDamage, Loc.F($"지속 피해\n(매턴 {player.currentDotDamage} 피해)"), false, player.currentDotDamage);
        if (player.nextEnemyTurnDamageImmune)
            Add(null, Loc.T("무적의 방화벽\n다음 적 턴의 공격 피해를 받지 않습니다"), true, 1);
        if (player.activeCardCostDiscount > 0)
            Add(null, Loc.F($"비용 절감\n이번 턴 카드 코스트 -{player.activeCardCostDiscount}"), true, 1);

        // 2. 보스 등이 등록한 효과
        player.AddSkillStatus((text, isBuff, count) => Add(null, text, isBuff, count));

        foreach (var effect in player.RegisteredEffects)
            if (effect.isActive()) Add(effect.icon, effect.getText(), effect.isBuff, effect.getCount?.Invoke() ?? 0);

        // 3. 여러 턴 동안 유지되는 능력치 변화
        foreach (var mod in player.activeModifiers)
            Add(mod.statusIcon, mod.held ? mod.descriptionText : Loc.F($"{Loc.T(mod.descriptionText)}\n({mod.durationTurns}턴 남음)"),
                mod.isBuff || mod.amount > 0, mod.held ? mod.amount : mod.durationTurns);

        chips.Show(states);
    }

    private void Add(Sprite icon, string text, bool isBuff, int count) => states.Add(new StatusInfo(icon, text, isBuff, count));
}
