using System;
using System.Collections.Generic;

public enum RoomKind { Battle, Elite, Repair, Exit }

/// <summary>지도 한 칸. level은 HDD에서 트랙(0 바깥 ~ 2 안쪽), SSD에서 감염 단계(0~2)이다.</summary>
[Serializable]
public class StageRoom
{
    public RoomKind kind;
    public int encounter, level, links;
    public bool done;
}

/// <summary>
/// 챕터마다 다른 지도 규칙. 화면과 씬을 모르므로 그대로 저장하고 검사할 수 있다.
/// 1 회전 디스크, 2 감염 확산, 3 메모리 스택, 4 렌더링 미로.
/// </summary>
[Serializable]
public class StageMap
{
    public const int Goal = 6, Side = 4, Stacks = 3, Depth = 4, Maze = 5, ExitDistance = 6;
    public static readonly int[] Rings = { 8, 6, 4 }, RingStart = { 0, 8, 14 };
    /// <summary>미로의 방향 비트: 위 1, 오른쪽 2, 아래 4, 왼쪽 8.</summary>
    public static readonly (int bit, int dx, int dy)[] Ways = { (1, 0, 1), (2, 1, 0), (4, 0, -1), (8, -1, 0) };

    public int chapter, seed, wins, turn, heat, current;
    public int lastStack = -1;
    public List<StageRoom> rooms = new();
    public List<int> spreadFrom = new(), spreadTo = new();

    // ── 만들기 ───────────────────────────────────────────────────

    public static StageMap Create(int chapter, int seed)
    {
        var map = new StageMap { chapter = chapter, seed = seed };
        var random = new Random(seed);
        switch (chapter)
        {
            case 1: map.BuildDisk(random); break;
            case 2: map.BuildCells(random); break;
            case 3: map.BuildStacks(random); break;
            case 4: map.BuildMaze(random); break;
        }
        return map;
    }

    void BuildDisk(Random random)
    {
        // 바깥은 쉽고 안쪽은 강하다. 수리 칸은 트랙마다 하나씩 둔다.
        int[][] encounters = { new[] { 0, 1 }, new[] { 1, 2, 3 }, new[] { 4, 5 } };
        int[] elites = { 0, 1, 2 };
        for (int ring = 0; ring < Rings.Length; ring++)
        {
            var kinds = new List<RoomKind> { RoomKind.Repair };
            for (int i = 0; i < elites[ring]; i++) kinds.Add(RoomKind.Elite);
            while (kinds.Count < Rings[ring]) kinds.Add(RoomKind.Battle);
            Shuffle(kinds, random);
            foreach (var kind in kinds)
                rooms.Add(new StageRoom { kind = kind, level = ring, encounter = encounters[ring][random.Next(encounters[ring].Length)] });
        }
    }

    void BuildCells(Random random)
    {
        var kinds = new List<RoomKind> { RoomKind.Repair, RoomKind.Repair, RoomKind.Elite, RoomKind.Elite };
        while (kinds.Count < Side * Side) kinds.Add(RoomKind.Battle);
        Shuffle(kinds, random);
        foreach (var kind in kinds) rooms.Add(new StageRoom { kind = kind, encounter = kind == RoomKind.Elite ? 4 + random.Next(2) : random.Next(5) });
        for (int i = 0; i < 2; i++) Infect(random);
        PlanSpread(random);
    }

    void BuildStacks(Random random)
    {
        // 아래로 갈수록 강하다. 수리 칸이 맨 위에 나와 바로 쓰이지 않게 둘째 칸부터 놓는다.
        var special = new List<RoomKind> { RoomKind.Repair, RoomKind.Repair, RoomKind.Elite, RoomKind.Elite };
        while (special.Count < Stacks * (Depth - 1)) special.Add(RoomKind.Battle);
        Shuffle(special, random);
        for (int stack = 0; stack < Stacks; stack++)
            for (int depth = 0; depth < Depth; depth++)
                rooms.Add(new StageRoom
                {
                    kind = depth == 0 ? RoomKind.Battle : special[stack * (Depth - 1) + depth - 1],
                    encounter = Math.Min(5, depth + random.Next(3))
                });
    }

