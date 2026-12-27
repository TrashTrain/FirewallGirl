using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>CPU 최종전의 수명은 한 프리팹이 소유한다. 마지막 체력만 챕터 클리어를 발행한다.</summary>
public sealed partial class BossRootkitZero : RootkitCaster
{
    public enum Round { First, Waves, Final }
    public static BossRootkitZero Active { get; private set; }
    public Round Battle { get; private set; }
    public int Phase { get; private set; } = 1;
    public int Wave { get; private set; }
    public bool Finished { get; private set; }
    public bool TransitionTurn { get; private set; }
    public RootkitHand Cards { get; } = new();
    public bool FlashActive { get; private set; }
    public bool FreeCost { get; private set; }
    public bool InputOpen => CanEndTurn && !depleted;
    // 특수 카드로 플레이어 턴 중에 체력이 바닥나도 턴은 끝낼 수 있어야 다음 구간으로 넘어간다.
    public bool CanEndTurn => !Finished && GameManager.PlayerTurn && Player && !Player.ResolvingTurn
                              && Player.currentHP > 0 && Time.timeScale > 0;
    public bool CanSelect(PlayerCard card) => InputOpen && !locked && card && !Cards.Sealed(card);
    static PlayerManager Player => PlayerManager.instance;
    static VirusSpawn Spawn => VirusSpawn.instance;

    [Header("1차전 / 초")]
    [SerializeField] float timeLimit = 600, coreCost = 120, coreCooldown = 60;
    [SerializeField] float comboSeconds = 12, cleanseSeconds = 15, echoSeconds = 30;
    [SerializeField] float noiseInterval = 25, noiseDuration = 4;
    [SerializeField, Range(0,1)] float hookBonus = .15f;
    [Header("지원과 감염")]
    [SerializeField] int coreDefense = 25, tempoDefense = 18, tempoReduction = 5;
    [SerializeField] int infectionDamage = 3, bombDamage = 12, bombTurns = 2, sealTurns = 2;
    [SerializeField, Min(1)] int secondHealth = 100;
    [Header("전투 리소스")]
    [SerializeField] GameObject echoPrefab;
    [SerializeField] GameObject[] waveEnemies;
    [SerializeField] Shader stableCpu;
    float seconds, coreWait, noiseWait, noise;
    int tempoCD, flashCD, renderCD, silence, skip, reduction, reflect;
    int leak, turn = 1, silenceSteps;
    bool glitch, locked, depleted, amplify, coreUsed, lowTime;
    RootkitEcho echo;
    RootkitOverlay overlay;
    SpriteRenderer backdrop;
    Material stable, original;
    string notice;
    float noticeTime;
    bool Noisy => Battle == Round.First && Phase == 3 || Battle == Round.Final && Phase == 1;

    protected override void Start()
    {
        Active = this;
        ChapterManager.instance.Initialize();
        ChapterManager.instance.SetChapter(5);
        if (virusData == null) InitData();
        seconds = timeLimit;
        noiseWait = noiseInterval;
        overlay = new RootkitOverlay(this, enemyUIController);
        var bg = FindObjectOfType<ChapterBackdrop>();
        if (bg && stableCpu && bg.TryGetComponent(out backdrop))
        {
            original = backdrop.sharedMaterial;
            stable = new Material(stableCpu);
            backdrop.sharedMaterial = stable;
        }
        UpdateData();
        RollNextActionAndUpdateIcon();
        Say(Loc.T("코어가 CPU를 지키는 동안 루트킷을 격파하세요."), 4);
    }

    void OnDestroy()
    {
        if (Active == this) Active = null;
        overlay?.Dispose();
        if (backdrop && stable) backdrop.sharedMaterial = original;
        if (stable) Destroy(stable);
    }

    void Say(string text, float duration = 2.5f)
    {
        notice = text;
        noticeTime = duration;
        overlay?.Invalidate();
    }

    void Update()
    {
        if (!Player || Finished || Time.timeScale <= 0) return;
        if (Player.currentHP <= 0) { Defeat(); return; }
        float dt = Time.unscaledDeltaTime;
        noticeTime -= dt;
        if (Battle == Round.First && !depleted)
        {
            coreWait = Mathf.Max(0, coreWait - dt);
            seconds -= dt;
            if (seconds <= 0) { Defeat(); return; }
            if (!lowTime && seconds <= coreCost)
            {
                lowTime = true;
                BattleTalk.Say("Core_Weak", "코어", "이제 코어를 사용할 수 없어요. 내 힘도 얼마 남지 않았어. 조금만 서둘러 주세요..!");
            }
        }
        noise = Mathf.Max(0, noise - dt);
        if (Noisy && (noiseWait -= dt) <= 0)
        {
            noise = noiseDuration;
            noiseWait = noiseInterval;
        }
        overlay.Refresh(noticeTime > 0 ? notice : null, noise > 0);
    }

