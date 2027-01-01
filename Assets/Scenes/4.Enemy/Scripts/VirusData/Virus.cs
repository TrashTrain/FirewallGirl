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
        PlayFall();
        PlayerManager.instance.TriggerVirusKilled(this);
        OnBossDeath?.Invoke();
    }

    private Coroutine _actionCo;
    protected Vector3 _originPos;

    [Header("Action Params")]
    private float atkMoveDuration = 0.3f;
    private float atkPause = 0.1f;
    private float defYOffset = 0.20f;
    private float defDuration = 0.3f;

    public void InitData()
    {
        virusData = new VirusData(virusObjectSO.virusIndex, virusObjectSO.virusImage, Loc.T(virusObjectSO.virusName), virusObjectSO.virusAtk, virusObjectSO.virusDef, virusObjectSO.virusHp, virusObjectSO.virusHp);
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

    // 모든 직접 공격 클립의 정규화 시간: 0 준비, 0.367 돌진, 0.4 도착해서 치켜듦, 0.433 스미어, 0.5 타격.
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
        // 한 걸음 앞에 멈춰 서서 치켜든 뒤, 휘두르면서 나머지 거리를 파고든다.
        Vector3 stand = front + transform.TransformVector(.24f, 0f, 0f);

        if (TryGetComponent(out SpriteRenderer body)) AttackHome = body.bounds;
        TryGetComponent(out StrikeEffects effects);
        try
        {
            // 등 뒤로 무게를 싣고 돌진한다. 공격 자세는 도착한 뒤에 잡는다.
            float elapsed = 0f;
            while (elapsed < move.Approach)
            {
                if (!player || !animator) yield break;
                if (elapsed < move.Windup)
                {
                    float t = elapsed / move.Windup;
                    animator.SetFloat(AttackTime, t * .36f);
                    transform.position = home + pullback * Mathf.SmoothStep(0f, 1f, t);
                }
                else if (elapsed < move.Windup + move.Dash)
                {
                    float t = (elapsed - move.Windup) / move.Dash;
                    if (effects && !feint) effects.Trail(move.Accent);
                    animator.SetFloat(AttackTime, .38f);
                    transform.position = Vector3.Lerp(home + pullback, stand, t * (1.5f - .5f * t))
                                       + lift * (4f * t * (1f - t));
                }
                else if (elapsed < move.Approach - BossStrike.Slash)
                {
                    float t = (elapsed - move.Windup - move.Dash) / move.Ready;
                    animator.SetFloat(AttackTime, .415f);
                    transform.position = stand + pullback * Mathf.SmoothStep(0f, 1f, t);
                }
                else
                {
                    float t = (elapsed - move.Approach + BossStrike.Slash) / BossStrike.Slash;
                    animator.SetFloat(AttackTime, .465f);
                    transform.position = Vector3.Lerp(stand + pullback, front, t);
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
        CombatImpact.Play(GetComponent<SpriteRenderer>(), point, Mob ? Mob.Accent : attack.Accent, blocked, origin);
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

        // 일반 몬스터는 MobMotion으로, 공격 상태가 없는 나머지는 이동만으로 공격한다.
        yield return CoMobStrike(() =>
        {
            if (!feint) HitPlayer(virusData.AtkDmg);
        });
    }

    protected IEnumerator CoSupport()
    {
        yield return CoSpecial(() =>
        {
            ChangeAtkValue(3);
            UpdateData();
        });
    }

    protected IEnumerator CoDefend()
    {
        yield return CoGuard(() =>
        {
            ChangeDefenseValue(3);
            UpdateData();
        });
    }

    // ─── 일반 몬스터의 동작 ──────────────────────────────────────
    // 핵심 자세만 끊어 보여 준다. MobMotion이 없는 적은 이동만으로 표현한다.
    private MobMotion _mob;
    protected MobMotion Mob => _mob ? _mob : _mob = GetComponent<MobMotion>();

    protected void ShowPose(MobMotion.Pose pose)
    {
        // 자세 그림은 대기 그림보다 칸이 크므로 체력 바는 대기 때의 자리를 지킨다.
        AttackHome ??= GetComponent<SpriteRenderer>().bounds;
        Mob.Show(pose);
    }

    private void RestPose()
    {
        AttackHome = null;
        if (Mob) Mob.Rest();
    }

    /// <summary>플레이어 앞까지 돌진해 때리고 돌아온다. onHit은 타격 순간에 한 번 실행한다.</summary>
    protected IEnumerator CoMobStrike(System.Action onHit)
    {
        var player = PlayerManager.instance;
        if (!player) yield break;
        Vector3 home = _originPos;

        if (!Mob)
        {
            Vector3 target = player.transform.position;
            target.y = home.y;
            yield return LerpPos(home, target, atkMoveDuration);
            onHit?.Invoke();
            if (atkPause > 0f) yield return new WaitForSeconds(atkPause);
            yield return LerpPos(target, home, atkMoveDuration);
            yield break;
        }

        const float windup = .2f, dash = .13f, ready = .15f, slash = BossStrike.Slash, stop = .16f, back = .2f;
        Bounds body = GetComponent<SpriteRenderer>().bounds;
        Vector3 front = home;
        front.x = player.transform.TransformPoint(.16f, 0f, 0f).x + body.extents.x * .85f;
        // 줄이 다른 적도 플레이어의 발 높이로 뛰어든다.
        front.y += player.GetComponent<SpriteRenderer>().bounds.min.y - body.min.y;
        Vector3 pullback = new Vector3(body.extents.x * .18f, 0f, 0f);
        Vector3 stand = front + new Vector3(body.extents.x * .4f, 0f, 0f);
        Vector3 lift = new Vector3(0f, body.extents.y * .22f, 0f);
        try
        {
            ShowPose(MobMotion.Pose.Windup);
            for (float t = 0f; t < windup; t += Time.deltaTime)
            {
                transform.position = home + pullback * Mathf.SmoothStep(0f, 1f, t / windup);
                yield return null;
            }
            ShowPose(MobMotion.Pose.Dash);
            for (float t = 0f; t < dash; t += Time.deltaTime)
            {
                float u = t / dash;
                Mob.Trail();
                transform.position = Vector3.Lerp(home + pullback, stand, u * (1.5f - .5f * u)) + lift * (4f * u * (1f - u));
                yield return null;
            }
            // 도착해서 다시 치켜든 뒤, 늘어난 그림 한 장과 함께 파고든다.
            ShowPose(MobMotion.Pose.Windup);
            for (float t = 0f; t < ready; t += Time.deltaTime)
            {
                transform.position = stand + pullback * Mathf.SmoothStep(0f, 1f, t / ready);
                yield return null;
            }
            if (Mob.HasSmear) ShowPose(MobMotion.Pose.Smear);
            for (float t = 0f; t < slash; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(stand + pullback, front, t / slash);
                yield return null;
            }
            transform.position = front;
            ShowPose(MobMotion.Pose.Strike);
            onHit?.Invoke();
            yield return new WaitForSeconds(stop);
            Mob.Rest();
            yield return LerpPos(front, home, back);
        }
        finally
        {
            if (this)
            {
                transform.position = home;
                RestPose();
            }
        }
    }

    /// <summary>방어 자세를 취한다. 효과는 자세를 잡는 순간 적용한다.</summary>
    protected IEnumerator CoGuard(System.Action effect = null)
    {
        effect?.Invoke();
        if (!Mob)
        {
            yield return CoNudge();
            yield break;
        }
        try
        {
            ShowPose(MobMotion.Pose.Guard);
            yield return CoShake(.6f, .03f);
        }
        finally
        {
            if (this) RestPose();
        }
    }

    /// <summary>특수능력. 힘을 모은 뒤 발동 자세로 바뀌는 순간 효과를 적용한다.</summary>
    /// <param name="first">방어를 겸하는 능력은 준비 자세 대신 방어 자세로 시작한다.</param>
    protected IEnumerator CoSpecial(System.Action effect = null, MobMotion.Pose first = MobMotion.Pose.Charge)
    {
        if (!Mob)
        {
            effect?.Invoke();
            yield return CoNudge();
            yield break;
        }
        try
        {
            ShowPose(first);
            yield return CoShake(.36f, .02f);
            ShowPose(MobMotion.Pose.Release);
            effect?.Invoke();
            yield return CoShake(.5f, .05f);
        }
        finally
        {
            if (this) RestPose();
        }
    }

    // 자세를 잡은 순간 몸이 살짝 튀었다가 멈춘다.
    protected IEnumerator CoShake(float seconds, float strength)
    {
        Vector3 home = _originPos;
        float size = GetComponent<SpriteRenderer>().bounds.extents.y * strength;
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            transform.position = home + Vector3.up * (size * Mathf.Abs(Mathf.Sin(t * 30f)) * Mathf.Clamp01(1f - t * 5f));
            yield return null;
        }
        transform.position = home;
    }

    protected IEnumerator CoNudge()
    {
        Vector3 up = _originPos + new Vector3(0f, defYOffset, 0f);
        yield return LerpPos(_originPos, up, defDuration);
        yield return LerpPos(up, _originPos, defDuration);
    }

    private Coroutine _flinch;

    // 방어도로 전부 막으면 방어 자세를 잠깐 보여 준다.
    private IEnumerator CoBlock()
    {
        ShowPose(MobMotion.Pose.Guard);
        HoldAction(HitLength);
        yield return CoShake(HitLength, .04f);
        RestPose();
        _flinch = null;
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
        bool blocked = damage > 0 && virusData.DefCnt >= damage;
        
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
        else if (blocked && Mob && isActiveAndEnabled)
        {
            _flinch ??= StartCoroutine(CoBlock());
        }

        return remaining;
    }

    // 방어력을 무시하고 체력만 직접 감소시키는 고정 피해 (바이러스 박멸 등)
    // 피해 처리는 각 적의 ApplyDamage에 맡겨 무적, 페이즈 전환, 보스 처치 규칙을 그대로 지킨다.
    public virtual void ApplyTrueDamage(int damage) => ApplyPiercing(damage);

    /// <summary>방어력을 무시하고 때린 뒤 남은 피해를 돌려준다.</summary>
    public int ApplyPiercing(int damage)
    {
        int armor = virusData.DefCnt;
        virusData.DefCnt = 0;
        int remaining = ApplyDamage(damage);
        if (virusData.CurHpCnt <= 0) return remaining;
        virusData.DefCnt += armor;
        UpdateData();
        return remaining;
    }

    // ─── 쓰러지는 모션 ───────────────────────────────────────
    // 몸은 바로 사라지고 그 자리에 쓰러지는 그림만 남는다. 처치 규칙과 다음 행동을 기다리게 하지 않는다.
    private bool _fell;

    /// <summary>폭발하거나 흩어지는 모션으로 끝난 적은 쓰러지는 그림을 남기지 않는다.</summary>
    protected void SkipFall() => _fell = true;

    /// <summary>처치될 때 한 번만 재생한다. 여러 번 불러도 된다.</summary>
    protected void PlayFall()
    {
        if (_fell || !TryGetComponent(out SpriteRenderer body)) return;
        _fell = true;
        if (enemyUIController != null) enemyUIController.panel.SetActive(false);
        ShowFall(body);
    }

    protected virtual void ShowFall(SpriteRenderer body) => EnemyFall.Play(body);

    // ─── 카드가 거는 상태 ────────────────────────────────────

    /// <summary>적 턴이 끝날 때마다 이만큼 방어력을 무시한 피해를 받고 1 줄어든다.</summary>
    public int Quarantine { get; private set; }

    /// <summary>다음 적 턴 동안 공격마다 줄어드는 피해.</summary>
    public int Weaken { get; private set; }

    private bool statusShown;

    public void AddQuarantine(int amount)
    {
        Quarantine += Mathf.Max(0, amount);
        ShowCardStatus();
    }

    public void AddWeaken(int amount)
    {
        Weaken += Mathf.Max(0, amount);
        ShowCardStatus();
    }

    public void TickQuarantine()
    {
        int amount = Quarantine;
        if (amount <= 0 || virusData.CurHpCnt <= 0) return;
        Quarantine--;
        HurtByCard(amount);
    }

    public void Detonate(int rate)
    {
        int amount = Quarantine * rate;
        if (amount <= 0) return;
        Quarantine = 0;
        HurtByCard(amount);
    }

    private void HurtByCard(int amount)
    {
        ApplyTrueDamage(amount);
        if (virusData.CurHpCnt > 0) PlayHitMotion();
    }

    public void EndWeaken()
    {
        if (Weaken == 0) return;
        Weaken = 0;
        UpdateData();
    }

    /// <summary>강제 재부팅이 카드로 건 상태까지 지운다.</summary>
    public void ClearCardStatus()
    {
        Quarantine = Weaken = 0;
        statusShown = false;
    }

    private void ShowCardStatus()
    {
        if (!enemyUIController) return;
        var ui = enemyUIController.enemyStatusUI;
        if (!ui) ui = enemyUIController.enemyStatusUI = EnemyStatusUI.Attach(enemyUIController);
        if (!statusShown)
        {
            statusShown = true;
            ui.RegisterEffect(new ActiveEffect(null, false, () => this && Quarantine > 0,
                () => Loc.F($"검역\n적 턴이 끝날 때 방어를 무시한 피해 {Quarantine}, 매 턴 1 감소"), () => Quarantine));
            ui.RegisterEffect(new ActiveEffect(null, false, () => this && Weaken > 0,
                () => Loc.F($"포트 차단\n다음 적 턴에 공격마다 피해 -{Weaken}"), () => Weaken));
        }
        ui.RefreshStatusUI();
    }

    // ���� ó���� ����ϴ� �Լ� �߰�
    protected virtual void OnDeath()
    {
        PlayFall();
        if (PlayerManager.instance) PlayerManager.instance.TriggerVirusKilled(this);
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
