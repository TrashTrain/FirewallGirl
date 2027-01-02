using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>스테이지 화면을 전투와 같은 유리 HUD로 그린다. 지도 모양만 챕터마다 다르다.</summary>
public sealed class StageBoard : MonoBehaviour
{
    private static readonly Color Ink = new Color32(232, 242, 255, 255), Dim = new Color32(150, 170, 205, 255),
        Gold = new Color32(255, 206, 84, 255), Sky = new Color32(96, 200, 255, 255), Night = new Color32(12, 20, 48, 225),
        BattleTint = new Color32(64, 112, 214, 255), EliteTint = new Color32(222, 104, 52, 255), RepairTint = new Color32(56, 168, 112, 255),
        DoneTint = new Color32(70, 80, 104, 235), WarnTint = new Color32(196, 72, 108, 255), DangerTint = new Color32(200, 32, 62, 255);

    private static readonly string[] Titles =
    {
        "", "CHAPTER 01  /  HDD   회전 디스크", "CHAPTER 02  /  SSD   감염 확산", "CHAPTER 03  /  RAM   메모리 스택", "CHAPTER 04  /  GPU   렌더링 미로"
    };
    private static readonly string[] Counters = { "", "조각", "정화", "해제", "승리" };
    private static readonly string[] Rules =
    {
        "",
        "칸 하나를 끝낼 때마다 디스크가 돌아갑니다. 헤드 아래로 온 칸만 고를 수 있습니다. 여섯 번 이기면 보스가 열립니다.",
        "칸 하나를 끝낼 때마다 화살표를 따라 감염이 번집니다. 감염된 칸의 적은 강합니다. 여섯 번 이기면 보스가 열립니다.",
        "스택의 맨 위 칸만 풀 수 있습니다. 같은 스택을 연달아 풀면 열이 오르고, 열만큼 적의 공격력이 오릅니다. 여섯 번 이기면 보스가 열립니다.",
        "지금 칸과 이어진 방향만 고를 수 있습니다. 지나온 칸은 싸우지 않고 되돌아갑니다. 출구를 찾으면 보스가 열립니다."
    };
    private static readonly string[] Tips =
    {
        "",
        "안쪽 트랙일수록 적이 강하고 보상이 좋습니다.",
        "화살표가 시작되는 칸이나 향하는 칸을 먼저 정화하면 그 감염을 막습니다.",
        "아래에 무엇이 있는지 보고 푸는 순서를 정하세요. 다른 스택을 풀면 열이 식습니다.",
        "막다른 길에는 수리 칸이나 정예가 있습니다. 렌더의 말은 맞을 때도, 틀릴 때도 있습니다."
    };

    private StageMgr stage;
    private RectTransform root, board, info;
    private TextMeshProUGUI counter, tip;
    private readonly List<(Transform label, RingSector sector, int ring)> spokes = new();
    private float spin = 1;
    private static StageMap Map => StageSaveManager.Map;

    public static StageBoard Create(StageMgr owner)
    {
        var canvas = StoryPlayer.CreateCanvas("Stage board", 10);
        var view = canvas.gameObject.AddComponent<StageBoard>();
        view.stage = owner;
        view.root = (RectTransform)canvas.transform;
        view.Build();
        return view;
    }

    // ── 공용 부품 (왼쪽 위가 0,0) ────────────────────────────────

    private static RectTransform At(RectTransform rect, float x, float y, float w, float h)
    {
        rect.pivot = Vector2.up;
        StoryPlayer.Place(rect, Vector2.up, new Vector2(x, -y), new Vector2(w, h));
        return rect;
    }

    private static Image Box(Transform parent, string label, string sprite, Color color, float x, float y, float w, float h)
    {
        var image = sprite == null ? StoryPlayer.Panel(parent, label, color) : StoryPlayer.Window(parent, label, Hud.Sprite(sprite));
        image.color = color;
        image.raycastTarget = false;
        At(image.rectTransform, x, y, w, h);
        return image;
    }

    private static TextMeshProUGUI Write(Transform parent, string text, float size, Color color, float x, float y, float w, float h,
        TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        var label = StoryPlayer.Label(parent, size, align, color);
        label.text = text;
        At(label.rectTransform, x, y, w, h);
        return label;
    }

