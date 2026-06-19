using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 챕터3 일반 몬스터: 프래그먼트 (메모리 단편화)
///
/// 스폰 슬롯이 3개뿐이라 "4~6개 군집"을 단일 엔티티 + 내부 파편 카운터로 모델링한다.
///  - 군집(Cluster): 체력 = 파편 수 × 5, 공격력 5. [파편 충돌]은 남은 파편 수만큼 중복 피해.
///    파편이 1개 이하(체력 ≤ 5)로 줄면 다음 턴 [합체]로 강화형 전환.
///    군집 상태로 처치하면 [누수 데이터 수집] +1 보너스(전체 동시 처치).
///  - 강화형(Enhanced): 체력 40, 공격력 10. 처치 시 [재분열]로 파편 2개 분열 재등장.
///  - 분열체(Split): 체력 10(2파편), 공격력 5. 합체 불가 + 수집 보너스 없음.
///
/// 스탯/스프라이트/스폰은 VirusObjectSO·프리팹·씬에서 지정.
/// ※ 행동 확률(파편충돌 60% 등)은 단순화를 위해 매 턴 공격으로 구현 — 밸런스 시 조정 가능.
/// </summary>
public class Fragment : Virus
{
    private enum Phase { Cluster, Enhanced, Split }

    private const int FragHp      = 5;  // 파편 1개당 체력
    private const int ClusterAtk  = 5;
    private const int EnhancedHp  = 40;
    private const int EnhancedAtk = 10;
    private const int SplitFrags  = 2;  // 재분열 시 파편 수

    [Header("강화형 스프라이트 (선택)")]
    [SerializeField] private Sprite _enhancedSprite;

    private Phase _phase = Phase.Cluster;
    private Sprite _baseSprite;
    private bool _mergeScheduled = false;

    private int FragmentCount => Mathf.CeilToInt(virusData.CurHpCnt / (float)FragHp);

    protected override Dictionary<string, string> GetActionDescriptions() =>
        new Dictionary<string, string>
        {
            { "Atk",   "남은 파편 수만큼 공격력 피해를 누적해서 가합니다." },
            { "Ready", "다음 턴 [강화형 프래그먼트]로 합체합니다." },
        };

    protected override void Start()
    {
        base.Start();
        if (virusData == null) return; // VirusMgr 부재 등으로 base.Start가 조기 반환한 경우

        var sr = GetComponent<SpriteRenderer>();
        _baseSprite = sr != null ? sr.sprite : null;

        // 군집 파편 수 4~6 → 체력 재설정
        int count = Random.Range(4, 7);
        virusData.HpCnt    = count * FragHp;
        virusData.CurHpCnt = count * FragHp;
        virusData.AtkDmg   = ClusterAtk;
        virusData.DefCnt   = 0;
        UpdateData();

        LeakDataManager.Instance.EnsureEffectsRegistered();
        RollNextActionAndUpdateIcon();
    }

    // ─── 행동 결정 ────────────────────────────────────────────────
    protected override void RollNextAction()
    {
        if (_phase == Phase.Cluster && _mergeScheduled)
        {
            NextAction = State.Ready; // 합체 예고
            return;
        }
        NextAction = State.Atk; // 파편 충돌 / 강화 돌진
    }

    // ─── 행동 실행 ────────────────────────────────────────────────
    protected override IEnumerator CoRunStateAction(State s)
    {
        // 합체 예약 시 행동 대신 합체 수행
        if (_phase == Phase.Cluster && _mergeScheduled)
        {
            _mergeScheduled = false;
            yield return CoMerge();
            yield break;
        }

        switch (_phase)
        {
            case Phase.Cluster: yield return CoFragmentClash(); break;
            case Phase.Enhanced: yield return CoEnhancedRush(); break;
            case Phase.Split:    yield return CoFragmentClash(); break;
        }
    }

    // 파편 충돌: 남은 파편 수만큼 공격력 중복 피해
    private IEnumerator CoFragmentClash()
    {
        int count = Mathf.Max(1, FragmentCount);
        int dmg = virusData.AtkDmg * count;
        yield return CoCustomAttack(dmg);
    }

