using UnityEngine;

// 거리와 높이는 100 PPU 시트의 중심 기준. 시간은 초 단위다.
public readonly struct BossStrike
{
    public readonly Vector2 Tip;
    /// <summary>스미어 한 장을 보이며 파고드는 시간.</summary>
    public const float Slash = .06f;
    public readonly float Windup, Dash, Ready, Lift, Stop, Finish;
    public readonly Color Accent;
    public readonly int BurstIndex;
    /// <summary>시작부터 타격까지의 시간.</summary>
    public float Approach => Windup + Dash + Ready + Slash;
    public float Duration => Approach + Stop + Finish;

    private BossStrike(float reach, float height, float windup, float dash, float ready, float lift,
                       float stop, float finish, Color accent, int burstIndex = 0)
    {
        Tip = new Vector2(-reach, height) * .01f;
        Windup = windup;
        Dash = dash;
        Ready = ready;
        Lift = lift * .01f;
        Stop = stop;
        Finish = finish;
        Accent = accent;
        BurstIndex = burstIndex;
    }

    private static readonly Color Violet = new Color32(177, 82, 255, 255);

    //                     손끝 X, Y, 준비, 돌진, 도착해서 치켜듦, 도약 높이, 멈춤, 여운, 타격색
    // 루트킷은 이동하지 않으므로 명중 색만 쓴다.
    public static readonly BossStrike RootSpell = new(0, 0, 0, 0, 0, 0, 0, 0, new Color32(255, 32, 89, 255));
    public static readonly BossStrike RootCube = new(0, 0, 0, 0, 0, 0, 0, 0, new Color32(255, 178, 36, 255));
    public static readonly BossStrike Zip = new(86, -10, .20f, .10f, .14f, 8, .07f, .23f, new Color32(255, 184, 35, 255));
    public static readonly BossStrike ZipCoat = new(78, 12, .18f, .10f, .14f, 5, .07f, .23f, new Color32(255, 184, 35, 255));
    public static readonly BossStrike ZipOpen = new(102, 0, .22f, .11f, .18f, 10, .10f, .27f, new Color32(255, 184, 35, 255));
    public static readonly BossStrike Null = new(107, -9, .24f, .11f, .16f, -6, .08f, .26f, new Color32(255, 33, 104, 255));
    public static readonly BossStrike Overclock = new(72, 10, .22f, .12f, .15f, 7, .09f, .26f, new Color32(255, 83, 18, 255));
    public static readonly BossStrike Render = new(79, 6, .18f, .11f, .13f, 9, .07f, .23f, Violet);
    public static readonly BossStrike Rhino = new(80, 21, .26f, .15f, .18f, 0, .10f, .29f, new Color32(149, 153, 255, 255), 1);
    public static readonly BossStrike Tiger = new(89, -11, .18f, .13f, .13f, 22, .07f, .23f, new Color32(255, 58, 209, 255), 2);
    public static readonly BossStrike Gorilla = new(107, 2, .26f, .13f, .20f, 3, .11f, .29f, Violet, 3);
    public static readonly BossStrike Drain = new(92, -6, .24f, .11f, .16f, 0, .08f, .24f, new Color32(137, 234, 60, 255), 3);
}
