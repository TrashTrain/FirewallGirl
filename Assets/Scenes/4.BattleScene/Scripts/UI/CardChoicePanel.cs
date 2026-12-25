using UnityEngine;

/// <summary>전투가 끝난 뒤의 보상 창을 연다. 내용은 panel의 UpDownMgr가 만든다.</summary>
public class CardChoicePanel : MonoBehaviour
{
    public GameObject panel;

    public void ShowPanel() => panel.SetActive(true);
}
