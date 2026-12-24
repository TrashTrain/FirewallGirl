# 보스 행동과 공격 모션 목록

[버프와 디버프 12종](BossStatus.md) · [강화와 회복](Preview/BossBuff.gif) · [약화](Preview/BossDebuff.gif) · [언렌더드](Preview/GPUCast.gif)

실제 보스 씬의 `VirusSpawn.bossPrefab`에서 시작해 프리팹, 스탯 데이터, 행동 선택과 실행 코루틴을 대조했다. 표의 효과는 스크립트 기준이며 모션 열은 처음에 세운 제작 제안이다. 실제로 연결한 모션은 바로 아래 표에 있다. 피해량은 별도 표기가 없으면 방어 처리 전 수치다. P는 페이즈를 뜻한다.

| 스테이지 | 보스 프리팹 | 실행 스크립트 | 시작 HP / 공격력 | 페이즈 진입 조건 | 현재 대기 외형 |
|---|---|---|---|---|---|
| 1 HDD | BossZipp | [BossZipp.cs](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossZipp.cs) | 100 / 10 | HP 50% 이하 → 25% 이하 | 집행자 |
| 2 SSD | BossNull | [BossNull.cs](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossNull.cs) | 300 / 3 | HP 70% 이하 → 40% 이하. HP 1~30이면 발악 | 망각 |
| 3 RAM | BossOverClock | [BossOverclock.cs](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossOverclock.cs) | 400 / 5 | HP 60% 이하 → 30% 이하 | 오버클럭 |
| 4 GPU | BossUnrendered | [BossUnrendered.cs](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossUnrendered.cs) | 400 / 5 | HP 80% 이하 → 50% 이하 → 100 이하 | 인간 → 코뿔소 → 호랑이 → 고릴라 |
| 5 CPU | BossRootkitZero | [BossRootkitZero.cs](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossRootkitZero.cs) | 100 / 10 | 1차 60%, 30% 이하 → 4웨이브 → 2차 체력 4회 | 루트킷 |

## 연결된 모션

| 보스 | 행동 → 모션 |
|---|---|
| 집행자 | 직접 공격 → Attack / 압축 풀기 → Summon / 압축 하기 → Compress / 용량 확보 → Reform / 바이러스 침투 → Drain |
| 망각 | 직접 공격, 자아 폭주 → Attack / 덧씌우기, 자아 안정, 안정화 → Guard / 약공격 → Wave / 강화된 자아 안정 → Absorb / 발악 경고 → Desperate / 자멸 → Destruct |
| 오버클럭 | 직접 공격 → Attack / 분신 소환 → Summon / 열기 → Heat / 행동 불능 → Stun / 향상 → Enhance / 초과열 → Overheat / 폭발 → Explode / 발악 → Rampage / 재발화 → Reignite |
| 오버클럭 분신 | 공격 → Attack / 열기 → Heat / 자폭 → Explode |
| 인간형 | 렌더 펀치 → Attack / 그래픽 혼란 → Chaos / 픽셀 붕괴 → Collapse / 그래픽 복사 → Copy |
| 코뿔소형 | 렌더 펀치 → Attack / 과열 → Overheat / 냉각 → Cooling / 레이어 분리, 그래픽 혼란 → Layer |
| 호랑이형 | 렌더 펀치, 일격 → Attack / 블루스크린 → Bluescreen / 복원 → Restore / 시스템 페이크 → Fake / 가짜 사망 → Fall |
| 고릴라형 | 박살 → Attack 2회 / 리소스 회수 → Recover / 행동 불능 → Stun / 가짜 사망 → Fall |
| 루트킷 | [루트킷 전용 전투](Rootkit.md). 연산 공격 → BossAttack(Claw) / 강공 → Crush / 원거리 → Infect / 조종 → Puppet / 역연산 → Guard / 피격 → Hit |

표의 Attack은 오버클럭 본체와 분신은 [Flare](OverclockFlare.md), 집행자와 망각, 언렌더드는 형태별 [Rush](BossRush.md) 클립으로 재생한다. 가짜 공격은 피해 없이 끝난다. 1~5스테이지 보스는 아이의 사격으로 체력이 줄면 Hit를 재생하고, 피해를 모두 막으면 방어 표시만 띄운다.

## 1 HDD 집행자

