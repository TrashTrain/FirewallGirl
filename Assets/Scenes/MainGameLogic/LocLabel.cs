using TMPro;
using UnityEngine;

/// <summary>장면이나 프리팹에 적힌 글자 하나. Loc.Apply가 실행 중에 붙인다.</summary>
public sealed class LocLabel : MonoBehaviour
{
    private TMP_Text label;
    private TMP_FontAsset font;
    private string source, shown;
    private bool autoSize;
    private float size, smallest, spacing;

    public void Bind(TMP_Text text)
    {
        label = text;
        font = text.font;
        source = shown = text.text;
        autoSize = text.enableAutoSizing;
        size = autoSize ? text.fontSizeMax : text.fontSize;
        smallest = text.fontSizeMin;
        spacing = text.characterSpacing;
        if (!Loc.Korean) Refresh();
    }

    public void Refresh()
    {
        if (!label) return;
        // 코드가 다른 글자로 바꿔 쓴 칸은 글자를 건드리지 않는다.
        if (label.text == shown) label.text = shown = Loc.T(source);
        label.font = Loc.Font(font);
        // 번역문은 원문보다 길 수 있어, 정해진 칸 안에서 글자를 줄인다.
        // 원래 한 줄도 담지 못하고 밖으로 흘려 쓰던 칸은 줄이면 읽을 수 없으므로 그대로 둔다.
        float height = label.rectTransform.rect.height;
        bool fit = !Loc.Korean && (height < 1 || height >= size * 1.2f);
        label.enableAutoSizing = autoSize || fit;
        // 두 글자짜리 버튼을 벌려 쓴 간격은 긴 단어에서 칸을 넘친다.
        label.characterSpacing = Loc.Korean ? spacing : Mathf.Min(spacing, 0);
        if (autoSize) label.fontSizeMin = Loc.Korean ? smallest : Mathf.Min(smallest * .7f, size * .5f);
        else if (fit) { label.fontSizeMax = size; label.fontSizeMin = size * .5f; }
        else label.fontSize = size;
    }
}
