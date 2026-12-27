using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 챕터3 [누수 데이터 수집] 전용 상시 표시 패널.
/// 수집량과 4개 단계(5/10/15/20) 진행도를 항상 표시하며,
/// LeakDataManager.OnStateChanged를 구독해 값이 바뀔 때마다 자동 갱신한다.
///
/// [Unity 연동]
///  1) 패널 UI를 만들고 이 스크립트를 붙인다.
///  2) 수집량 Text와 단계 슬롯 4개(5 / 10 / 15 / 20 순서)를 인스펙터에 연결한다.
///     - achievedMark : 달성 시 켜질 오브젝트(점등/체크 등)
///     - iconImage    : 달성/미달성 색을 바꿀 대상(선택)
///     - effectLabel  : 단계 효과 텍스트(선택 — 자동으로 "5 : 공격력 +2" 형태로 채움)
/// </summary>
public class LeakCollectPanelUI : MonoBehaviour
{
    [System.Serializable]
    public struct MilestoneSlot
    {
        [Tooltip("달성 시 켜질 오브젝트(점등/체크 표시 등)")]
        public GameObject achievedMark;
        [Tooltip("달성/미달성에 따라 색을 바꿀 대상(선택)")]
        public Image iconImage;
        [Tooltip("단계 효과 라벨(선택 — 자동으로 채워짐)")]
        public TextMeshProUGUI effectLabel;
    }

    [Header("수집량 표시")]
    [SerializeField] private TextMeshProUGUI _amountText;
    [SerializeField] private string _amountFormat = "누수 데이터 수집 : {0}";

    [Header("단계 슬롯 (5 / 10 / 15 / 20 순서)")]
    [SerializeField] private MilestoneSlot[] _slots;

    [Header("점등 색상")]
    [SerializeField] private Color _achievedColor = Color.white;
    [SerializeField] private Color _lockedColor   = new Color(1f, 1f, 1f, 0.35f);

    private bool _labelsInitialized;

    private void OnEnable()
    {
        LeakDataManager.OnStateChanged += Refresh;
        InitLabels();
        Refresh();
    }

    private void OnDisable()
    {
        LeakDataManager.OnStateChanged -= Refresh;
    }

    // 단계 효과 라벨 자동 채움 (한 번만)
    private void InitLabels()
    {
        if (_labelsInitialized || _slots == null) return;

        int count = Mathf.Min(_slots.Length, LeakDataManager.MilestoneThresholds.Length);
        for (int i = 0; i < count; i++)
        {
            if (_slots[i].effectLabel != null)
                _slots[i].effectLabel.text =
                    $"{LeakDataManager.MilestoneThresholds[i]} : {Loc.T(LeakDataManager.MilestoneEffects[i])}";
        }
        _labelsInitialized = true;
    }

    private void Refresh()
    {
        LeakDataManager mgr = LeakDataManager.Instance;

        if (_amountText != null)
            _amountText.text = string.Format(Loc.T(_amountFormat), mgr.CollectStacks);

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
