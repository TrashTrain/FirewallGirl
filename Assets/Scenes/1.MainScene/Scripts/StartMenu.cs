using System;
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>첫 화면을 누르면 올라오는 작업 표시줄과 시작 메뉴.</summary>
public sealed class StartMenu : MonoBehaviour
{
    [SerializeField] private RectTransform taskbar, menu;
    [SerializeField] private CanvasGroup menuGroup;
    [SerializeField] private TextMeshProUGUI continueNote, clock;
    [SerializeField] private float slideTime = .25f;

    private Vector2 menuHome;
    private bool open;
    private PlayerSaveData shownSave;
    private Coroutine sliding;

    private void Awake() => menuHome = menu.anchoredPosition;

    private void OnEnable()
    {
        open = false;
        menuGroup.alpha = 0;
        menuGroup.blocksRaycasts = false;
        Loc.Changed += Translate;
        Translate(); // 메뉴가 닫혀 있는 동안 언어가 바뀌었을 수 있다.
        InvokeRepeating(nameof(ShowTime), 0, 1);
        StartCoroutine(Enter());
    }

    private void OnDisable()
    {
        CancelInvoke();
        Loc.Changed -= Translate;
    }

    /// <summary>설정 창과 작업 표시줄에 언어를 고르는 자리를 더한다.</summary>
    public void AddLanguages(GameObject owner, RectTransform settings) =>
        LanguagePicker.Create(owner, settings, (RectTransform)transform, taskbar);

    // 코드로 적은 글자는 언어가 바뀔 때 다시 적는다.
    private void Translate()
    {
        ShowTime();
        ShowSave(shownSave);
    }

    private void ShowTime()
    {
        DateTime now = DateTime.Now;
        clock.text = $"{(now.Hour < 12 ? Loc.T("오전") : Loc.T("오후"))} {(now.Hour + 11) % 12 + 1}:{now.Minute:00}";
    }

    /// <summary>이어하기 줄에 저장된 위치를 적는다. 저장이 없으면 null.</summary>
    public void ShowSave(PlayerSaveData save)
    {
        shownSave = save;
        if (save == null) { continueNote.text = Loc.T("저장된 게임이 없습니다"); return; }
        int chapter = Mathf.Max(1, save.currentChapterId);
        string device = chapter switch { 1 => "HDD", 2 => "SSD", 3 => "RAM", 4 => "GPU", _ => "CPU" };
        // 이긴 횟수까지 적어 어디서 이어지는지 알 수 있게 한다. CPU는 지도가 없다.
        string wins = chapter > 4 || save.map == null ? "" : chapter == 4 ? $"  ({save.map.wins})" : $"  ({save.map.wins}/{StageMap.Goal})";
        continueNote.text = $"CHAPTER {chapter:00} / {device}{wins}";
    }

    private IEnumerator Enter()
    {
        Vector2 home = Vector2.zero, hidden = new(0, -taskbar.rect.height);
        for (float t = 0; t < slideTime; t += Time.unscaledDeltaTime)
        {
            taskbar.anchoredPosition = Vector2.Lerp(hidden, home, Ease(t / slideTime));
            yield return null;
        }
        taskbar.anchoredPosition = home;
        ToggleMenu();
    }

    /// <summary>작업 표시줄의 시작 버튼.</summary>
    public void ToggleMenu()
    {
        open = !open;
        menuGroup.blocksRaycasts = open;
        if (sliding != null) StopCoroutine(sliding);
        sliding = StartCoroutine(Slide(open ? 1 : 0));
    }

    private IEnumerator Slide(float goal)
    {
        float from = menuGroup.alpha;
        for (float t = 0; t < slideTime; t += Time.unscaledDeltaTime)
        {
            Show(Mathf.Lerp(from, goal, Ease(t / slideTime)));
            yield return null;
        }
        Show(goal);
        sliding = null;
    }

    private void Show(float amount)
    {
        menuGroup.alpha = amount;
        menu.anchoredPosition = menuHome + Vector2.down * (60 * (1 - amount));
    }

    private static float Ease(float t) => 1 - (1 - t) * (1 - t);
}
