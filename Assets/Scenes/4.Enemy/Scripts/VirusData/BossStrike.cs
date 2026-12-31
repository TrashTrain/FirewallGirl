using UnityEngine;

// 거리와 높이는 100 PPU 시트의 중심 기준. 시간은 초 단위다.
public readonly struct BossStrike
{
    public readonly Vector2 Tip;
    public readonly float Windup, Dash, Lift, Stop, Finish;
    public readonly Color Accent;
    public readonly int BurstIndex;
    public float Duration => Windup + Dash + Stop + Finish;

    private BossStrike(float reach, float height, float windup, float dash, float lift,
                       float stop, float finish, Color accent, int burstIndex = 0)
    {
        Tip = new Vector2(-reach, height) * .01f;
        Windup = windup;
        Dash = dash;
        Lift = lift * .01f;
        Stop = stop;
        Finish = finish;
        Accent = accent;
        BurstIndex = burstIndex;
    }

    private static readonly Color Violet = new Color32(177, 82, 255, 255);

    //                     손끝 X, Y, 준비, 돌진, 도약 높이, 멈춤, 여운, 타격색
    // 루트킷은 이동하지 않으므로 명중 색만 쓴다.
    public static readonly BossStrike RootSpell = new(0, 0, 0, 0, 0, 0, 0, new Color32(255, 32, 89, 255));
    public static readonly BossStrike RootCube = new(0, 0, 0, 0, 0, 0, 0, new Color32(255, 178, 36, 255));
    public static readonly BossStrike Zip = new(86, -10, .27f, .10f, 8, .07f, .23f, new Color32(255, 184, 35, 255));
    public static readonly BossStrike ZipCoat = new(78, 12, .25f, .09f, 5, .07f, .23f, new Color32(255, 184, 35, 255));
    public static readonly BossStrike ZipOpen = new(102, 0, .32f, .11f, 10, .10f, .27f, new Color32(255, 184, 35, 255));
    public static readonly BossStrike Null = new(107, -9, .33f, .11f, -6, .08f, .26f, new Color32(255, 33, 104, 255));
    public static readonly BossStrike Overclock = new(72, 10, .32f, .12f, 7, .09f, .26f, new Color32(255, 83, 18, 255));
    public static readonly BossStrike Render = new(79, 6, .25f, .11f, 9, .07f, .23f, Violet);
    public static readonly BossStrike Rhino = new(80, 21, .36f, .15f, 0, .10f, .29f, new Color32(149, 153, 255, 255), 1);
    public static readonly BossStrike Tiger = new(89, -11, .24f, .13f, 22, .07f, .23f, new Color32(255, 58, 209, 255), 2);
    public static readonly BossStrike Gorilla = new(107, 2, .38f, .13f, 3, .11f, .29f, Violet, 3);
    public static readonly BossStrike Drain = new(92, -6, .32f, .11f, 0, .08f, .24f, new Color32(137, 234, 60, 255), 3);
}
