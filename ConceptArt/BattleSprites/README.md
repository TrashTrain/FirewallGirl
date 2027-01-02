# 방화벽 소녀 보스 전투 도트

[최신 전투 인수인계](../../STAGE_COMBAT_HANDOFF.md) · [아이와 루트킷](Preview/RootkitPatterns.gif) · [이전 사격](Preview/Ai_Pulse.gif) · [이전 슬로 모션과 방어](Preview/Ai_Pulse_Slow.gif) · [크기 비교](Preview/BossScale.png) · [리소스와 조정 방법](Ai.md)

[버프와 디버프 12종](BossStatus.md) · [강화와 회복](Preview/BossBuff.gif) · [약화](Preview/BossDebuff.gif) · [언렌더드](Preview/GPUCast.gif)

> [집행자·망각·언렌더드](BossRush.md)와 [오버클럭·분신](OverclockFlare.md)의 현재 기본 공격은 전신 12포즈와 명중 효과 6장을 사용한다.

[8종 대기 동작 미리 보기](Preview/BossIdle.gif) · [교체 전 기본 공격](Preview/BossCounters.gif) · [명중과 방어](Preview/CombatImpact.gif) · [이전 모션별 미리 보기](Preview/Motion) · [작업 정리와 이어하기](Handoff.md)

- 기준 원화는 `ConceptArt/ArtReferences.json`에 등록되어 있다. `BossSprites.json`은 기준 원화와 파생 파일을 연결한다. 경로는 프로젝트 루트 기준이다.
- `Masters`에는 내장 이미지 생성 도구로 그린 좌향 도트를 원본 해상도로 보관한다. 전투용 기본 이미지는 [Enemy/Image/Boss](../../Assets/Scenes/4.Enemy/Enemy/Image/Boss)에, 대기 시트와 클립은 [Animation/Boss](../../Assets/Scenes/4.Enemy/Animation/Boss)에 있다.
- `*_Left.png`는 투명 배경의 160×160 스프라이트다. `*_Idle.png`는 640×640 시트다. 왼쪽 위부터 오른쪽으로 한 줄씩 00~15를 읽는다.
- 대기 클립은 10fps로 1.6초 동안 반복한다. 모든 셀의 피벗은 정중앙이다. Unity 임포트 설정은 100 PPU, Point, Full Rect, 압축과 밉맵 끄기다.
- `*_Idle.anim`은 Animator가 있는 오브젝트 자체의 SpriteRenderer에 적용된다. 보스 5종과 분신 2종의 프리팹에 연결했다. 언렌더드는 페이즈별로 대기 클립이 바뀐다. [씬 구성과 배경](../Stages/README.md)에서 적용 범위를 확인할 수 있다.
- 다른 Unity 프로젝트로 옮길 때는 위 두 `Boss` 폴더와 각 폴더 및 파일의 `.meta`를 함께 복사한다. 미리 보기 GIF의 배경색은 PNG에 포함되지 않는다.

| 구역 | 파일 접두어 | 대기 동작 |
|---|---|---|
| HDD | Zipp | 부유하는 폴더와 늘어진 팔, 두 갈래 지퍼 자락 |
| SSD | Null | 소용돌이와 데이터 흡수, 양팔 움직임 |
| RAM | Overclock | 불씨 상승, RAM 계기판 점등, 코트 자락 |
| GPU | UnrenderedRender | 곱슬머리와 한쪽 팔의 흔들림, 픽셀 파편 |
| GPU | UnrenderedRhino | 발을 고정한 채 숨을 쉬고 뿔과 꼬리를 움직임 |
| GPU | UnrenderedTiger | 낮은 자세로 호흡하며 꼬리를 흔듦 |
| GPU | UnrenderedGorilla | 주먹으로 몸을 지탱하고 어깨를 들썩임 |
| CPU | RootkitZero | 네 상징과 망토, 케이블의 흔들림 |

