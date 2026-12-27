using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 챕터4 [프레임 드랍] 전용 상시 표시 패널.
/// 누적 스택과 4개 구간(5/10/15/20) 진행도를 항상 표시하며,
/// GraphicOverloadManager.OnStateChanged를 구독해 값이 바뀔 때마다 자동 갱신한다.
///
/// [Unity 연동]
///  1) 패널 UI를 만들고 이 스크립트를 붙인다.
///  2) 스택량 Text와 구간 슬롯 4개(5 / 10 / 15 / 20 순서)를 인스펙터에 연결한다.
///     - achievedMark : 구간 도달 시 켜질 오브젝트(점등/경고 등)
///     - iconImage    : 도달/미도달 색을 바꿀 대상(선택)
///     - effectLabel  : 구간 효과 텍스트(선택 — 자동으로 채워짐)
/// </summary>
public class FrameDropPanelUI : MonoBehaviour
{
    [System.Serializable]
    public struct MilestoneSlot
    {
        [Tooltip("구간 도달 시 켜질 오브젝트(점등/경고 표시 등)")]
        public GameObject achievedMark;
        [Tooltip("도달/미도달에 따라 색을 바꿀 대상(선택)")]
        public Image iconImage;
        [Tooltip("구간 효과 라벨(선택 — 자동으로 채워짐)")]
        public TextMeshProUGUI effectLabel;
    }

    [Header("스택 표시")]
    [SerializeField] private TextMeshProUGUI _amountText;
    [SerializeField] private string _amountFormat = "프레임 드랍 : {0}";

    [Header("구간 슬롯 (5 / 10 / 15 / 20 순서)")]
    [SerializeField] private MilestoneSlot[] _slots;

    [Header("점등 색상 (부정 효과 강조용)")]
    [SerializeField] private Color _achievedColor = new Color(1f, 0.35f, 0.35f);
    [SerializeField] private Color _lockedColor   = new Color(1f, 1f, 1f, 0.35f);

    private bool _labelsInitialized;

    private void OnEnable()
    {
        GraphicOverloadManager.OnStateChanged += Refresh;
        InitLabels();
        Refresh();
    }

    private void OnDisable()
    {
        GraphicOverloadManager.OnStateChanged -= Refresh;
    }

    private void InitLabels()
    {
        if (_labelsInitialized || _slots == null) return;

        int count = Mathf.Min(_slots.Length, GraphicOverloadManager.MilestoneThresholds.Length);
        for (int i = 0; i < count; i++)
        {
            if (_slots[i].effectLabel != null)
                _slots[i].effectLabel.text =
                    $"{GraphicOverloadManager.MilestoneThresholds[i]} : {Loc.T(GraphicOverloadManager.MilestoneEffects[i])}";
        }
        _labelsInitialized = true;
    }

    private void Refresh()
    {
        GraphicOverloadManager mgr = GraphicOverloadManager.Instance;

        if (_amountText != null)
            _amountText.text = string.Format(Loc.T(_amountFormat), mgr.FrameDropStacks);

        if (_slots == null) return;

        int count = Mathf.Min(_slots.Length, mgr.MilestoneCount);
        for (int i = 0; i < count; i++)
        {
            bool achieved = mgr.IsMilestoneAchieved(i);
            MilestoneSlot slot = _slots[i];

            if (slot.achievedMark != null) slot.achievedMark.SetActive(achieved);
            if (slot.iconImage != null)    slot.iconImage.color = achieved ? _achievedColor : _lockedColor;
        }
    }
}
