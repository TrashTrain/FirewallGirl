# 소리

배경음과 효과음은 모두 CC0(출처 표기 의무 없음, 상업적 사용 가능) 음원이다. 2026-12-26에 OpenGameArt의 라이선스 표시를 확인하고 받았다.

| 묶음 | 만든 사람 | 쓰는 곳 |
|---|---|---|
| [5 Chiptunes (Action)](https://opengameart.org/content/5-chiptunes-action) | Juhani Junkala (SubspaceAudio) | title, battle1, battle2, battle3, ending |
| [4 Chiptunes (Adventure)](https://opengameart.org/content/4-chiptunes-adventure) | Juhani Junkala (SubspaceAudio) | battle4, boss, map |
| [Boss Battle #2 "8 bit"](https://opengameart.org/content/boss-battle-2-8-bit) | nene | final |
| [Emotional piano loop](https://opengameart.org/content/emotional-piano-loop) | extenz | story |
| [Tragic ambient main menu](https://opengameart.org/content/tragic-ambient-main-menu) | HaelDB (OGA-BY 3.0과 CC0 중 CC0 선택) | gameover |
| [512 Sound Effects (8-bit style)](https://opengameart.org/content/512-sound-effects-8-bit-style) | Juhani Junkala (SubspaceAudio) | 전투와 보상 효과음 |
| [54 Casino sound effects](https://opengameart.org/content/54-casino-sound-effects-cards-dice-chips) | Kenney | card_pick, card_back, card_draw |
| [Interface Sounds](https://opengameart.org/content/interface-sounds) | Kenney | click |

이전부터 있던 `sfx_alarm.wav`는 이 목록에 들지 않으며 출처 기록이 없다.

## 바꾸는 방법

- 같은 이름의 파일을 덮어쓰면 코드를 고치지 않아도 바뀐다. 배경음은 `Assets/Resources/Sounds/Music`, 효과음은 `Assets/Resources/Sounds/Sfx`에 있다.
- 어떤 원본을 골랐는지와 음량은 [convert.py](convert.py)의 `MUSIC`과 `SFX` 표에 있다.
- 곡을 고르는 규칙은 [GameAudio.cs](../../Assets/Scenes/MainGameLogic/GameAudio.cs)의 `Track`에 있다. 효과음은 `GameAudio.Play("이름")`으로 낸다.
