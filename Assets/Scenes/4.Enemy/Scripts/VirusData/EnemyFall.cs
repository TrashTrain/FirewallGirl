using UnityEngine;

/// <summary>
/// 처치된 적의 자리에 남아 쓰러지는 그림. 마지막 피격, 무너짐, 쓰러짐의 세 자세를 끊어 보여 준 뒤 사라진다.
/// 그림은 Resources/Fall/이름.png이고 ConceptArt/Monsters/pack_fall.py가 만든다.
/// </summary>
public sealed class EnemyFall : MonoBehaviour
{
    private const float Hit = .14f, Drop = .18f, Down = .55f, BossDown = 1f, Fade = .3f;

    private SpriteRenderer body;
    private Sprite[] poses;
    private Vector3 home;
    private Color color;
    private float time, width, hold;
    private bool boss, landed;

    /// <summary>원래 몸은 숨긴다. 지금 그림의 이름에서 어떤 적과 형태인지 찾는다.</summary>
    public static void Play(SpriteRenderer source)
    {
        if (!source || !source.sprite || !source.enabled) return;
        string key = source.sprite.texture.name.Split('_')[0];
        var go = new GameObject("Fall " + key) { layer = source.gameObject.layer };
        go.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        go.transform.localScale = source.transform.lossyScale;
        var copy = go.AddComponent<SpriteRenderer>();
        copy.sprite = source.sprite;
        copy.sharedMaterial = source.sharedMaterial;
        copy.sortingLayerID = source.sortingLayerID;
        copy.sortingOrder = source.sortingOrder;
        copy.flipX = source.flipX;
        var fall = go.AddComponent<EnemyFall>();
        fall.body = copy;
        fall.poses = Resources.LoadAll<Sprite>("Fall/" + key);
        System.Array.Sort(fall.poses, (a, b) => string.CompareOrdinal(a.name, b.name));
        fall.home = go.transform.position;
        fall.width = source.bounds.extents.x;
        fall.color = Color.white; // 가짜로 쓰러질 때의 회색이 남지 않게 한다.
        fall.boss = source.GetComponent<Virus>() is BossZipp or BossNull or BossOverclock or BossUnrendered or BossRootkitZero;
        fall.hold = Hit + Drop + (fall.boss ? BossDown : Down);
        source.enabled = false;
        fall.Show();
    }

    private void Update()
    {
        time += Time.deltaTime;
        if (time >= hold + Fade) Destroy(gameObject);
        else Show();
    }

    private void Show()
    {
        int pose = time < Hit ? 0 : time < Hit + Drop ? 1 : 2;
        if (pose < poses.Length) body.sprite = poses[pose];
        // 맞은 방향으로 밀려났다가 바닥에 닿는 순간 한 번 튄다.
        float push = Mathf.SmoothStep(0, 1, time / (Hit + Drop)) * width * .22f;
        float bounce = time - Hit - Drop;
        float lift = bounce is > 0 and < .12f ? Mathf.Sin(bounce / .12f * Mathf.PI) * width * .05f : 0;
        transform.position = home + new Vector3(push, lift, 0);
        if (!landed && bounce > 0)
        {
            landed = true;
            if (boss && CameraShake.Instance) CameraShake.Instance.ShakeImpact();
        }
        color.a = 1 - Mathf.Clamp01((time - hold) / Fade);
        body.color = color;
    }
}