    // 강화 돌진: 공격력(10) 피해
    private IEnumerator CoEnhancedRush()
    {
        yield return CoCustomAttack(virusData.AtkDmg);
    }

    // 합체: 강화형으로 전환
    private IEnumerator CoMerge()
    {
        _phase = Phase.Enhanced;
        virusData.HpCnt    = EnhancedHp;
        virusData.CurHpCnt = EnhancedHp;
        virusData.AtkDmg   = EnhancedAtk;
        virusData.DefCnt   = 0;
        SetSprite(_enhancedSprite);
        UpdateData();
        yield return CoNudge();
    }

    // ─── 피해 처리 ────────────────────────────────────────────────
    public override int ApplyDamage(int damage)
    {
        int remaining = damage;

        if (virusData.DefCnt > 0)
        {
            int used = Mathf.Min(virusData.DefCnt, remaining);
            virusData.DefCnt -= used;
            remaining -= used;
        }
        if (remaining > 0 && virusData.CurHpCnt > 0)
        {
            int used = Mathf.Min(virusData.CurHpCnt, remaining);
            virusData.CurHpCnt -= used;
            remaining -= used;
        }
        UpdateData();

        if (virusData.CurHpCnt <= 0)
        {
            OnDeath();
            return remaining;
        }

        // 군집: 파편 1개 이하로 줄면 다음 턴 [합체] 예약 + 예고 아이콘
        if (_phase == Phase.Cluster && !_mergeScheduled && FragmentCount < 2)
        {
            _mergeScheduled = true;
            if (enemyUIController != null)
                enemyUIController.state.UpdateStateImage(State.Ready);
        }
        return remaining;
    }

    // ─── 사망/전환 처리 ──────────────────────────────────────────
    protected override void OnDeath()
    {
        if (_phase == Phase.Enhanced)
        {
            // 재분열: 파편 2개로 분열 재등장 (실제 사망 아님)
            StartCoroutine(CoResplit());
            return;
        }

        if (_phase == Phase.Cluster)
        {
            // 전체 동시 처치 보너스
            LeakDataManager.Instance.AddCollect(1);
            Debug.Log("[Fragment] 군집 동시 처치 — 수집 +1");
        }
        // 분열체(Split) 처치는 보너스 없음

        base.OnDeath();
    }

    private IEnumerator CoResplit()
    {
        _phase = Phase.Split;
        virusData.HpCnt    = SplitFrags * FragHp;
        virusData.CurHpCnt = SplitFrags * FragHp;
        virusData.AtkDmg   = ClusterAtk;
        virusData.DefCnt   = 0;
        SetSprite(_baseSprite);
        UpdateData();
        RollNextActionAndUpdateIcon();
        Debug.Log("[Fragment] 강화형 처치 → 재분열 (파편 2개, 합체·수집 불가)");
        yield return null;
    }

    // ─── 헬퍼 ─────────────────────────────────────────────────────
    private void SetSprite(Sprite sp)
    {
        if (sp == null) return;
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.sprite = sp;
    }

    private IEnumerator CoCustomAttack(int damage)
    {
        Transform playerTr = PlayerManager.instance != null ? PlayerManager.instance.transform : null;
        if (playerTr == null) yield break;

        Vector3 start = _originPos;
        Vector3 target = playerTr.position;
        target.y = start.y;

        yield return LerpPos(start, target, 0.3f);
        PlayerManager.instance.TakeDamage(damage);
        yield return new WaitForSeconds(0.1f);
        yield return LerpPos(target, start, 0.3f);
        transform.position = start;
    }

    private IEnumerator CoNudge()
    {
        Vector3 start = _originPos;
        Vector3 up = start + new Vector3(0f, 0.20f, 0f);
        yield return LerpPos(start, up, 0.15f);
        yield return LerpPos(up, start, 0.15f);
        transform.position = start;
    }
}