    void BuildMaze(Random random)
    {
        while (true)
        {
            rooms.Clear();
            for (int i = 0; i < Maze * Maze; i++) rooms.Add(new StageRoom());
            var distance = new int[rooms.Count];
            for (int i = 1; i < distance.Length; i++) distance[i] = -1;
            var active = new List<int> { 0 };
            while (active.Count > 0)
            {
                // 마지막 칸에서 이어 가면 길어지고, 아무 칸에서 이어 가면 갈림길이 생긴다.
                int from = active[random.Next(5) < 2 ? random.Next(active.Count) : active.Count - 1];
                var open = new List<(int bit, int to)>();
                foreach (var way in Ways)
                    if (Step(from, way.dx, way.dy) is var to && to >= 0 && distance[to] < 0) open.Add((way.bit, to));
                if (open.Count == 0) { active.Remove(from); continue; }
                var next = open[random.Next(open.Count)];
                rooms[from].links |= next.bit;
                rooms[next.to].links |= next.bit <= 2 ? next.bit * 4 : next.bit / 4;
                distance[next.to] = distance[from] + 1;
                active.Add(next.to);
            }
            var ends = new List<int>();
            for (int i = 1; i < rooms.Count; i++)
                if (Array.Exists(Ways, w => w.bit == rooms[i].links)) ends.Add(i);
            var exits = ends.FindAll(i => distance[i] == ExitDistance);
            if (exits.Count == 0 || ends.Count < 4) continue;
            int exit = exits[random.Next(exits.Count)];
            ends.Remove(exit);
            Shuffle(ends, random);
            for (int i = 0; i < rooms.Count; i++) rooms[i].encounter = Math.Min(5, distance[i]);
            for (int i = 0; i < ends.Count; i++) rooms[ends[i]].kind = i % 2 == 0 ? RoomKind.Repair : RoomKind.Elite;
            rooms[exit].kind = RoomKind.Exit;
            return;
        }
    }

    static void Shuffle<T>(List<T> list, Random random)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    // ── 고르기 ───────────────────────────────────────────────────

    public bool BossOpen => chapter == 4 ? rooms.Exists(r => r.kind == RoomKind.Exit && r.done) : wins >= Goal;

    /// <summary>지금 들어갈 수 있는 칸.</summary>
    public List<int> Choices()
    {
        var list = new List<int>();
        if (chapter != 4 && BossOpen) return list;
        switch (chapter)
        {
            case 1:
                for (int ring = 0; ring < Rings.Length; ring++) Add(UnderHead(ring));
                break;
            case 2:
                for (int i = 0; i < rooms.Count; i++) Add(i);
                break;
            case 3:
                for (int stack = 0; stack < Stacks; stack++) if (Top(stack) is var top && top >= 0) Add(top);
                break;
            case 4:
                if (!rooms[current].done) Add(current);
                else foreach (var way in Ways) if (Neighbor(current, way.bit) is var to && to >= 0) Add(to);
                break;
        }
        return list;
        void Add(int room) { if (!rooms[room].done) list.Add(room); }
    }

    /// <summary>자동 진행과 렌더의 힌트가 따르는 다음 칸. 미로에서는 출구로 가는 길이라 이미 지난 칸일 수도 있다.</summary>
    public int Suggest()
    {
        if (chapter == 4 && rooms[current].done) return TowardExit();
        var choices = Choices();
        int battle = choices.FindIndex(i => rooms[i].kind == RoomKind.Battle);
        return choices.Count == 0 ? -1 : choices[Math.Max(0, battle)];
    }

    public int UnderHead(int ring) => RingStart[ring] + turn % Rings[ring];
    public static int StackOf(int room) => room / Depth;

    public int Top(int stack)
    {
        for (int depth = 0; depth < Depth; depth++)
            if (!rooms[stack * Depth + depth].done) return stack * Depth + depth;
        return -1;
    }

    static int Step(int room, int dx, int dy)
    {
        int x = room % Maze + dx, y = room / Maze + dy;
        return x < 0 || y < 0 || x >= Maze || y >= Maze ? -1 : y * Maze + x;
    }

    /// <summary>미로에서 그 방향으로 길이 이어져 있으면 이웃 칸, 아니면 -1.</summary>
    public int Neighbor(int room, int bit)
    {
        if ((rooms[room].links & bit) == 0) return -1;
        var way = Array.Find(Ways, w => w.bit == bit);
        return Step(room, way.dx, way.dy);
    }

    int TowardExit()
    {
        // 출구에서 거꾸로 퍼져 나가 지금 칸에 닿기 직전의 칸을 찾는다.
        int exit = rooms.FindIndex(r => r.kind == RoomKind.Exit);
        if (exit == current) return -1;
        var from = new Dictionary<int, int> { [exit] = exit };
        var queue = new Queue<int>(new[] { exit });
        while (queue.Count > 0)
        {
            int room = queue.Dequeue();
            if (room == current) return from[room];
            foreach (var way in Ways)
                if (Neighbor(room, way.bit) is var to && to >= 0 && from.TryAdd(to, room)) queue.Enqueue(to);
        }
        return -1;
    }

    // ── 칸의 세기와 보상 ─────────────────────────────────────────

    /// <summary>첫 전투는 언제나 챕터의 첫 편성이다. 뒤따르는 대화가 그 적을 이야기한다.</summary>
    public int Encounter(int room) => wins == 0 ? 0 : rooms[room].encounter;

    public int HeatFor(int room) => StackOf(room) == lastStack ? heat + 1 : Math.Max(0, heat - 1);