[집행자 행동 선택 및 실행](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossZipp.cs)

| 구간 | 행동과 실행 지점 | 실제 효과 | 모션 제안 |
|---|---|---|---|
| P1·P2 | 대기 · Idle | P1은 세 번째 선택마다 소환, 나머지는 0.5초 대기. P2의 첫 두 선택도 대기 | 기존 대기 반복 |
| P1·P2 | 압축 풀기 · Sup / CoUnzipSummon | 빈 1·2번 슬롯에 무작위 일반 적을 P1 최대 2기, P2 최대 1기 생성 | 지퍼 개방 후 적이 튀어나옴 |
| P2·P3 | 직접 공격 · Atk / CoAttack | 현재 공격력으로 1회 공격. P3은 실제 HP 피해의 절반 회복 | 긴 팔을 뻗어 긁고 거둠. P3은 흡수 효과 추가 |
| P2 | 압축 하기 · Def / CoZipHeal | HP 10~20 회복 | 지퍼를 닫아 몸을 압축 |
| P3 | 용량 확보 · Debuf / CoCapacitySecure | 현재 HP의 약 10%를 써 공격력 +5, 방어도는 소모량에서 1을 뺀 만큼 증가. HP는 1 이상 유지 | 몸 일부가 분리되어 갑옷으로 재조립 |
| P3 자동 | 바이러스 침투 · CoRunStateAction 앞부분 | 매 행동 전 피해 1부터 시작해 매번 +1. 실제 HP 피해의 절반 회복 | 본체 이동 없이 검은 입자 흡수 |

P2 대기 이후 직접 공격·소환·회복은 각각 1/3이다. P3은 직접 공격 60%, 용량 확보 40%다.

5스테이지의 전용 패턴과 관리자 지원은 [루트킷.ZERO 설계와 구현 기준](Rootkit.md)에 정리했다.

## 2 SSD 망각

[행동 선택](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossNull.cs) · [행동 실행](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossNull.cs) · [피격 반응](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossNull.cs)

| 구간 | 행동 코드 | 실제 효과 | 모션 제안 |
|---|---|---|---|
| P1 | 덧씌우기 · Overwrite | 매 행동 방어도 +5. 행동 전에 아이에게 피해 5, 최초 1회 코스트 −1 | 소용돌이 바깥에 보호막을 한 겹씩 생성 |
| P2 | 자아 안정 · SelfStabilize | 방어도 +10. 최초 선택 후 3회 간격으로 재사용 | 낫을 접고 코어를 감쌈 |
| P2 | 직접 공격 · DirectAtk | 공격력이 아이의 기존 방어도를 넘으면 드로우 감소량 +1 | 낫으로 베고 카드 파편을 흩뜨림 |
| P2 | 약공격 · WeakAtk | 제자리에서 피해 1, 방어도 획득 제한 카운터 2, 보스 공격력 +2 | 작은 파동을 발사 |
| P3 | 직접 공격 · DirectAtk | 기존 방어도를 넘는 공격력만큼 보스 공격력 증가 | 같은 베기에 코어 점등 추가 |
| P3 | 안정화 · Stabilize | 공격력의 2배만큼 방어도를 얻고 공격력을 기본값으로 복원 | 코어 에너지를 외곽으로 전개 |
| P3 | 강화된 자아 안정 · EnhancedSelfStabilize | 안정화 다음 행동. 남은 방어도가 있으면 그만큼 회복, 공격력 +5, 방어도 소진 | 보호막을 코어로 흡수 |
| 발악 | 발악 경고 · DesperateWarning | 공격 없이 플래시 카드 예약. 발악 중 보스 무적, 아이 방어도 유지 및 획득 배율 5 | 낫을 펼치고 균열 점멸 |
| 발악 | 자아 폭주 · DesperateAtk | 서로 다른 세 번의 보스 턴에 20 → 40 → 60 공격. 공격마다 플래시 카드 예약 | 같은 베기를 재사용하고 잔상과 힘을 단계별로 강화 |
| 발악 종료 | 자멸 · SelfDestruct / OnDeath | 통상 세 번째 공격 후 자멸 모션을 재생하고 사망. 별도 추가 피해 없음 | 코어 수축 후 소멸 |

