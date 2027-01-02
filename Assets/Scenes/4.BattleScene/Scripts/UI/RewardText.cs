using System.Collections.Generic;
using System.Text.RegularExpressions;

/// <summary>카드와 증강의 설명을 오르는 효과와 부정 효과로 나눈다.</summary>
public static class RewardText
{
    public const string Red = "#E24E3A", Blue = "#4152E5";

    public struct Line
    {
        public bool up;
        public string text, value; // value는 오른쪽에 크게 쓸 숫자. 문장 가운데에 있는 숫자는 text에 남는다.
    }

    private static readonly Regex Tail = new(@"^(.+?)\s*<color=#\w+>([+-]\d+)</color>\s*(장|번)?\s*(\(.+\))?$");
    private static readonly Regex PlainTail = new(@"^(.+?)\s*([+-]\d+)$");

    public static List<Line> Of(CardObject card)
    {
        string text = string.IsNullOrEmpty(card.summaryDescription) ? Loc.T(card.description) : card.Summary;
        return Split(text.Replace("{0}", card.positiveStatValue.ToString("+#;-#;0")).Replace("{1}", card.negativeStatValue.ToString("+#;-#;0")));
    }

    public static List<Line> Of(AugmentBase augment) => Split(Shown(augment.description));

    // 임의 조정처럼 뽑은 수치로 만든 설명은 번역표에 통째로 없으므로 능력치 이름만 바꾼다.
    private static string Shown(string text)
    {
        string found = Loc.T(text);
        return Loc.Korean || found != text ? found : Regex.Replace(text ?? "", @"(?m)^[^<\n]+?(?= <color)", name => Loc.T(name.Value));
    }

    private static List<Line> Split(string text)
    {
        text = (text ?? "").Replace("\r", "").Trim();
        // 증강은 빈 줄, 카드는 부정 수치가 시작되는 줄이나 빗금에서 나뉜다.
        int cut = text.IndexOf("\n\n"), skip = 2;
        if (cut < 0)
        {
            int blue = text.IndexOf("<color=" + Blue);
            int line = blue < 0 ? -1 : text.LastIndexOf('\n', blue), slash = blue < 0 ? -1 : text.LastIndexOf(" / ", blue);
            cut = line > slash ? line : slash;
            skip = line > slash ? 1 : 3;
            if (blue < 0) { cut = text.IndexOf(", "); skip = 2; }
        }
        var lines = new List<Line> { Read(cut < 0 ? text : text.Substring(0, cut), true) };
        if (cut >= 0) lines.Add(Read(text.Substring(cut + skip), false));
        return lines;
    }

    private static Line Read(string part, bool up)
    {
        part = part.Trim().Replace("</color>\n(", "</color> (").Replace("</color>\n", Loc.Unspaced ? "</color>、" : "</color>, ");
        // 일본어와 중국어는 줄을 이을 때 띄어 쓰지 않는다.
        if (Loc.Unspaced) part = part.Replace("\n", "");
        part = Regex.Replace(part, @"\s+", " ");
        Match tail = Tail.Match(part);
        if (tail.Success) return new Line { up = up, text = (tail.Groups[1].Value + " " + tail.Groups[4].Value).Trim(), value = tail.Groups[2].Value + tail.Groups[3].Value };
        tail = PlainTail.Match(part);
        if (tail.Success) return new Line { up = up, text = tail.Groups[1].Value, value = tail.Groups[2].Value };
        return new Line { up = up, text = part, value = "" };
    }

    /// <summary>한글과 영어가 단어 중간에서 줄이 바뀌지 않게 묶는다.</summary>
    public static string Whole(string text) => Loc.Unspaced ? text : Regex.Replace(text, @"(?:<[^>]+>|[^\s<])+", "<nobr>$0</nobr>");

    /// <summary>어두운 바탕에 한 덩어리로 쓰는 설명.</summary>
    public static string Dark(AugmentBase augment)
    {
        string all = "";
        foreach (Line line in Of(augment))
        {
            string color = line.up ? "#FF8A76" : "#8FB0FF";
            all += (all == "" ? "" : "\n") + line.text.Replace(Red, "#FF8A76").Replace(Blue, "#8FB0FF");
            if (line.value != "") all += $" <b><color={color}>{line.value}</color></b>";
        }
        return all;
    }
}
