# FirewallGirl 스테이지와 전투 인수인계

이 문서는 Unity **2022.3.62f3** 프로젝트의 현재 플레이 경로, 작업 순서, 수정 지점, 검증 범위를 한곳에 정리한다. 1~4챕터에서는 일반 전투를 각각 6번 클리어하고 보스에 도전한다. 5챕터는 곧바로 루트킷 전투로 이어진다. 마지막 사격이 끝난 뒤 적의 첫 행동까지 기본 대기 시간은 **게임 시간 1.5초**다.

[미클리어 지도](ConceptArt/Stages/StageMapPreview.png), [6곳 완료 지도](ConceptArt/Stages/StageUnlockedPreview.png), [아이와 루트킷 전투 녹화](ConceptArt/BattleSprites/Preview/RootkitPatterns.gif)

## 목차

1. [프로젝트 구조와 기존 작업](#overview)
2. [일반 스테이지 선택과 보스 해금](#map)
3. [24개 전투 편성과 적 생성](#encounters)
4. [보스전과 공유하는 전투 및 보상 처리](#combat)
5. [챕터별 특수 규칙](#rules)
6. [세이브와 챕터 전환](#save)
7. [플레이어와 적의 행동 간격](#timing)
8. [아이의 사격과 피격 변경](#ai)
9. [루트킷의 전투 구조와 16개 기술 연결](#rootkit)
10. [시나리오 진행과 엔딩](#story)
11. [시나리오 원고와 그림 관리](#story-art)
12. [통합 검사와 추가 수정](#tests)
13. [후속 작업과 변경 시 주의점](#next)
    - [다음에 이어서 할 작업](#next-todo)
    - [변경 시 주의점](#next-notes)
14. [2026-12-25 작업 기록](#log-1225)
    - [전투와 시나리오](#log-story)
    - [프롤로그와 대화창](#log-prologue)
    - [자동 진행 빌드와 결함 수정](#log-autoplay)
    - [표정 교체](#log-face)
    - [일반 몬스터 동작, 관리자 그림 교체](#log-motion)
    - [커밋과 검사 범위](#log-commit)
15. [2026-12-26 작업 기록](#log-1226)
16. [2026-12-28 작업 기록](#log-1228)
17. [2026-12-30 작업 기록](#log-1230)
18. [2026-12-31 작업 기록](#log-1231)

<a id="overview"></a>
## 1. 프로젝트 구조와 기존 작업

**방화벽 소녀**는 아이가 카드를 조합한 뒤 턴을 종료해 바이러스와 싸우는 게임이다. 이 문서에서 챕터는 HDD부터 CPU까지의 구역을, 스테이지는 지도에서 선택하는 개별 전투를 뜻한다. 예를 들어 3-2는 RAM의 두 번째 일반 전투다. 파일 경로는 프로젝트 루트를 기준으로 적었다.

### 먼저 구축한 기반

1. 관리자 5명과 보스 외형 8종을 [ArtReferences.json](ConceptArt/ArtReferences.json)에 등록했다. 새 이미지나 애니메이션을 만들 때 해당 목록과 원본 PNG를 먼저 확인한다. 언렌더드 인간형의 기준은 손을 수정한 [01-Render-v2.png](ConceptArt/Bosses/Unrendered/01-Render-v2.png)다. 네 외형은 한 보스의 변신이다.
2. 왼쪽을 보는 보스와 오른쪽을 보는 아이의 전투 스프라이트, 대기 동작, 아이의 헤일로를 연결했다. 지도는 중앙 칩까지 회로가 이어지는 평면 그림으로, 전투 배경은 각 장치의 내부 공간으로 구성했다. [배경 폴더](Assets/Scenes/2.StageScene/Images/Backgrounds)와 `ChapterBackdrop.cs`를 함께 확인한다.
3. [BattleStatusFollow.cs](Assets/Scenes/0.IntegratedScene/Script/BattleStatusFollow.cs)가 캐릭터와 적의 화면 위치를 기준으로 상태창을 배치한다. 씬별 위치 차이는 스폰 위치와 오프셋으로 둔다. 공격 중에는 원래 서 있던 곳을 기준으로 표시한다.
4. 1~4챕터 보스에 준비, 빠른 접근, 타격, 제자리 복귀와 피격, 강화, 약화 동작을 적용했다. 오버클럭은 공격하는 팔과 판을 든 팔을 구분한다. 실제 피해가 들어오면 화면이 흔들리고 가장자리가 붉어진다. 완전 방어는 방어 효과로 구분한다. 인간형은 아이와 비슷한 높이, 괴물형은 더 크게 맞췄다.
5. 5챕터 전용 전투와 분신, 웨이브, 카드 감염, 관리자 지원을 구현했다. **플레이어 화면에는 ‘1차전’과 ‘2차전’을 표시하지 않는다.** 이후 전개가 미리 노출되지 않도록 개발 문서에서만 구분한다.

| 챕터 | 관리자 | 보스와 프리팹 | 전투의 핵심 |
|---|---|---|---|
| 1 HDD | 아카이브 | 집행자.ZIP · BossZipp | 압축과 소환, 체력 50%와 25%에서 변화 |
| 2 SSD | 플래시 | 망각.NULL · BossNull | 자아 안정과 폭주, 저체력 발악 |
| 3 RAM | 템포 | 오버클럭.BIOS · BossOverClock | 과열과 분신, 공격과 폭발 |
| 4 GPU | 렌더 | 언렌더드.RAW · BossUnrendered | 인간, 코뿔소, 호랑이, 고릴라 순서로 변신 |
| 5 CPU | 코어 | 루트킷.ZERO · BossRootkitZero | 시간 관리, 분신, 방어 웨이브, 감염 |

실제 씬 목록은 [EditorBuildSettings.asset](ProjectSettings/EditorBuildSettings.asset)에서 확인한다. `Assets/Scenes` 아래의 `1.MainScene`, `8. DeckBuildingScene`, `2.StageScene`, `0.IntegratedScene`, `9. PrologueScene`, `10. TutorialScene`이 사용된다. 보스 씬 5개는 [2.StageScene/StageBossScene](Assets/Scenes/2.StageScene/StageBossScene)에 있다. 다른 번호의 폴더에도 위 씬에서 참조하는 전투 코드, UI, 프리팹이 있다.

<a id="map"></a>
## 2. 일반 스테이지 선택과 보스 해금

1~4챕터는 지도 규칙이 서로 다르다. 규칙과 저장 데이터는 [StageMap.cs](Assets/Scenes/2.StageScene/Scripts/StageMap.cs), 화면은 [StageBoard.cs](Assets/Scenes/2.StageScene/Scripts/StageBoard.cs)에 있다. [StageMgr.cs](Assets/Scenes/2.StageScene/Scripts/StageMgr.cs)는 칸 선택, 전투와 보스 진입, 이어하기를 맡는다.

| 챕터 | 지도 | 보스가 열리는 조건 |
|---|---|---|
| 1 HDD | 세 줄짜리 디스크. 칸 하나를 끝낼 때마다 돌고, 헤드 아래의 칸만 고른다. | 6번 승리 |
| 2 SSD | 4×4칸. 화살표가 다음 감염을 예고한다. 화살표의 시작 칸이나 대상 칸을 정화하면 막는다. | 6번 승리 |
| 3 RAM | 스택 3개. 맨 위 칸만 고르고, 같은 스택을 연달아 풀면 열이 올라 적이 강해진다. | 6번 승리 |
| 4 GPU | 5×5 미로. 출구까지 최소 6칸이다. 지나온 칸은 싸우지 않고 되돌아가고, 렌더의 힌트는 75% 맞는다. | 출구 도착 |
| 5 CPU | 지도 없이 `Stage5BossScene`으로 바로 간다. | 없음 |

- 칸은 전투, 정예, 수리가 있다. 정예는 적의 체력이 1.5배이고 공격력도 오르며 높은 등급의 보상이 더 잘 나온다. 수리는 최대 체력의 30%를 회복한다.
- 이기면 카드 3장 중 하나를 고르고, 칸에 증강이 걸려 있으면 증강 3개 중 하나도 고른다. 증강이 걸릴 확률은 일반 25%, 정예 60%이고, 1챕터 안쪽 트랙과 2챕터 감염 2단계는 15%를 더한다. 칸마다 지도를 만들 때 정해지므로 이어하기로 다시 뽑을 수 없다. 등급 확률은 [RewardTable.cs](Assets/Scenes/5.%20UpDownCardSysScene/Scripts/RewardTable.cs)의 표에서, 등급은 카드와 증강 에셋의 `rank`에서 고친다.

| 전투 | 커먼 | 레어 | 유니크 | 에픽 |
|---|---|---|---|---|
| 일반 | 60% | 28% | 10% | 2% |
| 정예 | 25% | 40% | 25% | 10% |
| 보스 | 없음 | 없음 | 70% | 30% |

- 얻은 카드는 바로 덱에 들어가고 같은 카드도 여러 장 가질 수 있다. 챕터를 깨면 가진 카드에서 10장을 다시 고르며, 남은 카드는 `CardDatabaseManager.bench`에 보관하고 저장한다. 새 게임은 커먼 20장으로만 덱을 짠다.
- 카드는 48장이다. 능력치 변화 말고 하는 일은 에셋의 `skill`로 정하고 [PlayerSkills.cs](Assets/Scenes/4.BattleScene/Scripts/Manager/PlayerSkills.cs)에서 처리한다. 조합 미리보기와 실제 적용은 `Effect`의 같은 계산을 쓴다. `Copy`부터는 조합하지 않고 누르는 즉시 발동한다.
- **새 카드에는 반드시 부정 수치(`negativeStatValue`)를 넣는다.** 이 게임의 핵심 규칙이다. 카드의 핵심 능력이 아닌 능력치에서 깎는다. 카드별 수치는 [DESIGN_PROPOSALS.md](DESIGN_PROPOSALS.md#cards)에 있다.
- 증강은 28개다. 새로 넣은 24개는 `SkillAugment` 에셋의 `skill`, `gain`(좋은 효과), `loss`(부정 효과)로 정한다. 얻을 때, 전투를 시작할 때, 적을 처치할 때의 효과는 [SkillAugment.cs](Assets/Scenes/5.%20UpDownCardSysScene/Scripts/Augments/SkillAugment.cs)에, 조합과 피격에 걸리는 효과는 [PlayerAugments.cs](Assets/Scenes/4.BattleScene/Scripts/Manager/PlayerAugments.cs)에 있다. **증강에도 반드시 부정 효과를 넣는다.** 레어 이상은 한 번만 나온다.
- 적이 `TakeDamage`를 거치지 않고 플레이어 체력을 깎을 때는 `PlayerManager.Harm`을 쓴다. `currentHP`를 직접 줄이면 `비상 복구`가 걸리지 않는다.
- 검역 피해와 역추적 피해는 적의 동작이 모두 끝난 뒤에 준다. 동작 도중에 적이 사라지면 적 턴이 멈춘다.
- 보스 보상은 `ChapterManager.CoBossReward`가 띄운다. 아직 얻지 않은 유니크와 에픽 증강이 3개 이상이면 증강도 고른다.
- 기본 방어력은 공격을 막으면 영구히 깎인다. 의도한 규칙이다.
- 1~3챕터는 보스가 열리면 남은 칸을 고를 수 없다.
- 증강 확률과 회복량은 `StageMap.AugmentChance`와 `HealPercent`, 적 강화는 `AttackBonus`와 `HealthScale`에서 고친다. 전투에는 `VirusSpawn.Strengthen`이 적용한다.
- 에디터에서만 지도 화면의 F1~F5로 각 보스 씬에 바로 갈 수 있다.

<a id="encounters"></a>
## 3. 24개 전투 편성과 적 생성

[ChapterData.cs](Assets/Scenes/2.StageScene/Scripts/ChapterData.cs)에 `Encounter[] encounters`를 추가했다. 각 원소의 `enemies`에는 [Enemy 폴더](Assets/Scenes/4.Enemy/Enemy)의 프리팹을 배치 순서대로 넣는다. 아래 표의 이름은 프리팹 파일명에서 확장자를 뺀 것이다. 같은 이름을 두 번 쓰면 두 마리가 나온다.

| 번호 | 1 HDD | 2 SSD | 3 RAM | 4 GPU |
|---|---|---|---|---|
| 1 | TestTroy | Memoryleak | Ramleak + TempoDecoy | CoolerFan |
| 2 | TestWorm + TestTroy | SsdRootkit + TestWorm | Fragment | CoolerFan ×2 |
| 3 | ErrorVirus + TestWorm | RamsomWare + Memoryleak | BufferOverflow | VramBuffer |
| 4 | BombVirus + TestTroy | SsdRootkit + RamsomWare | BufferOverflow + Ramleak ×2 | HeatThrottle |
| 5 | TestTroy + ErrorVirus + TestWorm | Memoryleak ×2 | Fragment ×2 | CoolerFan + HeatThrottle |
| 6 | BombVirus + ErrorVirus + TestTroy | RamsomWare + Memoryleak + SsdRootkit | Ramleak + TempoDecoy + Fragment | VramBuffer + HeatThrottle |

**편성 근거**는 [SSD](Assets/Documents/Stage2_Monster_Design.md), [RAM](Assets/Documents/Stage3_Monster_Design.md), [GPU](Assets/Documents/Stage4_Monster_Design.md) 몬스터 기획이다. 1챕터 전체, 2-5와 2-6은 빈 구간을 기존 몬스터로 채운 임시 편성이다. 난이도 검토 후 챕터 에셋에서 조정할 수 있다.

- [VirusSpawn.cs](Assets/Scenes/4.Enemy/Scripts/VirusData/VirusSpawn.cs)의 `useChapterEncounters`를 일반 전투 씬에서 켰다. 선택한 편성이 없거나 적 수가 슬롯을 넘거나 프리팹에 `Virus`가 없으면 오류로 위치를 알린다.
- 1마리는 중앙 슬롯, 2~3마리는 배열 순서대로 배치한다. 사용하지 않는 상태창은 숨긴다. 스프라이트 경계와 부모 배율로 크기를 보정한다. 보스는 기존 `bossPrefab`을 사용한다.
- 2챕터 관통형 일반 몬스터에 `SsdRootkit.prefab`과 `SsdRootkit.asset`을 만들고 `Rootkit.cs`를 연결했다. HP 30, 공격력 6이다. CPU 보스는 별도 클래스인 `BossRootkitZero`다.
- `Ramleak.prefab`에 잘못 연결된 `BufferOverflow`를 `RamLeak`로 교체했다. 랜섬웨어 데이터 `Ramsomware.asset`의 체력은 50에서 28로 조정했다.

<a id="combat"></a>
## 4. 보스전과 공유하는 전투 및 보상 처리

일반 씬과 보스 씬은 이미 핵심 전투 클래스를 공유했다. 일반 씬의 적 편성, 첫 손패, UI 참조와 전투 종료 순서를 정리해 같은 턴 처리 경로를 사용한다.

| 순서 | 담당 코드 | 동작 |
|---|---|---|
| 1 | [GameManager.Start](Assets/Scenes/3.InGameScene/Scripts/GameManager.cs) | 저장 데이터가 있으면 복원한다. 전투 덱과 코스트, 적의 행동 예고, 첫 손패를 한 번씩 초기화한다. 튜토리얼은 자체 손패 처리를 유지한다. |
| 2 | [PlayerManager](Assets/Scenes/4.BattleScene/Scripts/Manager/PlayerManager.cs) | 카드 조합, 비용 결제, 턴 종료 후 앞쪽 적부터 사격을 담당한다. 적을 쓰러뜨리고 남은 피해가 있으면 다음 적을 조준한다. 플레이어가 고른 적이 있으면 그 적이 먼저다(`PlayerTarget.cs`). |
| 3 | [EnemyTurnManager](Assets/Scenes/4.Enemy/Scripts/EnemyTurnManager.cs) | 턴 종료 효과를 계산하고 한 번 기다린다. 살아 있는 적을 스폰 순서로 실행하고 다음 행동을 정한다. 다음 플레이어 턴에 손패와 코스트를 갱신한다. |
| 4 | [Virus](Assets/Scenes/4.Enemy/Scripts/VirusData/Virus.cs)와 VirusSpawn | 일반 적 전멸 시 `VictoryPending`을 설정한다. 마지막 사격과 턴 종료 효과가 끝나면 `OnAllEnemiesDefeated`를 발행한다. 승리 후 불필요한 적 행동과 다음 손패 생성을 막는다. |
| 5 | [UIManager](Assets/Scenes/0.IntegratedScene/UIManager.cs)와 [UpDownMgr](Assets/Scenes/5.%20UpDownCardSysScene/Scripts/UpDownMgr.cs) | 현재 씬의 보상 패널에 카드 3장을, 증강이 걸린 칸이면 이어서 증강 3개를 제시한다. 다 고르면 체력을 회복하고 선택한 칸을 완료 처리한 뒤 저장하고 지도로 돌아간다. |

보상 패널을 여는 것만으로 스테이지가 완료되지는 않는다. 일반 전투는 보상 확정 시점에, 보스전은 `Virus.OnBossDeath`와 `ChapterManager.HandleBossClear()` 경로에서 진행을 갱신한다. 루트킷 전용 웨이브는 일반 보상을 억제한다.

<a id="rules"></a>
## 5. 챕터별 특수 규칙

[ChapterBattleUI.cs](Assets/Scenes/2.StageScene/Scripts/ChapterBattleUI.cs)는 일반전에서 스테이지와 규칙을 안내하고 RAM과 GPU 보스전에서는 해당 챕터의 누적치를 보여준다. 개별 적의 행동은 [FSMSystem/VirusKind](Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind)에 있다.

### 1 HDD

트로이와 웜의 기본 행동, 에러 바이러스의 약화, 폭탄 바이러스의 준비와 자폭을 이용한다. 이 챕터에 별도 누적 자원은 추가하지 않았다.

### 2 SSD

- 메모리 리크는 공격 후 다음 턴 코스트를 낮추거나 스스로 회복하고 방어한다. 일반 루트킷의 관통 공격은 방어도를 무시한다.
- 랜섬웨어가 요구를 걸면 다음 플레이어 턴에 비용 3 이상을 사용해야 한다. 미달하면 체력 10을 잃는다. `TurnCostSpent`로 실제 낸 비용을 집계해 코스트 회복 효과가 섞여도 요구를 판정할 수 있다. 이전 플레이어에게 걸린 요구가 새 전투의 플레이어를 공격하지 않도록 검사한다.

### 3 RAM

- [LeakDataManager.cs](Assets/Scenes/4.Enemy/Scripts/Chapter3/LeakDataManager.cs)가 누수, 현재 수집량과 최고 수집량을 관리한다. 백신 사용 수만큼 남은 누수를 데이터로 전환한다. 램리크 처치 시 누수가 사라진다.
- 누수 3 도달 시 다음 손패 전체를, 5 도달 시 카드 한 장을 봉인 대상으로 예약한다. 무작위 봉인은 같은 카드를 중복 선택하지 않는다. 봉인 카드는 선택과 실행을 모두 막는다.
- 최고 수집량 5에서 공격 +2, 10에서 매 턴 방어 +2, 15에서 최대 코스트 +1, 20에서 드로우 +1을 얻는다. 수집량을 소비해도 이미 얻은 효과는 해당 챕터 동안 유지한다.
- 일반 몬스터 디코이([TempoDecoy.cs](Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/TempoDecoy.cs))는 오버클럭 분신의 그림과 동작을 함께 쓴다. HP 20, 공격력 5다. 첫 행동은 열기 부여이고, 이후 화염 장타와 열기 부여를 반반으로 고른다. 열기는 3까지 쌓이며 다음 전투를 시작할 때 사라진다. **3챕터의 1번 편성에서 빼지 않는다.** 첫 전투는 언제나 1번 편성이고, 이긴 뒤의 `3_Map1` 장면이 디코이를 이야기한다. 그 전에 정체가 드러나지 않도록 화면의 이름은 "템포?"로 둔다.
- 전투 종료 시 누수와 예약된 봉인은 정리한다. 수집 기록은 보스전까지 유지한다. 파편 수는 방어력과 분리해 체력 바 아래에 표시한다.

### 4 GPU

- [GraphicOverloadManager.cs](Assets/Scenes/4.Enemy/Scripts/Chapter4/GraphicOverloadManager.cs)가 적의 공격으로 쌓이는 그래픽 과부하를 관리한다. 백신과 패치 각 1장 이상, 루트 2장 이상, 백신 3장 이상, 패치 3장 이상 중 하나라도 충족하면 턴 종료 시 과부하가 2 감소한다.
- 승리 시 남은 과부하를 프레임 드랍으로 전환한다. 5부터 화면 정지 연출을 시작하고 10에서 강화한다. 15에서 노이즈를 더하고 20에서 최대 강도가 된다. 누적치는 GPU 보스전까지 이어진다.

분신 패턴(그래픽-혼란)에서는 본체를 감추고 분신 5기만 보인다. 맞혀야 하는 한 기는 채도만 1.7배 높다. 찾기 쉬운 정도는 [UnrenderedHitbox.mat](Assets/Scenes/4.Enemy/Enemy/Boss/UnrenderedHitbox.mat)의 `Saturation`으로 바꾼다. 1이면 다른 분신과 똑같다.

<a id="save"></a>
## 6. 세이브와 챕터 전환

- [StageSaveManager.cs](Assets/Scenes/2.StageScene/Scripts/StageSaveManager.cs)는 현재 지도 전체를 PlayerPrefs의 `StageMap` 키에 JSON으로 기록한다. 저장 파일에도 같은 지도가 들어가므로 이어하면 칸의 배치, 감염, 열, 현재 위치가 그대로 돌아온다. 지도가 없는 옛 저장 파일은 이긴 횟수만 새 지도로 옮긴다.
- [PlayerStateSaveManager.cs](Assets/Scenes/4.BattleScene/Scripts/Manager/PlayerStateSaveManager.cs)는 `Application.persistentDataPath` 아래 `player_save.json`에 챕터, 지도, 체력, 기본 능력치, 증강과 덱을 저장한다. **저장은 전투에서 이겨 보상을 고른 직후, 보스를 이긴 직후, 챕터의 덱을 정한 직후에 한다**(`SaveProgress`). 전투 도중에는 저장하지 않으므로, 이어하면 마지막으로 이긴 전투 다음부터 한다. 수리 칸과 출구에서는 저장하지 않는다. 보스를 이긴 뒤 덱을 정하지 않고 껐다면 `pickDeck`이 켜져 있어 덱 구성 화면으로 이어진다. 새 게임의 1챕터는 아이가 아직 없어 체력과 능력치를 비워 두고, 이어할 때 기본값으로 시작한다. 덱은 증강 적용을 반영한 현재 카드 데이터베이스에서 읽는다.
- [PlayerSaveData.cs](Assets/Scenes/4.BattleScene/Scripts/Manager/PlayerSaveData.cs)에 `collectedData`, `highestCollection`, `frameDropStacks`를 추가했다. 이전 세이브에서 없는 정수 필드는 0으로 시작한다.
- 이어하기는 `PlayerStateSaveManager.Resume`에서 지도 상태를 복원하고 다음 전투 시작 때 대기 중인 데이터로 덱과 챕터 효과를 복원한다. 전투 메뉴의 "게임 종료"는 그 전투를 저장하지 않고 끝낸다.
- [ChapterManager.cs](Assets/Scenes/2.StageScene/Scripts/ChapterManager.cs)는 챕터 변경과 새 게임에서 누적 효과를 초기화한다. 1~4챕터 보스를 쓰러뜨리면 다음 챕터 덱 구성으로, 마지막 보스를 쓰러뜨리면 게임 클리어로 연결한다.
- [RunRecord.cs](<Assets/Scenes/11. GameOverScene/Scripts/RunRecord.cs>)는 한 판의 처치 수, 클리어한 스테이지 수, 얻은 카드를 센다. 저장 파일의 `record`에 들어가므로 이어하기를 해도 이어진다. 다음 판으로 가져갈 카드 번호는 새 게임이 저장 파일을 지워도 남도록 PlayerPrefs의 `CarriedCards`에 따로 둔다.
- 보상 창은 [UpDownMgr.cs](<Assets/Scenes/5. UpDownCardSysScene/Scripts/UpDownMgr.cs>)가 `WindowBlank.png`로 만들고 [RewardCard.cs](Assets/Scenes/4.BattleScene/Scripts/UI/RewardCard.cs)가 한 줄씩 채운다. 씬의 `CardChoicePanel` 안에는 따로 배치한 것이 없다. [RewardText.cs](Assets/Scenes/4.BattleScene/Scripts/UI/RewardText.cs)는 설명을 오르는 효과와 부정 효과로 나눈다. 카드는 파란색(`#4152E5`) 수치 앞의 줄바꿈이나 ` / `, 증강은 빈 줄에서 나뉘므로 새 설명도 이 형식을 지킨다.
- 획득한 증강은 [AugmentTray.cs](Assets/Scenes/4.BattleScene/Scripts/UI/AugmentTray.cs)가 전투 씬마다 스스로 붙어 보여 준다. 지도 화면에서는 `StageBoard`가 같은 목록을 제목 줄에 붙이고, 이어한 직후에는 저장 파일의 증강을 읽는다. 손패는 이 자리를 피해 6장부터 줄어든다. 임의 조정처럼 뽑을 때 정해지는 설명은 저장 파일의 `augmentTexts`에 남긴다.
- [GameOverScreen.cs](<Assets/Scenes/11. GameOverScene/Scripts/GameOverScreen.cs>)는 `GameManager.GameOver`와 `GameClear`가 부르는 결과 화면이다. 전투 씬에 남아 있는 옛 `gameOverPanel`과 `gameClearPanel` 오브젝트는 꺼진 채로 쓰지 않는다. 쓰러진 뒤에도 저장 파일은 지우지 않으므로 메인 화면에서 마지막으로 이긴 전투 다음부터 이어할 수 있다. 최종전에서 이기면 엔딩 크레딧이 끝난 뒤에 나온다.

<a id="timing"></a>
## 7. 플레이어와 적의 행동 간격

**턴 종료 입력 → 조준 → 발사와 피해 → 반동과 자세 복귀 → 기본 1.5초 대기 → 첫 적 행동** 순서로 처리한다.

1. `TurnChanger.OnClickButton`이 `GameManager.OnTrunButtonClick`을 호출한다. `PlayerManager.CoPlayerTurnSequence`가 실행되는 동안 입력을 잠근다.
2. `CoShoot`에서 사격 시작 시 `_shotEndTime`을 정한다. 0.20초에 피해를 처리한다. 다음 사격은 이전 사격의 0.55초가 지난 뒤 시작한다. 마지막 사격도 반동이 끝날 때까지 기다리고 `GameManager.PlayerTurn`을 내린다.
3. `EnemyTurnManager.CoEnemyTurnSequence`가 턴 종료 이벤트를 처리한다. 이때 비용 요구나 과열 같은 턴 종료 효과는 계산될 수 있다. 승리가 확정됐다면 적 행동으로 넘어가지 않는다.
4. **첫 적의 행동 직전 한 번만** `WaitForSeconds(enemyActionDelay)`를 호출한다. 루트킷의 `BeforeEnemies()`도 이 대기 뒤에 실행한다. 적 수나 루트킷의 연속 행동 수만큼 대기가 반복되지 않는다. 사격이 없는 턴에도 기본 대기는 적용된다.

`EnemyTurnManager`의 Inspector에서 **Enemy Action Delay**를 1~2초 사이로 조정한다. 게임 시간 기준이므로 일시정지와 배속을 따른다. 화면에서 보이는 간격에는 프레임 경계와 코루틴 전환 시간이 조금 더해진다.

<a id="ai"></a>
## 8. 아이의 사격과 피격 변경

기존 전신 시트에서 동작의 차이가 큰 포즈를 골라 클립의 키 시점을 바꿨다. 아래 숫자는 화면 출력 FPS와 구별되는 **포즈 수**다. 대기 모션, 원본 이미지와 클립 GUID는 유지했다.

| 클립 | 변경 | 시트 번호 | 재생 기준 |
|---|---|---|---|
| [Ai_Attack.anim](Assets/Scenes/Character/Animation/Ai_Attack.anim) | 12 → 7 | 01, 03, 04, 05, 07, 08, 10 | 0.55초. 05에서 총구 섬광과 피해를 맞추고 반동을 강조한다. |
| [Ai_Hit.anim](Assets/Scenes/Character/Animation/Ai_Hit.anim) | 6 → 4 | 03, 06, 09, 12 | 0.30초. 충격, 움츠림, 회복을 짧게 구분한다. |

사격의 길이를 바꾸면 `PlayerManager.ShotLength`와 클립 종료 시각을 함께 바꾼다. 발사 포즈의 시각은 `ShotImpact`와 맞춰야 한다. [CombatImpact.cs](Assets/Scenes/MainGameLogic/CombatImpact.cs)와 `Ai_Shot.asset`이 총구와 명중 효과를 담당한다. 이전 사격 GIF는 12포즈 버전이다. 현재 동작은 문서 상단의 루트킷 녹화를 기준으로 한다.

<a id="rootkit"></a>
## 9. 루트킷의 전투 구조와 16개 기술 연결

[Stage5BossScene](Assets/Scenes/2.StageScene/StageBossScene/Stage5BossScene.unity)의 VirusSpawn이 [본체](Assets/Scenes/4.Enemy/Enemy/Boss/BossRootkitZero.prefab)를 생성한다. [분신](Assets/Scenes/4.Enemy/Enemy/Boss/RootkitEcho.prefab)도 같은 캐릭터 동작을 사용한다. 기획의 상세 수치와 가정은 [Rootkit.md](ConceptArt/BattleSprites/Rootkit.md)에 별도로 기록돼 있다.

### 진행과 책임 분리

- `BossRootkitZero.cs`가 흐름과 지원을 담당한다. 첫 구간은 HP 100, 제한 시간 600초이며 체력 60%와 30%에서 패턴이 바뀐다. 30%에서 분신이 등장한다. 분신을 잡으면 시간이 늘고 본체가 한 턴 멈춘다.
- 본체의 체력을 소진하면 기습과 배경 변화 후 일반 적 웨이브 4개가 이어진다. 이후 체력 100씩 4단계를 진행한다. 후반에는 감염, 인접 전파, 봉인, 폭탄, 반사와 두 행동 조합이 등장한다. 마지막 체력을 소진해야 최종 클리어가 발생한다.
- [RootkitPatterns.cs](Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/RootkitPatterns.cs)의 `Plan`이 행동을 정하고 `Execute`가 효과와 동작을 실행한다. 분열 재구성으로 재사용하는 행동은 원래 기술의 모션을 따른다.
- `RootkitHand.cs`는 후킹과 카드별 감염, 봉인, 폭탄을 관리한다. `RootkitOverlay.cs`는 남은 시간과 코어, 템포, 플래시, 렌더의 지원 버튼을 표시한다. `RootkitEcho.cs`는 분신 공격과 누수 주입을 담당한다.

### 모션 연결표

루트킷은 직접 달려들지 않고 제자리에서 주문을 쓴다. 기준 원화를 바탕으로 그린 [시전 자세 9장](ConceptArt/BattleSprites/Masters/Attack/RootkitZero_Cast.png)과 [주문 효과 16장](ConceptArt/BattleSprites/Masters/Attack/RootkitZero_Spells.png)을 [pack_rootkit.py](ConceptArt/BattleSprites/Tools/pack_rootkit.py)로 줄여 [자세 시트](Assets/Scenes/4.Enemy/Animation/Boss/RootkitZero_Skills.png)와 [효과 시트](Assets/Scenes/4.Enemy/Animation/Boss/RootkitZero_Spells.png)를 만들었다.

| Animator 상태 | 클립 이름의 끝부분 | 기술 | 화면에서 보이는 동작 |
|---|---|---|---|
| BossAttack | Cast | 연산공격 | 발밑에 마법진을 펼치고 손끝에서 붉은 데이터 창을 쏜다. |
| Crush | Crush | 압축해제, 압축해제심화, 연산과부하, 완전장악선언 | 두 팔을 들어 큐브를 만들고 팔을 내리면 아이 머리 위로 떨어진다. |
| Infect | Infect | 동시다발침식, 침투명령, 코어침식 | 아이 발밑에도 마법진이 열리고 붉은 가시가 솟는다. |
| Puppet | Puppet | 침투코드, 신호교란, 강제동기화, 결함증폭, 권한몰수, 카운트다운폭탄, 최후동기화 | 실에 달린 기호를 들어 올리고 약화 효과로 상태 변화를 알린다. |
| Guard | Guard | 역연산 | 육각 방벽을 펼쳐 반사 준비를 알린다. |
| Hit | Hit | 체력 피해를 받을 때 | 충격을 받은 뒤 대기 자세로 돌아간다. |

[RootkitCaster.cs](Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/RootkitCaster.cs)가 본체와 분신의 시전을 함께 맡는다. 준비 0.4초 뒤 주문이 날아가고, 시전을 시작한 지 약 0.6초에 피해가 들어간다. 피해는 주문이 닿는 순간 한 번만 적용한다. `BossStrike.RootSpell`과 `RootCube`는 명중 색만 정한다. 분신은 누수가 3 이상이면 큐브를, 아니면 창을 쓴다.

<a id="story"></a>
## 10. 시나리오 진행과 엔딩

기획서 다섯 편의 대사를 장면 25개로 나눠 넣었다. [장면 미리보기](ConceptArt/Story/Preview.png)에서 화면 구성을 볼 수 있다. 새 게임을 처음 시작하면 프롤로그와 튜토리얼을 거쳐 덱을 구성한다. 튜토리얼을 끝낸 뒤의 새 게임은 덱 구성부터 시작한다.

### 장면이 나오는 시점

| 챕터 | 지도 진입 | 일반 전투 후 | 보스 버튼 | 보스전 도중 | 보스 처치 후 |
|---|---|---|---|---|---|
| 1 HDD | 구역 소개 | 없음 | 집행자 조우 | 없음 | 아카이브 복구 |
| 2 SSD | 구역 소개 | 1회 완료: 플래시 합류 | 망각 조우 | 체력 30 이하: 플래시의 방벽 | 권한 회복 |
| 3 RAM | 구역 소개 | 1회 완료: 템포의 디코이 | 오버클럭 조우 | 2단계와 3단계: 템포의 짧은 대사 | 템포 회복과 사과 |
| 4 GPU | 렌더 합류 | 1, 2, 3회 완료와 출구 발견: 길 안내 | 분신과 본체 설명 | 4단계: 렌더의 짧은 대사 | 가면을 벗은 렌더 |
| 5 CPU | 코어 합류 | 없음 | 루트킷 조우(진입 장면에서 바로 이어짐) | 기습, 관리자 합류, 렌더의 투영 | 마지막 명령, 합격 메일, 알림 6개, 크레딧 |

### 코드의 역할

1. [StoryFlow.cs](Assets/Scenes/7.DialogScene/Scripts/StoryFlow.cs)가 장면 목록과 재생 시점을 정한다. 본 장면은 PlayerPrefs의 `Story_장면이름`에 남고, 새 게임을 시작하면 지운다. 엔딩만 매번 다시 재생한다.
2. [StoryPlayer.cs](Assets/Scenes/7.DialogScene/Scripts/StoryPlayer.cs)가 현재 씬 위에 장면을 띄운다. 재생 중에는 게임 시간을 멈추므로 루트킷전의 제한 시간도 줄지 않는다. 클릭, Space, Enter로 넘기고 오른쪽 위 버튼으로 건너뛴다. 효과 칸의 `Memory`는 그 줄만 회색 회상으로 보여 주고, `Move`는 화면을 어둡게 했다가 새 배경에서 흔들며 연다. 건너뛰어도 다음 단계는 똑같이 진행된다.
3. [BattleTalk.cs](Assets/Scenes/7.DialogScene/Scripts/BattleTalk.cs)는 전투를 멈추지 않는 짧은 대사를 화면 위쪽에 띄운다. 장면이 열리면 남은 대사를 지운다.
4. [ChapterManager.cs](Assets/Scenes/2.StageScene/Scripts/ChapterManager.cs)의 `HandleBossClear`가 결말 장면을 끝까지 재생한 뒤 다음 챕터로 넘긴다. 마지막 챕터에서는 엔딩과 크레딧이 끝난 뒤 클리어 창을 연다.

### 대화창과 프롤로그

- 장면의 대화창은 프롤로그의 [Dialog.prefab](Assets/Scenes/7.DialogScene/Prefabs/Dialog.prefab)과 상자 크기(1240x210), 위치, 이름 칸(190x46), Galmuri14 굵은 글씨를 맞췄다. 한쪽을 바꾸면 `StoryPlayer.Build`의 수치와 PrologueScene, TutorialScene의 덮어쓴 값도 함께 바꾼다.
- 대화창은 네 가지 [제시안](ConceptArt/Story/DialogDesigns/Compare.png) 중 1안(시스템 창)이다. [dialog_designs.py](ConceptArt/Story/dialog_designs.py)가 9분할 그림 `DialogWindow`, `NameWindow`와 다음 표시 `DialogNext`를 만든다. 테두리 폭을 바꾸면 `.meta`의 `spriteBorder`도 맞춘다.
- "사용자"의 대사에는 이름 칸을 띄우지 않는다. 이름은 `StoryPlayer.User` 한 곳에 있고 프롤로그의 `ChatMgr`도 이 값을 쓴다.
- 전투 중 짧은 대사는 튜토리얼 대화창처럼 상자 왼쪽에 초상을 두고 NanumGothic 글꼴을 쓴다. 이름은 창의 제목 줄에 나온다.
- 프롤로그는 사용자의 모습 없이 컴퓨터 화면만 보여 준다. 원고는 `Assets/Resources/Test_DialogSheet2.csv`다. 아이는 바탕화면에 열린 창 안에 서고, 웹캠을 언급하는 대사에서 이벤트 그림으로 바뀐다.
- 알림을 누르는 자리는 PrologueScene의 `AlarmBtn`이다. 알림창 그림은 `pack_story.py`가 같은 좌표에 그리므로 둘을 함께 옮긴다.

<a id="story-art"></a>
## 11. 시나리오 원고와 그림 관리

원고는 [story.py](ConceptArt/Story/story.py) 한 파일에 모았다. 대사를 고친 뒤 프로젝트 루트에서 `python ConceptArt/Story/story.py`를 실행하면 `Assets/Resources/Story`의 CSV가 다시 만들어지고 없는 그림 이름을 알려 준다. CSV를 직접 고치면 다음 실행 때 덮어쓴다. 제작진 명단은 `Assets/Resources/Story/Credits.txt`에서 바꾼다. 대사 어디에서 어떤 곡으로 바뀌는지는 같은 파일의 `MUSIC` 표에 있고, 장면별 분위기는 [소리 문서](ConceptArt/Audio/README.md)에 정리했다.

`python ConceptArt/Story/export_dialogue.py`는 프롤로그, 튜토리얼, 시나리오, 전투 중 대사를 `방화벽소녀_대사집.xlsx`로 뽑는다(openpyxl, Pillow 필요). 대사집은 검토용이고 원본은 위의 파일들이다. 대사집이 이미 있으면 덮어쓰지 않고 멈춘다.

- 이벤트 그림 4장, 복구된 구역 배경 5장, 프롤로그 배경과 이벤트 그림, 엔딩 배경 2장은 등록된 원화를 참조해 Codex로 만들었다. 원본은 `ConceptArt/Story/Masters`에 있고, [pack_story.py](ConceptArt/Story/pack_story.py)가 배경과 보스 초상을 `Assets/Resources`로 옮긴다.
- **표정은 원화를 다시 그리지 않는다.** [pack_faces.py](ConceptArt/Story/pack_faces.py)가 원화의 몸, 머리, 얼굴 윤곽을 그대로 두고 눈, 눈썹(관리자는 입까지)만 얹는다. 고친 얼굴 조각은 `ConceptArt/Story/Masters/Expressions`에 있다. 전체를 새로 그리면 표정마다 얼굴형이 달라지므로, 새 표정도 이 방식으로 추가한다.
- 아카이브, 템포, 렌더, 코어는 `ConceptArt/Administrators`의 원화를 쓴다. 배경 지우기와 윤곽선은 `pack_faces.py`가 처리하고, 두께는 `OUT, IN`이다. 머리카락 사이에 흰 부분이 남으면 `HOLES`에 원화 좌표를 더하고, 틈에 떠 있는 조각은 `ERASE`에 더한다.
- 플래시만 아이의 그림체로 새로 그린 `ConceptArt/Story/Masters/Administrators/Flash.png`를 쓴다. 2026-12-30에 헬멧을 어깨에 멘 제시안 G(여유)로 바꿨고, 제시안은 `ConceptArt/Story/RedrawDesigns`에 있다. 기본 얼굴은 원화 그대로이고, 나머지 네 표정은 [gen_admin_faces.py](ConceptArt/Story/gen_admin_faces.py)가 얼굴 칸만 확대해 그린 뒤 `pack_faces.py`가 `AREA` 안에서 달라진 부분만 얹는다. `Flash_Worry`는 호들갑스러운 걱정, `Flash_Concern`은 차분한 걱정이다. 구출 장면 `cg_rescue`의 플래시는 머리를 묶지 않은 예전 모습이다.
- 나머지 네 명도 새 그림체로 그려 봤으나 사용자가 원화로 되돌렸다. 그 그림과 표정은 `ConceptArt/Story/AdminDesigns`에 보관만 한다.
- 슬픔, 결심, 분노는 `AI_Default`의 눈을 바탕으로 `pack_faces.py`의 `EYES`에 한 칸씩 적어 그린다. 윗눈꺼풀은 둥글게 흰자를 감싸야 하고 눈 밖으로 나오면 안 된다. 예전에는 눈꺼풀을 직선으로 그어 눈이 튀어나와 보였다.
- 렌더의 표정은 원화 도트를 4배로 확대해 그린 뒤 한 칸씩 색 하나로 되돌린다(`cells`). 가면 구멍의 윗선이 곧 속눈썹이다. 그 사이에 살색이 보이면 속눈썹이 두 겹으로 보인다.
- 아이의 웃는 얼굴은 프롤로그, 튜토리얼, 시나리오, 승리 화면 모두 `AI_Smile`을 쓴다. **`AI_Joy`는 앞으로도 쓰지 않는다**(2026-12-26 사용자 결정). 파일만 남아 있다.
- 아이의 표정은 `AI_Default`와 같은 552x480 도트다. 눈썹은 짧은 두 줄, 눈은 세로로 긴 모양에 하늘색 반사광, 눈 밑은 점 네 개로 그린다. 코는 짧은 선 하나이고 입은 옷깃에 가려 그리지 않는다. 고개가 기울어 있어 오른쪽 눈이 왼쪽 눈보다 약 8칸 높다.
- 시나리오 화면에서는 `StoryPlayer.Portrait`가 아이의 그림을 상반신으로 잘라 쓴다. 프롤로그와 튜토리얼은 원본 전체를 쓴다.
- 보스 초상은 새로 그리지 않고 `ConceptArt/Bosses`의 원화에서 배경과 머리카락 사이의 흰 부분을 지우고 얇은 남색 윤곽선을 둘렀다. 흰 부분이 남으면 `pack_story.py`의 `HOLES`에 원화 좌표를 더한다.
- 글꼴과 대화창 그림은 `Assets/Resources/Story/StoryStyle.asset`에서 한 번에 바꾼다.
- 기획서의 오탈자는 바로잡았고, 이름 자리 "OOO"는 "사용자"로 정했다. 확인이 필요한 내용은 [STORY_QUESTIONS.md](STORY_QUESTIONS.md)에 모았다.

<a id="tests"></a>
## 12. 통합 검사와 추가 수정

Unity 2022.3.62f3의 별도 프로젝트 복사본에서 Play Mode로 실행했다. 테스트 저장 경로와 스테이지 완료 키를 분리했다. 임시 검사용 스크립트와 수치 변경은 실제 게임 에셋에 넣지 않았다.

| 검사 항목 | 방법과 결과 |
|---|---|
| 지도와 일반 전투 | 각 챕터에서 3 → 1 → 6 → 2 → 5 → 4 순서로 선택했다. 버튼 중앙의 클릭 대상, 적 종류와 수, 첫 손패, 승리, 보상 3개, 선택 후 저장과 지도 복귀가 **24곳 모두 통과**했다. |
| 진행 복구와 해금 | 각 챕터에서 3곳을 완료한 뒤 저장 데이터를 다시 읽었다. 완료 버튼 비활성화와 6곳 완료 후 보스 해금, 1~4챕터 보스 씬 진입과 CPU 직접 진입을 확인했다. |
| 챕터 누적 효과 | RAM 누수 발생과 수집 최고치 20 이후 5 소비, 보스전 4장 드로우를 확인했다. GPU 과부하 6을 추가해 승리 후 프레임 드랍으로 전환되고 보스전까지 유지되는지 확인했다. |
| 행동 간격 | 30fps, 1배속에서 마지막 사격 포즈가 관측된 시점부터 측정했다. 일반전 1-2에서 발사 포즈 2회 후 남은 적의 첫 이동까지 **1.57초**, 루트킷의 첫 동작까지 **1.60초**였다. |
| 모션과 피해 | 아이 사격 7포즈와 피격 4포즈, 루트킷 9포즈를 확인했다. 16개 기술을 개별 호출해 대응 상태, 직접 피해 유무, 대기 복귀를 검사했다. 기본 발톱 10, 별도 조건이 없는 압축해제심화 20, 침투명령 10, 분신 기본 공격 10 피해도 확인했다. |
| 화면과 씬 종료 | 1280×720에서 지도와 전투를 캡처했다. 파편 수가 방어력을 덮는 문제, 보스 버튼 글자가 가장자리에 닿는 문제와 GPU 씬 종료 시 파괴된 BluescreenPanel을 호출하는 예외를 수정했다. 최종 검사에서 컴파일 오류와 실행 예외는 없었다. |

### 시나리오와 시전 모션을 넣은 뒤의 검사

별도 복사본에서 Windows 실행 파일을 빌드하고 1280×720으로 실행했다. 저장 데이터가 섞이지 않도록 제품 이름을 바꿨다.

| 검사 항목 | 방법과 결과 |
|---|---|
| 장면 25개 | 모든 줄을 끝까지 넘겼다. 빠진 그림과 예외가 없고, 끝난 뒤 게임 시간과 다음 단계가 정상으로 이어졌다. |
| 챕터 1~4 | 지도 진입, 중간 장면, 보스 조우, 보스전, 결말, 덱 구성, 다음 챕터 번호까지 확인했다. 지도에 다시 들어와도 본 장면은 반복되지 않는다. |
| 챕터 5 | 직접 진입, 코어 대사, 기습, 웨이브 4개, 관리자 합류, 후반 4단계, 엔딩, 클리어 창 순서를 확인했다. 웨이브의 적은 시험 코드로 제거했다. |
| 루트킷 시전 | 16개 기술과 분신을 하나씩 실행했다. 본체의 이동 거리는 모두 0이고, 공격 기술만 약 0.6초에 피해를 줬다. 남은 주문 그림은 없었다. |
| 새 게임 | 메인, 프롤로그, 튜토리얼, 덱 구성 순서와 두 번째 새 게임의 건너뛰기를 확인했다. 튜토리얼 내용은 아래의 자동 진행 빌드로 확인했다. |
| 특수 카드 6장 | 보스 5명에게 각각 사용했다. 보스가 규칙을 무시하고 사라지는 경우는 없었다. |
| 일반 전투 보상 | 챕터마다 한 곳씩 승리해 보상 창이 열리는지 확인했다. |

이 과정에서 기존 결함 네 가지를 고쳤다.

1. GPU 보스를 잡으면 5챕터로 가지 않고 게임이 끝났다. 다른 보스와 같은 클리어 경로를 쓰도록 바꿨다.
2. 집행자를 소환체보다 먼저 쓰러뜨리면 일반 보상이 열리고 챕터가 넘어가지 않았다. 보스 씬에서는 마지막 적이 누구든 보스 클리어로 처리한다.
3. `바이러스 박멸`이 보스의 무적과 단계 전환을 무시했다. 방어력만 무시하고 나머지는 각 보스의 `ApplyDamage`를 따르게 했다.
4. 즉시 발동 카드가 루트킷의 봉인과 카드 사용 금지, 렌더의 무료 코스트를 따르지 않았다. `UseInstantCard`에서 확인한다.

### 자동 진행 빌드

[AutoPlay.cs](Assets/AutoPlay/AutoPlay.cs)는 프롤로그부터 엔딩까지 스스로 넘기는 확인용 도구다. `AUTOPLAY` 기호를 켠 빌드에만 들어가므로 본 게임에는 영향을 주지 않는다. Unity 메뉴의 `FirewallGirl/자동 진행 빌드`를 누르면 `Builds/FirewallGirl_AutoPlay`에 실행 파일이 생긴다. 제품 이름이 달라 본 게임의 저장과 섞이지 않는다.

- 위쪽 막대에서 자동 진행, 배속, 장면 넘기기, 일반전 범위, 전투 보정, 시작 구간을 바꾼다. F1~F4는 각각 자동 진행, 배속, 장면 넘기기, 막대 숨기기다.
- 기본 설정에서는 챕터마다 일반전 한 곳만 싸우고 나머지는 완료 처리한다. 전투 보정은 매 턴 체력을 채우고 적의 체력을 덜어 낸다. 난이도를 볼 때는 보정을 끈다.
- `-from 0~6`, `-speed 배속`, `-shots 폴더`, `-quit` 인자로 구간별 검사를 돌릴 수 있다.

이 빌드로 처음부터 이어서 돌리다가 진행이 막히는 결함을 찾아 고쳤다.

1. 튜토리얼 첫 전투의 고정 손패가 삭제된 카드를 가리켜 손패가 비었다. 처음 시작한 플레이어는 더 진행할 수 없었다.
2. 4챕터 보스 씬에 `SequenceUIRegistrar`가 없어 "효과 적용" 버튼과 조합 안내가 작동하지 않았다.
3. 특수 카드로 플레이어 턴 중에 루트킷의 체력을 0으로 만들면 턴을 끝낼 수 없었다.
4. 집행자의 소환체와 튜토리얼 적의 예고 아이콘이 흰 네모로 나왔다. `EnemyStatus.prefab`에 기본 행동 이름을 넣었다.
5. 전투 첫 턴의 조합 안내에 `New Text`가 보였다.
6. 튜토리얼을 거친 뒤에는 적이 한 턴에 두 번 행동했다. `StatIconManager`가 같은 오브젝트의 `EnemyTurnManager`까지 다음 씬으로 넘긴 탓이다. 이제 씬마다 자기 아이콘 관리자를 쓴다. 이 오브젝트에 `DontDestroyOnLoad`를 다시 넣지 않는다.

**이전 검사의 범위**는 기능 연결과 모션이다. 일반전은 빠른 진행을 위해 테스트용 덱, 체력 1000, 공격력 최대 500과 배속을 사용했다. 챕터 사이에는 테스트 코드로 챕터를 바꿨다. 루트킷 기술별 호출은 모든 패턴의 자연 발생 확률이나 각 페이즈의 난이도를 증명하지 않는다. 기존 `UpDownMgr`의 미사용 애니메이션 변수 2개에 대한 CS0414 경고는 남아 있다.

<a id="next"></a>
## 13. 후속 작업과 변경 시 주의점

<a id="next-todo"></a>
### 다음에 이어서 할 작업

**개편 제안**: 스테이지 방식, 전투와 메인 화면 UI, 카드와 증강의 분석, 후보, 시안을 [DESIGN_PROPOSALS.md](DESIGN_PROPOSALS.md)에 모았다. 메인 화면(시작 메뉴), 전투 UI(유리 HUD), 스테이지 방식은 적용했다. 카드 24장과 증강 24개, 게임 오버 화면과 카드 이어받기도 적용했다.

전투 화면의 조합 칸은 [CombinationPanel.cs](Assets/Scenes/4.BattleScene/Scripts/UI/CombinationPanel.cs), 상태 칸은 [StatusChips.cs](Assets/Scenes/4.BattleScene/Scripts/UI/StatusChips.cs)가 그린다. 미리보기 값과 실제 적용은 `PlayerManager.CardDeltas` 하나를 함께 쓴다. 그림은 [hud_sprites.py](ConceptArt/UI/hud_sprites.py)로 만들고, 전투 씬 여섯 개와 튜토리얼이 같은 프리팹을 쓴다.

 작업 확인은 새 빌드를 만들지 않고 Unity 에디터에서 한다.

1. **소리 확인**: CC0 배경음 10곡과 효과음 25개, Codex로 작곡한 대화용 배경음 10곡을 넣었다. 새 10곡은 수치로만 검사했고 아직 아무도 들어 보지 않았다. 사람이 들어 보고 어울리지 않는 곡이나 음량을 고친다. 버튼, 피격, 회복, 강화와 약화, 보스 처치, 패배, 대사 소리는 연결만 했고 실제로 나는지 확인하지 않았다. 이전부터 있던 `sfx_alarm.wav`는 출처 기록이 없어 공개 전에 확인하거나 바꾼다. 출처와 바꾸는 방법은 [소리 문서](ConceptArt/Audio/README.md)에 있다.
2. **난이도 조정**: 증강을 얻는 횟수가 크게 줄었다. 확률은 `StageMap.AugmentChance`에서 고친다. 사람이 기본 덱으로 처음부터 끝까지 플레이하고 적과 루트킷의 수치를 고친다. 적이 두 번 행동하던 결함을 고쳤으므로 이전에 느낀 난이도와 다를 수 있다.
3. **그림 확인**: 빠진 손동작 자세, 프롤로그와 엔딩 그림의 분위기를 확인받는다. 자세한 내용은 [STORY_QUESTIONS.md](STORY_QUESTIONS.md)에 있다. 구출 장면 `cg_rescue`의 플래시를 새 모습에 맞춰 다시 그릴지도 정한다.
4. **번역 검수**: 네 언어 모두 초벌이다. 공개 전에 원어민 검수를 받는다. 타이틀 로고 그림은 모든 언어에서 한글이므로 언어별 로고를 새로 그릴지 정한다.
5. **필살기 조정**: "긴급 방수"의 피해, 코스트 감소, 게이지가 차는 속도는 첫 제안값이다. 직접 플레이해 보고 `PlayerUltimate.cs` 맨 위의 숫자를 고친다. 이름과 대사도 우선 정한 것이다.
6. **빌드**: `Builds/FirewallGirl`은 2026-12-28에 만든 것이라 번역, 새 그림, 새 음악, 12월 30일의 수정이 없다. 사용자가 요청하면 새로 만든다.

<a id="next-notes"></a>
### 변경 시 주의점

전투 리소스 목록은 [BossSprites.json](ConceptArt/BattleSprites/BossSprites.json)에 있다. `frameCount`는 원본 시트의 그림 수다. 실제로 재생하는 포즈는 아이의 `poseIndices`와 루트킷의 `poseCount`, 각 클립의 키를 확인한다.

1. **실제 난이도**를 확인하려면 메인 화면에서 새 게임을 시작해 기본 덱과 일반 배속으로 진행한다. 저체력 상태에서 보상 선택, 사망, 이어하기, 보스 승리 후 덱 구성과 다음 챕터 진입을 차례로 확인한다. 자동 검사는 챕터별로 나눠 진행했고 보스 체력은 시험 코드로 줄였다. 자동 진행 빌드는 처음부터 끝까지 이어서 돌지만 전투 보정을 쓴다. 사람이 끝까지 플레이한 기록은 아직 없다.
2. **일반 몬스터 외형**은 1~4챕터 13종과 프래그먼트 강화형을 전용 도트로 바꿨다. 만드는 방법과 `Pixels Per Unit`, `Flip X` 주의점은 [몬스터 그림 문서](ConceptArt/Monsters/README.md)에 있다. 일반전 24곳을 띄워 방향, 크기, 첫 턴, 프래그먼트 합체와 재분열을 확인했다.
3. **적 편성 변경**은 `Assets/Resources/Chapters/Chapter_0N.asset`에서 진행한다. 칸은 `encounters`의 번호로 편성을 고른다. `normalStageCount`와 `encounters` 길이를 일치시키고 한 편성에 적 3마리를 넘기지 않는다. 5챕터의 일반 스테이지 수는 0으로 유지한다.
4. **연출 회귀 검사**는 1-2에서 연속 사격, 3-2에서 파편 수와 방어력, 4챕터에서 보스 씬 종료, 5챕터에서 분신과 원거리 공격을 우선 확인한다. 일시정지 중 대기 시간이 흐르지 않는지도 확인한다.
5. **원본 관리**는 `AGENTS.md`에 따른다. 기준 원화와 파생 시트는 분리한다. Unity 리소스를 옮길 때는 참조 GUID가 바뀌지 않도록 `.meta`를 함께 보존한다. 기존 일부 스크립트는 한국어 레거시 인코딩이므로 파일 전체를 재인코딩하지 않도록 주의한다.

<a id="log-1225"></a>
## 14. 2026-12-25 작업 기록

<a id="log-story"></a>
### 전투와 시나리오

- 일반 스테이지 24곳과 루트킷 전투를 연결하고, 루트킷의 공격을 제자리에서 주문을 쓰는 모션으로 바꿨다. 자세한 구조는 [9절](#rootkit)에 있다.
- 챕터 1~5의 시나리오, 보스 전후 장면, 엔딩과 크레딧을 넣었다. 장면이 나오는 시점은 [10절](#story)에 있다.
- 주인공의 이름을 "사용자"로 정하고 제작진 명단을 넣었다. 시나리오 기획서 5편을 저장소에 올렸다.

<a id="log-prologue"></a>
### 프롤로그와 대화창

- 시나리오 대화창을 프롤로그와, 전투 중 짧은 대사를 튜토리얼과 비슷한 모양으로 맞췄다.
- 프롤로그 그림을 새로 그려 사용자의 모습 없이 컴퓨터 화면만 나오게 했다. 엔딩 배경도 여기에 맞췄다.
- 인물을 확대할 때 얼굴이 화면 위로 잘리던 문제와 그림 아래쪽이 대화창 옆에서 잘려 보이던 문제를 고쳤다.

<a id="log-autoplay"></a>
### 자동 진행 빌드와 결함 수정

- 프롤로그부터 엔딩까지 스스로 넘기는 확인용 빌드를 만들었다. 실행 파일은 `Builds/FirewallGirl_AutoPlay`에 있고 git에는 올리지 않는다.
- 이 빌드로 적의 이중 행동, 튜토리얼의 빈 손패, 루트킷전의 턴 멈춤을 포함한 결함 6가지를 찾아 고쳤다. 목록은 [12절](#tests)에 있다.

<a id="log-face"></a>
### 표정 교체

- 아이 표정 8장과 관리자 표정 15장을 원화의 얼굴형에 맞춰 다시 만들었다. [전체 표정](ConceptArt/Story/Expressions.png)에서 한눈에 비교할 수 있다. 만드는 방법은 [11절](#story-art)에 있다.
- 아이가 화면을 들여다보는 장면과 코어에게 칩을 받는 장면의 얼굴도 같은 기준으로 고쳤다.

<a id="log-dialog"></a>
### 대화창, 관리자 윤곽선, 1챕터 몬스터

- 대화창을 시스템 창 모양으로 바꾸고 크기를 줄였다. 프롤로그, 튜토리얼, 시나리오, 전투 중 대사에 모두 적용했다. 사용자의 대사에서는 이름 칸을 뺐다.
- 관리자 그림 20장에 아이처럼 굵은 남색 윤곽선을 넣고, 머리카락 사이와 외곽에 남은 흰 배경을 지웠다. 플래시는 대화 중 왼쪽을 본다.
- 트로이, 웜, 바이러스 파일, 에러코드를 도트로 새로 그렸다.
- 1챕터 전투 6곳에서 방향과 첫 턴을, 프롤로그와 튜토리얼, 장면 5개에서 대화창을 확인했다. 대사가 가장 긴 줄도 창 안에 들어간다.

<a id="log-motion"></a>
### 일반 몬스터 동작, 관리자 그림 교체

- 일반 몬스터 13종과 프래그먼트 강화형에 대기, 공격, 수비, 특수능력 동작을 넣었다. 만드는 방법과 자세 순서는 [몬스터 그림 문서](ConceptArt/Monsters/README.md)에 있다. 적의 수치와 효과는 바꾸지 않았다.
- 웜을 굴착 칠성장어로 바꿨다.
- 플래시를 아이의 그림체로 다시 그리고 활발한 성격에 맞는 표정 5장을 만들었다. 진지한 대사 4곳은 차분한 걱정 얼굴로 바꿨다. 나머지 관리자 4명은 원화를 유지한다.
- 아이의 슬픔, 결심, 분노, 놀람 표정을 고쳤다.
- 보스 초상 5장에 남은 흰 부분을 지우고 윤곽선을 넣었다. 관리자 윤곽선은 전보다 얇다.
- 일반전 1~4챕터를 네 턴씩 돌려 자세 전환, 제자리 복귀, 프래그먼트 합체와 재분열, 스로틀 과열을 확인했다. 자동 진행으로 1~5챕터 시작점에서 엔딩까지, 처음부터는 1챕터 끝까지 돌렸고 예외는 없었다.

<a id="log-commit"></a>
### 커밋과 검사 범위

| 커밋 | 내용 |
|---|---|
| `047521e` | 일반 스테이지 24곳, 루트킷 전투와 보스 돌진 모션 |
| `8d676d6` | 시나리오와 엔딩 진행, 루트킷 주문 시전 모션 |
| `dbf427c` | 챕터별 시나리오 기획서 |
| `3aefe0c` | 적 이중 행동, 튜토리얼 빈 손패, 루트킷 턴 멈춤 수정 |
| `acb1901` | 프롤로그 그림과 대화창 통일, 크레딧, 자동 진행 빌드 |
| `be014c0` | 아이와 관리자 표정을 원화 얼굴형에 맞춰 교체 |
| `03ca69c` | 아이의 웃는 얼굴을 `AI_Smile`로 통일 |
| `3c30732` | 2~4챕터 일반 몬스터 전용 그림 |
| `8f1372d` | 대화창 새 디자인, 관리자 윤곽선 정리, 1챕터 몬스터 도트 |
| `2b119ff` | 일반 몬스터 동작, 웜과 관리자 그림 교체, 아이 표정과 보스 초상 정리 |
| `2ec4aa6` | 관리자 4명을 원화로 복원, 플래시 표정 새 디자인 |

처음부터 엔딩까지 이어서 돌린 검사는 `acb1901`의 내용으로 마쳤다. 표정을 교체한 뒤에는 시작 구간을 나눠 돌리고 회귀 검사 9종을 다시 실행했다. `final` 검사의 FAIL 3건은 검사용 환경에서 이전부터 나오던 것이다. `2ec4aa6`에서는 관리자가 나오는 장면을 모두 재생해 표정 21장을 확인했고 예외는 없었다. 이때 전투 코드는 바뀌지 않아 전투 검사는 다시 하지 않았다. 사람이 직접 플레이한 확인은 하지 않았다.

<a id="log-1226"></a>
## 15. 2026-12-26 작업 기록

| 커밋 | 내용 |
|---|---|
| `c4eed48` | 겹친 적은 더 아래에 선 쪽을 앞에 그린다 |
| `b3151f0` | 언렌더드 분신 패턴에서 본체를 감추고 분신 5기만 표시 |
| `5424212` | 튜토리얼 웜을 85%로 줄여 화면 끝에서 잘리지 않게 변경 |
| `dd6a541` | 획득한 증강을 지도 화면에서도 표시 |
| `f8b9d3f` | CC0 배경음 11곡과 효과음 25개, 음량 저장 |
| `4c4d864` | 언렌더드 분신 패턴의 본체를 노란색 대신 높은 채도로 표시 |

- 분신 패턴의 첫 안내 문구를 "한 명만 색이 더 선명한 것 같아요!"로 바꿨다.
- 소리는 장면별 배경음, 음량 슬라이더, 전투 한 판의 효과음을 에디터에서 확인했다. 2·4챕터 보스전의 배경음은 따로 돌리지 않았다.
- 분신 표시는 1~3페이즈마다 본체 위치를 6번씩 옮기며 한 기만 채도가 높은지 확인했다. 예외는 없었다.

<a id="log-1228"></a>
## 16. 2026-12-28 작업 기록

- 3챕터 일반 몬스터에 디코이를 추가했다. 규칙은 [5절](#rules)의 3 RAM에 있다.
- 프로젝트 복사본에서 확인했다. 지도 5000장에서 첫 선택지가 모두 1번 편성이었고, 3-1과 3-6 편성의 전투에서 행동, 열기 상한, 피해, 처치, 보상 창을 검사했다. 첫 승리 뒤 `3_Map1` 장면까지 이어졌고 예외는 없었다. 난이도는 사람이 확인해야 한다.
- 사용자가 대사집에 적은 대사 34줄과 메모 2개를 반영했다. `3_Map1`의 플래시 대사는 회색 회상으로, `4_Enter`의 GPU 구역 진입은 암전 뒤 이동으로 보여 준다. 대사 456줄이 모두 대화창 안에 들어가는 것을 확인했다.

### 다국어 지원

- 영어, 일본어, 중국어 간체, 중국어 번체 번역 1,168개를 `Assets/Resources/Localization/Strings.csv`에 넣었다. 한국어 원문이 열쇠이고, 고치는 방법은 `ConceptArt/Localization/README.md`에 적었다.
- 처음 실행하면 PC 언어를 따른다. 설정 창의 언어 줄과 작업 표시줄 시계 옆의 목록에서 바꿀 수 있고, 고른 언어는 저장된다. 두 자리는 `LanguagePicker.cs`가 실행할 때 만든다.
- 프로젝트 복사본을 빌드해 다섯 언어로 메뉴, 덱, 지도, 전투, 보상, 보스, 게임 오버 화면과 대사 456줄을 검사했다. 남은 한글(제작진 이름 제외)과 빠진 글자는 0건이다.
- 번역은 초벌이며 원어민 검수 전이다. 타이틀 로고는 한국어로 남아 있고, 제작진 이름은 사용자 결정으로 한글을 유지한다.

<a id="log-1230"></a>
## 17. 2026-12-30 작업 기록

- 게임 오버 화면의 아이를 무릎 꿇고 두 손을 짚은 자세로 바꿨다.
- 플래시의 기본 그림을 헬멧을 어깨에 멘 자세로 바꾸고 표정 4장을 여기에 맞춰 다시 만들었다.
- 제시안 7장과 비교 그림은 `ConceptArt/Story/RedrawDesigns`에 있다. 그리는 스크립트는 `gen_redraw.py`, 비교 그림은 `redraw_compare.py`다.

### 플레이 점검에서 나온 문제

- **튜토리얼 카드 창**: 대사가 나올 때 열려 있던 카드 창을 닫는다. 카드를 처음 눌렀을 때의 설명은 창을 보며 읽어야 하므로 대사가 끝날 때 닫고, 그동안 창은 눌리지 않는다. 카드가 사라지면 그 카드의 창도 함께 사라진다.
- **긴급 정리**: 조합에 담은 카드는 버리지 않는다. 새로 뽑은 뒤에도 담긴 카드를 적용하거나 뺄 수 있다. 전에는 버려진 카드가 조합 칸에 이름만 남아 적용도 취소도 되지 않았다. 튜토리얼의 조합 단계에서도 칸을 눌러 뺄 수 있다.
- **체력 35/83**: 프리팹에 적힌 예시 글자였다. 체력 막대가 첫 턴 갱신보다 늦게 준비되면 그대로 남았으므로, 준비되는 즉시 실제 값을 쓴다. 일반 전투와 보스 씬 5개에서 재현하고 고친 것을 확인했다.
- **이어하기**: 마지막으로 이긴 전투를 기준으로 바꿨다. 규칙은 [6절](#save)에 있다.
- **증강**: 보스가 아닌 칸은 확률로만 준다. 규칙은 [2절](#map)에 있다.
- **배경음**: 대화 장면 전체에 한 곡만 나오던 것을 장면과 대사의 분위기에 따라 바뀌게 했다.
- **언어**: 상태 아이콘 설명에 카드와 증강 이름이 한국어로 남던 것, 저장 안내 문구가 언어를 바꿔도 그대로이던 것, 타이틀의 "Press the any button"을 고쳤다. 카드 48장, 증강 28개, 적 16종과 보스 5명의 설명을 영어, 일본어, 중국어 간체로 모두 띄워 한국어가 남지 않은 것을 확인했다. 타이틀 로고 그림은 그대로다. 에디터에서 Play로 바로 연 첫 장면은 `sceneLoaded`를 거치지 않아 시작 메뉴가 번역되지 않았으므로, `Loc.ApplyFirst`가 첫 장면에도 번역을 붙인다. 이 프로젝트는 Play 때 장면을 다시 불러오지 않는 설정이라, 첫 장면을 검사할 때는 `LoadScene`을 거치지 않고 확인해야 한다.

<a id="log-1231"></a>
## 18. 2026-12-31 작업 기록

- 대사집 219행(`5_Ending-65`, 렌더의 편지)의 수정 대사를 반영했다. 게임과는 말줄임표만 달라 번역문은 그대로 두고 번역표의 원문만 맞췄다. `check.py`의 문제는 0개다.
- 튜토리얼의 강조 상자와 대화창 기준 위치를 실제 전투 UI에 맞췄다. 전에는 `TutorialPositions`의 고정 좌표를 써서 HUD 개편 뒤 어긋났고, 16:9가 아닌 화면에서는 크게 벗어났다. 이제 `TutorialManager.LateUpdate`가 체력, 공격력, 방어력, 코스트, 손패의 위치를 매 프레임 옮기고, 증강을 고를 때는 화면 전체가 아니라 세 줄을 강조한다. 전투 UI의 오브젝트 이름(`PlayerHP`, `PlayerAttackPower`, `PlayerDefense`, `PlayerCost`)을 바꾸면 함께 고친다.
- 복사본에서 1920×1080과 1280×800으로 튜토리얼을 끝까지 돌려 강조 위치를 확인했다. 예외는 없었다.
- 덱 구성 화면의 제시안 세 가지를 그렸고, 사용자가 C안에 B안의 속성별 장수를 더하기로 정했다. 비교는 [DESIGN_PROPOSALS.md](DESIGN_PROPOSALS.md)의 마지막 절에 있다.
- 덱 구성 화면을 새로 만들었다. `DeckScreen.cs`가 창을, `DeckTile.cs`가 카드 한 칸을 실행할 때 그리고, 고르기와 저장은 `DeckManager.cs`가 맡는다. 덱 구성 씬과 튜토리얼이 같은 코드를 쓴다. 카드는 속성, 코스트 순서로 놓고 지난 게임에서 가져온 카드는 맨 앞에 둔다. `CardController`에 있던 예전 덱 구성 코드는 지웠다.
- 복사본에서 다섯 언어(1920×1080)와 1280×800, 1680×720을 검사했다. 실제 클릭으로 넣기, 빼기, 열한 번째 거절, 속성 탭, 저장 순서, 챕터 이어받기, 카드 48장 스크롤을 확인했고 넘치는 글자와 예외는 없었다. 튜토리얼도 끝까지 돌렸다.
- 코스트를 시작 바 오른쪽 끝, 윈도우 시계 자리로 되돌리고 배터리 칸 다섯 개와 숫자 `2/5`로 보여 준다. 사용자가 C안을 골랐다. 지금 코스트가 5를 넘으면 찬 칸 위에 왼쪽부터 초록색을, 10을 넘으면 더 밝은 초록색을 덧입힌다. `CostUI.cs`가 화면 오른쪽 아래를 기준으로 자리를 잡아 화면 비율이 달라도 시작 바를 벗어나지 않는다.
- 설정 창에 화면 모드(전체 화면, 창 모드)와 해상도 줄을 더했다. `GameScreen.cs`가 맡고 1280×720, 1600×900, 1920×1080, 2560×1440, 3840×2160 가운데 모니터에 들어가는 것만 고를 수 있다. 처음에는 전체 화면에 가장 큰 크기로 켜진다. Alt+Enter로 바꾼 것도 저장한다. 실행 인자 `-screen-width`를 주면 저장된 값 대신 그 크기로 켜진다.
- 창 테두리를 끌어 크기를 바꾸는 기능은 본 게임에는 원래 없었고, 자동 진행 빌드에만 켜져 있어 껐다. 에디터의 Game 창 크기는 게임이 막을 수 없으므로 Full HD로 두고 본다.
- 아이의 필살기 "긴급 방수"를 넣었다. 사용자가 게이지 방식과 사선 띠 컷씬을 골랐다.
  - 규칙은 `PlayerUltimate.cs`에 있다. 조합한 카드 한 장마다 5, 배율이 1.5배 이상이면 5, 적을 쓰러뜨리면 5씩 차고 100이 되면 쓸 수 있다. 가짜 카드가 섞여 무효가 된 조합은 세지 않는다. 모든 적에게 방어력을 무시하고 `10 + 공격력의 2배` 피해를 주고, 다음 턴 코스트가 2 줄어든다. 코스트와 조합 횟수는 쓰지 않고 턴도 끝나지 않는다. 코스트 감소는 그 전투에서만 이어진다.
  - 게이지는 전투가 끝나도 남고 `PlayerSaveData.ultimateCharge`로 저장한다. 챕터가 바뀌거나 새 게임을 시작하면 0이다. 이 칸이 없는 예전 저장은 0으로 읽는다.
  - 보스가 피해를 받지 않는 동안에도 버튼을 잠그거나 알려 주지 않는다(사용자 결정). 피해는 각 적의 `ApplyDamage`를 거치므로 무적, 페이즈, 반사 규칙이 그대로 적용된다. 언렌더드의 블루스크린은 평소 공격처럼 막는다.
  - 버튼은 `UltimateButton.cs`, 컷씬은 `UltimateCutscene.cs`가 그린다. 그림은 메인 화면 오른쪽과 같은 파일인 `Characters/AI_Transform`이고, 섬광은 아이의 사격 이펙트를 쓴다. 컷씬 동안 전투 시간이 멈춰 루트킷의 제한 시간도 줄지 않는다. 클릭, 스페이스, Enter, Esc로 건너뛴다. 튜토리얼에는 나오지 않는다.
  - 언렌더드의 블루스크린이 5초 뒤 턴을 끝내는 순간 필살기가 진행 중이면 턴 종료가 무시될 수 있어, 필살기가 끝나기를 기다렸다가 넘긴다.
  - 복사본에서 일반전, 보스전 다섯 개, 다섯 언어, 1280×800, 튜토리얼을 검사했다. 실제 조합으로 차는 양, 피해, 무적 상태, 코스트 감소와 회복, 건너뛰기, 저장, 승리와 보상을 확인했고 예외는 없었다. 보스의 무적 상태와 남은 체력은 시험 코드로 만들었다. 자동 진행에서는 일곱 턴 만에 한 번 찼는데, 한 번만 잰 값이다. 3챕터 보스는 원래 플레이어의 공격으로 쓰러지지 않으므로 필살기로도 끝나지 않는다.
- 공격할 적을 고를 수 있다. 플레이어 턴에 적을 누르면 다음 행동 아이콘 왼쪽에 체크 표시가 붙고, 턴을 끝내면 그 적을 먼저 공격한다. 남은 피해는 다시 앞쪽 적부터 받는다. 다시 누르면 취소되고, 고른 적은 쓰러질 때까지 다음 턴에도 이어진다. 가리키기만 하면 체크가 흐리게 보인다.
  - 순서는 `PlayerTarget.cs`, 누르기와 표시는 `TargetMark.cs`가 맡는다. 카드나 창에 가려진 적은 고르지 않고, 언렌더드의 분신을 맞히는 클릭과 겹치지 않는다. 튜토리얼에서는 고를 수 없다.
  - 적 한 명에게 쓰는 카드(검역 격리, 정밀 치료, 포트 차단)도 고른 적에게 쓰인다. 고르지 않았거나 고른 적이 쓰러지면 맨 앞 적이다(2027-01-01 변경, `PlayerSkills.cs`의 `Aimed()`). 증강 "전염성 백신"도 쓰러진 적의 검역을 고른 적에게 옮긴다(19절). 복사본의 1챕터 전투(적 세 마리)에서 고르기, 취소, 조합 도중 쓰러짐, 턴 진행을 확인했고, 다섯 언어의 카드 창과 1챕터 안내 문구가 칸을 넘지 않는다.
- 다음 행동 아이콘을 모두 새로 그렸다: 공격, 방어, 강화, 약화, 준비, 폭발. 언렌더드의 기절은 빈 흰 원이었는데 블루스크린 아이콘을 새로 만들어 오버클럭과 함께 쓴다. `ConceptArt/UI/action_icons.py`가 30칸 도트로 그리고 화면에는 60칸으로 나온다. 체력 바 아래의 상태 칸도 같은 그림을 쓴다. 공격력과 방어력 수치의 그림은 원래 디자인 그대로다.
- 아이의 `AI_Angry`, `AI_Determined`, `AI_Sad`의 눈과 렌더의 `Render_Shy`, `Render_Smile`, `Render_Unmask`를 다시 그렸다. 자세한 방법은 11절에 있다.
  - 복사본에서 챕터 1~5의 일반전과 보스전, 1280×800, 영어, 튜토리얼, 자동 진행을 검사했다. 기본 순서, 고른 적 먼저, 넘친 피해, 취소, 적 턴과 일시 정지, 루트킷 웨이브, 언렌더드 분신을 확인했고 예외는 없었다. 마우스 입력은 시험 코드로 넣었다.

<a id="log-0101"></a>
## 19. 2027-01-01 작업 기록

- 증강 "전염성 백신"이 쓰러진 적의 검역을 고른 적에게 옮긴다. 고르지 않았거나 고른 적이 쓰러졌으면 맨 앞 적이다. 고른 적이 다음 턴에도 이어지는 것은 사용자가 그대로 두기로 정했다.
- 카드 정보가 "긴급 방수" 칸과 겹치면 그 칸 위로 올라가고 맨 앞에 그려진다. `PlayerCard.LiftHover()`가 두 칸의 위치를 비교하므로 지금은 첫 번째 카드만 해당한다.
- 모든 일반 몬스터와 보스가 처치될 때 맞고, 무너지고, 쓰러지는 세 자세로 넘어진 뒤 사라진다. `EnemyFall.cs`가 재생하고 그림은 `Resources/Fall`에 있다. 만드는 방법은 `ConceptArt/Monsters/README.md`에 있다. 폭탄의 자폭과 `NULL`의 가짜 죽음에는 나오지 않는다. 보스를 이긴 뒤 보상 창까지의 시간은 0.8초에서 1.4초로 늘렸다.
- 오버클럭, 언렌더드, 루트킷은 죽은 뒤에도 체력 바가 남을 수 있어 쓰러지는 순간 숨긴다.
- 집행자.ZIP의 자리를 오른쪽으로 옮겼다. 압축풀기로 나온 몬스터가 크면 혼자 나온 일반 몬스터 크기까지 줄인다. 모든 전투에서 더 아래에 선 적의 상태 UI를 앞에 그리고, 체력 바가 작업 표시줄 뒤로 내려가지 않는다.
- 집행자.ZIP의 페이즈는 체력이 50%와 25% 이하가 되는 순간 바뀐다. 전에는 적 턴이 끝날 때만 확인했고 바뀌어도 보이는 변화가 없었다. 이제 모션, 화면 흔들림, 소리가 나오고 다음 행동도 새로 고른다. 페이즈 2에 들어가 두 턴 쉬던 규칙은 사용자 요청으로 없앴다. 들어간 직후부터 공격, 소환, 회복 가운데 하나를 한다.
- 복사본에서 페이즈 전환(카드 피해, 사격, 한 번에 25% 이하), 소환 UI, 검역 옮기기, 일반 몬스터 14종과 보스 5명의 쓰러짐, 승리와 보상, 카드 정보 창을 검사했고 예외는 없었다. 피해와 소환, 2~5챕터 보스의 죽음은 시험 코드로 일으켰다. 처음부터 끝까지 직접 플레이하지는 않았다.
- 집행자.ZIP의 페이즈 2는 코트를 잠근 집행관, 페이즈 3은 지퍼가 터져 쏟아져 나온 본체로 바뀐다. 사용자가 A안을 골랐다. 모습마다 변신, 대기, 돌진, 피격, 기술 두 가지, 쓰러짐이 따로 있다. 한 번에 25% 이하로 떨어지면 페이즈 3으로 바로 변신한다. 모션 중에 체력 바가 아래로 밀리던 것도 고쳤다. 만드는 방법은 `ConceptArt/BattleSprites/README.md`에 있다.
  - 복사본에서 모든 상태의 재생, 변신 순서, 타격과 피해, 연속 변신, 공격 도중의 변신, 쓰러짐과 보상을 검사했다. 페이즈 3은 턴 종료로 적 턴까지 돌렸고 나머지 행동과 피해는 시험 코드로 일으켰다.
