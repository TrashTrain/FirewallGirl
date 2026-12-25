# 일반 몬스터 전투 도트

1~4챕터 일반 몬스터 13종과 프래그먼트 강화형의 그림이다. 각 챕터 보스의 색과 도트 방식을 따르고 모두 왼쪽을 본다. [전체 그림](Preview.png)

| 몬스터 | 챕터 | 모습 |
|---|---|---|
| Troy | 1 | 바퀴 달린 목마. 옆구리의 문틈에서 눈이 빛나고 압축 파일처럼 지퍼가 달렸다 |
| Worm | 1 | 이를 드러내고 웃는 연두색 벌레 |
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

## 주의점

- `Pixels Per Unit`은 예전 임시 그림과 월드 크기가 같도록 정했다. 전투 씬이 그림 크기로 배율을 정하므로, 바꾸면 공격 이동과 이펙트 크기도 달라진다.
- 그림이 이미 왼쪽을 보므로 프리팹의 `Flip X`는 끈다.
- 프래그먼트의 겹침 간격은 `Fragment.prefab`의 `_stackOffset`이다. 파편 6개가 그림 칸 안에 들어가도록 맞췄다.
