using System.Collections;
using UnityEngine;

/// <summary>
/// 일반 몬스터의 도트 동작. 대기 그림을 계속 돌리고, 행동 중에는 Virus가 정한 자세를 보여 준다.
/// 그림과 연결은 ConceptArt/Monsters/pack_motion.py가 만든다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public sealed class MobMotion : MonoBehaviour
{
    public enum Pose { Windup, Dash, Strike, Guard, Charge, Release, Smear }

    [SerializeField] private Sprite[] idle;
    [Tooltip("공격 준비, 돌진, 타격, 방어, 특수능력 준비, 특수능력 발동, 타격 직전 스미어 순서")]
    [SerializeField] private Sprite[] poses;
    [Header("프래그먼트 강화형 (다른 몬스터는 비워 둔다)")]
    [SerializeField] private Sprite[] mergedIdle;
    [SerializeField] private Sprite[] mergedPoses;
    [Tooltip("돌진 잔상과 타격 색")]
    [SerializeField] private Color accent = Color.white;

    private const float IdleStep = .14f;
    private const float EchoStep = .033f, EchoLife = .12f;

    private SpriteRenderer body;
    private int pose = -1;
    private bool merged;
    private float phase, nextEcho;

    public Color Accent => accent;
    public bool HasSmear => (merged ? mergedPoses : poses).Length > (int)Pose.Smear;

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        phase = Random.value * 10f; // 같은 적이 여럿일 때 숨이 겹치지 않게 한다.
    }

    private void OnEnable() => Refresh();
    private void Update() => Refresh();

    public void Show(Pose next)
    {
        pose = (int)next;
        Refresh();
    }

    public void Rest()
    {
        pose = -1;
        Refresh();
    }

    public void SetMerged(bool on)
    {
        merged = on;
        Refresh();
    }

    private void Refresh()
    {
        var loop = merged ? mergedIdle : idle;
        var acts = merged ? mergedPoses : poses;
        if (pose >= 0 && pose < acts.Length) body.sprite = acts[pose];
        else if (loop.Length > 0) body.sprite = loop[(int)((Time.time + phase) / IdleStep) % loop.Length];
    }

    /// <summary>돌진하는 동안 매 프레임 부르면 몸 뒤에 옅은 잔상을 남긴다.</summary>
    public void Trail()
    {
        if (!isActiveAndEnabled || Time.time < nextEcho) return;
        nextEcho = Time.time + EchoStep;
        StartCoroutine(Echo());
    }

    private IEnumerator Echo()
    {
        var go = new GameObject("Mob echo") { layer = gameObject.layer };
        go.transform.SetPositionAndRotation(transform.position, transform.rotation);
        go.transform.localScale = transform.lossyScale;
        var echo = go.AddComponent<SpriteRenderer>();
        echo.sprite = body.sprite;
        echo.sharedMaterial = body.sharedMaterial;
        echo.sortingLayerID = body.sortingLayerID;
        echo.sortingOrder = body.sortingOrder - 1;
        Destroy(go, EchoLife); // 본체가 먼저 사라져도 잔상이 남지 않는다.
        for (float t = 0f; t < EchoLife && echo; t += Time.deltaTime)
        {
            var tint = accent;
            tint.a = .45f * (1f - t / EchoLife);
            echo.color = tint;
            yield return null;
        }
    }
}
