using TMPro;
using UnityEngine;

/// <summary>시작 바 오른쪽 끝, 윈도우의 날짜와 시계 자리에 남은 코스트를 적는다.</summary>
public class CostUI : MonoBehaviour
{
    public TextMeshProUGUI costText;

    private void Start()
    {
        PlayerManager player = PlayerManager.instance;
        player.costUI = this;
        UpdateCostUI(player.currentCost, player.totalCost);
    }

    // PlayerStatus는 화면 가운데를 기준으로 놓여 있어, 화면 비율이 달라도 시작 바를 벗어나지 않게 자리를 잡아 준다.
    private void LateUpdate()
    {
        var canvas = (RectTransform)costText.canvas.rootCanvas.transform;
        costText.transform.position = canvas.TransformPoint(canvas.rect.xMax - 50, canvas.rect.yMin + 28, 0);
    }

    public void UpdateCostUI(int current, int total) => costText.text = $"{current}/{total}";
}
