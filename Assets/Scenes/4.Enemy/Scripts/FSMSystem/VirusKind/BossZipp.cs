using System.Collections;
using UnityEngine;

public class BossZipp : Virus
{
    [Header("보스 소환 설정")]
    [Tooltip("소환할 일반 바이러스 프리팹들을 넣어주세요.")]
    public GameObject[] randomVirusPrefabs;

    [Header("페이즈별 외형 이미지")]
    public Sprite phase1Sprite; // 평범한 zip 파일
    public Sprite phase2Sprite; // 사람과 비슷한 형태
    public Sprite phase3Sprite; // 지퍼가 열린 검은색 형체

    // 모습은 변신 모션이 시작될 때 바뀐다. 그때까지의 피격은 이전 모습으로 재생한다.
    private int _form = 1;
    private Coroutine _shift;

    protected override string IdleStateName => _form == 1 ? base.IdleStateName : "Base Layer.Phase" + _form;
    protected override string AttackStateName => _form == 1 ? base.AttackStateName : MotionStateName("Attack");
    protected override string MotionStateName(string motion) => _form == 1 ? base.MotionStateName(motion) : IdleStateName + motion;
    protected override BossStrike Strike => _form switch { 1 => BossStrike.Zip, 2 => BossStrike.ZipCoat, _ => BossStrike.ZipOpen };

    private int _currentPhase = 1;
    private int _turnInPhase = 0; // 현재 페이즈에서 진행된 턴 수
    private int _phase3DotDamage = 1; // 3페이즈 누적 지속 피해량

    protected override void Start()
    {
        if (VirusMgr.instance == null) return;
        InitData();

        // 💡 1페이즈 기본 이미지 적용
        ChangeSprite(phase1Sprite);

        // 보스 스폰 위치 강제 확인
        if (spawnNum != 3)
        {
            Debug.LogError("[BossZipp] 보스는 반드시 Spawn3 (3번 슬롯)에 스폰되어야 합니다! 현재 위치: " + transform.parent.name);
        }

        RollNextActionAndUpdateIcon();
    }

    protected override void RollNextAction()
    {
        CheckPhaseTransition(); // 페이즈가 넘어갔는지 확인
        _turnInPhase++;

        if (_currentPhase == 1)
        {
            // 3턴째, 6턴째, 9턴째... 에 소환 (첫 2턴 대기 조건 충족)
            if (_turnInPhase % 3 == 0)
                NextAction = State.Sup;
            else
                NextAction = State.Idle;
        }
        else if (_currentPhase == 2)
        {
            // 3가지 행동 완전 랜덤
            int rand = Random.Range(0, 3);
            if (rand == 0) NextAction = State.Atk;
            else if (rand == 1) NextAction = State.Sup;
            else NextAction = State.Def;
        }
        else if (_currentPhase == 3)
        {
            // 공격 60%, 용량 확보(버프) 40%
            int rand = Random.Range(0, 100);
            if (rand < 60) NextAction = State.Atk;
            else NextAction = State.Debuf;
        }
    }

    // 체력이 기준까지 내려간 순간 페이즈를 넘긴다. 카드, 사격, 검역 피해가 모두 이곳을 지난다.
    public override int ApplyDamage(int damage)
    {
        int remaining = base.ApplyDamage(damage);
        if (virusData.CurHpCnt > 0) CheckPhaseTransition();
        return remaining;
    }

    // 한 번에 크게 맞으면 2페이즈를 건너뛴다. 회복해도 이전 페이즈로 돌아가지 않는다.
    private void CheckPhaseTransition()
    {
        float hpRatio = (float)virusData.CurHpCnt / virusData.HpCnt;
        int next = hpRatio <= 0.25f ? 3 : hpRatio <= 0.5f ? 2 : 1;
        if (next <= _currentPhase) return;

        _currentPhase = next;
        _turnInPhase = 0;
        Debug.Log($"[BossZipp] {next}페이즈 진입");
        if (_shift != null) StopCoroutine(_shift);
        _shift = StartCoroutine(CoPhaseShift(next));
        // 적 턴에 바뀌면 턴이 끝날 때 다음 행동을 정하므로 여기서는 플레이어 턴에만 다시 정한다.
        if (GameManager.PlayerTurn) RollNextActionAndUpdateIcon();
    }

