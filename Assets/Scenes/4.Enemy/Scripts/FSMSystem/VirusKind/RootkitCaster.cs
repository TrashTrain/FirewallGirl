using System.Collections;
using UnityEngine;

/// <summary>루트킷 본체와 분신의 시전. 제자리에서 마법진을 펼치고 주문이 닿는 순간 피해를 준다.</summary>
public abstract class RootkitCaster : Virus
{
    protected enum Spell { Lance, Cube, Thorns }

    [Header("RootkitZero_Spells의 16장")]
    [SerializeField] Sprite[] spellArt;

    const float Flight = .2f, Linger = .3f;
    static readonly Vector2 Hand = new(-.69f, .2f), Feet = new(0f, -.66f);

    protected IEnumerator CoCast(Spell spell, int damage)
    {
        var player = PlayerManager.instance;
        if (!player) yield break;
        float scale = Mathf.Abs(transform.lossyScale.x);
        Vector3 target = player.transform.TransformPoint(.16f, 0f, 0f);
        // 아이의 발밑과 머리 위. 두 캐릭터의 기준점은 몸통 중앙이다.
        Vector3 floor = target + Vector3.down * (.52f * scale);

        StartCoroutine(CoRune(transform.TransformPoint(Feet), scale, -1));
        if (spell == Spell.Thorns) StartCoroutine(CoRune(floor, scale * .8f, -1));
        if (spell == Spell.Cube) StartCoroutine(CoPrepareCube(target + Vector3.up * (1.35f * scale), scale));
        yield return CoMotionWindup(spell switch { Spell.Cube => "Crush", Spell.Thorns => "Infect", _ => "BossAttack" });

        if (spell == Spell.Thorns)
        {
            var root = Layer("Thorns", floor + Vector3.up * (.43f * scale), scale, 11);
            yield return CoFrames(root, .09f, 12, 13);
            Land(player, damage, target, BossStrike.RootSpell);
            StartCoroutine(CoFade(root, 14, 15));
        }
        else
        {
            bool cube = spell == Spell.Cube;
            Vector3 from = cube ? target + Vector3.up * (1.35f * scale) : transform.TransformPoint(Hand);
            var shot = Layer(cube ? "Compression cube" : "Data lance", from, scale, 11);
            if (!cube) shot.transform.right = from - target; // 원본은 왼쪽을 향한다.
            for (float t = 0f; t < Flight && shot; t += Time.deltaTime)
            {
                float u = t / Flight;
                shot.sprite = Art(cube ? 9 : u < .3f ? 4 : 5);
                shot.transform.position = Vector3.Lerp(from, target, u * u);
                yield return null;
            }
            if (shot)
            {
                shot.transform.SetPositionAndRotation(target, Quaternion.identity);
                Land(player, damage, target, cube ? BossStrike.RootCube : BossStrike.RootSpell);
                StartCoroutine(CoFade(shot, cube ? 10 : 6, cube ? 11 : 7));
            }
        }
        yield return CoMotionRecover();
    }

    void Land(PlayerManager player, int damage, Vector3 at, BossStrike style)
    {
        if (player) HitPlayer(damage, at, style);
    }

    Sprite Art(int index) => spellArt != null && index < spellArt.Length ? spellArt[index] : null;

    SpriteRenderer Layer(string label, Vector3 at, float scale, int order)
    {
        TryGetComponent(out SpriteRenderer body);
        var go = new GameObject(label) { layer = gameObject.layer };
        go.transform.position = at;
        go.transform.localScale = Vector3.one * scale;
        var layer = go.AddComponent<SpriteRenderer>();
        layer.sharedMaterial = body.sharedMaterial;
        layer.sortingLayerID = body.sortingLayerID;
        layer.sortingOrder = body.sortingOrder + order;
        layer.color = body.color;
        // 본체가 사라져 코루틴이 멈춰도 주문이 화면에 남지 않는다.
        Destroy(go, 1.4f);
        return layer;
    }

    IEnumerator CoRune(Vector3 at, float scale, int order)
    {
        var rune = Layer("Rune", at, scale, order);
        yield return CoFrames(rune, .13f, 0, 1, 2);
        yield return new WaitForSeconds(.22f);
        yield return CoFade(rune, 3, 3);
    }

    IEnumerator CoPrepareCube(Vector3 at, float scale)
    {
        var seed = Layer("Cube seed", at, scale, 11);
        seed.sprite = Art(8);
        for (float t = 0f; t < .4f && seed; t += Time.deltaTime)
        {
            seed.transform.localScale = Vector3.one * (scale * Mathf.Lerp(.3f, 1.35f, t / .4f));
            yield return null;
        }
        if (seed) Destroy(seed.gameObject);
    }

    IEnumerator CoFrames(SpriteRenderer layer, float each, params int[] frames)
    {
        foreach (int frame in frames)
        {
            if (!layer) yield break;
            layer.sprite = Art(frame);
            yield return new WaitForSeconds(each);
        }
    }

    IEnumerator CoFade(SpriteRenderer layer, int first, int last)
    {
        Color tint = layer ? layer.color : Color.white;
        for (float t = 0f; t < Linger && layer; t += Time.deltaTime)
        {
            layer.sprite = Art(t < Linger * .5f ? first : last);
            layer.color = new Color(tint.r, tint.g, tint.b, tint.a * (1f - Mathf.InverseLerp(.4f, 1f, t / Linger)));
            yield return null;
        }
        if (layer) Destroy(layer.gameObject);
    }
}
