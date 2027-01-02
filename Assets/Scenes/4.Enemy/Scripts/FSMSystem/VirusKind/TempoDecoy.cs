using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 챕터3 일반 몬스터: 디코이. 정크 데이터로 만든 템포의 분신이다.
/// 보스전 분신(OverclockDecoy)의 그림과 동작을 함께 쓰고, 강화 누적, 자폭, 본체 연동은 뺐다.
///  - 첫 행동은 항상 [열기 부여]. 이후 [화염 장타]와 [열기 부여]를 반반으로 고른다.
///  - 열기가 MaxHeat에 이르면 [화염 장타]만 쓴다.
/// 열기는 전투가 시작될 때 PlayerManager.InitializeBattleDeck이 지운다.
/// </summary>
public class TempoDecoy : Virus
{
    private const int MaxHeat = 3;

    [SerializeField] private Sprite _heatIcon;

    private static ActiveEffect _heatEffect; // 디코이가 둘이어도 상태 칸은 하나만 쓴다.
    private bool _opened;

    protected override BossStrike Strike => BossStrike.Overclock;

    protected override Dictionary<string, string> GetActionDescriptions() =>
        new Dictionary<string, string>
        {
            { "Atk",   Loc.T("공격력만큼 피해를 줍니다. (화염 장타)") },
            { "Debuf", Loc.F($"[열기]를 1 부여합니다. (최대 {MaxHeat})\n열기만큼 카드의 부정 수치가 커집니다.") },
        };

    protected override void Start()
    {
        base.Start();
        RegisterHeat();
    }

    private void RegisterHeat()
    {
        var player = PlayerManager.instance;
        if (!player) return;
        _heatEffect ??= new ActiveEffect(
            _heatIcon, false,
            () => PlayerManager.instance && PlayerManager.instance.heatStacks > 0,
            () => Loc.F($"열기 ({PlayerManager.instance.heatStacks})\n카드 부정 수치 +{PlayerManager.instance.heatStacks}"),
            () => PlayerManager.instance.heatStacks);
        foreach (var effect in player.RegisteredEffects) if (effect == _heatEffect) return;
        player.RegisterEffect(_heatEffect);
        player.UpdateUI();
    }

    protected override void RollNextAction()
    {
        bool full = PlayerManager.instance && PlayerManager.instance.heatStacks >= MaxHeat;
        NextAction = !full && (!_opened || Random.Range(0, 2) == 0) ? State.Debuf : State.Atk;
    }

    protected override IEnumerator CoRunStateAction(State s)
    {
        _opened = true;
        switch (s)
        {
            case State.Atk:   yield return CoAttack(); break;
            case State.Debuf: yield return CoHeat();   break;
        }
    }

    private IEnumerator CoHeat()
    {
        yield return CoMotionWindup("Heat");
        var player = PlayerManager.instance;
        if (player)
        {
            player.heatStacks = Mathf.Min(MaxHeat, player.heatStacks + 1);
            StatusPulse.Weaken(player);
            player.UpdateUI();
        }
        yield return CoMotionRecover();
    }
}
