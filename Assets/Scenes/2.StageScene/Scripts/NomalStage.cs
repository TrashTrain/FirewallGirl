using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NomalStage : MonoBehaviour
{
    public int stageIdx { get; set; }
    private TextMeshProUGUI label;

    public void ShowState(bool cleared, TMP_FontAsset font)
    {
        var button = GetComponent<Button>();
        var colors = button.colors;
        colors.disabledColor = Color.white;
        colors.pressedColor = new Color32(192, 208, 249, 255);
        button.colors = colors;
        button.image.color = cleared ? new Color32(35, 89, 180, 255) : new Color32(190, 40, 61, 255);
        if (!label)
        {
            label = new GameObject("Stage ID", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(transform, false);
            label.rectTransform.sizeDelta = new Vector2(118, 48);
            label.alignment = TextAlignmentOptions.Center;
            label.font = font;
            label.raycastTarget = false;
        }
        label.fontSize = cleared ? 18 : 24;
        label.text = cleared ? $"{stageIdx + 1:00} 완료" : $"{ChapterManager.instance.CurrentChapterId}-{stageIdx + 1}";
    }
}