    private static void Clickable(Graphic target, Action action, bool on = true)
    {
        target.raycastTarget = on;
        var button = target.gameObject.AddComponent<Button>();
        button.targetGraphic = target;
        var colors = ColorBlock.defaultColorBlock;
        colors.highlightedColor = new Color(.82f, .9f, 1);
        colors.pressedColor = new Color(.66f, .74f, .88f);
        colors.disabledColor = Color.white;
        button.colors = colors;
        button.interactable = on;
        button.onClick.AddListener(() => action());
    }

    private static void Clear(RectTransform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var child = parent.GetChild(i);
            child.SetParent(null);
            Destroy(child.gameObject);
        }
    }

    // ── 틀 ───────────────────────────────────────────────────────

    private void Build()
    {
        var shade = StoryPlayer.Panel(root, "Shade", new Color(.02f, .03f, .1f, .5f));
        shade.raycastTarget = false;
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.sizeDelta = Vector2.zero;

        var title = Box(root, "Title", "Panel", Color.white, 30, 24, 760, 66);
        Write(title.transform, Loc.T(Titles[Map.chapter]), 32, Ink, 28, 0, 710, 66);
        var count = Box(root, "Counter", "Panel", Color.white, 1456, 24, 434, 66);
        counter = Write(count.transform, "", 32, Gold, 20, 0, 394, 66, TextAlignmentOptions.Center);

        board = At(new GameObject("Board", typeof(RectTransform)).GetComponent<RectTransform>(), 0, 0, 0, 0);
        board.SetParent(root, false);
        At(board, 30, 106, 1396, 860);
        var side = Box(root, "Info", "Panel", Color.white, 1456, 106, 434, 860);
        info = side.rectTransform;

        var foot = Box(root, "Foot", "Panel", Color.white, 30, 984, 1396, 66);
        tip = Write(foot.transform, Loc.T(Tips[Map.chapter]), 26, Ink, 24, 0, 1348, 66, TextAlignmentOptions.Center);
        var back = Box(root, "Back", "Button", new Color32(52, 66, 110, 255), 1456, 984, 434, 66);
        Line(back.transform, Dim, 434, 66);
        Write(back.transform, Loc.T("메인 화면으로"), 26, Ink, 0, 0, 434, 66, TextAlignmentOptions.Center);
        Clickable(back, () => stage.BackToMain());
        AugmentTray.AttachToMap(root);
    }

    private static void Line(Transform parent, Color color, float w, float h) => Box(parent, "Line", "ButtonLine", color, 0, 0, w, h);

    public void Notice(string text)
    {
        tip.text = text;
        tip.color = Gold;
    }

    public void Refresh(bool advanced)
    {
        counter.text = Map.chapter == 4 ? Loc.F($"승리  {Map.wins}") : $"{Loc.T(Counters[Map.chapter])}  {Map.wins} / {StageMap.Goal}";
        tip.text = Loc.T(Tips[Map.chapter]);
        tip.color = Ink;
        Clear(board);
        spokes.Clear();
        spin = 1;
        switch (Map.chapter)
        {
            case 1: DrawDisk(advanced); break;
            case 2: DrawCells(); break;
            case 3: DrawStacks(); break;
            case 4: DrawMaze(); break;
        }
        DrawInfo();
    }

    private static Color Tint(int index)
    {
        var room = Map.rooms[index];
        if (room.done) return DoneTint;
        if (Map.chapter == 2 && room.level > 0) return room.level == 1 ? WarnTint : DangerTint;
        return room.kind switch { RoomKind.Elite => EliteTint, RoomKind.Repair => RepairTint, _ => BattleTint };
    }

    private static string Name(int index) => Map.rooms[index].kind switch
    {
        RoomKind.Elite => Loc.T("정예"), RoomKind.Repair => Loc.T("수리"), RoomKind.Exit => Loc.T("출구"), _ => Loc.T("전투")
    };

    // ── 1 회전 디스크 ────────────────────────────────────────────

    private const float DiskX = 560, DiskY = 430;
    private static readonly float[] Inner = { 304, 196, 92 }, Outer = { 408, 298, 190 };

    private void DrawDisk(bool advanced)
    {
        var hub = Pivot("Disk", DiskX, DiskY);
        Sector(hub, 0, 416, 0, 360, Night);
        var choices = Map.Choices();
        for (int ring = 0; ring < StageMap.Rings.Length; ring++)
        {
            int count = StageMap.Rings[ring];
            for (int i = 0; i < count; i++)
            {
                int room = StageMap.RingStart[ring] + i;
                bool open = choices.Contains(room), picked = room == stage.Selected;
                float sweep = 360f / count;
                if (open)
                {
                    var edge = Sector(hub, Inner[ring] - 3, Outer[ring] + 5, 0, sweep, picked ? Gold : Ink);
                    spokes.Add((null, edge, ring));
                    edge.center = Angle(ring, i);
                }
                float gap = 260f / Outer[ring];
                Color color = Tint(room);
                if (!open) color = Color.Lerp(color, Night, Map.rooms[room].done ? .45f : .5f);
                var sector = Sector(hub, Inner[ring] + (open ? 4 : 2), Outer[ring] - (open ? 3 : 1), Angle(ring, i), sweep - gap * (open ? 1.8f : 1), color);
                Clickable(sector, () => stage.Select(room), open);
                var label = Write(sector.transform, Map.rooms[room].done ? Loc.T("완료") : Name(room), 27, open ? Ink : Dim, 0, 0, 96, 40, TextAlignmentOptions.Center);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = Vector2.one / 2;
                spokes.Add((label.transform, sector, ring));
            }
        }
        var core = Sector(hub, 0, 84, 0, 360, Map.BossOpen ? DangerTint : new Color32(28, 42, 84, 255));
        if (Map.BossOpen) Clickable(core, () => stage.Enter());
        var boss = Write(hub, Loc.T("보스"), 32, Map.BossOpen ? Ink : Dim, -60, -30, 120, 60, TextAlignmentOptions.Center);
        boss.rectTransform.anchorMin = boss.rectTransform.anchorMax = Vector2.one / 2;

        var head = Box(board, "Head", "Head", Color.white, DiskX + 424, DiskY - 36, 272, 72);
        head.type = Image.Type.Simple;
        Write(head.transform, Loc.T("헤드"), 28, Ink, 96, 0, 160, 72, TextAlignmentOptions.Center);
        spin = advanced ? 0 : 1;
        Turn();
    }

    // 고를 칸이 오른쪽(0도)의 헤드 아래로 오도록 트랙마다 한 칸씩 돌린다.
    private static float Angle(int ring, int i) => (i - Map.turn) * 360f / StageMap.Rings[ring];

    private void Turn()
    {
        float ease = 1 - Mathf.Pow(1 - spin, 3);
        foreach (var (label, sector, ring) in spokes)
        {
            float back = (1 - ease) * 360f / StageMap.Rings[ring];
            sector.transform.localEulerAngles = new Vector3(0, 0, back);
            if (!label) continue;
            float angle = sector.center * Mathf.Deg2Rad, radius = (sector.inner + sector.outer) / 2;
            label.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            label.eulerAngles = Vector3.zero;
        }
    }

    private void Update()
    {
        if (spin >= 1) return;
        spin = Mathf.Min(1, spin + Time.unscaledDeltaTime / .7f);
        Turn();
    }

    private RectTransform Pivot(string label, float x, float y)
    {
        var rect = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(board, false);
        StoryPlayer.Place(rect, Vector2.up, new Vector2(x, -y), Vector2.zero);
        return rect;
    }

    private static RingSector Sector(Transform parent, float inner, float outer, float center, float sweep, Color color)
    {
        var sector = new GameObject("Sector", typeof(RectTransform)).AddComponent<RingSector>();
        sector.transform.SetParent(parent, false);
        sector.rectTransform.sizeDelta = Vector2.one * outer * 2;
        sector.inner = inner;
        sector.outer = outer;
        sector.center = center;
        sector.sweep = sweep;
        sector.color = color;
        sector.raycastTarget = false;
        return sector;
    }

    // ── 2 감염 확산 ──────────────────────────────────────────────

    private const float CellW = 240, CellH = 184, CellGapX = 44, CellGapY = 30, CellX = 152, CellY = 6;

    private void DrawCells()
    {
        for (int i = 0; i < Map.rooms.Count; i++)
        {
            int room = i;
            var data = Map.rooms[i];
            string detail = data.done ? Loc.T("안전") : data.level > 0 ? Loc.F($"적 공격력 +{Map.AttackBonus(i)}") : data.kind == RoomKind.Elite ? Loc.T("강한 적") : data.kind == RoomKind.Repair ? Loc.T("체력 회복") : Loc.T("일반");
            string title = data.done ? Loc.T("정화") : data.level > 0 ? (data.kind == RoomKind.Elite ? Loc.T("정예 ") : "") + Loc.F($"감염 {data.level}단계") : Name(i);
            var pos = CellPos(i);
            Tile(room, title, detail, pos.x, pos.y, CellW, CellH, !data.done && !Map.BossOpen);
        }
        if (Map.BossOpen) return;
        for (int i = 0; i < Map.spreadTo.Count; i++)
        {
            Vector2 from = CellPos(Map.spreadFrom[i]), to = CellPos(Map.spreadTo[i]), way = to - from;
            var arrow = Box(board, "Spread", "Arrow", new Color32(255, 96, 120, 255), 0, 0, 60, 60);
            arrow.type = Image.Type.Simple;
            var rect = arrow.rectTransform;
            rect.pivot = Vector2.one / 2;
            rect.anchoredPosition = new Vector2((from.x + to.x + CellW) / 2, -(from.y + to.y + CellH) / 2);
            rect.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(-way.y, way.x) * Mathf.Rad2Deg);
        }
    }

    private static Vector2 CellPos(int i) => new(CellX + i % StageMap.Side * (CellW + CellGapX), CellY + i / StageMap.Side * (CellH + CellGapY));

    private void Tile(int room, string title, string detail, float x, float y, float w, float h, bool open, bool bright = true)
    {
        Color color = Tint(room);
        if (!open && !Map.rooms[room].done || !bright) color = Color.Lerp(color, Night, .6f);
        var tile = Box(board, "Room " + room, "Button", color, x, y, w, h);
        bool picked = room == stage.Selected;
        Line(tile.transform, picked ? Gold : open ? Ink : new Color32(96, 124, 176, 255), w, h);
        if (picked) Box(tile.transform, "Picked", "ButtonLine", Gold, -5, -5, w + 10, h + 10);
        Color text = open || Map.rooms[room].done ? Ink : Dim;
        float middle = h / 2;
        Write(tile.transform, title, 30, text, 8, detail == "" ? 0 : middle - 46, w - 16, detail == "" ? h : 48, TextAlignmentOptions.Center);
        if (detail != "") Write(tile.transform, detail, 22, text, 8, middle + 4, w - 16, 36, TextAlignmentOptions.Center);
        Clickable(tile, () => stage.Select(room), open);
    }

    // ── 3 메모리 스택 ────────────────────────────────────────────

    private void DrawStacks()
    {
        for (int stack = 0; stack < StageMap.Stacks; stack++)
        {
            float x = 118 + stack * 400;
            Write(board, Loc.F($"스택 {(char)('A' + stack)}"), 32, Ink, x, 0, 340, 48, TextAlignmentOptions.Center);
            Box(board, "Stack", "Panel", Color.white, x, 52, 340, 690);
            for (int pin = 0; pin < StageMap.Depth; pin++) Box(board, "Pin", null, new Color32(214, 176, 72, 255), x - 22, 98 + pin * 164, 20, 78);
            int top = Map.Top(stack);
            for (int depth = 0; depth < StageMap.Depth; depth++)
            {
                int room = stack * StageMap.Depth + depth;
                if (Map.rooms[room].done) continue;
                bool open = room == top && !Map.BossOpen;
                int heat = Map.HeatFor(room);
                string detail = !open || Map.rooms[room].kind == RoomKind.Repair ? "" : heat > 0 ? Loc.F($"열 {heat}, 적 공격력 +{Map.AttackBonus(room)}") : Loc.T("열 없음");
                Tile(room, Name(room), detail, x + 18, 72 + depth * 164, 304, 152, open);
            }
        }
        Write(board, Loc.T("열"), 30, Ink, 118, 774, 60, 50);
        for (int i = 0; i < 6; i++) Box(board, "Heat", null, i < Map.heat ? new Color32(255, 122, 60, 255) : new Color32(70, 84, 124, 255), 172 + i * 42, 782, 32, 32);
        Write(board, Map.lastStack < 0 ? Loc.T("아직 푼 스택이 없습니다") : Loc.F($"방금 푼 스택  {(char)('A' + Map.lastStack)}"), 26, Dim, 450, 774, 500, 50);
    }

    // ── 4 렌더링 미로 ────────────────────────────────────────────

    private const float MazeCell = 152, MazeStep = 172, MazeX = 90;

    private void DrawMaze()
    {
        var choices = Map.Choices();
        // 지나온 칸에서 이어진 길만 보인다.
        for (int i = 0; i < Map.rooms.Count; i++)
        {
            if (!Map.rooms[i].done) continue;
            Vector2 pos = MazePos(i);
            foreach (var way in StageMap.Ways)
                if (Map.Neighbor(i, way.bit) >= 0)
                    Box(board, "Path", null, new Color32(120, 236, 214, 255), pos.x + MazeCell / 2 - 13 + way.dx * MazeStep / 2, pos.y + MazeCell / 2 - 13 - way.dy * MazeStep / 2, 26, 26);
        }
        for (int i = 0; i < Map.rooms.Count; i++)
        {
            int room = i;
            var data = Map.rooms[i];
            Vector2 pos = MazePos(i);
            bool open = choices.Contains(i), here = i == Map.current && data.done;
            if (!data.done && !open)
            {
                Box(board, "Mesh", "Mesh", Color.white, pos.x, pos.y, MazeCell, MazeCell).type = Image.Type.Simple;
                continue;
            }
            var tile = Box(board, "Room " + i, "Button", here ? new Color32(196, 148, 30, 255) : data.done ? new Color32(34, 128, 118, 255) : new Color32(36, 58, 112, 255), pos.x, pos.y, MazeCell, MazeCell);
            Line(tile.transform, open || here ? Gold : Sky, MazeCell, MazeCell);
            if (i == stage.Selected) Box(tile.transform, "Picked", "ButtonLine", Gold, -5, -5, MazeCell + 10, MazeCell + 10);
            if (open && i != Map.current)
            {
                Write(tile.transform, "?", 60, Gold, 0, 14, MazeCell, 80, TextAlignmentOptions.Center);
                Write(tile.transform, WayName(WayTo(i)), 24, Ink, 0, 98, MazeCell, 36, TextAlignmentOptions.Center);
            }
            else Write(tile.transform, here ? data.kind == RoomKind.Exit ? Loc.T("출구") : Loc.T("현재") : i == 0 ? Loc.T("시작") : data.kind == RoomKind.Battle ? Loc.T("완료") : Name(i), 30, Ink, 0, 0, MazeCell, MazeCell, TextAlignmentOptions.Center);
            Clickable(tile, () => stage.Select(room), open || data.done && !here);
        }

        var face = Box(board, "Render", "Support_Render", Color.white, 1150, 566, 128, 128);
        face.type = Image.Type.Simple;
        Box(face.transform, "Frame", "ButtonLine", Sky, -4, -4, 136, 136);
        var bubble = Box(board, "Hint", "Panel", Color.white, 996, 712, 394, 124);
        var words = Write(bubble.transform, Hint(), 25, Ink, 22, 8, 350, 108, TextAlignmentOptions.Center);
        words.enableWordWrapping = true;
    }

    private static Vector2 MazePos(int i) => new(MazeX + i % StageMap.Maze * MazeStep, (StageMap.Maze - 1 - i / StageMap.Maze) * MazeStep + 6);

    private static int WayTo(int room)
    {
        foreach (var way in StageMap.Ways) if (Map.Neighbor(Map.current, way.bit) == room) return way.bit;
        return 0;
    }

    private static string WayName(int bit) => bit switch { 1 => Loc.T("위"), 2 => Loc.T("오른쪽"), 4 => Loc.T("아래"), 8 => Loc.T("왼쪽"), _ => "" };

    private static string Hint()
    {
        if (!Map.rooms[Map.current].done) return Loc.T("여, 여기서부터... 시작이에요..!");
        if (Map.rooms[Map.current].kind == RoomKind.Exit) return Loc.T("차, 찾았어요..! 이 너머예요..!");
        int hint = Map.Hint();
        return hint switch
        {
            1 => Loc.T("위, 위쪽이 더 밝은 것 같아요..."),
            2 => Loc.T("오, 오른쪽이 더 밝은 것 같아요..."),
            4 => Loc.T("아, 아래쪽이 더 밝은 것 같아요..."),
            8 => Loc.T("왼, 왼쪽이 더 밝은 것 같아요..."),
            _ => Map.Choices().Count > 0 ? Loc.T("기, 길은 하나뿐이에요...") : Loc.T("마, 막다른 길이에요... 되돌아가요...")
        };
    }

    // ── 구역 정보 ────────────────────────────────────────────────

    private void DrawInfo()
    {
        Clear(info);
        Write(info, Loc.T("구역 정보"), 28, Sky, 28, 14, 370, 46);
        Paragraph(Loc.T(Rules[Map.chapter]), 24, Ink, 66, 190);
        Box(info, "Rule", null, new Color(.38f, .78f, 1, .5f), 28, 266, 378, 2);

        int room = stage.Selected;
        string action = Loc.T("칸을 고르세요");
        bool ready = false;
        if (room < 0 && stage.AtBoss)
        {
            Write(info, Loc.T("보스"), 26, Gold, 28, 282, 378, 40);
            Paragraph(Loc.T("이 구역을 차지한 보스가 기다립니다. 이기면 구역을 되찾습니다."), 24, Ink, 326, 120);
            (action, ready) = (Loc.T("보스전 시작"), true);
        }
        else if (room < 0)
            Paragraph(Map.chapter == 4 && Map.Choices().Count == 0 ? Loc.T("더 갈 길이 없습니다. 지나온 칸을 눌러 되돌아가세요.") : Loc.T("밝은 테두리가 있는 칸을 고르면 적과 보상이 여기에 나옵니다."), 24, Dim, 290, 120);
        else if (Map.chapter == 4 && room != Map.current)
        {
            Write(info, Loc.F($"{WayName(WayTo(room))} 길"), 26, Gold, 28, 282, 378, 40);
            Paragraph(Loc.T("아직 렌더링되지 않았습니다. 가 보기 전에는 무엇이 있는지 알 수 없습니다."), 24, Ink, 326, 120);
            (action, ready) = (Loc.T("이동하기"), true);
        }
        else
        {
            var data = Map.rooms[room];
            Write(info, data.kind == RoomKind.Battle ? Loc.T("전투") : data.kind == RoomKind.Elite ? Loc.T("정예 전투") : Loc.T("수리"), 26, Gold, 28, 282, 378, 40);
            if (data.kind == RoomKind.Repair)
            {
                Paragraph(Loc.T("싸우지 않고 몸을 고칩니다. 승리 횟수에는 들어가지 않지만 지도는 다음으로 넘어갑니다."), 24, Ink, 326, 130);
                action = Loc.T("수리하기");
            }
            else
            {
                DrawEnemies(room);
                action = Loc.T("전투 시작");
            }
            Write(info, Loc.T("보상"), 26, Gold, 28, 640, 378, 38);
            Paragraph(Reward(room), 24, Ink, 680, 70);
            ready = true;
        }

        var button = Box(info, "Enter", "Button", ready ? new Color32(40, 120, 230, 255) : new Color32(40, 56, 98, 255), 24, 766, 386, 70);
        Line(button.transform, ready ? Sky : new Color32(90, 112, 160, 255), 386, 70);
        Write(button.transform, action, 32, ready ? Ink : Dim, 0, 0, 386, 70, TextAlignmentOptions.Center);
        Clickable(button, () => stage.Enter(), ready);
    }

    private void Paragraph(string text, float size, Color color, float y, float h)
    {
        var label = Write(info, text, size, color, 28, y, 378, h, TextAlignmentOptions.TopLeft);
        label.enableWordWrapping = true;
    }

    private static string Reward(int room)
    {
        var parts = new List<string>();
        if (Map.rooms[room].kind != RoomKind.Repair) parts.Add(Loc.F($"카드 1장, {Map.AugmentChance(room)}% 확률로 증강 1개"));
        if (Map.rooms[room].kind == RoomKind.Elite) parts.Add(Loc.T("높은 등급이 더 잘 나옴"));
        if (Map.HealPercent(room) > 0) parts.Add(Loc.F($"최대 체력의 {Map.HealPercent(room)}% 회복"));
        return string.Join("\n", parts);
    }

    private void DrawEnemies(int room)
    {
        var enemies = ChapterManager.instance.GetCurrentChapter().encounters[Map.Encounter(room)].enemies;
        float width = 378f / enemies.Length, size = Mathf.Min(150, width - 8);
        for (int i = 0; i < enemies.Length; i++)
        {
            var data = enemies[i].GetComponent<Virus>().virusObjectSO;
            var art = Box(info, "Enemy", null, Color.white, 28 + i * width + (width - size) / 2, 334 + (150 - size) / 2, size, size);
            art.sprite = data.virusImage;
            art.preserveAspect = true;
            Write(info, Loc.T(data.virusName), 21, Ink, 28 + i * width, 490, width, 34, TextAlignmentOptions.Center);
        }
        var threats = new List<string>();
        if (Map.AttackBonus(room) > 0) threats.Add(Loc.F($"적 공격력 +{Map.AttackBonus(room)}"));
        if (Map.HealthScale(room) > 1) threats.Add(Loc.F($"적 체력 {Map.HealthScale(room)}배"));
        Paragraph(threats.Count > 0 ? string.Join("\n", threats) : Loc.T("강화되지 않은 적"), 23, threats.Count > 0 ? new Color32(255, 140, 128, 255) : Dim, 540, 80);
    }
}