Unity 2022.3.62f3 별도 검증 프로젝트에서 시트마다 16개 슬라이스와 클립의 SpriteRenderer 참조를 검사했다. 각 클립을 Animator와 AnimationClipPlayable로 두 주기 재생해 총 256개 시점에서 표시된 스프라이트를 확인했다.

## 공격, 피격, 행동 모션

[집행자와 망각](Preview/DiskRush.gif) · [오버클럭](Preview/Overclock_Flare.gif) · [언렌더드](Preview/UnrenderedRush.gif) · [현재 전투 모션](Handoff.md)

아래 표는 초기 제작 시트의 규격이다. 새 버프와 디버프 12종은 6장씩 재생한다. 나머지 제자리 행동과 피격은 기존 시트에서 포즈를 골라 재생한다.

| 시트 | 크기 | 셀 | 배열 |
|---|---|---|---|
| 새 모션 45종 | 2048×320 | 256×160 | 8열 2행 |
| `Overclock_Attack` | 1664×320 | 208×160 | 8열 2행 |

셀 크기가 달라도 높이와 중앙 피벗, 100 PPU가 대기 시트와 같아서 그림 위치는 어긋나지 않는다.

| 대상 | 공격 | 피격 | 행동 |
|---|---|---|---|
| 집행자 `Zipp` | Attack | Hit | Summon, Compress, Reform, Drain |
| 집행자 페이즈 2 `ZippCoat` | Attack | Hit | Enter, Summon, Compress |
| 집행자 페이즈 3 `ZippOpen` | Attack | Hit | Enter, Drain, Reform |
| 망각 `Null` | Attack | Hit | Guard, Wave, Absorb, Desperate, Destruct |
| 오버클럭과 분신 `Overclock` | Attack | Hit | Summon, Heat, Stun, Enhance, Overheat, Explode, Rampage, Reignite |
| 인간형 `UnrenderedRender` | Attack | Hit | Chaos, Collapse, Copy |
| 코뿔소형 `UnrenderedRhino` | Attack | Hit | Overheat, Cooling, Layer |
| 호랑이형 `UnrenderedTiger` | Attack | Hit | Bluescreen, Restore, Fake, Fall |
| 고릴라형 `UnrenderedGorilla` | Attack | Hit | Recover, Stun, Fall |
| 루트킷과 분신 `RootkitZero` | Cast, Crush, Infect (제자리 시전) | Hit | Puppet, Guard |
| 아이 `Ai` | Attack | Hit | |

어떤 행동에서 어떤 모션이 나오는지는 [보스 행동 목록](BossActions.md)에 있다. 아이의 모션은 [Ai.md](Ai.md)에서 설명한다.

### 재생 방식

- [Virus.cs](../../Assets/Scenes/4.Enemy/Scripts/VirusData/Virus.cs)의 `CoMotionWindup`이 제자리 행동의 전반부를 재생하고, 효과를 적용한 뒤 `CoMotionRecover`가 나머지를 재생한다.
- Animator 상태 이름은 `Hit`, `Summon`처럼 모션 이름과 같고, 공격만 `BossAttack`이다. 언렌더드는 `Phase1Hit`처럼 페이즈 번호를 붙인다. 루트킷은 BossAttack에 Cast 클립을 연결하며 Crush, Infect, Puppet, Guard, Hit는 해당 이름의 상태를 사용한다.
- 직접 공격은 제자리 준비 0.18~0.26초, 돌진 0.10~0.15초 뒤에 도착해서 0.13~0.20초 동안 치켜들고 타격한다. 타격 후 아이 앞에서 동작을 마무리하고 원래 자리로 즉시 돌아간다.
- 직접 공격으로 체력이 줄면 화면 흔들림과 붉은 가장자리가 함께 나온다. 가짜 공격에는 나오지 않는다.
- 타격 거리와 궤적은 [BossStrike.cs](../../Assets/Scenes/4.Enemy/Scripts/VirusData/BossStrike.cs)에서 형태별로 조절한다.
- 피격 모션 중에는 보스의 다음 행동을 미룬다.