P2의 자아 안정 사이에는 직접 공격과 약공격이 같은 확률로 나온다. 행동 전 방어도가 있으면 HP 5 회복, 없으면 자해 5다. P3 진입 시 공격 3회를 차단하고 이후 HP가 감소할 때마다 공격력이 1 오른다. P3은 첫 두 번 직접 공격 후 직접 공격과 안정화를 같은 확률로 고른다. 강화된 자아 안정 예약이 우선한다.

## 3 RAM 오버클럭

[본체 행동](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossOverclock.cs) · [턴 종료 효과](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossOverclock.cs) · [분신](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/OverclockDecoy.cs)

| 구간 | 행동 코드 | 실제 효과 | 모션 제안 |
|---|---|---|---|
| P1 | 분신 소환 · SummonDecoy | 첫 행동 및 분신이 없고 봉인되지 않았을 때 2번 슬롯에 소환 | 서류에서 잔상 하나가 분리 |
| P1 | 직접 공격 · DirectAtk | 강화 스택 +1 후 현재 스택만큼 공격력과 방어도를 올리고 1회 공격 | 게이지를 채우고 팔을 휘두름 |
| P1 | 열기 · Debuf | 아이의 열기 +1 | 열파를 방출 |
| P1·P2 | 행동 불능 · Stunned | 행동을 쉬며 0.5초 대기 | 어깨를 떨구고 게이지 소등 |
| 분신 | Atk / Debuf | 첫 4회는 같은 확률로 자체 강화 공격 또는 열기 +1 | 본체 동작 공유, 잔상으로 구별 |
| 분신 | 자폭 · Bomb / CoSelfDestruct | 5번째 행동에 0.4초 뒤 아이에게 피해 10. 본체 HP·방어도 +10, 공격력 +3 및 재소환 예약 | 분신만 점멸 후 파열 |
| P2 | 향상 · Enhance | 다음 직접 공격에 공격력 +20 예약. 세 번째 행동의 과열이 우선 | 계기판 바늘을 한계까지 밀어 올림 |
| P2 | 직접 공격 · DirectAtk | 예약 보너스를 적용하고 공격. 아이가 막은 양만큼 본체 자해 | 돌진 뒤 충격이 본체로 되돌아옴 |
| P2 | 초과열 · Overheat | 세 번째 행동에 양수 발화 수치만큼 자해 후 두 번 행동 불능 | 불길 폭주 후 급정지 |
| P3 | 폭발 · Explode | 자신에게 피해 20을 먼저 적용하고 생존 시 아이에게 피해 20 | 본체 중심 원형 폭발 |
| P3 | 발악 · Rampage | 직전 턴 루트 카드를 쓰지 않았으면 소화 권한 −1 | 계기판 역회전 |
| P3 | 재발화 · Reignite | 패치 카드를 쓰지 않았으면 재발화 스택 +1 | 꺼진 불씨가 다시 붙음 |

- 분신을 자폭 전에 처치하면 본체는 1회 행동 불능, 공격력 반감 카운터 2, 재소환 봉인 상태가 된다.
- P1 첫 행동에서 아이에게 코스트 +3과 추가 드로우 +1을 부여한다. 이후 아이가 사용한 카드 한 장당 피해 3을 준다. P2에서는 한 장당 보스 방어도 +3이다. 패치와 루트는 장당 발화 +2, 백신은 −3이다.
- P3은 세 행동을 같은 확률로 고른다. 본체는 일반 피격을 막고 행동 전에 재발화 스택당 10과 기본 50의 자해를 처리한다. 자해로 HP가 0이 되면 플레이어가 패배한다. 백신 1장당 본체 HP 40 회복, 패치·루트 1장당 소화 권한 +1, 권한 10 이상이면 보스 클리어 이벤트가 발생한다.

## 4 GPU 언렌더드

[행동 선택](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossUnrendered.cs) · [행동 실행](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossUnrendered.cs) · [분신](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/UnrenderedDecoy.cs) · [가짜 동작](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossUnrendered.cs)

