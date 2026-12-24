using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Virus : MonoBehaviour
{
    [Header("SO������")]
    public VirusObjectSO virusObjectSO;

    [Header("���� ������")]
    public SpriteRenderer image;

    //public TextMeshProUGUI atkDmgText;
    //public TextMeshProUGUI hpCntText;

    [HideInInspector]
    public VirusData virusData;
    public int RandState;

    public int spawnNum;

    public bool virusState = false;

    public EnemyUIController enemyUIController;

    public State NextAction { get; protected set; }

    /// <summary>보스 처치/챕터 클리어 조건 달성 시 발행. GameManager가 구독하여 챕터 전환을 시작한다.</summary>
    public static event System.Action OnBossDeath;

    /// <summary>보스 서브클래스의 OnDeath()에서 호출. OnBossDeath 이벤트를 발행한다.</summary>
    protected void InvokeOnDeathBoss()
    {
        OnBossDeath?.Invoke();
    }

    private Coroutine _actionCo;
    protected Vector3 _originPos;
    private Vector3 _originScale;

    [Header("Action Params")]
    private float atkMoveDuration = 0.3f;
    private float atkPause = 0.1f;
    private float supScaleMul = 1.15f;
    private float supDuration = 0.5f;
    private float defYOffset = 0.20f;
    private float defDuration = 0.3f;

    public void InitData()
    {
        virusData = new VirusData(virusObjectSO.virusIndex, virusObjectSO.virusImage, virusObjectSO.virusName, virusObjectSO.virusAtk, virusObjectSO.virusDef, virusObjectSO.virusHp, virusObjectSO.virusHp);
        gameObject.GetComponent<SpriteRenderer>().sprite = virusData.VirusImage;
        //atkDmgText.text = virusData.AtkDmg.ToString();
        //hpCntText.text = virusData.HpCnt.ToString();

        if (transform.parent.name == "Spawn1")
            spawnNum = 1;
        else if (transform.parent.name == "Spawn2")
            spawnNum = 2;
        else if (transform.parent.name == "Spawn3")
            spawnNum = 3;
        else
            spawnNum = 0;
    }

    
    public virtual void UpdateData()
    {
        enemyUIController.atk.text = virusData.AtkDmg.ToString();
        enemyUIController.def.text = virusData.DefCnt.ToString();
        enemyUIController.healthBar.UpdateHPBar(virusData.CurHpCnt, virusData.HpCnt);

        // 보스 전용 상태 효과 UI 갱신 (일반 몬스터는 null이므로 자동 스킵)
        enemyUIController.enemyStatusUI?.RefreshStatusUI();
    }
    public enum State
    {
        Idle,
        Atk,
        Def,
        Sup,
        Ready,      // ���� �غ�
        Bomb,
        Debuf,
        Death
    }


    private void Awake()
    {
        _originPos = transform.position;
        _originScale = transform.localScale;
    }

    protected virtual void Start()
    {
        if (VirusMgr.instance == null)
        {
            Debug.LogError("CardMgr.instance�� �ʱ�ȭ���� �ʾҽ��ϴ�.");
            return;
        }
        
        Debug.Log($"바이러스 수: {VirusSpawn.instance.virusCnt}");

        if (virusData == null) InitData();

        if (enemyUIController != null)
        {
            enemyUIController.panel.SetActive(true); // Ȥ�� �������� UI �г� ���� Ȱ��ȭ
            UpdateData(); // ���� ü��, ���ݷ�, ������ UI �ؽ�Ʈ�� Ȯ���ϰ� ���� (�̹� �����ν� �Լ� Ȱ��!)
            enemyUIController.state.OverrideDescriptions(GetActionDescriptions());
        }

        // ������ �� ������ ��������
        RollNextActionAndUpdateIcon();
    }

    //private void Update()
    //{
    //    if (virusData.CurHpCnt <= 0)
    //    {
    //        Debug.Log("���̷��� ��ġ");
    //        Destroy(enemyUIController.gameObject);
    //        Destroy(gameObject);
    //    }
    //}

    protected virtual Dictionary<string, string> GetActionDescriptions() => new Dictionary<string, string>();

    public virtual void RollNextActionAndUpdateIcon()
    {
        RollNextAction();

        if (enemyUIController != null)
        {
            enemyUIController.state.UpdateStateImage(NextAction);
        }
    }

    //protected virtual void RollNextAction()
    //{
    //    GetRandState();
    //    NextAction = (State)RandState;
    //}
    protected virtual void RollNextAction()
    {
        // 1. �Ϲ����� ����(�θ� ������ �״�� ���� �ֵ�)�� �ൿ Ǯ
        State[] basicStates = { State.Atk, State.Def, State.Sup };

        // 2. �迭 �ȿ����� �������� ����
        int randomIndex = Random.Range(0, basicStates.Length);
        NextAction = basicStates[randomIndex];
    }


    public int ChangeStateRand(int endNum)
    {
        int check = Random.Range(1, endNum);
        return check;
    }

    public void ChangeAtkValue(int atk)
    {
        virusData.AtkDmg += atk;
    }
    
    public void ChangeDefenseValue(int def)
    {
        virusData.DefCnt += def;
    }

    private static readonly int AttackTime = Animator.StringToHash("AttackTime");
    protected virtual string AttackStateName => "Base Layer.BossAttack";
    protected virtual string IdleStateName => "Base Layer.Idle";

    protected virtual string MotionStateName(string motion) => "Base Layer." + motion;

    // 제자리 행동은 0.8초이며, 0.4초에 효과가 발생한다.
    protected const float MotionLength = 0.8f;
    private const float MotionImpact = 0.4f;
    protected const float HitLength = 0.3f;
    protected virtual BossStrike Strike => BossStrike.Zip;

    // 돌진 중에는 출발 위치의 체력 바와 다음 행동 아이콘을 유지한다.
    public Bounds? AttackHome { get; private set; }

    // 사격 순간의 몸통 위치를 로컬 좌표로 지정한다.
    public virtual Vector2 ShotAnchor => new Vector2(-.16f, .12f);

    private Animator _motionAnimator;
    private float _actionReadyTime;

    private bool TryGetMotion(string stateName, out Animator animator) =>
        TryGetComponent(out animator) && animator.isActiveAndEnabled
        && animator.runtimeAnimatorController && animator.HasState(0, Animator.StringToHash(stateName));

    /// <summary>아이의 공격을 받았을 때 호출한다. 피격 상태가 없는 적은 아무 동작도 하지 않는다.</summary>
    public void PlayHitMotion()
    {
        string state = MotionStateName("Hit");
        if (!TryGetMotion(state, out Animator animator)) return;
        animator.Play(state, 0, 0f); // 끝나면 컨트롤러가 대기로 되돌린다.
        HoldAction(HitLength);
    }

    /// <summary>지정한 시간 동안 다음 행동을 미룬다.</summary>
    protected void HoldAction(float seconds) => _actionReadyTime = Mathf.Max(_actionReadyTime, Time.time + seconds);

    /// <summary>특수 행동의 준비 동작을 효과 발생 직전까지 재생한다. 모션이 없으면 바로 끝난다.</summary>
    protected IEnumerator CoMotionWindup(string motion)
    {
        _motionAnimator = null;
        string state = MotionStateName(motion);
        if (!TryGetMotion(state, out Animator animator)) yield break;

        _motionAnimator = animator;
        animator.Play(state, 0, 0f);
        for (float t = 0f; t < MotionImpact; t += Time.deltaTime)
        {
            animator.SetFloat(AttackTime, Mathf.Min(t / MotionLength, 0.499f));
            yield return null;
        }
        animator.SetFloat(AttackTime, MotionImpact / MotionLength);
    }

    protected bool HasMotion(string motion) => TryGetMotion(MotionStateName(motion), out _);

    /// <summary>모션의 from~to 구간(0~1)을 지정한 시간 동안 재생한다.</summary>
    protected IEnumerator CoMotionRange(string motion, float from, float to, float duration)
    {
        string state = MotionStateName(motion);
        if (!TryGetMotion(state, out Animator animator)) yield break;
        animator.Play(state, 0, 0f);
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            animator.SetFloat(AttackTime, Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        animator.SetFloat(AttackTime, to);
        if (to >= 1f) animator.Play(IdleStateName, 0, 0f);
    }

    /// <summary>효과가 발생한 뒤의 동작을 재생한다. 모션이 없으면 기존처럼 0.5초 기다린다.</summary>
    protected IEnumerator CoMotionRecover(float end = MotionLength)
    {
        Animator animator = _motionAnimator;
        _motionAnimator = null;
        if (!animator)
        {
            yield return new WaitForSeconds(0.5f);
            yield break;
        }

        for (float t = MotionImpact; t < end; t += Time.deltaTime)
        {
            if (!animator) yield break;
            animator.SetFloat(AttackTime, t / MotionLength);
            yield return null;
        }
        if (animator && end >= MotionLength) animator.Play(IdleStateName, 0, 0f);
    }

    // 모든 직접 공격 클립은 정규화 시간 0.367부터 돌진하고 0.5에서 타격한다.
    private IEnumerator CoStrike(PlayerManager player, Animator animator, BossStrike move, bool feint)
    {
        Vector3 home = transform.position;
        Vector3 tip = transform.TransformVector(move.Tip);
        Vector3 contact = player.transform.TransformPoint(.16f, 0f, 0f);
        contact.y += tip.y;
        contact.z = home.z;
        Vector3 front = contact - tip;
        Vector3 pullback = transform.TransformVector(.085f, 0f, 0f);
        Vector3 lift = transform.TransformVector(0f, move.Lift, 0f);

        if (TryGetComponent(out SpriteRenderer body)) AttackHome = body.bounds;
        TryGetComponent(out StrikeEffects effects);
        try
        {
            // 등 뒤로 무게를 싣고, 돌진 중에만 몸을 뻗은 포즈를 쓴다.
            float elapsed = 0f;
            while (elapsed < move.Windup + move.Dash)
            {
                if (!player || !animator) yield break;
                if (elapsed < move.Windup)
                {
                    float t = elapsed / move.Windup;
                    animator.SetFloat(AttackTime, t * .36f);
                    transform.position = home + pullback * Mathf.SmoothStep(0f, 1f, t);
                }
                else
                {
                    float t = (elapsed - move.Windup) / move.Dash;
                    if (effects && !feint) effects.Trail(move.Accent);
                    animator.SetFloat(AttackTime, Mathf.Lerp(.37f, .495f, t));
                    transform.position = Vector3.Lerp(home + pullback, front, t * (.6f + .4f * t))
                                       + lift * (4f * t * (1f - t));
                }
                yield return null;
                elapsed += Time.deltaTime;
            }

            if (!player || !animator) yield break;
            transform.position = front;
            animator.SetFloat(AttackTime, .5f);
            if (!feint) HitPlayer(virusData.AtkDmg, contact, move);

            // 타격 자세만 잠깐 멈춘 뒤 무게가 앞으로 쏠렸다 풀린다. 게임 시간은 건드리지 않는다.
            for (float t = 0f; t < move.Stop + move.Finish; t += Time.deltaTime)
            {
                if (!animator) yield break;
                float u = Mathf.Clamp01((t - move.Stop) / move.Finish);
                animator.SetFloat(AttackTime, .5f + .49f * u);
                transform.position = front + pullback * (u * (2.2f * u - 1.6f));
                yield return null;
            }
        }
        finally
        {
            AttackHome = null;
            if (this) transform.position = home;
            if (animator && animator.isActiveAndEnabled) animator.Play(IdleStateName, 0, 0f);
        }
    }

    // 직접 공격만 화면을 흔든다. 제자리 기술은 아이 쪽에 명중 또는 방어 표시만 남긴다.
    protected void HitPlayer(int damage, Vector3? contact = null, BossStrike? move = null, Vector3? origin = null)
    {
        var player = PlayerManager.instance;
        if (!player) return;
        int before = player.currentHP;
        Vector3 point = contact ?? player.transform.TransformPoint(.16f, .08f, 0f);
        player.TakeDamage(damage);
        if (damage <= 0 || !player) return;
        bool blocked = player.currentHP >= before;
        var attack = move ?? Strike;
        CombatImpact.Play(GetComponent<SpriteRenderer>(), point, attack.Accent, blocked, origin);
        if (blocked || !contact.HasValue) return;
        if (TryGetComponent(out StrikeEffects effects)) effects.Ignite(point, attack.BurstIndex);
        if (CameraShake.Instance) CameraShake.Instance.ShakeImpact();
        if (enemyUIController) AttackEdgeGlow.Flash(enemyUIController);
    }

    /// <summary>기본 공격. stateName을 넘기면 같은 이동과 타격에 다른 공격 모션을 쓴다.</summary>
    /// <param name="feint">참이면 피해와 화면 연출 없이 동작만 보여 준다.</param>
    protected IEnumerator CoAttack(string stateName = null, bool feint = false, BossStrike? strike = null)
    {
        var player = PlayerManager.instance;
        if (!player) yield break;

        stateName ??= AttackStateName;
        if (TryGetMotion(stateName, out Animator animator))
        {
            animator.Play(stateName, 0, 0f);
            yield return CoStrike(player, animator, strike ?? Strike, feint);
            yield break;
        }

        // 공격 상태가 없는 일반 적과 루트킷은 기존 이동을 유지한다.
        Vector3 start = _originPos;
        Vector3 target = player.transform.position;
        target.y = start.y;
        yield return LerpPos(start, target, atkMoveDuration);
        if (!feint) player.TakeDamage(virusData.AtkDmg);
        if (atkPause > 0f) yield return new WaitForSeconds(atkPause);
        yield return LerpPos(target, start, atkMoveDuration);
        transform.position = start;
    }

    protected IEnumerator CoSupport()
    {
        // ��ǥ: Ŀ���ٰ� �۾��� + ���ݷ� ����
        ChangeAtkValue(3);
        UpdateData();

        Vector3 start = _originScale;
        Vector3 big = start * supScaleMul;

        yield return LerpScale(start, big, supDuration);
        yield return LerpScale(big, start, supDuration);

        transform.localScale = start;
    }

    protected IEnumerator CoDefend()
    {
        // ��ǥ: y������ �ö󰬴� ������ + ���� ����
        ChangeDefenseValue(3);
        UpdateData();
        
        Vector3 start = _originPos;
        Vector3 up = start + new Vector3(0f, defYOffset, 0f);

        yield return LerpPos(start, up, defDuration);
        yield return LerpPos(up, start, defDuration);

        transform.position = start;
    }

    protected IEnumerator LerpPos(Vector3 start, Vector3 target, float dur)
    {
        float t = 0f;
        dur = Mathf.Max(0.0001f, dur);

        while (t < 1f)
        {
            t += Time.deltaTime / dur;
            float easedT = Mathf.SmoothStep(0f, 1f, t);
            transform.position = Vector3.Lerp(start, target, easedT);
            yield return null;
        }
        transform.position = target;
    }

    private IEnumerator LerpScale(Vector3 a, Vector3 b, float dur)
    {
        float t = 0f;
        dur = Mathf.Max(0.0001f, dur);
        while (t < 1f)
        {
            t += Time.deltaTime / dur;
            transform.localScale = Vector3.Lerp(a, b, t);
            yield return null;
        }
        transform.localScale = b;
    }

    public IEnumerator CoDoOneAction()
    {

        // �ൿ ����
        // 피격 모션이 끝난 뒤 행동한다.
        while (Time.time < _actionReadyTime) yield return null;

        yield return CoRunStateAction(NextAction);
    }

    protected virtual IEnumerator CoRunStateAction(State s)
    {
        switch (s)
        {
            case State.Atk:
                yield return CoAttack();
                break;
            case State.Sup:
                yield return CoSupport();
                break;
            case State.Def:
                yield return CoDefend();
                break;
            case State.Death:
                Destroy(gameObject);
                yield break;
            default:
                // Idle/Death�� �׳� �Ѿ

                yield break;
        }
        //RollNextAction();
    }

    public virtual int ApplyDamage(int damage)
    {
        int remaining = damage;
        
        // ���� ����
        if (virusData.DefCnt > 0)
        {
            int defUsed = Mathf.Min(virusData.DefCnt, remaining);
            virusData.DefCnt = Mathf.Max(0, virusData.DefCnt - defUsed);
            remaining -= defUsed;
        }
        
        // ���� ��������ŭ ü�� ����
        if (remaining > 0 && virusData.CurHpCnt > 0)
        {
            int hpUsed = Mathf.Min(virusData.CurHpCnt, remaining);
            virusData.CurHpCnt = Mathf.Max(0, virusData.CurHpCnt - hpUsed);
            remaining -= hpUsed;
        }
        
        UpdateData();
        
        Debug.Log($"[Enemy] ���� ������: {damage}, ���� ü��: {virusData.CurHpCnt}");

        if (virusData.CurHpCnt <= 0)
        {
            // Death state�� ���� ����
            OnDeath();
        }

        return remaining;
    }

    // 방어력을 무시하고 체력만 직접 감소시키는 고정 피해 (바이러스 박멸 등)
    public virtual void ApplyTrueDamage(int damage)
    {
        if (virusData.CurHpCnt > 0)
        {
            virusData.CurHpCnt = Mathf.Max(0, virusData.CurHpCnt - damage);
        }

        UpdateData();

        Debug.Log($"[Enemy] 방어 무시 피해: {damage}, 현재 체력: {virusData.CurHpCnt}");

        if (virusData.CurHpCnt <= 0)
        {
            OnDeath();
        }
    }
    // ���� ó���� ����ϴ� �Լ� �߰�
    protected virtual void OnDeath()
    {
        VirusSpawn.instance.SetDiscountVirusCount();
        
        if (VirusSpawn.instance.virusCnt <= 0)
        {
            VirusSpawn.instance.StartCoroutine(VirusSpawn.instance.GetReward());
        }

        //gameObject.SetActive(false);


        // ���� UI�� ���� ���� �Ѵٸ�:
        if (enemyUIController != null) enemyUIController.panel.SetActive(false);

        Destroy(gameObject);
    }

    
}
