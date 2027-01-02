using UnityEngine;
using UnityEngine.UI;

/// <summary>등급 색 네모 틀에 담은 증강 아이콘.</summary>
public static class AugmentIcon
{
    /// <summary>아이콘은 32칸 도트라 32의 배수로 그려야 또렷하다. 크기는 틀까지 포함한다.</summary>
    public static Image Create(Transform parent, AugmentBase augment, float x, float y, int size)
    {
        Color rank = RewardTable.Tint(augment.rank);
        Image frame = StoryPlayer.Panel(parent, "Augment", rank);
        RewardCard.Put(frame.rectTransform, x, y, size, size);
        int line = size >= 96 ? 6 : 4, art = (size - line * 2) / 32 * 32;
        Image paper = StoryPlayer.Panel(frame.transform, "Paper", Color.Lerp(Color.white, rank, .18f));
        paper.raycastTarget = false;
        RewardCard.Put(paper.rectTransform, line, line, size - line * 2, size - line * 2);
        Image icon = StoryPlayer.Panel(frame.transform, "Icon", Color.white);
        icon.sprite = augment.icon;
        icon.raycastTarget = false;
        RewardCard.Put(icon.rectTransform, (size - art) / 2, (size - art) / 2, art, art);
        return frame;
    }
}
