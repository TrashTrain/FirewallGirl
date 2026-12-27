using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>전투를 멈추지 않는 짧은 대사 띠. 클릭을 막지 않으며 여러 줄은 차례로 나온다.</summary>
public sealed class BattleTalk : MonoBehaviour
{
    const float FadeTime = .18f;
    static BattleTalk current;
    readonly Queue<(string face, string name, string text)> lines = new();
    CanvasGroup group;
    Image face;
    TextMeshProUGUI title, body;

    public static void Say(string portrait, string speaker, string text)
    {
        if (!current) current = Build();
        current.lines.Enqueue((portrait, Loc.T(speaker), Loc.T(text)));
    }

    /// <summary>장면이 열리면 밀린 대사를 버린다. 상황이 바뀐 뒤 늦게 나오지 않게 한다.</summary>
    public static void Clear()
    {
        if (current) Destroy(current.gameObject);
        current = null;
    }

    static BattleTalk Build()
    {
        var canvas = StoryPlayer.CreateCanvas("BattleTalk", 90);
        // 씬이 바뀌면 함께 사라진다.
        SceneManager.MoveGameObjectToScene(canvas.gameObject, SceneManager.GetActiveScene());
        var talk = canvas.gameObject.AddComponent<BattleTalk>();
        talk.group = canvas.gameObject.AddComponent<CanvasGroup>();
        talk.group.alpha = 0;
        talk.group.blocksRaycasts = talk.group.interactable = false;
        // 튜토리얼 대화창과 같은 모양. 이름은 창의 제목 줄에 쓴다. 초상은 상자 왼쪽 바깥에 선다.
        var bar = StoryPlayer.Window(canvas.transform, "Bar", StoryPlayer.Style.dialogBox);
        StoryPlayer.Place(bar.rectTransform, new Vector2(.5f, 1), new Vector2(90, -224), new Vector2(640, 140));
        talk.face = StoryPlayer.Panel(bar.transform, "Face", Color.white);
        StoryPlayer.Place(talk.face.rectTransform, new Vector2(0, .5f), new Vector2(-72, 13), new Vector2(176, 176));
        talk.face.preserveAspect = true;
        talk.title = StoryPlayer.Label(bar.transform, 22, TextAlignmentOptions.Left, new Color32(236, 240, 255, 255));
        StoryPlayer.Place(talk.title.rectTransform, new Vector2(.5f, 1), new Vector2(-40, -18), new Vector2(500, 28));
        talk.body = StoryPlayer.Label(bar.transform, 29, TextAlignmentOptions.TopLeft, StoryPlayer.Style.ink);
        StoryPlayer.Place(talk.body.rectTransform, new Vector2(.5f, 1), new Vector2(0, -83), new Vector2(580, 80));
        if (StoryPlayer.Style.talkFont) talk.title.font = talk.body.font = Loc.Font(StoryPlayer.Style.talkFont);
        foreach (var graphic in canvas.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
        return talk;
    }

    IEnumerator Start()
    {
        while (true)
        {
            while (lines.Count == 0) yield return null;
            var line = lines.Dequeue();
            face.sprite = StoryPlayer.Portrait(line.face);
            face.enabled = face.sprite;
            title.text = line.name;
            body.text = line.text;
            GameAudio.Play("talk");
            yield return Fade(1);
            yield return new WaitForSeconds(Mathf.Clamp(1.6f + line.text.Length * (Loc.English ? .035f : Loc.Unspaced ? .08f : .055f), 2.4f, 5f));
            yield return Fade(0);
        }
    }

    IEnumerator Fade(float to)
    {
        float from = group.alpha;
        for (float t = 0; t < FadeTime; t += Time.deltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / FadeTime);
            yield return null;
        }
        group.alpha = to;
    }
}