### 다시 만들거나 추가하기

원본 시트는 `Masters/Attack`과 `Masters/Motion`, 문구는 [MotionPrompts.md](MotionPrompts.md)에 있다. [Tools](Tools)에는 이번에 쓴 생성(`gen.py`), 변환(`pack.py`), 흔들림 측정과 보정(`stab.py`) 스크립트를 참고용으로 보관했다. 작업 폴더 경로에 맞춰 쓴 것이라 그대로 실행되지는 않는다. [BossSprites.json](BossSprites.json)의 `motions`에는 모션별 파일 경로가 있다.

## 집행자.ZIP의 페이즈별 모습

[미리보기](Preview/ZippForms.gif) · 자세 모음 [페이즈 2](Preview/ZippCoat.png) · [페이즈 3](Preview/ZippOpen.png)

기준 그림은 `ConceptArt/Bosses/ZippPhases/A.png`다. 프로젝트 루트에서 차례로 실행한다.

1. `Tools/zipp_forms_base.py`: 기준 그림을 160x160 대기 도트로 줄인다.
2. `Tools/gen_zipp_forms.py [이름_시트...]`: 돌진, 기술, 변신·피격·쓰러짐 원본을 `Masters/ZippForms`에 그린다.
3. `Tools/pack_zipp_forms.py`: 도트 시트, 대기 모션, 클립, `Zipp.controller`의 `Phase2*`, `Phase3*` 상태를 만든다. 다시 실행해도 GUID는 같다.

모습은 `BossZipp.CoPhaseShift`가 바꾼다. 타격점은 `BossStrike.ZipCoat`와 `BossStrike.ZipOpen`에 있고, 변환할 때 출력되는 "타격 끝" 좌표에 맞춘다.

## 타격 직전 스미어

[전체 그림](Preview/Smear/Smear_Frames.png) · [보스](Preview/Smear/Smear_Boss.gif) · [일반 몬스터](Preview/Smear/Smear_Mob.gif)

적은 돌진 자세로 다가와 아이 앞에서 멈춰 치켜든 뒤, 파고드는 0.06초(`BossStrike.Slash`) 동안 늘어난 그림 한 장을 보여 주고 타격한다. 흐림 없이 단색 도트로만 그린다.

| 세기 | 대상 | 모양 |
|---|---|---|
| 크게 | 집행자 세 모습, 망각, 오버클럭(분신과 디코이 포함), 언렌더드 인간형·호랑이·고릴라, 에러코드, 프래그먼트 강화형, 랜섬웨어, RAM 누수, VRAM 버퍼 | 손이나 날이 지나온 궤적 |
| 약하게 | 코뿔소, 트로이, 웜, 메모리 누수, SSD 루트킷, 프래그먼트, 버퍼 오버플로, 쿨러팬, 스로틀 | 몸 뒤로 끌리는 짧은 줄 |
| 없음 | 아이의 사격, 루트킷의 주문, 바이러스 파일의 자폭, 고릴라형의 리소스 회수 | |

프로젝트 루트에서 `Tools/pack_smear.py`를 실행하면 `Assets/Scenes/4.Enemy/Animation/Smear`에 그림을 만들고 연결한다. Pillow와 NumPy가 필요하다. 크기와 색은 `Tools/smear.py`의 `SMEAR`에서 고친다.

- 보스는 돌진 클립의 06번 자리에, 일반 몬스터는 `MobMotion`의 `poses` 맨 뒤(`Pose.Smear`)에 들어간다.
- `pack_motion.py`나 `pack_zipp_forms.py`를 다시 실행하면 연결이 지워진다. 그 뒤에 `pack_smear.py`를 한 번 더 실행한다.
- 잔상은 돌진하는 동안에만 생긴다.
- 출발 전 준비 그림과 도착해서 치켜드는 그림은 `pack_smear.py`의 `POSES`에서 고른다.
