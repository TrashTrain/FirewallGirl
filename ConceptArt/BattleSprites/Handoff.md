# 작업 정리와 이어하기

2026-12-16 기준이다. 보스와 아이의 전투 애니메이션 작업은 여기서 일단락했다.

## 끝난 일

- 집행자, 망각, 오버클럭, 언렌더드 네 형태의 공격, 피격, 행동 모션
- 아이의 제자리 사격과 피격 모션
- 오버클럭 본체와 분신의 위치, 크기 조정

모션은 모두 16프레임이다. 새로 만든 것은 45종이고 오버클럭 공격은 기존 시트를 쓴다.

## 다음에 할 일

1. 에디터에서 1~4스테이지를 처음부터 끝까지 플레이하며 움직임과 턴 길이를 확인한다. 자동 검사는 복사본에서 행동별로만 했다.
2. 튜토리얼, 일반 전투, 빌드를 확인한다.
3. [결정 사항](Decisions.md)의 "먼저 확인할 것" 네 가지를 유지할지 정한다.
4. 루트킷 기획이 정해지면 공격, 피격, 행동 모션을 만든다. 지금 루트킷은 집행자와 같은 `BossZipp.cs`를 쓴다. Animator에 `BossAttack`, `Hit`, `Summon`, `Compress`, `Reform`, `Drain` 상태를 추가하면 코드 수정 없이 재생된다.

## 문서

| 문서 | 내용 |
|---|---|
| [README.md](README.md) | 시트 사양, 모션 목록, 재생 방식 |
| [BossActions.md](BossActions.md) | 보스 행동별 효과와 연결된 모션 |
| [Ai.md](Ai.md) | 아이의 대기, 사격, 피격 |
| [Decisions.md](Decisions.md) | 정한 내용, 바꾸는 방법, 검증 범위 |
| [MotionPrompts.md](MotionPrompts.md) | 그림 제작 문구 |

## 커밋에서 뺀 파일

아래 파일은 애니메이션 작업과 관련이 없어 커밋하지 않고 작업 폴더에 그대로 두었다.

- `Assets/Scenes/1.MainScene/Image/image.png` 삭제: 씬 세 곳(`InGameScene`, `EnemyTest`, `6.BattleSceneMerge/BattleScene`)이 아직 이 이미지를 참조한다. 삭제를 커밋하면 이미지가 빠진다.
- `Assets/TextMesh Pro/Fonts/NanumGothic SDF.asset`: 에디터가 글자를 추가하며 바뀐 33MB 폰트 파일이다.
- `.시나리오기획서`: 기획 PDF다. 저장소에 올릴지 정해지지 않았다.