    void Defeat()
    {
        if (Finished) return;
        Finished = true;
        overlay.Hide();
        Player.currentHP = 0;
        Player.UpdateUI();
        GameManager.Instance.GameOver();
    }

    public void Preview(PlayerCard card)
    {
        if (Battle == Round.Waves) return;
        float chance = Battle == Round.First ? Phase == 1 ? 0f : Phase == 2 ? .1f : .15f : .15f;
        if (Cards.Preview(card, chance + (noise > 0 ? hookBonus : 0)))
            Say(Loc.T("명령어 후킹! 루트 속성으로 변경됐습니다. 취소하거나 조합을 실행하세요."), 5);
    }

    public void Combo(List<PlayerCard> cards)
    {
        bool patch = false, pair = false;
        var seen = new HashSet<CardType>();
        foreach (var card in cards)
        {
            var type = Cards.TypeOf(card);
            patch |= type == CardType.Patch;
            if (type != CardType.None && !Cards.Infected(card)) pair |= !seen.Add(type);
        }
        if (Battle == Round.First)
        {
            float bonus = (pair ? comboSeconds : 0) + (patch && glitch ? cleanseSeconds : 0);
            if (bonus > 0) { seconds += bonus; Say(Loc.F($"코어 유지 시간 +{bonus:0}초")); }
            if (bonus > 0 && lowTime && seconds > coreCost)
            {
                lowTime = false;
                BattleTalk.Say("Core_Default", "코어", "좋아, 힘이 어느 정도 돌아왔어요. 잘하고 있어요!");
            }
        }
        if (patch) glitch = false;
    }

    public bool CanAssist(int index)
    {
        if (!InputOpen || Battle == Round.Waves) return false;
        if (Battle == Round.First) return index == 0 && coreWait <= 0 && seconds > coreCost;
        return index switch
        {
            0 => tempoCD == 0 && silence == 0,
            1 => flashCD == 0 && silence == 0,
            2 => renderCD == 0 && Phase >= 3,
            _ => false
        };
    }

    public void Assist(int index)
    {
        if (!CanAssist(index)) return;
        if (Battle == Round.First)
        {
            seconds -= coreCost;
            coreWait = coreCooldown;
            Player.AddTurnStatDelta(StatType.Defense, coreDefense);
            skip = 1;
            if (!coreUsed) BattleTalk.Say("Core_Serious", "코어", "제 코어를 사용했군요! 그만큼 상황이 긴박하다는 뜻이겠죠. 남은 시간을 잘 확인하고 사용해 주세요!");
            coreUsed = true;
            Say(Loc.F($"코어 지원 / 방어 +{coreDefense} / 루트킷 1턴 정지"));
        }
        else if (index == 0)
        {
            tempoCD = 3;
            Player.AddTurnStatDelta(StatType.Defense, tempoDefense);
            reduction = tempoReduction;
            BattleTalk.Say("Tempo_Default", "템포", "완벽한 타이밍이었습니다.");
            Say(Loc.F($"템포 / 방어 +{tempoDefense} / 이번 턴 보스 공격력 -{tempoReduction}"));
        }
        else if (index == 1)
        {
            flashCD = 5;
            FlashActive = true;
            BattleTalk.Say("Flash_Talk", "플래시", "더 팍팍 가 보자고!");
            Say(Loc.T("플래시 / 이번 턴 공격력 2배 / 본체가 받는 피해 1.5배"));
        }
        else
        {
            renderCD = 8;
            skip = 1;
            FreeCost = true;
            Player.DrawCards(2);
            Player.UpdateSequenceSummaryUI();
            Say(Loc.T("렌더 / 코어 재현 / 이번 턴 코스트 무료, 다음 턴 카드 사용 금지"));
        }
        Player.UpdateUI();
        RefreshIntent();
    }

    public override int ApplyDamage(int damage)
    {
        if (Finished || depleted || Battle == Round.Waves || damage <= 0) return damage;
        int before = virusData.CurHpCnt;
        if (FlashActive) damage = Mathf.RoundToInt(damage * 1.5f);
        int absorbed = Mathf.Min(virusData.DefCnt, damage);
        virusData.DefCnt -= absorbed;
        virusData.CurHpCnt = Mathf.Max(0, before - damage + absorbed);
        int dealt = before - virusData.CurHpCnt;
        UpdateData();
        if (reflect > 0 && dealt > 0)
        {
            Player.TakeDamage(Mathf.CeilToInt(dealt * reflect * .01f));
            if (Player.currentHP <= 0) { Finished = true; overlay.Hide(); return 0; }
        }
        if (virusData.CurHpCnt == 0)
        {
            depleted = true;
            RemoveEcho();
            if (Battle == Round.Final && Phase == 4)
            {
                Finished = true;
                overlay.Hide();
                InvokeOnDeathBoss();
            }
        }
        else if (Battle == Round.First)
        {
            int next = virusData.CurHpCnt * 100 <= virusData.HpCnt * 30 ? 3 :
                       virusData.CurHpCnt * 100 <= virusData.HpCnt * 60 ? 2 : 1;
            if (next != Phase) EnterPhase(next);
        }
        else if (Phase == 4)
        {
            int steps = (virusData.HpCnt - virusData.CurHpCnt) * 5 / virusData.HpCnt;
            if (steps > silenceSteps) { silenceSteps = steps; silence = 2; Say(Loc.T("침묵 / 다음 턴 템포와 플래시 봉쇄")); }
        }
        return 0;
    }

