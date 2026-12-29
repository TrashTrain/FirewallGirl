# 소리

아래 표의 배경음과 효과음은 모두 CC0(출처 표기 의무 없음, 상업적 사용 가능) 음원이다. 2026-12-26에 OpenGameArt의 라이선스 표시를 확인하고 받았다.

| 묶음 | 만든 사람 | 쓰는 곳 |
|---|---|---|
| [5 Chiptunes (Action)](https://opengameart.org/content/5-chiptunes-action) | Juhani Junkala (SubspaceAudio) | title, battle1, battle2, battle3, ending |
| [4 Chiptunes (Adventure)](https://opengameart.org/content/4-chiptunes-adventure) | Juhani Junkala (SubspaceAudio) | battle4, boss, map |
| [Boss Battle #2 "8 bit"](https://opengameart.org/content/boss-battle-2-8-bit) | nene | final |
| [Tragic ambient main menu](https://opengameart.org/content/tragic-ambient-main-menu) | HaelDB (OGA-BY 3.0과 CC0 중 CC0 선택) | gameover |
| [512 Sound Effects (8-bit style)](https://opengameart.org/content/512-sound-effects-8-bit-style) | Juhani Junkala (SubspaceAudio) | 전투와 보상 효과음 |
| [54 Casino sound effects](https://opengameart.org/content/54-casino-sound-effects-cards-dice-chips) | Kenney | card_pick, card_back, card_draw |
| [Interface Sounds](https://opengameart.org/content/interface-sounds) | Kenney | click |

이전부터 있던 `sfx_alarm.wav`는 이 목록에 들지 않으며 출처 기록이 없다.

## 대화 장면의 음악

2026-12-30에 대화 장면용으로 10곡을 Codex로 새로 작곡했다. 외부 샘플 없이 파이썬 코드로 선율, 화성, 음색을 만들었다. 코드는 [Score/compose.py](Score/compose.py), 곡별 구성은 [Score/NOTES.md](Score/NOTES.md)에 있다. "아이의 주제" 한 선율을 gloom에서는 조각만, hope에서는 온전하게, farewell에서는 피아노로 들려주어 이야기를 잇는다.

수치 검사(음량, 이음매, 무음, 조성)만 했고 사람이 들어 보지 않았다.

| 곡 | 분위기 | 나오는 곳 |
|---|---|---|
| gloom | 망연자실, 고요함 | 프롤로그: 컴퓨터가 망가짐 |
| comic | 티격태격, 어수선함 | 프롤로그: 아이의 등장, 2챕터: 플래시와 만남, 3챕터: 템포와 인사, 4챕터: 렌더와의 대화 |
| depart | 출발, 설렘 | 1, 2, 4챕터 진입 |
| uneasy | 수상함, 단서 찾기 | 2챕터 플래시를 찾기 전, 3챕터 진입과 템포?, 4챕터 보스 직전, 5챕터 함정을 눈치챌 때 |
| omen | 강한 적의 등장 | 1~5챕터 보스 등장, 엔딩 직전 루트킷의 재등장 |
| crisis | 패배 직전, 급박함 | 2챕터 위기, 5챕터 습격과 구출 전, 엔딩의 첫머리 |
| hope | 구원, 반격 | 2챕터 플래시의 방벽, 5챕터 동료들의 합류, 엔딩의 코어 |
| restored | 안도, 회복 | 1~4챕터 클리어, 5챕터 첫머리 |
| core | 위엄, 멈춘 시간 | 5챕터 CPU 도착과 코어 |
| farewell | 작별, 고마움 | 엔딩의 마지막 대화 |

엔딩은 crisis, hope, farewell, ending 순서로 넘어간다. 5챕터에서 루트킷의 소리가 울리는 순간에는 음악을 끊는다.

- 챕터 장면에서 곡이 바뀌는 대사는 `ConceptArt/Story/story.py`의 `MUSIC` 표에서 고치고 스크립트를 다시 실행한다. 프롤로그는 `Assets/Resources/Test_DialogSheet2.csv`의 `Music` 칸을 고친다. 빈 칸은 앞 곡을 잇고 `-`는 무음이다.
- 곡을 고치려면 `Score`에서 `python compose.py 곡이름`을 실행한다. `Score/out`에 나온 WAV를 OGG로 바꿔 같은 이름으로 덮어쓴다.

## 바꾸는 방법

- 같은 이름의 파일을 덮어쓰면 코드를 고치지 않아도 바뀐다. 배경음은 `Assets/Resources/Sounds/Music`, 효과음은 `Assets/Resources/Sounds/Sfx`에 있다.
- 어떤 원본을 골랐는지와 음량은 [convert.py](convert.py)의 `MUSIC`과 `SFX` 표에 있다. 새로 작곡한 10곡은 여기에 없다.
- 곡을 고르는 규칙은 [GameAudio.cs](../../Assets/Scenes/MainGameLogic/GameAudio.cs)의 `Track`에 있다. 효과음은 `GameAudio.Play("이름")`으로 낸다.
