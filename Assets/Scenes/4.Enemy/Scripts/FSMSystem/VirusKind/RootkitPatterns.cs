using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class BossRootkitZero
{
    enum Skill
    {
        연산공격, 침투코드, 압축해제, 신호교란, 연산과부하, 동시다발침식, 압축해제심화,
        침투명령, 강제동기화, 코어침식, 결함증폭, 완전장악선언, 권한몰수, 역연산, 카운트다운폭탄, 최후동기화
    }

    [Header("패턴 확률과 위력")]
    [SerializeField, Range(0,1)] float patternChance = .45f, replayChance = .6f;
    [SerializeField] int leakBonus = 3, glitchBonus = 5, infectedBonus = 4;
    [SerializeField] float strongMultiplier = 1.5f, ultimateMultiplier = 2f;
    readonly List<Skill> plan = new();
    readonly Dictionary<Skill,int> cooldowns = new();
    [SerializeField] int waveExplosionDamage = 12;
    int pendingInfections;
    readonly List<Skill> pendingMarks = new();
    Skill? replay;

    bool Ready(Skill skill) => !cooldowns.TryGetValue(skill, out int until) || turn >= until;

    void Plan()
    {
        if (Battle == Round.Waves || depleted || Finished || plan.Count > 0) return;
        replay = null;
        bool first = Battle == Round.First;
        if (first || Phase == 1)
        {
            int mimic = first ? Phase : 3;
            if (leak >= 3) plan.Add(mimic == 3 ? Skill.압축해제심화 : Skill.압축해제);
            else if (mimic == 2 && turn % 3 == 0) plan.Add(Skill.신호교란);
            else if (mimic == 2 && glitch) plan.Add(Skill.연산과부하);
            else if (turn % 2 == 0) plan.Add(mimic == 3 ? Skill.동시다발침식 : Skill.침투코드);
            else plan.Add(Skill.연산공격);
            return;
        }
        int count = Cards.Count;
        if (Phase == 2)
        {
            plan.Add(count == 0 ? Skill.강제동기화 : count >= 2 ? Skill.코어침식 :
                turn % 2 == 0 ? Skill.침투명령 : Skill.연산공격);
            return;
        }
        if (Phase == 3 && count == 0) { plan.Add(Skill.강제동기화); return; }
        var pool = new List<Skill>();
        if (count >= 3) pool.Add(Skill.완전장악선언);
        if (Ready(Skill.역연산) && Random.value < patternChance) pool.Add(Skill.역연산);
        if (Ready(Skill.카운트다운폭탄) && Random.value < patternChance) pool.Add(Skill.카운트다운폭탄);
        if (Phase == 3)
        {
            if (count > 0 && Random.value < patternChance) pool.Add(Skill.결함증폭);
            if (Ready(Skill.권한몰수) && Random.value < patternChance) pool.Add(Skill.권한몰수);
            plan.Add(count >= 3 ? Skill.완전장악선언 : pool.Count > 0 ? Pick(pool) : Skill.침투명령);
            return;
        }

        if (Ready(Skill.최후동기화) && Random.value < patternChance) pool.Add(Skill.최후동기화);
        if (Random.value < replayChance)
        {
            var history = new List<Skill> { Skill.연산공격 };
            if (count == 0) history.Add(Skill.강제동기화);
            if (count < 3) history.Add(Skill.침투명령);
            if (count > 0) history.Add(Skill.결함증폭);
            if (count >= 2) history.Add(Skill.코어침식);
            if (Ready(Skill.권한몰수)) history.Add(Skill.권한몰수);
            replay = Pick(history);
            pool.Add(replay.Value);
        }
        // 확률 조건이 부족할 때만 서로 다른 기본 행동으로 빈 자리를 채운다.
        foreach (var fallback in new[] { Skill.연산공격, count == 0 ? Skill.강제동기화 : Skill.결함증폭, Skill.침투명령 })
            if (pool.Count < 2 && !pool.Contains(fallback)) pool.Add(fallback);
        for (int i = 0; i < 2; i++)
        {
            var next = Pick(pool);
            plan.Add(next);
            pool.Remove(next);
        }
    }

    static Skill Pick(List<Skill> pool) => pool[Random.Range(0, pool.Count)];

    public override void RollNextActionAndUpdateIcon()
    {
        Plan();
        RefreshIntent();
    }

    string Intent()
    {
        if (skip > 0) return "행동 불능";
        if (plan.Count == 0) return "재구성";
        string Name(Skill s) => (s == replay ? "분열 재구성 / " : "") + s;
        return Name(plan[0]) + (plan.Count == 2 ? "  +  " + Name(plan[1]) : "");
    }

    void RefreshIntent()
    {
        if (Battle == Round.Waves || !enemyUIController || !enemyUIController.state) return;
        NextAction = skip > 0 ? State.Def : plan.Exists(IsAttack) ? State.Atk : State.Debuf;
        var state = enemyUIController.state;
        state.OverrideDescriptions(new Dictionary<string, string> { [NextAction.ToString()] = Intent() });
        state.UpdateStateImage(NextAction);
    }

    static bool IsAttack(Skill skill) => skill is Skill.연산공격 or Skill.압축해제 or Skill.압축해제심화
        or Skill.동시다발침식 or Skill.연산과부하 or Skill.침투명령 or Skill.코어침식 or Skill.완전장악선언;

    protected override IEnumerator CoRunStateAction(State state)
    {
        if (Battle == Round.Waves || Finished || depleted) yield break;
        Plan();
        if (skip > 0)
        {
            skip--;
            Say("루트킷의 행동이 차단됐습니다.");
            yield return new WaitForSeconds(.35f);
            yield break;
        }
        foreach (Skill skill in plan)
        {
            if (Player.currentHP <= 0 || Finished) yield break;
            yield return Execute(skill);
        }
        turn++;
        plan.Clear();
    }

    protected override BossStrike Strike => BossStrike.RootClaw;

    IEnumerator Execute(Skill skill)
    {
        int damage = Mathf.Max(0, virusData.AtkDmg - reduction);
        int count = Cards.Count;
        Say(skill.ToString());
        bool ranged = skill is Skill.침투명령 or Skill.동시다발침식 or Skill.코어침식;
        bool heavy = skill is Skill.압축해제 or Skill.압축해제심화 or Skill.연산과부하 or Skill.완전장악선언;
        if (ranged || !IsAttack(skill))
            yield return CoMotionWindup(ranged ? "Infect" : skill == Skill.역연산 ? "Guard" : "Puppet");
        switch (skill)
        {
            case Skill.침투코드:
                leak++;
                break;
            case Skill.신호교란:
                glitch = true;
                break;
            case Skill.연산과부하:
                if (glitch) damage += glitchBonus;
                break;
            case Skill.동시다발침식:
                leak++;
                glitch = true;
                break;
            case Skill.압축해제:
            case Skill.압축해제심화:
                damage = Mathf.RoundToInt(damage * (skill == Skill.압축해제 ? strongMultiplier : ultimateMultiplier))
                    + leak * leakBonus + (glitch && skill == Skill.압축해제심화 ? glitchBonus : 0);
                leak = 0;
                break;
            case Skill.침투명령:
                Infect(1);
                break;
            case Skill.강제동기화:
                Infect(2);
                break;
            case Skill.코어침식:
            case Skill.완전장악선언:
                // 예고를 본 뒤 정화한 경우 증폭 피해를 피할 수 있다.
                if (count >= (skill == Skill.코어침식 ? 2 : 3))
                    damage = Mathf.RoundToInt(damage * ultimateMultiplier) + infectedBonus * count;
                break;
            case Skill.결함증폭:
                amplify = count > 0;
                break;
            case Skill.권한몰수:
            case Skill.카운트다운폭탄:
                if (!Cards.Mark(Player.Hand, skill == Skill.권한몰수, skill == Skill.권한몰수 ? sealTurns : bombTurns))
                    pendingMarks.Add(skill);
                cooldowns[skill] = turn + (skill == Skill.권한몰수 ? 3 : 2);
                break;
            case Skill.역연산:
                reflect = Phase == 4 ? 50 : 30;
                cooldowns[skill] = turn + 2;
                break;
            case Skill.최후동기화:
                Infect(Mathf.Max(3, Player.Hand.Count));
                cooldowns[skill] = turn + 3;
                break;
        }
        if (ranged)
        {
            var source = transform.TransformPoint(-.85f, .13f, 0f);
            var target = Player.transform.TransformPoint(.16f, 0f, 0f);
            HitPlayer(damage, target, origin: source);
            yield return CoMotionRecover();
        }
        else if (IsAttack(skill))
        {
            int originalAttack = virusData.AtkDmg;
            virusData.AtkDmg = damage;
            UpdateData();
            if (heavy) yield return CoAttack(MotionStateName("Crush"), strike: BossStrike.RootCrush);
            else yield return CoAttack();
            virusData.AtkDmg = originalAttack;
            UpdateData();
        }
        else
        {
            if (skill == Skill.역연산) StatusPulse.Guard(this);
            else if (skill != Skill.강제동기화 && skill != Skill.최후동기화) StatusPulse.Weaken(Player);
            yield return CoMotionRecover();
        }
    }

    void Infect(int count)
    {
        pendingInfections += count - Cards.Infect(Player.Hand, count);
        StatusPulse.Weaken(Player);
    }

    public void HandReady()
    {
        if (pendingInfections > 0) Cards.Infect(Player.Hand, pendingInfections);
        pendingInfections = 0;
        foreach (Skill mark in pendingMarks)
        {
            bool seal = mark == Skill.권한몰수;
            Cards.Mark(Player.Hand, seal, seal ? sealTurns : bombTurns);
        }
        pendingMarks.Clear();
        overlay.Invalidate();
        RollNextActionAndUpdateIcon();
        foreach (var card in Player.Hand) if (card) card.SetSealed(locked || Cards.Sealed(card));
    }

    internal bool Compressible => leak >= 3;
    internal void AddLeak() => leak++;
    internal int EchoAttack(int attack)
    {
        attack = Mathf.Max(0, attack - reduction);
        if (!Compressible) return attack;
        int damage = Mathf.RoundToInt(attack * strongMultiplier) + leak * leakBonus;
        leak = 0;
        return damage;
    }

    // 보스 씬의 예비 슬롯은 아이콘만 들어 있고 키가 비어 있다.
    static void PrepareSlot(int slot, bool wave)
    {
        var ui = Spawn.enemyUIController[slot];
        string[] keys = { "Atk", "Def", "Sup", "Debuf", "Ready", "Bomb" };
        var icons = ui.state.stateIcons;
        for (int i = 0; i < keys.Length && i < icons.Count; i++)
        {
            var item = icons[i];
            item.key = keys[i];
            icons[i] = item;
        }
        if (ui.TryGetComponent(out BattleStatusFollow follow))
            follow.SetActionOffset(wave ? new Vector2(-158, -112) : new Vector2(0, 36));
    }

    void SummonEcho()
    {
        if (echo || !echoPrefab) return;
        Spawn.spawns[1].localPosition = Spawn.spawns[2].localPosition + new Vector3(-9f, 0f, 0f);
        Spawn.spawns[1].localScale = Vector3.one * 2.6f;
        PrepareSlot(1, false);
        Spawn.SpawnVirus(1, echoPrefab);
        echo = Spawn.spawns[1].GetComponentInChildren<RootkitEcho>();
        echo.Setup(this, Mathf.Max(1, Mathf.RoundToInt(virusData.HpCnt * .3f)));
        GameManager.Instance.enemyCount = 2;
        Spawn.virusCnt++;
    }

    public void EchoKilled()
    {
        GameManager.Instance.enemyCount = 1;
        echo = null;
        skip = 1;
        if (Battle == Round.First) seconds += echoSeconds;
        Say("분신 제거 / 루트킷 1턴 정지");
        RefreshIntent();
    }

    void RemoveEcho()
    {
        if (!echo) return;
        echo.Dismiss();
        echo = null;
    }

    void SpawnWave()
    {
        Wave++;
        // 본체는 3번 슬롯에서 숨긴 채 유지한다. 네 적이 각자 상태 UI를 갖는다.
        while (Spawn.spawns.Count < 5)
        {
            var slot = new GameObject("WaveSlot" + Spawn.spawns.Count).transform;
            slot.SetParent(Spawn.transform, false);
            Spawn.spawns.Add(slot);
            var template = Spawn.enemyUIController[0];
            Spawn.enemyUIController.Add(Instantiate(template, template.transform.parent));
        }
        int[] slots = {0, 1, 3, 4};
        for (int i = 0; i < slots.Length; i++)
        {
            int slot = slots[i];
            var point = Spawn.spawns[slot];
            point.localPosition = Spawn.spawns[2].localPosition + new Vector3(i % 2 == 0 ? -5f : 4f, i < 2 ? 3.6f : -3.6f);
            point.localScale = Vector3.one;
            PrepareSlot(slot, true);
            Spawn.SpawnVirus(slot, waveEnemies[(Wave + i - 1) % waveEnemies.Length]);
            var enemy = point.GetComponentInChildren<Virus>();
            enemy.spawnNum = i + 1;
            if (enemy is BombVirus bomb) bomb.explosionDamage = waveExplosionDamage;
            enemy.RollNextActionAndUpdateIcon();
            Spawn.virusCnt++;
        }
        GameManager.Instance.enemyCount = 4;
    }
}