| 형태 | 행동 코드 | 실제 효과 | 모션 제안 |
|---|---|---|---|
| 인간·코뿔소 | 그래픽 혼란 · GraphicChaos | 분신 5기 중 정답 1기. 정답 선택 시 보스에 피해 30, 두 번 실패 시 아이에게 피해 30. 예고와 진행 중 일반 공격 차단 | 본체가 다섯 잔상으로 분열, 정답 이동 시 짧은 점멸 |
| 인간 | 픽셀 붕괴 · PixelCollapse | 다음 손패 갱신 시 무작위 카드 한 장을 모자이크 처리 | 손끝에서 픽셀 파편 방출 |
| 인간 | 그래픽 복사 · GraphicCopy | 아이 공격력·방어력의 양수 변화분을 2턴 복사 | 상대 윤곽을 스캔해 몸으로 흡수 |
| 인간 | 렌더 펀치 · RenderPunch | 공격력 ×1 | 폴리곤 팔을 모아 직선 펀치 |
| 코뿔소 | 렌더 펀치 · RenderPunch | 공격력 ×1.5, 소수점 버림 | 앞발을 구르고 뿔로 들이받기 |
| 코뿔소 | 그래픽 과열 · GraphicOverheat | 직전 사용 카드 수 ×5 피해 | 뿔과 등에서 열파 방출 |
| 코뿔소 | 그래픽 냉각 · GraphicCooling | 2턴 동안 받는 피해 50% 감소 | 푸른 냉각 파동 |
| 코뿔소 | 레이어 분리 · GraphicLayerSep | 방어도 +20 | 외피가 여러 겹으로 갈라짐 |
| 호랑이 | 렌더 펀치 · RenderPunch | 공격력 ×2 | 도약 후 앞발 내리찍기 |
| 호랑이 | 블루스크린 · GraphicBlueScreen | 다음 플레이어 턴에 입력을 제한하고 5초 후 강제로 턴 종료 | 눈과 줄무늬 점등 후 화면 전환 |
| 호랑이 | 복원 · GraphicRestore | 잃은 HP의 5% 회복, 소수점 버림. 재사용 카운터 3 | 흩어진 삼각형이 몸으로 복귀 |
| 호랑이 | 시스템 페이크 · GraphicSystemFake | 가짜 카드 한 장 추가 예약 | 줄무늬에서 카드 분리 |
| 호랑이 | 일격 · GraphicStrike | 공격력 ×1로 공격하고 실제 HP 피해의 절반만큼 자해 | 옆으로 할퀸 뒤 몸이 깨지며 반동 |
| 고릴라 | 리소스 회수 · GraphicResourceRecovery | 공격력 ×1로 공격 후 실제 HP 피해만큼 회복 | 한 손으로 낚아채 에너지를 흡수 |
| 고릴라 | 박살 · GraphicSmash | 한 행동에서 공격 → 0.2초 대기 → 공격. 다음 행동 불능 | 양 주먹을 번갈아 내리찍고 지침 |
| 고릴라 | 행동 불능 · Stunned | 0.5초 대기 | 주먹을 바닥에 짚고 숨 고르기 |

### 보스 턴 밖의 동작과 화면 효과

| 발동 | 실제 동작 | 제작 시 주의 |
|---|---|---|
| P2 이상, 플레이어 턴 시작 시 30% | 가짜 공격 · CoFakeAttack | 붉게 변한 채 형태별 기본 공격 모션 재생. 피해와 화면 효과 없음 |
| P3 이상, 방어 후 남은 피해가 있을 때 30% | 가짜 사망 · CoDeathFake | 피격 모션 0.8초 뒤 0.6초 동안 쓰러지고 0.8초 정지, 0.4초에 일어남. 그동안 보스 행동을 미룸 |
| P2 이상, 플레이어 턴 종료 | 패치당 HP 10 회복, 3회마다 화면 모자이크 예약 | 본체 회복과 화면 연출을 별도로 처리 |
| P3 이상 | 5초마다 아이 HP 5 감소, 턴 종료 시 본체 자해 10 및 루트·백신당 추가 10, 3회마다 UI 상하 반전 | 블루스크린 중에는 일반 타이머 대신 강제 턴 종료 타이머 사용 |
| P4 | 진입 시 공격력 +20, 보스 행동 시작마다 방어도 20으로 설정. 플레이어 턴 시작 시 아이 방어도 +10 | 행동 불능일 때도 방어도 설정이 먼저 실행됨 |

## 클립 제작 기준

크기, 재생 속도, 타격 시점은 [README](README.md#공격-피격-행동-모션)를 따른다. 모션은 행동을 고르는 시점이 아니라 실행하는 시점에 재생한다.
