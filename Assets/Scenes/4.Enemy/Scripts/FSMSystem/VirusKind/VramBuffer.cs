using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 챕터4 일반 몬스터: VRAM.버퍼 (GPU 메모리 버퍼링)
///
/// 받은 피해 일부를 내부 버퍼에 저장했다가 [데이터 압축]으로 방어도로 전환한다.
/// 버퍼링 자체로 공격력도 소폭 증가해 "때릴수록 오히려 단단해지고 강해지는" 역설적 긴장감을 유발.
///
/// 스탯(HP35/ATK3/DEF5)·스폰(단독)은 VirusObjectSO/프리팹/씬에서 지정.
/// </summary>
public class VramBuffer : Virus
{
    private const float BufferRatio       = 0.3f; // 받은 피해 → 버퍼 저장 비율
    private const float AtkGrowthRatio    = 0.3f; // 버퍼 증가량 → 공격력 증가 비율
    private const int   CompressThreshold = 10;   // 이 이상이면 [데이터 압축] 강제
    private const int   CacheMissDef      = 3;    // 캐시 미스 방어도

    private int _buffer = 0;

    protected override Dictionary<string, string> GetActionDescriptions() =>
        new Dictionary<string, string>
        {
            { "Sup", Loc.T("저장된 버퍼량만큼 방어도로 전환합니다. (데이터 압축)") },
            { "Atk", Loc.T("공격력만큼 피해를 줍니다. (병목 타격)") },
            { "Def", Loc.T("방어도 +3. (캐시 미스)") },
        };

    protected override void Start()
    {
        base.Start();
        GraphicOverloadManager.Instance.EnsureEffectsRegistered();
    }

    // 피해를 받을 때마다 일부를 버퍼에 저장 + 저장량의 일부만큼 공격력 증가
    public override int ApplyDamage(int damage)
    {
        int before = virusData.CurHpCnt;
        int remaining = base.ApplyDamage(damage);
        int hpLost = before - virusData.CurHpCnt;

        if (hpLost > 0)
        {
            int gain = Mathf.RoundToInt(hpLost * BufferRatio);
            if (gain > 0)
            {
                _buffer += gain;
                int atkGrowth = Mathf.RoundToInt(gain * AtkGrowthRatio);
                if (atkGrowth > 0) virusData.AtkDmg += atkGrowth;
                UpdateData();
            }
        }

        return remaining;
    }

    // ─── 행동 결정 ────────────────────────────────────────────────
    protected override void RollNextAction()
    {
        if (_buffer >= CompressThreshold) { NextAction = State.Sup; return; } // 버퍼 과다 → 압축 강제

        int r = Random.Range(0, 100);
        if (r < 40)      NextAction = State.Atk; // 병목 타격 (40%)
        else if (r < 80) NextAction = State.Sup; // 데이터 압축 (40%)
        else             NextAction = State.Def; // 캐시 미스 (20%)
    }

    // ─── 행동 실행 ────────────────────────────────────────────────
    protected override IEnumerator CoRunStateAction(State s)
    {
        switch (s)
        {
            case State.Sup: yield return CoCompress();          break;
            case State.Atk: yield return CoBottleneckStrike();  break;
            case State.Def: yield return CoCacheMiss();         break;
            default: yield break;
        }
    }

    // 데이터 압축: 저장된 버퍼량만큼 방어도로 전환
    private IEnumerator CoCompress()
    {
        yield return CoSpecial(() =>
        {
            virusData.DefCnt += _buffer;
            _buffer = 0;
            UpdateData();
        });
    }

    // 병목 타격: 공격력만큼 피해
    private IEnumerator CoBottleneckStrike()
    {
        yield return CoMobStrike(() =>
        {
            HitPlayer(virusData.AtkDmg);
            GraphicOverloadManager.Instance.AddOverload(1); // 챕터4 몬스터 공격 시 [그래픽 과부하] +1
        });
    }

    // 캐시 미스: 방어도 +3 (버퍼 없을 때 보험용 소량 방어)
    private IEnumerator CoCacheMiss()
    {
        yield return CoGuard(() =>
        {
            virusData.DefCnt += CacheMissDef;
            UpdateData();
        });
    }
}