    void EnterPhase(int phase)
    {
        Phase = phase;
        turn = 1;
        reflect = silenceSteps = 0;
        noise = 0;
        noiseWait = noiseInterval;
        cooldowns.Clear();
        plan.Clear();
        if (Battle == Round.Final)
        {
            virusData.HpCnt = virusData.CurHpCnt = secondHealth;
            virusData.DefCnt = 0;
            if (phase == 2) { leak = 0; glitch = false; }
            UpdateData();
            StatusPulse.Heal(this);
            Say(phase == 3 ? Loc.T("렌더 각성 / 코어 재현 해금") : Loc.F($"루트킷 재구성 / {phase}페이즈"));
        }
        if (Noisy) SummonEcho();
        RollNextActionAndUpdateIcon();
    }

    // 조합 처리와 모든 잔여 사격이 끝난 후, 적 목록을 수집하기 전에 구간을 넘긴다.
    public IEnumerator BeforeEnemies()
    {
        TransitionTurn = false;
        if (Finished || !Player) yield break;
        if (Player.currentHP <= 0) { Defeat(); yield break; }
        int harm = Cards.EndTurn(Player.Hand, infectionDamage * (amplify ? 2 : 1), bombDamage);
        amplify = false;
        reflect = 0;
        if (harm > 0)
        {
            // 카드 비용과 달리 감염과 폭탄 피해로는 쓰러질 수 있다.
            Player.Harm(harm);
            Player.PlayHitMotion();
            Player.UpdateUI();
            if (Player.currentHP <= 0) { Defeat(); yield break; }
            Say(Loc.F($"감염 및 폭탄 피해 {harm}"));
        }
        if (!depleted && (Battle != Round.Waves || Spawn.virusCnt > 1)) yield break;
        yield return ChangeStage();
    }

    // 마지막 적이 자폭, 검역, 역추적으로 적 턴에 쓰러진 경우도 즉시 다음 구간으로 넘어간다.
    public IEnumerator AfterWaveActions()
    {
        if (!TransitionTurn && (depleted || Battle == Round.Waves && Spawn.virusCnt == 1))
            yield return ChangeStage();
    }

    IEnumerator ChangeStage()
    {
        TransitionTurn = true;
        depleted = false;
        skip = 0;
        if (Battle == Round.Final)
        {
            EnterPhase(Phase + 1);
            yield return new WaitForSeconds(.7f);
            if (Phase == 3) yield return StoryFlow.Co("5_Render");
            yield break;
        }
        if (Battle == Round.First)
        {
            Battle = Round.Waves;
            noise = 0;
            leak = 0;
            glitch = false;
            if (backdrop && original) backdrop.sharedMaterial = original;
            GetComponent<SpriteRenderer>().enabled = false;
            enemyUIController.panel.SetActive(false);
            yield return StoryFlow.Co("5_Ambush");
            Say(Loc.T("루트킷의 기습으로 코어가 쓰러졌습니다. CPU 방어선을 지키세요."), 4);
            yield return new WaitForSeconds(1.3f);
        }
        // 이미 쓰러진 적이 슬롯에서 제거된 다음 새 UI를 연결한다.
        yield return null;
        if (Wave < 4)
        {
            SpawnWave();
            yield return null;
        }
        else
        {
            yield return StoryFlow.Co("5_Rescue");
            Battle = Round.Final;
            GameManager.Instance.enemyCount = 1;
            GetComponent<SpriteRenderer>().enabled = true;
            enemyUIController.panel.SetActive(true);
            EnterPhase(1);
            Say(Loc.T("관리자들이 합류했습니다. 템포와 플래시의 지원을 사용하세요."), 4);
            yield return new WaitForSeconds(1f);
        }
    }

    public void AfterEnemies()
    {
        locked = FreeCost;
        FreeCost = FlashActive = false;
        reduction = 0;
        if (tempoCD > 0) tempoCD--;
        if (flashCD > 0) flashCD--;
        if (renderCD > 0) renderCD--;
        if (silence > 0) silence--;
        TransitionTurn = false;
    }
}
