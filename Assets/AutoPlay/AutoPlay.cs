#if AUTOPLAY
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 진행 확인용 자동 재생기. AUTOPLAY 기호를 켠 빌드에만 들어가며 게임 코드는 바꾸지 않는다.
/// 프롤로그부터 엔딩까지 대사, 덱 구성, 지도, 전투를 스스로 넘긴다.
/// 실행 인자: -from 0~6 (0 처음, 6 엔딩), -speed n, -shots 폴더, -quit (끝나면 종료)
/// </summary>
public sealed class AutoPlay : MonoBehaviour
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly string[] Devices = { "", "HDD", "SSD", "RAM", "GPU", "CPU" };
    static readonly float[] Speeds = { 1, 2, 4 };

    bool auto = true, panel = true, assist = true, everyStage, finished;
    float speed = 2, lastMove, nextShot;
    int turns, shot;
    string status = "", mark = "", battle = "";
    GUIStyle text, button;

    static string Arg(string key)
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, key);
        return i < 0 ? null : i + 1 < args.Length ? args[i + 1] : "";
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("AutoPlay");
        DontDestroyOnLoad(go);
        go.AddComponent<AutoPlay>();
    }

    // ── 리플렉션 ─────────────────────────────────────────────────

    static FieldInfo Field(object o, string name)
    {
        for (var t = o as Type ?? o.GetType(); t != null; t = t.BaseType)
            if (t.GetField(name, Any) is { } f) return f;
        throw new MissingFieldException(o.ToString(), name);
    }
    static T Get<T>(object o, string name) => (T)Field(o, name).GetValue(o is Type ? null : o);
    static void Set(object o, string name, object value) => Field(o, name).SetValue(o is Type ? null : o, value);
    static void Call(object o, string name, params object[] args) => o.GetType().GetMethod(name, Any).Invoke(o, args);
    static StoryPlayer Story => Get<StoryPlayer>(typeof(StoryPlayer), "current");

    // ── 진행 ─────────────────────────────────────────────────────

    IEnumerator Start()
    {
        Application.runInBackground = true;
        if (float.TryParse(Arg("-speed"), out float s)) speed = s;
        lastMove = Time.realtimeSinceStartup;
        yield return null;
        ChapterManager.instance.Initialize();
        Jump(int.TryParse(Arg("-from"), out int from) ? from : 0);
        while (true)
        {
            if (!auto || finished) { yield return null; continue; }
            yield return Step();
            yield return null;
        }
    }

    IEnumerator Step()
    {
        if (StoryPlayer.Playing) return StoryStep();
        string scene = SceneManager.GetActiveScene().name;
        if (scene == GameOverScreen.SceneName) return Retry();
        battle = scene;
        if (scene == "MainScene") return MainStep();
        if (scene == "PrologueScene") return PrologueStep();
        if (scene == "TutorialScene") return TutorialStep();
        if (scene == "DeckBuildingScene") return DeckStep();
        if (scene == "StageScene") return MapStep();
        return BattleStep();
    }

    WaitForSecondsRealtime Rest(float seconds) => new(seconds / speed);
    static float ReadTime(string line) => Mathf.Clamp(.7f + line.Length * .045f, 1.1f, 4f);

    IEnumerator StoryStep()
    {
        var story = Story;
        if (!story) yield break;
        if (Get<bool>(story, "waitingButton"))
        {
            yield return Rest(1.8f);
            if (story) Set(story, "advance", true);
            yield return Rest(.2f);
            yield break;
        }
        var box = Get<RectTransform>(story, "box");
        var words = Get<TextMeshProUGUI>(story, "words");
        if (!box.gameObject.activeSelf || words.text.Length == 0) yield break;
        string line = words.text;
        status = "장면 " + story.name.Substring(6);
        Moved(story.name + line);
        // 배속이 2 이상이면 글자가 다 나올 때까지 기다리지 않고 배속만큼만 보여 준다.
        for (float t = 0; story && words.maxVisibleCharacters != int.MaxValue; t += Time.unscaledDeltaTime)
        {
            if (words.text != line) yield break;
            if (speed > 1 && t > line.Length * .035f / speed) Set(story, "advance", true);
            yield return null;
        }
        yield return Rest(ReadTime(line));
        if (!story || words.text != line || words.maxVisibleCharacters != int.MaxValue) yield break;
        Set(story, "advance", true);
        yield return null;
        yield return null;
    }

    IEnumerator MainStep()
    {
        status = "메인 화면";
        yield return Rest(1.5f);
        var menu = FindObjectOfType<MainScreenBG>();
        if (menu && auto) menu.LoadDeckBuildingScene();
        yield return Rest(.5f);
    }

    IEnumerator PrologueStep()
    {
        var chat = FindObjectOfType<ChatMgr>();
        if (!chat || Get<List<Dictionary<string, object>>>(chat, "chatData") == null) yield break;
        status = "프롤로그";
        int row = Get<int>(chat, "scriptCount");
        Moved("prologue" + row);
        if (Get<bool>(chat, "isWaitingForButton"))
        {
            yield return Rest(2);
            if (chat) chat.OnActionButtonClicked();
            yield break;
        }
        while (chat && Get<bool>(chat, "isTyping")) yield return null;
        if (!chat) yield break;
        string line = chat.ChatGameObject.activeSelf ? Get<string>(chat, "currentFullText") : "";
        yield return Rest(line.Length == 0 ? 2.2f : ReadTime(line));
        if (!chat || !auto || Get<int>(chat, "scriptCount") != row) yield break;
        Set(chat, "scriptCount", row + 1);
        Call(chat, "ShowStep");
    }

    IEnumerator TutorialStep()
    {
        var guide = TutorialManager.instance;
        if (!guide) yield break;
        var dialog = Get<TutorialDialogPanel>(guide, "dialogPanel");
        var phase = Get<TutorialPhase>(guide, "_currentPhase");
        status = "튜토리얼";
        if (dialog && Get<GameObject>(dialog, "dialogBox").activeSelf)
        {
            while (dialog && Get<bool>(dialog, "_isTyping")) yield return null;
            if (!dialog) yield break;
            string line = Get<TextMeshProUGUI>(dialog, "dialogText").text;
            Moved("tutorial" + line);
            yield return Rest(ReadTime(line));
            if (dialog && auto && Get<GameObject>(dialog, "dialogBox").activeSelf) Call(dialog, "AdvanceLine");
            yield break;
        }
        yield return Rest(.6f);
        if (!guide || !auto || Get<GameObject>(dialog, "dialogBox").activeSelf) yield break;
        if (phase == TutorialPhase.DeckBuilding) { yield return DeckStep(); yield break; }
        var player = PlayerManager.instance;
        if (!player) yield break;
        if (phase == TutorialPhase.CardLearn)
        {
            ((Action)Field(typeof(CardController), "OnCardClicked").GetValue(null))?.Invoke();
            yield break;
        }
        bool Open(string group) => Get<CanvasGroup>(guide, group) is { } g && g && g.interactable;
        bool hand = Open("battleCardHandGroup"), combine = Open("battleCombineGroup"), end = Open("battleTurnEndGroup");
        if (phase == TutorialPhase.FinalBattle) yield return BattleStep();
        else if (phase == TutorialPhase.CombineLearn && hand && player.sequenceQueue.Count < 2) Pick(player, true);
        else if (phase == TutorialPhase.FirstBattle && hand && player.sequenceQueue.Count < 1) Pick(player, true);
        else if (combine && player.sequenceQueue.Count > 0) player.ExecuteCombination();
        else if (end && GameManager.PlayerTurn && !player.ResolvingTurn) GameManager.Instance.OnTrunButtonClick();
    }

    IEnumerator DeckStep()
    {
        var deck = FindObjectOfType<DeckManager>();
        if (!deck) yield break;
        if (TutorialManager.instance == null) status = $"{ChapterManager.instance.CurrentChapterId}장 덱 구성";
        var chosen = Get<List<DeckTile>>(deck, "selectedCards");
        yield return Rest(chosen.Count == 0 ? .8f : .16f);
        if (!deck || !auto) yield break;
        if (chosen.Count >= deck.maxDeckSize)
        {
            yield return Rest(1);
            if (deck && auto) deck.OnConfirmClicked();
            yield return Rest(.5f);
            yield break;
        }
        var free = new List<DeckTile>();
        foreach (Transform child in deck.collectionContainer)
            if (child.TryGetComponent(out DeckTile card) && !chosen.Contains(card)) free.Add(card);
        if (free.Count == 0) yield break;
        deck.OnCardClicked(free[UnityEngine.Random.Range(0, free.Count)]);
        Moved("deck" + chosen.Count);
    }

    IEnumerator MapStep()
    {
        var map = StageMgr.Instance;
        if (!map || Get<bool>(map, "loading") || !Get<StageBoard>(map, "board")) yield break;
        var data = StageSaveManager.Map;
        status = $"{data.chapter}장 {Devices[Mathf.Clamp(data.chapter, 1, 5)]} 지도, 승리 {data.wins}";
        Moved($"map{data.chapter}/{data.wins}/{data.turn}/{data.current}");
        yield return Rest(1.4f);
        if (!map || !auto || StoryPlayer.Playing) yield break;
        if (map.AtBoss) { map.EnterBoss(); yield return Rest(.5f); yield break; }
        int next = data.Suggest();
        map.Select(next);
        yield return Rest(.8f);
        // 미로에서 지나온 칸은 고르기만 해도 옮겨 간다.
        if (!map || !auto || map.Selected != next) yield break;
        if (data.wins == 0 || everyStage || !(data.rooms[next].kind is RoomKind.Battle or RoomKind.Elite)) map.Enter();
        else
        {
            // 두 번째 일반전부터는 결과만 반영해 지도 장면과 보스까지 빨리 닿게 한다.
            StageSaveManager.ClearStage(next);
            SceneManager.LoadScene("StageScene");
        }
        yield return Rest(.5f);
    }

    IEnumerator Retry()
    {
        // 쓰러지면 게임 오버 씬으로 넘어간다. 화면을 잠깐 보여 준 뒤 그 전투로 돌아온다.
        status = "쓰러져서 다시 도전";
        yield return Rest(4);
        Time.timeScale = 1;
        PlayerManager.instance.currentHP = PlayerManager.instance.MaxHP;
        SceneManager.LoadScene(battle);
        yield return null;
        yield return null;
    }

    static bool Pick(PlayerManager player, bool mix)
    {
        if (player.Picking)
        {
            foreach (var card in player.Hand)
                if (player.CanPick(card)) { card.TogglePreviewState(); return true; }
        }
        PlayerCard best = null;
        int cost = 0, top = int.MinValue;
        foreach (var card in player.sequenceQueue) cost += card.cost;
        foreach (var card in player.Hand)
        {
            if (!card || !card.cardData || card.IsInPreview || card.IsSealed || card.isFakeCard || card.currentCoolTime > 0) continue;
            if (cost + card.cost > player.currentCost) continue;
            int value = card.posValue + (card.cardData.positiveStatType == StatType.Attack ? 4 : 0);
            // 속성이 다른 카드를 섞어 조합 배율을 보여 준다.
            if (mix && player.sequenceQueue.Exists(c => c.Type != card.Type)) value += 3;
            if (value > top) { top = value; best = card; }
        }
        if (!best)
        {
            string hand = "";
            foreach (var c in player.Hand) hand += c ? $" {c.cardData.cardName}(cost {c.cost}, cool {c.currentCoolTime}, seal {c.IsSealed})" : " null";
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", $"[Auto] nocard cost {player.currentCost} queue {player.sequenceQueue.Count} hand{hand}");
            return false;
        }
        bool before = best.IsInPreview;
        int count = player.Hand.Count;
        best.TogglePreviewState();
        return !best || best.IsInPreview != before || player.Hand.Count != count;
    }

    IEnumerator BattleStep()
    {
        var player = PlayerManager.instance;
        var game = GameManager.Instance;
        if (!player || !game) yield break;
        int chapter = ChapterManager.instance.CurrentChapterId;
        bool lesson = TutorialManager.instance != null;
        if (!lesson) status = $"{chapter}장 {(FindBoss() ? "보스전" : "일반전")}, {turns}턴째";

        if (UIManager.Ins && UIManager.Ins.choicePanel.panel.activeInHierarchy)
        {
            yield return Rest(1.6f);
            var reward = FindObjectOfType<UpDownMgr>();
            if (reward && auto) Call(reward, "OnCardClicked", 1);
            yield return Rest(.6f);
            yield break;
        }
        if (!GameManager.PlayerTurn || player.ResolvingTurn || Time.timeScale == 0) yield break;
        if (VirusSpawn.instance && VirusSpawn.instance.VictoryPending) yield break;

        if (assist) player.currentHP = Mathf.Max(player.currentHP, player.MaxHP);
        player.UpdateUI();
        yield return Rest(1);
        for (int i = 0; i < 3 && Ready(player); i++)
        {
            if (!Pick(player, true)) break;
            yield return Rest(.45f);
        }
        if (!Ready(player)) yield break;
        if (player.sequenceQueue.Count > 0) { player.ExecuteCombination(); yield return Rest(.8f); }
        if (!Ready(player)) yield break;
        if (player.UltimateReady)
        {
            player.UseUltimate();
            yield return null;
            while (player && player.ResolvingTurn) yield return null;
            yield return Rest(.5f);
            if (!Ready(player)) yield break;
        }
        if (assist && !lesson) Assist();
        yield return Rest(.5f);
        if (!Ready(player)) yield break;
        // 전투 관리자가 씬을 넘어 남으면 적이 두 번 행동한다. 다시 생기면 기록에 바로 드러나게 한다.
        int managers = FindObjectsOfType<EnemyTurnManager>().Length;
        if (managers != 1) Debug.LogError($"[Auto] EnemyTurnManager {managers}개");
        turns++;
        Moved("turn" + turns);
        game.OnTrunButtonClick();
        yield return Rest(.5f);
    }

    bool Ready(PlayerManager player) =>
        auto && player && player.currentHP > 0 && GameManager.PlayerTurn && !player.ResolvingTurn && !StoryPlayer.Playing && Time.timeScale > 0;

    static Virus FindBoss()
    {
        foreach (var virus in FindObjectsOfType<Virus>())
            if (virus.GetType().Name.StartsWith("Boss")) return virus;
        return null;
    }

    // 전투가 서너 턴에서 예닐곱 턴 사이에 끝나도록 매 턴 적의 체력을 덜어 낸다. 보스의 마지막 한 칸은 남긴다.
    static void Assist()
    {
        var boss = FindBoss();
        if (boss is BossUnrendered && Get<bool>(boss, "_decoyPatternActive"))
        {
            var decoys = Get<List<UnrenderedDecoy>>(boss, "_activeDecoys");
            int real = Get<int>(boss, "_hitboxDecoyIndex");
            if (real < decoys.Count) ((BossUnrendered)boss).OnDecoyClicked(decoys[real], true);
            return;
        }
        if (boss is BossOverclock && Get<int>(boss, "_currentPhase") == 3)
        {
            Set(boss, "_digestAuthStacks", Mathf.Min(9, Get<int>(boss, "_digestAuthStacks") + 4));
            return;
        }
        bool hidden = boss is BossRootkitZero { Battle: BossRootkitZero.Round.Waves };
        if (boss && !hidden && boss.virusData.CurHpCnt > 0)
        {
            var data = boss.virusData;
            int hit = Mathf.Max(3, Mathf.CeilToInt(data.HpCnt * .18f));
            // 루트킷은 체력이 다해도 다음 단계로 이어지므로 그대로 깎는다.
            if (!(boss is BossRootkitZero)) hit = Mathf.Min(hit, data.CurHpCnt - 1);
            if (hit > 0) boss.ApplyDamage(hit + data.DefCnt);
            return;
        }
        foreach (var virus in FindObjectsOfType<Virus>())
            if (virus != boss && virus.virusData.CurHpCnt > 0)
                virus.ApplyDamage(Mathf.Max(3, Mathf.CeilToInt(virus.virusData.HpCnt * .4f)) + virus.virusData.DefCnt);
    }

    // ── 이동과 조작 ──────────────────────────────────────────────

    void Jump(int target)
    {
        if (Story) DestroyImmediate(Story.gameObject); // 이어지는 콜백 없이 닫는다.
        BattleTalk.Clear();
        Time.timeScale = 1;
        finished = RunRecord.Won = false;
        turns = 0;
        TutorialManager.instance = null;
        ChapterManager.instance.ResetToChapter1();
        StageSaveManager.ResetStage();
        var player = PlayerManager.instance;
        if (player) { player.isTutorialMode = false; player.ResetForNewRun(); }
        RunRecord.Reset();
        Moved("jump" + target + Time.realtimeSinceStartup);
        StoryFlow.PrologueDone = target > 0;
        if (target == 0) SceneManager.LoadScene("MainScene");
        else if (target <= 5)
        {
            ChapterManager.instance.SetChapter(target);
            SceneManager.LoadScene("DeckBuildingScene");
        }
        else
        {
            ChapterManager.instance.SetChapter(5);
            StoryPlayer.Play("5_Ending", Finish);
        }
    }

    void Finish()
    {
        finished = true;
        status = "끝까지 진행했습니다. 아래에서 다시 볼 구간을 고르세요.";
        Debug.Log("[Auto] FINISH");
        if (Arg("-quit") != null) Application.Quit();
    }

    void Moved(string now)
    {
        if (now == mark) return;
        mark = now;
        lastMove = Time.realtimeSinceStartup;
        Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "{0}", $"[Auto] {lastMove:0} {SceneManager.GetActiveScene().name} {now.Replace('\n', ' ')}");
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1)) auto = !auto;
        if (Input.GetKeyDown(KeyCode.F2)) NextSpeed();
        if (Input.GetKeyDown(KeyCode.F3)) SkipScene();
        if (Input.GetKeyDown(KeyCode.F4)) panel = !panel;
        if (!StoryPlayer.Playing && Time.timeScale > 0) Time.timeScale = auto ? speed : 1;
        if (!finished && RunRecord.Won && SceneManager.GetActiveScene().name == GameOverScreen.SceneName) Finish();
        if (Arg("-shots") is { } folder && Time.realtimeSinceStartup > nextShot)
        {
            nextShot = Time.realtimeSinceStartup + 4;
            ScreenCapture.CaptureScreenshot($"{folder}/auto{Arg("-from")}_{shot++:000}.png");
        }
    }

    void NextSpeed() => speed = Speeds[(Array.IndexOf(Speeds, speed) + 1) % Speeds.Length];

    void SkipScene()
    {
        if (Story) Set(Story, "skipping", true);
        else if (SceneManager.GetActiveScene().name == "PrologueScene") Call(FindObjectOfType<ChatMgr>(), "EndDialogue");
        else if (TutorialManager.instance) Call(TutorialManager.instance, "Complete");
    }

    void OnGUI()
    {
        if (!panel) return;
        float k = Screen.height / 1080f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
        float width = Screen.width / k;
        if (text == null)
        {
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Arial" }, 24);
            text = new GUIStyle(GUI.skin.label) { font = font, fontSize = 23, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
            button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 21 };
        }
        const float h = 44;
        GUI.color = new Color(0, 0, 0, .82f);
        GUI.DrawTexture(new Rect(0, 0, width, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
        float x = 8;
        bool Press(string label, float w)
        {
            bool hit = GUI.Button(new Rect(x, 4, w, h - 8), label, button);
            x += w + 6;
            return hit;
        }
        if (Press(auto ? "자동 켜짐 F1" : "직접 조작 F1", 150)) auto = !auto;
        if (Press($"{speed:0}배속 F2", 110)) NextSpeed();
        if (Press("장면 넘기기 F3", 158)) SkipScene();
        if (Press(everyStage ? "일반전 전부" : "일반전 1번만", 140)) everyStage = !everyStage;
        if (Press(assist ? "전투 보정 켬" : "전투 보정 끔", 140)) assist = !assist;
        x += 14;
        if (Press("처음", 66)) Jump(0);
        for (int i = 1; i <= 5; i++) if (Press($"{i}장", 58)) Jump(i);
        if (Press("엔딩", 66)) Jump(6);
        bool stuck = auto && !finished && Time.realtimeSinceStartup - lastMove > 45;
        GUI.Label(new Rect(x + 10, 0, width - x - 10, h), stuck ? status + "  (45초째 멈춤)" : status, text);
    }
}
#endif
