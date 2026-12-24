using System.Collections;
using System.Collections.Generic;
using TMPro;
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
    private const int ClusterAtk  = 3;
    private const int EnhancedHp  = 40;
    private const int EnhancedAtk = 10;
    private const int SplitFrags  = 2;  // 재분열 시 파편 수

    [Header("강화형 스프라이트 (선택)")]
    [SerializeField] private Sprite _enhancedSprite;

    [Header("파편 수 표시 (선택 — 미지정 시 체력 바 아래에 생성)")]
    [SerializeField] private TextMeshProUGUI _fragmentCountText;

    [Header("파편 스택 비주얼 (파편 수만큼 스프라이트를 겹쳐 표시)")]
    [SerializeField] private bool _showStackedSprites = true;
    [SerializeField] private Vector3 _stackOffset = new Vector3(0.2f, 0.12f, 0f);

    private SpriteRenderer _mainRenderer;
    private readonly List<SpriteRenderer> _extraSprites = new List<SpriteRenderer>();

    private Phase _phase = Phase.Cluster;
    private Sprite _baseSprite;
    private bool _mergeScheduled = false;

    private int FragmentCount => Mathf.CeilToInt(virusData.CurHpCnt / (float)FragHp);

    // 파편 수/상태를 플레이어에게 표시 (피해·합체·재분열 시마다 UpdateData 통해 자동 갱신)
    public override void UpdateData()
    {
        base.UpdateData();

        if (!_fragmentCountText && enemyUIController && enemyUIController.healthBar)
        {
            // 기존 상태창에서는 hp와 def가 같은 텍스트를 참조한다.
            var bar = enemyUIController.healthBar;
            var label = new GameObject("FragmentCount", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(bar.transform, false);
            _fragmentCountText = label.GetComponent<TextMeshProUGUI>();
            var rect = _fragmentCountText.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
            rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = new Vector2(0, -2);
            rect.sizeDelta = new Vector2(200, 32);
            _fragmentCountText.font = bar.hpText.font;
            _fragmentCountText.fontSize = 22;
            _fragmentCountText.alignment = TextAlignmentOptions.Center;
            _fragmentCountText.enableWordWrapping = false;
            _fragmentCountText.raycastTarget = false;
            label.AddComponent<UnityEngine.UI.Shadow>();
        }
        if (_fragmentCountText) _fragmentCountText.text = GetFragmentLabel();
        RefreshStackVisual();
    }

    private string GetFragmentLabel()
    {
        switch (_phase)
        {
            case Phase.Cluster:  return $"파편 {Mathf.Max(1, FragmentCount)}개";
            case Phase.Split:    return $"분열 파편 {Mathf.Max(1, FragmentCount)}개";
            case Phase.Enhanced: return "강화형";
            default:             return "";
        }
    }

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

        _mainRenderer = GetComponent<SpriteRenderer>();
        _baseSprite = _mainRenderer != null ? _mainRenderer.sprite : null;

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
        if (sp == null || _mainRenderer == null) return;
        _mainRenderer.sprite = sp;
    }

    // 파편 수만큼 스프라이트를 겹쳐 표시 (메인 렌더러 1개 + 추가 복제본 (파편수-1)개)
    private void RefreshStackVisual()
    {
        if (!_showStackedSprites || _mainRenderer == null) return;

        // 강화형은 단일 몸체 → 추가 스프라이트 없음
        int visualCount = (_phase == Phase.Enhanced) ? 1 : Mathf.Max(1, FragmentCount);
        int extras = visualCount - 1;

        // 필요한 만큼 복제본 확보 (재사용 풀)
        while (_extraSprites.Count < extras)
            _extraSprites.Add(CreateExtraSprite(_extraSprites.Count + 1));

        for (int i = 0; i < _extraSprites.Count; i++)
        {
            SpriteRenderer sr = _extraSprites[i];
            if (sr == null) continue;

            bool active = i < extras;
            if (sr.gameObject.activeSelf != active) sr.gameObject.SetActive(active);
            if (active)
            {
                sr.sprite = _mainRenderer.sprite;
                sr.color  = _mainRenderer.color;
            }
        }
    }

    private SpriteRenderer CreateExtraSprite(int index)
    {
        var go = new GameObject($"FragmentStack_{index}");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = _stackOffset * index; // 뒤로 갈수록 오프셋 누적
        go.transform.localScale = Vector3.one;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite         = _mainRenderer.sprite;
        sr.sharedMaterial = _mainRenderer.sharedMaterial;
        sr.sortingLayerID = _mainRenderer.sortingLayerID;
        sr.sortingOrder   = _mainRenderer.sortingOrder - index; // 메인보다 뒤에 깔림
        sr.color          = _mainRenderer.color;
        return sr;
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
