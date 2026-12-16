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

    // 제자리 행동은 포즈 4장으로 0.8초이고, 세 번째 포즈가 나오는 0.4초에 효과가 발생한다.
    protected const float MotionLength = 0.8f;
    private const float MotionImpact = 0.4f;
    protected const float HitLength = 0.4f;

    /// <summary>타격 프레임에서 몸 중심부터 손끝이나 뿔 끝까지의 거리. 원본 스프라이트 픽셀(100 PPU) 기준이다.</summary>
    protected virtual float AttackReachPixels => 68f;
    private float AttackReach => Mathf.Abs(transform.lossyScale.x) * AttackReachPixels * 0.01f;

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

    // 준비 0.5초 → 순간이동 → 공격 자세 0.4초(도착 포즈 포함) → 공격 0.1초 → 원상태
    private const float KeyPoseReady = 0.5f;
    private const float KeyPoseArrive = 0.05f;
    private const float KeyPoseStance = 0.4f;
    private const float KeyPoseStrike = 0.1f;
    protected const float AttackLength = KeyPoseReady + KeyPoseStance + KeyPoseStrike;

    /// <summary>핵심 포즈 4장(준비, 이동, 공격 자세, 공격)으로 아이 앞에 순간이동해 공격한다.</summary>
    private IEnumerator CoKeyPoseAttack(PlayerManager player, Animator animator, bool feint)
    {
        Vector3 start = transform.position;
        try
        {
            ShowPose(0);
            yield return new WaitForSeconds(KeyPoseReady);
            if (!player) yield break;

            transform.position = InFrontOfPlayer(player, start);
            ShowPose(1);
            yield return new WaitForSeconds(KeyPoseArrive);
            ShowPose(2);
            yield return new WaitForSeconds(KeyPoseStance - KeyPoseArrive);
            if (!player) yield break;

            ShowPose(3);
            if (!feint) HitPlayer(player);
            yield return new WaitForSeconds(KeyPoseStrike);
        }
        finally
        {
            if (this) transform.position = start;
            if (animator && animator.isActiveAndEnabled) animator.Play(IdleStateName, 0, 0f);
        }

        // 클립은 4등분되어 있으므로 각 칸의 가운데 시점을 가리켜 포즈를 고정한다.
        void ShowPose(int index)
        {
            if (animator) animator.SetFloat(AttackTime, (index + 0.5f) / 4f);
        }
    }

    private void HitPlayer(PlayerManager player)
    {
        player.TakeDamage(virusData.AtkDmg);
        if (CameraShake.Instance) CameraShake.Instance.ShakeImpact();
        if (enemyUIController) AttackEdgeGlow.Flash(enemyUIController);
    }

    private Vector3 InFrontOfPlayer(PlayerManager player, Vector3 start)
    {
        Vector3 front = player.transform.position;
        // 아이 중심보다 21px 앞에서 손끝이 닿도록 양쪽 스폰 배율을 반영한다.
        float playerFront = Mathf.Abs(player.transform.lossyScale.x) * 0.21f;
        front.x = Mathf.MoveTowards(front.x, start.x, AttackReach + playerFront);
        front.z = start.z;
        return front;
    }

    /// <summary>기본 공격. stateName을 넘기면 같은 이동과 타격에 다른 공격 모션을 쓴다.</summary>
    /// <param name="feint">참이면 피해와 화면 연출 없이 동작만 보여 준다.</param>
    protected IEnumerator CoAttack(string stateName = null, bool feint = false)
    {
        var player = PlayerManager.instance;
        if (!player) yield break;

        stateName ??= AttackStateName;
        if (TryGetMotion(stateName, out Animator animator))
        {
            animator.Play(stateName, 0, 0f);
            yield return CoKeyPoseAttack(player, animator, feint);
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
