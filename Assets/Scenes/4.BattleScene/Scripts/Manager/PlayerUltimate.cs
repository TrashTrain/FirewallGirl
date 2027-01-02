using System.Collections;
using UnityEngine;

/// <summary>필살기 "긴급 방수". 조합할수록 차는 게이지를 다 쓰고 모든 적을 때린다.</summary>
public partial class PlayerManager
{
    public const int UltimateFull = 100, UltimateBase = 10, UltimateRate = 2, UltimateCostLoss = 2;
    private const int UltimateStep = 5;       // 카드 한 장, 높은 배율, 처치마다 차는 양
    private const float UltimateCombo = 1.5f; // 이 배율부터 한 번 더 찬다.

    private bool ultimateTired;

    /// <summary>전투가 끝나도 남고 저장된다. 챕터가 바뀌면 0이 된다.</summary>
    public int UltimateCharge { get; private set; }
    public bool UltimateReady => UltimateCharge >= UltimateFull;

    /// <summary>지금 쓰면 줄 피해. 플래시가 돕는 턴에는 평소 공격처럼 공격력을 두 배로 센다.</summary>
    public int UltimateDamage =>
        UltimateBase + AttackPower * UltimateRate * (BossRootkitZero.Active && BossRootkitZero.Active.FlashActive ? 2 : 1);

    public void ResetUltimate()
    {
        UltimateCharge = 0;
        ultimateTired = false;
    }

    private void ChargeUltimate(int steps)
    {
        // 튜토리얼에는 필살기가 나오지 않는다.
        if (!TutorialManager.instance) UltimateCharge = Mathf.Min(UltimateFull, UltimateCharge + steps * UltimateStep);
    }

    /// <summary>
    /// 게이지가 다 찼으면 필살기를 쓴다. 보스가 피해를 받지 않는 동안에도 막거나 알려 주지 않는다.
    /// 지금 써도 되는지는 플레이어가 직접 살펴야 한다.
    /// </summary>
    public void UseUltimate()
    {
        var root = BossRootkitZero.Active;
        if (!UltimateReady || _running || Picking || !GameManager.PlayerTurn || currentHP <= 0 || Time.timeScale <= 0
            || StoryPlayer.Playing || root && !root.CanEndTurn || VirusSpawn.instance && VirusSpawn.instance.VictoryPending)
        {
            GameAudio.Play("denied");
            return;
        }
        StartCoroutine(CoUltimate());
    }

    private IEnumerator CoUltimate()
    {
        _running = true;
        UltimateCharge = 0;
        ultimateTired = true;
        UpdateUI();
        yield return UltimateCutscene.Play(shotEffects);

        // 페이크 돌진 중인 적은 제자리로 돌아온 뒤에 때린다.
        foreach (Virus foe in Foes())
            while (foe && foe.AttackHome.HasValue) yield return null;
        yield return CoShoot();

        // 블루스크린은 평소 공격과 똑같이 막는다. 나머지 무효 규칙은 각 적의 ApplyDamage가 지킨다.
        bool stopped = BossUnrendered.BluescreenAttackBlocked;
        int damage = UltimateDamage;
        TryGetComponent(out SpriteRenderer body);
        foreach (Virus foe in Foes())
        {
            if (!foe || foe.virusData.CurHpCnt <= 0) continue;
            int before = foe.virusData.CurHpCnt;
            Vector3 target = foe.transform.TransformPoint(foe.ShotAnchor);
            if (!stopped) foe.ApplyTrueDamage(damage);
            bool blocked = foe && foe.virusData.CurHpCnt >= before;
            CombatImpact.Shot(body, transform.TransformPoint(.65f, 0f, 0f), target, blocked, shotEffects);
            if (foe && !blocked && foe.virusData.CurHpCnt > 0) foe.PlayHitMotion();
            // 최종 보스의 반사 피해로 쓰러졌으면 멈춘다.
            if (currentHP <= 0) break;
        }
        if (CameraShake.Instance) CameraShake.Instance.ShakeImpact();
        while (Time.time < _shotEndTime) yield return null;
        _running = false;
        UpdateUI();
    }

    // 새 턴의 코스트를 채우기 전에 부른다.
    private void PayUltimate()
    {
        if (!ultimateTired) return;
        ultimateTired = false;
        AddMultiTurnStat(StatType.Cost, -UltimateCostLoss, 1, Loc.T("긴급 방수: 수압을 다시 채우는 중"));
    }

    private void AddUltimateStatus(System.Action<string, bool, int> add)
    {
        if (ultimateTired) add(Loc.F($"긴급 방수\n다음 턴 코스트 -{UltimateCostLoss}"), false, UltimateCostLoss);
    }
}
