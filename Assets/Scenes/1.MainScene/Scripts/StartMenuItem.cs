using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>시작 메뉴 한 줄. 가리키면 파랗게 바뀌고, 쓸 수 없으면 흐려진다.</summary>
[RequireComponent(typeof(Button))]
public sealed class StartMenuItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private Image back, icon;
    [SerializeField] private TextMeshProUGUI title, note;

    private static readonly Color Hot = new Color32(72, 110, 230, 255), Ink = new Color32(22, 30, 70, 255),
        Gray = new Color32(105, 115, 145, 255), HotNote = new Color32(210, 224, 255, 255);
    private Button button;
    private bool pointed, selected, shownHot, shownUsable;

    private void Awake() => button = GetComponent<Button>();
    private void OnEnable() { pointed = false; Paint(); }
    private void OnDisable() => selected = false;

    public void OnPointerEnter(PointerEventData e) => pointed = true;
    public void OnPointerExit(PointerEventData e) => pointed = false;
    public void OnSelect(BaseEventData e) => selected = !(e is PointerEventData);
    public void OnDeselect(BaseEventData e) => selected = false;

    private void Update()
    {
        if (shownUsable != button.IsInteractable() || shownHot != (shownUsable && (pointed || selected))) Paint();
    }

    private void Paint()
    {
        shownUsable = button.IsInteractable();
        shownHot = shownUsable && (pointed || selected);
        back.color = shownHot ? Hot : Color.clear;
        icon.color = shownUsable ? Color.white : new Color(1, 1, 1, .35f);
        title.color = shownHot ? Color.white : shownUsable ? Ink : new Color(Gray.r, Gray.g, Gray.b, .7f);
        note.color = shownHot ? HotNote : Gray;
    }
}
