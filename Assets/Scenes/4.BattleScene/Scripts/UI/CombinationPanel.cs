using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>조합 미리보기에 보여 줄 값. PlayerManager가 실제 적용과 같은 계산으로 채운다.</summary>
public sealed class CombinationPreview
{
    public struct Row { public int before, after; }
    public readonly List<PlayerCard> cards = new();
    public readonly List<CardType> types = new();
    public string combo = "", prompt; // prompt는 특수 카드의 대상을 고르는 동안의 안내
    public Row attack, defense, health, cost;
    public bool hidden, usable, used;
}

/// <summary>왼쪽 조합 칸. 담은 카드, 배율, 적용 전후 능력치를 보여 주고 효과 적용 버튼을 갖는다.</summary>
public sealed class CombinationPanel : MonoBehaviour
{
    public static CombinationPanel Current { get; private set; }

    [SerializeField] private Button[] slots;
    [SerializeField] private TextMeshProUGUI[] slotNames, slotCosts, before, after;
    [SerializeField] private TextMeshProUGUI combo, executeLabel;
    [SerializeField] private CanvasGroup details;
    [SerializeField] private Button execute;

    private static readonly Color Empty = new Color32(96, 130, 180, 110), Dim = new Color32(150, 170, 205, 255),
        Text = new Color32(232, 242, 255, 255), Up = new Color32(110, 240, 170, 255), Down = new Color32(255, 128, 118, 255);
    private readonly PlayerCard[] shown = new PlayerCard[3];

    public static Color TypeColor(CardType type) => type switch
    {
        CardType.Vaccine => new Color32(255, 150, 50, 255),
        CardType.Patch => new Color32(96, 200, 100, 255),
        CardType.Root => new Color32(165, 135, 235, 255),
        _ => new Color32(120, 190, 255, 255)
    };

    private void Awake()
    {
        Current = this;
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i].onClick.AddListener(() => Remove(index));
        }
        execute.onClick.AddListener(() => PlayerManager.instance.ExecuteCombination());
    }

    private void Start()
    {
        if (!PlayerManager.instance) return;
        PlayerManager.instance.executeCombinationBtn = execute;
        PlayerManager.instance.UpdateSequenceSummaryUI();
        UltimateButton.Attach(transform);
        gameObject.AddComponent<TargetMark>();
    }

    private void OnDestroy() { if (Current == this) Current = null; }

    private void Remove(int index)
    {
        if (shown[index] && PlayerManager.instance) PlayerManager.instance.ToggleCardInPreview(shown[index]);
    }

    /// <summary>루트킷의 신호 교란 중에는 수치를 읽을 수 없다.</summary>
    public void Obscure(bool value) => details.alpha = value ? 0 : 1;
    public bool Obscured => details.alpha <= 0;

    public void Show(CombinationPreview p)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            bool filled = i < p.cards.Count;
            shown[i] = filled ? p.cards[i] : null;
            // 튜토리얼은 정해진 순서로 진행되므로 조합을 배우는 단계에서만 담은 카드를 뺄 수 있다.
            slots[i].interactable = filled && (!PlayerManager.instance.isTutorialMode || TutorialManager.instance && TutorialManager.instance.CanUnpick);
            slots[i].image.color = filled ? TypeColor(p.types[i]) : Empty;
            slotNames[i].alignment = filled ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            slotNames[i].color = filled ? Text : Dim;
            slotNames[i].text = !filled ? Loc.T("빈 칸") : BossUnrendered.CardInfoHidingActive ? "???" : shown[i].cardData.Name;
            slotCosts[i].text = filled ? shown[i].cost.ToString() : "";
        }
        combo.text = p.prompt != null ? $"<color=#FFCE54>{p.prompt}</color>" : p.used ? Loc.T("이번 턴에는 이미 적용했습니다") : p.cards.Count == 0 ? Loc.T("카드를 담아 조합하세요") : p.combo;
        Row(0, p.attack, p.hidden);
        Row(1, p.defense, p.hidden);
        Row(2, p.health, p.hidden);
        Row(3, p.cost, false);
        if (p.cost.after < 0) after[3].text = Loc.T("부족");
        execute.interactable = p.usable;
        executeLabel.color = p.usable ? Color.white : Dim;
    }

    private void Row(int i, CombinationPreview.Row row, bool hidden)
    {
        before[i].text = hidden ? "???" : row.before.ToString();
        after[i].text = hidden ? "???" : row.after.ToString();
        after[i].color = hidden || row.after == row.before ? Dim : row.after > row.before ? Up : Down;
    }
}
