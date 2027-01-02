using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

[System.Serializable]
public struct StateIconMapping
{
    public string key;
    public Sprite iconSprite;
    [TextArea(2, 5)]
    public string description;
}

public class StateImageChange : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("상태별 아이콘 맵핑")]
    public List<StateIconMapping> stateIcons;

    [Header("툴팁 UI 설정")]
    public GameObject tooltipPanel;
    public TextMeshProUGUI tooltipText;

    private Image _imageComponent;
    private string _currentDescription = "";

    private void Awake()
    {
        _imageComponent = GetComponent<Image>();

        if (tooltipPanel != null)
            tooltipPanel.SetActive(false);
    }

    // 기존 바이러스 호환용: Virus.State → string으로 위임
    public void UpdateStateImage(Virus.State state) => UpdateStateImage(state.ToString());

    public void UpdateStateImage(string key)
    {
        if (_imageComponent == null) return;

        foreach (var mapping in stateIcons)
        {
            if (mapping.key == key)
            {
                _imageComponent.sprite = mapping.iconSprite;
                _imageComponent.enabled = mapping.iconSprite != null;
                _currentDescription = mapping.description;
                return;
            }
        }

        // 예고할 행동이 없으면 흰 사각형 대신 아이콘을 숨긴다.
        _imageComponent.enabled = false;
        if (tooltipPanel != null) tooltipPanel.SetActive(false);
        if (key == nameof(Virus.State.Idle)) return;

        _currentDescription = Loc.T("설명이 등록되지 않은 상태입니다.");
        Debug.LogWarning($"[StateImageChange] '{key}'에 해당하는 아이콘이 설정되지 않았습니다! (오브젝트명: {gameObject.name})");
    }

    public void OverrideDescriptions(Dictionary<string, string> overrides)
    {
        for (int i = 0; i < stateIcons.Count; i++)
        {
            var mapping = stateIcons[i];
            if (overrides.TryGetValue(mapping.key, out string desc))
                mapping.description = desc;
            stateIcons[i] = mapping;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (tooltipPanel != null && tooltipText != null)
        {
            tooltipText.text = Loc.T(_currentDescription);
            tooltipPanel.SetActive(true);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (tooltipPanel != null)
            tooltipPanel.SetActive(false);
    }
}