    // 2페이즈는 코트를 목까지 잠그고, 3페이즈는 지퍼가 터지며 본체가 쏟아져 나온다. 끝날 때까지 다음 행동을 미룬다.
    private IEnumerator CoPhaseShift(int form)
    {
        const float gather = .6f, release = .5f;
        HoldAction(HitLength + gather + release + .1f);
        yield return new WaitForSeconds(HitLength);
        while (AttackHome.HasValue) yield return null; // 공격하다가 반사 피해를 받았으면 돌아온 뒤 변신한다.
        _form = form;
        ChangeSprite(form == 2 ? phase2Sprite : phase3Sprite);
        yield return CoMotionRange("Enter", 0f, .499f, gather);
        if (CameraShake.Instance) CameraShake.Instance.ShakeImpact();
        GameAudio.Play("buff");
        yield return CoMotionRange("Enter", .5f, 1f, release);
        _shift = null;
    }

    // 이미지를 교체하는 공통 함수
    private void ChangeSprite(Sprite newSprite)
    {
        if (newSprite != null)
        {
            // 부모 클래스(Virus)에 있는 SpriteRenderer에 접근하여 이미지를 바꿉니다.
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sprite = newSprite;
            }
        }
    }

    protected override IEnumerator CoRunStateAction(State s)
    {
        // 💡 1. 3페이즈 지속 피해 (도트 데미지 흡혈)
        if (_currentPhase == 3)
        {
            yield return CoMotionWindup("Drain");

            int hpBeforeDot = PlayerManager.instance.currentHP; // 피해 전 체력 저장

            Debug.Log($"[바이러스 침투] 플레이어에게 {_phase3DotDamage}의 지속 피해를 입힙니다.");
            PlayerManager.instance.currentDotDamage = _phase3DotDamage; // UI 동기화용 변수 업데이트
            PlayerManager.instance.TakeDamage(_phase3DotDamage);

            // 실제 들어간 데미지 계산 및 흡혈
            int dotDamageDealt = hpBeforeDot - PlayerManager.instance.currentHP;
            if (dotDamageDealt > 0)
            {
                int healAmount = dotDamageDealt / 2; // 절반 회복 (소수점 버림)
                if (healAmount > 0)
                {
                    if (virusData.CurHpCnt < virusData.HpCnt && HasMotion("Drain")) StatusPulse.Heal(this);
                    virusData.CurHpCnt = Mathf.Min(virusData.HpCnt, virusData.CurHpCnt + healAmount);
                    UpdateData();
                    Debug.Log($"[침투 흡혈] 지속 피해의 절반인 {healAmount}만큼 보스가 회복했습니다!");
                }
            }

            _phase3DotDamage++;
            yield return CoMotionRecover();
        }

        // 💡 2. 상태에 따른 실제 행동 실행 및 기본 공격 흡혈
        switch (s)
        {
            case State.Atk:
                int hpBeforeAtk = PlayerManager.instance.currentHP; // 공격 전 체력 저장

                yield return CoAttack(); // 부모의 기본 공격 실행 (데미지 적용됨)

                // 3페이즈라면 기본 공격 후 흡혈 로직 실행
                if (_currentPhase == 3)
                {
                    int atkDamageDealt = hpBeforeAtk - PlayerManager.instance.currentHP;
                    if (atkDamageDealt > 0)
                    {
                        int healAmount = atkDamageDealt / 2; // 절반 회복
                        if (healAmount > 0)
                        {
                            if (virusData.CurHpCnt < virusData.HpCnt && HasMotion("Drain")) StatusPulse.Heal(this);
                            virusData.CurHpCnt = Mathf.Min(virusData.HpCnt, virusData.CurHpCnt + healAmount);
                            UpdateData();
                            Debug.Log($"[공격 흡혈] 입힌 피해({atkDamageDealt})의 절반인 {healAmount}만큼 보스가 회복했습니다!");
                        }
                    }
                }
                break;

            case State.Sup:
                yield return CoUnzipSummon();
                break;
            case State.Def:
                yield return CoZipHeal();
                break;
            case State.Debuf:
                yield return CoCapacitySecure();
                break;
            default:
                yield return new WaitForSeconds(0.5f);
                break;
        }
    }

    // ==========================================
    // 보스 전용 특수 패턴 코루틴들 (이전과 동일)
    // ==========================================

    private IEnumerator CoUnzipSummon()
    {
        Debug.Log("[보스 패턴] 압축 풀기! 몬스터를 소환합니다.");

        yield return CoMotionWindup("Summon");

        int summonCount = (_currentPhase == 1) ? 2 : 1;
        int spawned = 0;

        // 💡 [수정] VirusSpawn 인스턴스를 통해 스폰 위치와 빈 공간을 확인합니다.
        if (VirusSpawn.instance != null)
        {
            // 스폰 슬롯 0번(Spawn1)과 1번(Spawn2)을 확인
            for (int i = 0; i < 2; i++)
            {
                if (VirusSpawn.instance.spawns[i].childCount == 0 && spawned < summonCount)
                {
                    SpawnRandomVirus(i); // 인덱스 번호를 넘겨줌
                    spawned++;
                }
            }
        }

        if (spawned == 0)
        {
            Debug.Log("모든 스폰 공간이 차있어 소환을 건너뜁니다.");
        }

        yield return CoMotionRecover();
    }

    // 💡 [수정] 스포너의 SpawnVirus를 호출하여 몬스터 생성과 UI 할당을 동시에 처리합니다.
    private void SpawnRandomVirus(int spawnIndex)
    {
        if (randomVirusPrefabs == null || randomVirusPrefabs.Length == 0) return;

        int rand = Random.Range(0, randomVirusPrefabs.Length);
        GameObject prefabToSpawn = randomVirusPrefabs[rand];

        // 스포너에게 특정 위치(spawnIndex)에 특정 몬스터(prefabToSpawn)를 소환하라고 명령
        VirusSpawn.instance.FitSlot(spawnIndex, prefabToSpawn, VirusSpawn.AloneSize, true);
        VirusSpawn.instance.SpawnVirus(spawnIndex, prefabToSpawn);

        // 💡 [선택사항] 몬스터가 늘어났으므로 GameManager의 적 숫자도 올려줍니다 (스테이지 클리어 판정 오류 방지)
        if (VirusSpawn.instance != null)
        {
            VirusSpawn.instance.virusCnt++;
        }
    }

    private IEnumerator CoZipHeal()
    {
        yield return CoMotionWindup("Compress");

        int healAmt = Random.Range(10, 21);

        if (virusData.CurHpCnt < virusData.HpCnt && HasMotion("Compress")) StatusPulse.Heal(this);
        virusData.CurHpCnt = Mathf.Min(virusData.HpCnt, virusData.CurHpCnt + healAmt);

        Debug.Log($"[보스 패턴] 압축 하기! 체력을 {healAmt} 회복했습니다. (현재 체력: {virusData.CurHpCnt})");
        UpdateData();

        yield return CoMotionRecover();
    }

    private IEnumerator CoCapacitySecure()
    {
        yield return CoMotionWindup("Reform");

        int consumeHp = virusData.CurHpCnt / 10;

        if (consumeHp < 1) consumeHp = 1;
        if (consumeHp >= virusData.CurHpCnt) consumeHp = virusData.CurHpCnt - 1;

        virusData.CurHpCnt -= consumeHp;

        ChangeAtkValue(5);
        if (HasMotion("Reform")) StatusPulse.Power(this);

        int addDef = Mathf.Max(0, consumeHp - 1);
        if (addDef > 0)
        {
            ChangeDefenseValue(addDef);
        }

        Debug.Log($"[보스 패턴] 용량 확보! 체력을 {consumeHp} 소모하여 공격력 5, 방어력 {addDef} 증가!");
        UpdateData();

        yield return CoMotionRecover();
    }

    protected override void OnDeath()
    {
        PlayFall();
        VirusSpawn.instance.SetDiscountVirusCount();

        if (VirusSpawn.instance.virusCnt <= 0)
            InvokeOnDeathBoss();

        if (enemyUIController != null) enemyUIController.panel.SetActive(false);

        Destroy(gameObject);
    }
}
