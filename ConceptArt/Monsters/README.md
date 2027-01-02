# 일반 몬스터 전투 도트

1~4챕터 일반 몬스터 13종과 프래그먼트 강화형의 그림이다. 각 챕터 보스의 색과 도트 방식을 따르고 모두 왼쪽을 본다. [전체 그림](Preview.png), [전체 동작](Motion.png)

| 몬스터 | 챕터 | 모습 |
|---|---|---|
| Troy | 1 | 바퀴 달린 목마. 옆구리의 문틈에서 눈이 빛나고 압축 파일처럼 지퍼가 달렸다 |
| Worm | 1 | 굴착기 이빨이 둥글게 돋은 칠성장어. 마디마다 감염된 폴더가 박혀 있다 |
| BombVirus | 1 | 사슬로 묶인 폭탄. 등에 붉은 결정이 돋았다 (바이러스 파일) |
| ErrorVirus | 1 | 금 간 가면을 쓴 망토 유령. 데이터는 `DebuffVirus.asset`이다 (에러코드) |
| MemoryLeak | 2 | 금이 간 메모리 칩 벌레. 등에서 데이터가 새고 에너지 셀을 갉아먹는다 |
| SsdRootkit | 2 | 방패 같은 껍질과 관통용 드릴 뿔, 뿌리 다리 |
| Ransomware | 2 | 열쇠 구멍이 눈인 자물쇠. 한 손을 내밀고 묶인 폴더를 끈다 |
| RamLeak | 3 | 주황색 액체가 새는 부서진 RAM 해파리 |
| Fragment | 3 | 작은 RAM 파편. 남은 파편 수만큼 겹쳐 표시한다 |
| FragmentEnhanced | 3 | 파편이 합쳐진 골렘 |
| BufferOverflow | 3 | 배에 에너지가 넘치는 두꺼비 |
| CoolerFan | 4 | 등껍질이 냉각팬인 거북 |
| VramBuffer | 4 | 메모리 칸이 차오르는 칩 골렘 |
| HeatThrottle | 4 | 방열판 등이 달아오른 도마뱀 |

## 다시 만들기

프로젝트 루트에서 실행한다. Pillow, NumPy, SciPy가 필요하다.

1. `python ConceptArt/Monsters/gen_mobs.py 이름`은 Codex로 원본을 새로 그려 `Masters`에 덮어쓴다. 프롬프트도 이 파일에 있다.
2. `python ConceptArt/Monsters/pack_mobs.py`는 원본을 160x160 도트로 줄여 `Assets/Scenes/4.Enemy/Enemy/Image/Monster`에 넣고 몬스터 데이터에 연결한다.
3. `python ConceptArt/Monsters/gen_motion.py 이름`은 위 그림을 참조해 자세 6개를 한 장(3x2칸)에 그려 `Masters/Motion`에 넣는다.
4. `python ConceptArt/Monsters/pack_motion.py`는 대기 6장과 자세 6장을 `Assets/Scenes/4.Enemy/Animation/Monster`에 만들고 프리팹의 `MobMotion`에 연결한다. 그림을 바꿨다면 3번과 4번도 다시 실행한다.
5. `python ConceptArt/BattleSprites/Tools/pack_smear.py`는 타격 직전의 스미어를 다시 연결한다. 4번이 연결을 지우므로 4번 뒤에 꼭 실행한다. 설명은 [보스 그림 문서](../BattleSprites/README.md#타격-직전-스미어)에 있다.

웜은 `gen_worm.py`로 만든 제시안 중 B안이다. 나머지 안은 `WormDesigns`에 있다.

## 동작

[MobMotion.cs](../../Assets/Scenes/4.Enemy/Scripts/VirusData/MobMotion.cs)가 그림을 바꾸고, 이동과 효과 시점은 [Virus.cs](../../Assets/Scenes/4.Enemy/Scripts/VirusData/Virus.cs)가 맡는다.

| 동작 | 자세 순서 | 효과가 적용되는 때 |
|---|---|---|
| 대기 | 6장 반복 (한 장 0.14초) | |
| 공격 `CoMobStrike` | 공격 준비 → 돌진 → 도착해서 공격 준비 → 스미어 → 타격 → 제자리 | 타격 자세로 바뀔 때 |
| 수비 `CoGuard` | 방어 | 자세를 잡을 때 |
| 특수능력 `CoSpecial` | 특수 준비 → 발동 | 발동 자세로 바뀔 때 |

- 공격을 방어도로 모두 막아도 방어 자세가 잠깐 나온다.
- 메모리 누수와 SSD 루트킷의 방어 행동은 고유 능력이라 방어 자세에서 발동 자세로 이어진다.
- 바이러스 파일의 자폭은 공격 준비, 돌진, 타격 자세를 제자리에서 웅크림, 팽창, 폭발로 쓴다.
- 프래그먼트는 합체하는 순간 강화형 그림으로 바뀌고, 재분열하면 돌아온다.

## 쓰러지는 동작

일반 몬스터와 보스 모두 `Fall.png`처럼 세 자세(피격, 무너짐, 쓰러짐)를 쓴다.

1. `python ConceptArt/Monsters/gen_fall.py [이름...]`이 원본을 `Masters/Fall`에 그린다.
2. `python ConceptArt/Monsters/pack_fall.py [이름...]`이 도트로 줄여 `Assets/Resources/Fall`에 넣고 `Fall.png`를 다시 만든다.

`EnemyFall.cs`는 대기 그림 파일 이름의 `_` 앞부분으로 그림을 찾는다. 그림이 없는 적은 넘어지지 않고 흐려지기만 한다.

## 주의점

- `Pixels Per Unit`은 예전 임시 그림과 월드 크기가 같도록 정했다. 전투 씬이 그림 크기로 배율을 정하므로, 바꾸면 공격 이동과 이펙트 크기도 달라진다.
- 그림이 이미 왼쪽을 보므로 프리팹의 `Flip X`는 끈다.
- 자세 그림(272x216)은 대기 그림(160x160)보다 칸이 크다. 동작하는 동안 체력 바가 움직이지 않도록 `Virus.AttackHome`에 대기 때의 크기를 넣어 둔다.
- 프래그먼트의 겹침 간격은 `Fragment.prefab`의 `_stackOffset`이다. 파편 6개가 그림 칸 안에 들어가도록 맞췄다.