    public int AttackBonus(int room)
    {
        var r = rooms[room];
        int bonus = r.kind == RoomKind.Elite ? 2 : 0;
        return bonus + chapter switch { 1 => r.level, 2 => r.level * 2, 3 => HeatFor(room), _ => 0 };
    }

    public float HealthScale(int room) => rooms[room].kind == RoomKind.Elite ? 1.5f : 1;

    /// <summary>이겼을 때 증강이 나올 확률(%). 보스는 이 값을 쓰지 않는다.</summary>
    public int AugmentChance(int room) => (rooms[room].kind == RoomKind.Elite ? 60 : 25) + (chapter <= 2 && rooms[room].level == 2 ? 15 : 0);

    /// <summary>이 칸에서 증강이 나오는가. 지도를 만들 때의 씨앗으로 정해져 이어하기로 다시 뽑을 수 없다.</summary>
    public bool HasAugment(int room) => new Random(seed ^ (room + 1) * 7919).Next(100) < AugmentChance(room);

    /// <summary>끝낸 뒤 회복하는 최대 체력의 비율(%).</summary>
    public int HealPercent(int room) => rooms[room].kind == RoomKind.Repair ? 30 : chapter <= 2 && rooms[room].level == 1 ? 10 : 0;

    // ── 끝내기 ───────────────────────────────────────────────────

    public void Complete(int index)
    {
        var room = rooms[index];
        if (room.done) return;
        if (chapter == 3)
        {
            heat = HeatFor(index);
            lastStack = StackOf(index);
        }
        room.done = true;
        if (room.kind is RoomKind.Battle or RoomKind.Elite) wins++;
        turn++;
        var random = new Random(seed + turn * 7919);
        if (chapter == 1)
        {
            // 헤드 아래가 모두 끝난 칸이면 고를 수 있을 때까지 더 돈다.
            while (!BossOpen && Choices().Count == 0) turn++;
        }
        else if (chapter == 2) Spread(random);
        else if (chapter == 4) current = index;
    }

    void Spread(Random random)
    {
        for (int i = 0; i < spreadTo.Count; i++)
        {
            // 번지려던 칸이나 번질 칸을 먼저 정화하면 막힌다.
            if (rooms[spreadFrom[i]].done || rooms[spreadTo[i]].done) continue;
            RaiseInfection(spreadTo[i]);
        }
        if (!rooms.Exists(r => !r.done && r.level > 0)) Infect(random);
        PlanSpread(random);
    }

    void RaiseInfection(int index)
    {
        var room = rooms[index];
        room.level = Math.Min(2, room.level + 1);
        if (room.kind == RoomKind.Repair) room.kind = RoomKind.Battle; // 감염된 수리 칸은 싸워서 되찾아야 한다.
    }

    void Infect(Random random)
    {
        var clean = new List<int>();
        for (int i = 0; i < rooms.Count; i++) if (!rooms[i].done && rooms[i].level == 0 && rooms[i].kind != RoomKind.Repair) clean.Add(i);
        if (clean.Count > 0) RaiseInfection(clean[random.Next(clean.Count)]);
    }

    void PlanSpread(Random random)
    {
        spreadFrom.Clear();
        spreadTo.Clear();
        var pairs = new List<(int from, int to)>();
        for (int i = 0; i < rooms.Count; i++)
        {
            if (rooms[i].done || rooms[i].level == 0) continue;
            if (i % Side > 0) Pair(i, i - 1);
            if (i % Side < Side - 1) Pair(i, i + 1);
            if (i >= Side) Pair(i, i - Side);
            if (i < Side * (Side - 1)) Pair(i, i + Side);
        }
        Shuffle(pairs, random);
        foreach (var (from, to) in pairs)
        {
            if (spreadTo.Count == 2) break;
            if (spreadTo.Contains(to) || spreadFrom.Contains(from)) continue;
            spreadFrom.Add(from);
            spreadTo.Add(to);
        }
        void Pair(int from, int to) { if (!rooms[to].done && rooms[to].level < 2) pairs.Add((from, to)); }
    }

    // ── 렌더의 힌트 ──────────────────────────────────────────────

    /// <summary>갈림길에서 가리키는 방향 비트. 네 번 중 한 번꼴로 틀리고, 같은 자리에서는 늘 같은 말을 한다. 갈림길이 아니면 0.</summary>
    public int Hint()
    {
        var choices = Choices();
        if (chapter != 4 || BossOpen || choices.Count < 2) return 0;
        int target = TowardExit();
        var random = new Random(seed + current * 131);
        if (!choices.Contains(target)) return 0;
        if (random.Next(4) == 0)
        {
            choices.Remove(target);
            target = choices[random.Next(choices.Count)];
        }
        foreach (var way in Ways) if (Neighbor(current, way.bit) == target) return way.bit;
        return 0;
    }
}
