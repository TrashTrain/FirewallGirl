using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 시작 바 오른쪽 끝, 윈도우의 날짜와 시계 자리에 남은 코스트를 배터리 칸과 숫자로 보여 준다.
/// 칸은 다섯 개다. 코스트가 5를 넘으면 가득 찬 칸 위에 왼쪽부터 초록색을 덧입힌다.
/// </summary>
public class CostUI : MonoBehaviour
{
    private const int Cells = 5;
    private const float Width = 206, Height = 44;

    // 한 칸에 겹쳐 담긴 코스트 수에 따른 색: 빈 칸, 1~5, 6~10, 11 이상
    private static readonly Color32[] Layers = { new(52, 62, 150, 255), new(255, 214, 92, 255), new(52, 200, 104, 255), new(176, 255, 160, 255) };

    public TextMeshProUGUI costText;

    private readonly Image[] cells = new Image[Cells];
    private RectTransform group;

    private void Awake() => Build();

    // PlayerManager가 먼저 깨어나 값을 적을 수 있어, 처음 쓰일 때 만든다.
    private void Build()
    {
        if (group) return;
        group = (RectTransform)costText.transform.parent;
        // 오른쪽과 아래에 밝은 선을 두어 시작 바에 움푹 들어간 칸처럼 보이게 한다.
        Box("CostTrayLight", new Color32(142, 168, 255, 255), 2, 2, Width, Height);
        Box("CostTray", new Color32(24, 20, 96, 255), 0, 0, Width, Height);
        Box("CostTrayFill", new Color32(26, 34, 110, 255), 2, 2, Width - 4, Height - 4);
        for (int i = 0; i < Cells; i++) cells[i] = Box("CostCell", Layers[0], 9 + i * 21, 7, 17, 30);
        costText.transform.SetAsLastSibling();
        Put(costText.rectTransform, 116, 0, 84, Height);
    }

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
        group.position = canvas.TransformPoint(canvas.rect.xMax - 14 - Width / 2, canvas.rect.yMin + 7 + Height / 2, 0);
    }

    public void UpdateCostUI(int current, int total)
    {
        Build();
        costText.text = $"{current}/{total}";
        for (int i = 0; i < Cells; i++)
        {
            int layer = Mathf.Max(0, current - i + Cells - 1) / Cells;
            cells[i].color = Layers[Mathf.Min(layer, Layers.Length - 1)];
        }
    }

    private Image Box(string label, Color color, float x, float y, float width, float height)
    {
        Image box = StoryPlayer.Panel(group, label, color);
        box.raycastTarget = false;
        Put(box.rectTransform, x, y, width, height);
        return box;
    }

    /// <summary>칸의 왼쪽 위를 기준으로 놓는다.</summary>
    private static void Put(RectTransform rect, float x, float y, float width, float height) =>
        StoryPlayer.Place(rect, Vector2.one * .5f, new Vector2(x + (width - Width) / 2, (Height - height) / 2 - y), new Vector2(width, height));
}
