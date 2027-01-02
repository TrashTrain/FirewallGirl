using System;
using System.Collections.Generic;

/// <summary>보상을 주는 전투의 종류.</summary>
public enum RewardSource { Normal, Elite, Boss }

/// <summary>카드와 증강이 함께 쓰는 등급별 출현 확률.</summary>
public static class RewardTable
{
    // 커먼, 레어, 유니크, 에픽 순서의 확률(%). 보스는 위의 두 등급만 나온다.
    private static readonly int[][] Odds =
    {
        new[] { 60, 28, 10, 2 },
        new[] { 25, 40, 25, 10 },
        new[] { 0, 0, 70, 30 },
    };

    private static readonly string[] Names = { "커먼", "레어", "유니크", "에픽" };
    private static readonly string[] Colors = { "#5A6478", "#1F6FE0", "#8A3FD1", "#C77700" };

    /// <summary>등급 이름에 등급 색을 입힌 글자.</summary>
    public static string Label(AugmentRank rank) => $"<color={Colors[(int)rank]}>{Loc.T(Names[(int)rank])}</color>";

    private static readonly string[] PaleColors = { "#B4C0DC", "#7DB8FF", "#CB9BFF", "#FFC062" };

    /// <summary>어두운 바탕에 쓰는 등급 이름.</summary>
    public static string Pale(AugmentRank rank) => $"<color={PaleColors[(int)rank]}>{Loc.T(Names[(int)rank])}</color>";

    public static string Name(AugmentRank rank) => Loc.T(Names[(int)rank]);

    public static UnityEngine.Color Tint(AugmentRank rank) =>
        UnityEngine.ColorUtility.TryParseHtmlString(Colors[(int)rank], out UnityEngine.Color color) ? color : UnityEngine.Color.gray;

    public static bool Allows(RewardSource source, AugmentRank rank) => Odds[(int)source][(int)rank] > 0;

    public static AugmentRank Roll(RewardSource source)
    {
        int[] odds = Odds[(int)source];
        int roll = UnityEngine.Random.Range(0, 100);
        for (int i = 0; i < odds.Length; i++)
            if ((roll -= odds[i]) < 0) return (AugmentRank)i;
        return AugmentRank.Common;
    }

    /// <summary>
    /// 칸마다 등급을 먼저 정하고 그 등급에서 하나를 뽑는다. 이미 가진 것도 다시 나오지만 한 화면에 같은 것이 겹치지는 않는다.
    /// 그 등급에 남은 것이 없으면 이 전투에서 나올 수 있는 가까운 등급으로 바꾼다.
    /// </summary>
    public static List<T> Draw<T>(IEnumerable<T> pool, Func<T, AugmentRank> rankOf, RewardSource source, int count, Func<T, bool> canRepeat = null)
    {
        var left = new List<T>(pool);
        var drawn = new List<T>();
        while (drawn.Count < count && left.Count > 0)
        {
            var found = Nearest(left, rankOf, source, (int)Roll(source));
            T pick = found[UnityEngine.Random.Range(0, found.Count)];
            drawn.Add(pick);
            if (canRepeat == null || !canRepeat(pick)) left.Remove(pick);
        }
        return drawn;
    }

    private static List<T> Nearest<T>(List<T> left, Func<T, AugmentRank> rankOf, RewardSource source, int rank)
    {
        for (int step = 0; step < Names.Length; step++)
            foreach (int near in new[] { rank - step, rank + step })
            {
                if (near < 0 || near >= Names.Length || !Allows(source, (AugmentRank)near)) continue;
                var found = left.FindAll(item => (int)rankOf(item) == near);
                if (found.Count > 0) return found;
            }
        return left;
    }
}
