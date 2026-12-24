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
        readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[3];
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
            font = Player.sequenceSummaryText ? Player.sequenceSummaryText.font :
                ui.state.tooltipText ? ui.state.tooltipText.font : ui.atk.font;
            panel = Rect(canvas.transform, "Rootkit HUD", 0, 0, 1920, 150);
            var info = Rect(panel, "CPU", 0, 54, 760, 108);
            Background(info, false);
            headline = Text(info, 4, 730, 40, 29);
            intent = Text(info, 43, 745, 32, 22);
            feedback = Text(info, 76, 740, 28, 20);
            feedback.color = new Color32(255, 207, 123, 255);
            for (int i = 0; i < 3; i++)
            {
                var slot = Rect(panel, "Support " + i, -850 + 170 * i, 58, 162, 83);
                var bg = Background(slot, true);
                var button = slot.gameObject.AddComponent<Button>();
                button.targetGraphic = bg;
                int index = i;
                button.onClick.AddListener(() => boss.Assist(index));
                assist[i] = button;
                labels[i] = Text(slot, 2, 157, 78, 21);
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

        static Image Background(RectTransform parent, bool button)
        {
            var bg = parent.gameObject.AddComponent<Image>();
            bg.color = button ? new Color32(26, 75, 116, 248) : new Color32(12, 19, 42, 236);
            bg.raycastTarget = button;
            return bg;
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
            if (Player && Player.sequenceSummaryText) Player.sequenceSummaryText.alpha = value ? 0 : 1;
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
            headline.text = waves ? r.Wave == 0 ? "CPU 제어권 상실" : $"CPU 방어전     {r.Wave} / 4" :
                $"루트킷.ZERO     P{r.Phase}    " + (first ? $"{sec/60:00}:{sec%60:00}" : $"감염 {r.Cards.Count}장");
            string status = first || r.Phase == 1 ? $"누수 {r.leak}   글리치 {(r.glitch ? "ON" : "OFF")}" :
                (r.reflect > 0 ? $"반사 {r.reflect}%  " : "") + (r.amplify ? "결함 증폭  " : "") +
                (r.silence > 0 ? "침묵  " : "") + (r.locked ? "카드 금지" : r.FreeCost ? "코스트 무료" : "");
            intent.text = waves ? r.Wave == 0 ? "코어 응답 없음" : "남은 적  " + Mathf.Max(0, Spawn.virusCnt - 1) :
                noise ? "///  신호 교란    명령어 후킹 확률 상승  ///" : status + "     다음 행동   " + r.Intent();
            feedback.text = notice ?? (r.locked ? "렌더의 반동으로 카드를 쓸 수 없습니다. 턴을 종료하세요." :
                first ? "같은 속성 조합, 글리치 정화, 분신 제거로 시간 연장" :
                waves ? "방어선을 지키면 템포와 플래시가 합류합니다." : "패치로 감염 정화   /   남은 감염 카드마다 턴 종료 피해");
            for (int i = 0; i < 3; i++)
            {
                bool show = !waves && (!first || i == 0);
                assist[i].gameObject.SetActive(show);
                if (!show) continue;
                assist[i].interactable = r.CanAssist(i);
                int cd = i == 0 ? r.tempoCD : i == 1 ? r.flashCD : r.renderCD;
                string name = i == 0 ? "템포" : i == 1 ? "플래시" : "렌더";
                string effect = i == 0 ? "방어 / 약화" : i == 1 ? "공격 증폭" : "코어 재현";
                labels[i].text = first ? "코어 지원\n" + (r.coreWait > 0 ? $"{Mathf.CeilToInt(r.coreWait)}초" : $"방어 / 정지\n-{r.coreCost:0}초") :
                    name + "\n" + (i == 2 && r.Phase < 3 ? "P3 해금" : i != 2 && r.silence > 0 ? "침묵" : cd > 0 ? $"{cd}턴" : effect);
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
                    Background(bar, false);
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
