using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class BossRootkitZero
{
    sealed class RootkitOverlay
    {
        readonly BossRootkitZero boss;
        readonly RectTransform panel;
        readonly TMP_FontAsset font;
        readonly TextMeshProUGUI headline, intent, feedback;
        readonly Button[] assist = new Button[3];
        readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[3], waits = new TextMeshProUGUI[3];
        readonly Image[] faces = new Image[3], rings = new Image[3];
        static readonly string[] Names = { "Tempo", "Flash", "Render" };
        readonly Dictionary<PlayerCard, TextMeshProUGUI> tags = new();
        readonly List<PlayerCard> expired = new();
        readonly EnemyUIController ui;
        float refreshIn;
        bool obscured;

        public RootkitOverlay(BossRootkitZero owner, EnemyUIController status)
        {
            boss = owner;
            ui = status;
            var canvas = ui.GetComponentInParent<Canvas>().rootCanvas;
            font = StoryPlayer.Style.font;
            panel = Rect(canvas.transform, "Rootkit HUD", 0, 0, 1920, 150);
            var info = Rect(panel, "CPU", 0, 54, 760, 108);
            Background(info);
            headline = Text(info, 4, 730, 40, 29);
            intent = Text(info, 43, 745, 32, 22);
            feedback = Text(info, 76, 740, 28, 20);
            feedback.color = new Color32(255, 207, 123, 255);
            for (int i = 0; i < 3; i++)
            {
                // 조합 칸 아래에 관리자의 얼굴로 놓는다. 쓸 수 있으면 금색 테두리로 밝힌다.
                var slot = Rect(panel, "Support " + i, -878 + 108 * i, 700, 104, 140);
                var hex = Hex(slot, "Hex", 0, 100);
                hex.raycastTarget = true;
                hex.gameObject.AddComponent<Mask>();
                faces[i] = Hex(hex.transform, "Support_" + Names[i], 0, 100);
                rings[i] = Hex(slot, "HexLine", 0, 100);
                var button = slot.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = hex;
                int index = i;
                button.onClick.AddListener(() => boss.Assist(index));
                assist[i] = button;
                waits[i] = Text(slot, 26, 96, 48, 34);
                waits[i].fontStyle = FontStyles.Bold;
                labels[i] = Text(slot, 100, 112, 42, 18);
            }
        }

        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        static void Background(RectTransform parent)
        {
            var bg = parent.gameObject.AddComponent<Image>();
            bg.sprite = Hud.Sprite("Panel");
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = false;
        }

        static Image Hex(Transform parent, string sprite, float y, float size)
        {
            var image = Rect(parent, sprite, 0, y, size, size).gameObject.AddComponent<Image>();
            image.sprite = Hud.Sprite(sprite);
            image.raycastTarget = false;
            return image;
        }

        TextMeshProUGUI Text(RectTransform parent, float y, float w, float h, int size)
        {
            var t = Rect(parent, "Label", 0, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.fontSize = t.fontSizeMax = size;
            t.fontSizeMin = 13;
            t.enableAutoSizing = true;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        void Obscure(bool value)
        {
            if (obscured == value) return;
            obscured = value;
            if (ui && ui.state)
            {
                ui.state.gameObject.SetActive(!value);
                if (ui.state.tooltipPanel) ui.state.tooltipPanel.SetActive(false);
            }
            if (CombinationPanel.Current) CombinationPanel.Current.Obscure(value);
        }

        public void Invalidate() => refreshIn = 0;

        public void Refresh(string notice, bool noise)
        {
            if (!panel || (refreshIn -= Time.unscaledDeltaTime) > 0) return;
            refreshIn = .05f;
            var r = boss;
            bool first = r.Battle == Round.First, waves = r.Battle == Round.Waves;
            Obscure(noise);
            int sec = Mathf.CeilToInt(r.seconds);
            headline.color = first && sec > 60 ? new Color32(104, 228, 255, 255) : new Color32(255, 140, 117, 255);
            // 기습 이후의 전개가 미리 드러나지 않도록 전투 차수는 표시하지 않는다.
            headline.text = waves ? r.Wave == 0 ? Loc.T("CPU 제어권 상실") : Loc.F($"CPU 방어전     {r.Wave} / 4") :
                Loc.F($"루트킷.ZERO     P{r.Phase}    ") + (first ? $"{sec/60:00}:{sec%60:00}" : Loc.F($"감염 {r.Cards.Count}장"));
            string status = first || r.Phase == 1 ? Loc.F($"누수 {r.leak}   글리치 {(r.glitch ? "ON" : "OFF")}") :
                (r.reflect > 0 ? Loc.F($"반사 {r.reflect}%  ") : "") + (r.amplify ? Loc.T("결함 증폭  ") : "") +
                (r.silence > 0 ? Loc.T("침묵  ") : "") + (r.locked ? Loc.T("카드 금지") : r.FreeCost ? Loc.T("코스트 무료") : "");
            intent.text = waves ? r.Wave == 0 ? Loc.T("코어 응답 없음") : Loc.T("남은 적  ") + Mathf.Max(0, Spawn.virusCnt - 1) :
                noise ? Loc.T("///  신호 교란    명령어 후킹 확률 상승  ///") : status + Loc.T("     다음 행동   ") + r.Intent();
            feedback.text = notice ?? (r.locked ? Loc.T("렌더의 반동으로 카드를 쓸 수 없습니다. 턴을 종료하세요.") :
                first ? Loc.T("같은 속성 조합, 글리치 정화, 분신 제거로 시간 연장") :
                waves ? Loc.T("방어선을 지키세요.") : Loc.T("패치로 감염 정화   /   남은 감염 카드마다 턴 종료 피해"));
            for (int i = 0; i < 3; i++)
            {
                bool show = !waves && (!first || i == 0);
                assist[i].gameObject.SetActive(show);
                if (!show) continue;
                bool ready = assist[i].interactable = r.CanAssist(i);
                int cd = i == 0 ? r.tempoCD : i == 1 ? r.flashCD : r.renderCD;
                string name = i == 0 ? Loc.T("템포") : i == 1 ? Loc.T("플래시") : Loc.T("렌더");
                string effect = i == 0 ? Loc.T("방어 / 약화") : i == 1 ? Loc.T("공격 증폭") : Loc.T("코어 재현");
                faces[i].color = ready ? Color.white : new Color(.36f, .38f, .46f);
                rings[i].color = ready ? new Color32(255, 206, 84, 255) : new Color32(96, 130, 180, 255);
                waits[i].text = first ? r.coreWait > 0 ? Loc.F($"{Mathf.CeilToInt(r.coreWait)}초") : "" :
                    i == 2 && r.Phase < 3 ? Loc.T("잠김") : i != 2 && r.silence > 0 ? Loc.T("침묵") : cd > 0 ? cd.ToString() : "";
                labels[i].text = first ? Loc.F($"코어 지원 -{r.coreCost:0}초\n방어 / 정지") : name + "\n" + (i == 2 && r.Phase < 3 ? Loc.T("P3 해금") : effect);
            }
            foreach (var key in tags.Keys) if (!key) expired.Add(key);
            foreach (var key in expired) tags.Remove(key);
            expired.Clear();
            foreach (var card in Player.Hand)
            {
                if (!card) continue;
                string label = r.Cards.Label(card);
                if (!tags.TryGetValue(card, out var tag))
                {
                    if (label.Length == 0) continue;
                    var bar = Rect(card.transform, "Rootkit status", 0, -42, 232, 40);
                    Background(bar);
                    tag = Text(bar, 0, 230, 40, 23);
                    tag.color = new Color32(255, 154, 125, 255);
                    tags[card] = tag;
                }
                tag.transform.parent.gameObject.SetActive(label.Length > 0);
                tag.text = label;
            }
        }

        public void Hide() { Obscure(false); if (panel) panel.gameObject.SetActive(false); }
        public void Dispose()
        {
            Hide();
            if (panel) Destroy(panel.gameObject);
            foreach (var tag in tags.Values) if (tag) Destroy(tag.transform.parent.gameObject);
        }
    }
}
