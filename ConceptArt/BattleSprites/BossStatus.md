# 보스 버프와 디버프

[강화와 회복](Preview/BossBuff.gif) · [디버프](Preview/BossDebuff.gif) · [언렌더드의 복사·냉각·방어·복원](Preview/GPUCast.gif) · [분신과 기타 기술](Preview/CastExtras.gif)

## 캐릭터 모션

한 동작에 전신 6장을 새로 그렸다. 준비 3장, 발동 1장, 마무리 2장 순으로 0.8초 동안 재생한다. 기존 애니메이터 상태와 클립 GUID를 유지했다. 발동은 CoMotionWindup이 끝나는 0.4초, 클립의 정규화 시간 0.5, 네 번째 그림인 03에 맞췄다.

| 형태 | 첫 동작 | 두 번째 동작 |
|---|---|---|
| 집행자 | 압축 하기. 지퍼를 잠갔다가 두 팔을 펼친다. | 용량 확보. 팔을 모으고 폴더를 갑옷처럼 두른다. |
| 망각 | 방어. 양쪽 낫을 포개 코어를 감싼다. | 약공격. 낫을 벌리고 파동을 내보낸다. |
| 오버클럭 | 향상. 불꽃을 모아 주먹을 치켜든다. | 열기. 빈손으로 불씨를 날린다. 분신과 공유한다. |
| 언렌더드 인간형 | 그래픽 복사. 손을 모아 보랏빛 결정을 흡수한다. | 픽셀 붕괴. 팔을 올리고 픽셀을 흩뿌린다. |
| 코뿔소형 | 그래픽 냉각. 고개를 젖혀 냉기를 배출한다. | 레이어 분리. 앞발을 구르며 외피를 펼친다. |
| 호랑이형 | 복원. 몸을 웅크렸다가 일어나 포효한다. | 블루스크린. 앞발에 모인 픽셀을 쏟아낸다. |

## 효과가 뜨는 조건

[StatusPulse.cs](../../Assets/Scenes/MainGameLogic/StatusPulse.cs)가 대상의 스프라이트를 기준으로 0.48초 동안 고리, 빛줄기와 기호를 그린다. 공격과 별개로 실행하며 추가 대기 시간은 없다. 금색 상승 화살표는 강화, 파란 방패는 방어, 녹색 십자는 회복, 붉은 하강 화살표는 약화다.

- 망각의 약공격은 아이의 방어도 획득 제한과 보스의 공격력 증가를 양쪽에 동시에 표시한다. 집행자의 용량 확보처럼 한 대상에 여러 변화가 생길 때는 대표 효과 하나를 표시한다.
- 블루스크린과 픽셀 붕괴, 페이크 카드는 예약 순간에 표시한다. 다음 턴의 실제 발동과 카드 처리 시점은 유지한다.
- 회복할 체력이나 복사할 수치가 없을 때는 성공 표시를 생략한다. 발악과 재발화의 차단 조건도 반영한다. 재발화는 자신이 받는 지속 피해이므로 보스에게 약화가 표시된다.
- 고릴라형은 기존 리소스 회수와 박살에 회복과 행동 불능 표시를 추가했다. 루트킷은 기존 동작을 유지한다.

## 제작 자료

내장 이미지 생성 도구로 만든 투명 원본은 각각 3열 4행이다. 위 두 행과 아래 두 행을 별도 전투 시트로 패킹했다. 클립별 셀은 256×192, 중앙 피벗, 100 PPU다. 각 시트와 클립의 경로는 [BossSprites.json](BossSprites.json)에도 기록했다.

### 집행자.ZIP

- 원본 [시트](Masters/Motion/Zipp_Cast.png)
- [Compress](../../Assets/Scenes/4.Enemy/Animation/Boss/Zipp_Compress_Cast.png) · [클립](../../Assets/Scenes/4.Enemy/Animation/Boss/Zipp_Compress.anim)
- [Reform](../../Assets/Scenes/4.Enemy/Animation/Boss/Zipp_Reform_Cast.png) · [클립](../../Assets/Scenes/4.Enemy/Animation/Boss/Zipp_Reform.anim)

~~~text
Use case: stylized-concept. Draw ONE sprite atlas of an original boss performing TWO DIFFERENT stationary spells in the supplied pixel art style. Use supplied idle sprite as design reference. TRANSPARENT background. Portrait 1024 x 1536 image with exactly 3 columns and 4 rows of equal SQUARE cells, TWELVE whole body drawings of the same creature equally spaced. Centers at x=17%,50%,83% and y=12.5%,37.5%,62.5%,87.5%. Leave transparent gutters around every sprite, no cell lines, no lettering, no ground, no shadow. Keep same scale, palette, proportions and LEFT-facing side view throughout. Sharp arcade pixel clusters, limited colors, dark outline. Fully redraw every pose with convincing weight shifts and follow-through. No travel. All extremities fully visible. Small floating living yellow zip-up jacket demon with black clawed hands, silver belt zippers and a featureless hollow smoky black hood. Keep gold folders.
Top two rows, read left to right six poses: Self heal: dip and cup claws together low; hunch smaller and pull zipper up; fold tight into a round yellow cocoon; dramatically burst upright spreading sleeves HIGH with glowing gold plus motes; alight floating spreading arms low and ribbons flutter; return to idle with arms down.
Bottom two rows, second sequence read left to right six poses: Reinforce: cross claws over chest; curl hood down and fan out folder plates; crouch into tightly crossed braced shield; snap back, powerful raised double fists with angular gold folder armor locking around chest; flare claws horizontally; settle into normal hover.
No large magic effects, those are a separate layer. Each sequence's fourth pose (first cell of row two or four) is the climax. Strong silhouettes.
~~~

### 망각.NULL

- 원본 [시트](Masters/Motion/Null_Cast.png)
- [Guard](../../Assets/Scenes/4.Enemy/Animation/Boss/Null_Guard_Cast.png) · [클립](../../Assets/Scenes/4.Enemy/Animation/Boss/Null_Guard.anim)
- [Wave](../../Assets/Scenes/4.Enemy/Animation/Boss/Null_Wave_Cast.png) · [클립](../../Assets/Scenes/4.Enemy/Animation/Boss/Null_Wave.anim)

~~~text
Use case: stylized-concept. Draw ONE sprite atlas of an original boss performing TWO DIFFERENT stationary spells in the supplied pixel art style. Use supplied idle sprite as design reference. TRANSPARENT background. Portrait 1024 x 1536 image with exactly 3 columns and 4 rows of equal SQUARE cells, TWELVE whole body drawings of the same creature equally spaced. Centers at x=17%,50%,83% and y=12.5%,37.5%,62.5%,87.5%. Leave transparent gutters around every sprite, no cell lines, no lettering, no ground, no shadow. Keep same scale, palette, proportions and LEFT-facing side view throughout. Sharp arcade pixel clusters, limited colors, dark outline. Fully redraw every pose with convincing weight shifts and follow-through. No travel. All extremities fully visible. Floating crimson spiral black hole creature with two black curved scythe arms, red blade edges and a short trailing tail of dark data fragments. No head, no legs.
Top two rows, read left to right six poses: Barrier: scythes swing to sides; twist both blades forward; curl both in; interlock sickles to make round shield over glowing chest, tight defensive ball; unwind in opposite directions; open up to normal stance.
Bottom two rows, second sequence read left to right six poses: Curse: wind arms back, lean right; pull both scythes up; lift to an open V, core turns white pink; bow and thrust both blades sharply towards LEFT unleashing a small crimson spiral curse between blades; droop low in follow through; lift back into resting hover.
No large magic effects, those are a separate layer. Each sequence's fourth pose (first cell of row two or four) is the climax. Strong silhouettes.
~~~

### 오버클럭.BIOS

- 원본 [시트](Masters/Motion/Overclock_Cast.png)
- [Enhance](../../Assets/Scenes/4.Enemy/Animation/Boss/Overclock_Enhance_Cast.png) · [클립](../../Assets/Scenes/4.Enemy/Animation/Boss/Overclock_Enhance.anim)
- [Heat](../../Assets/Scenes/4.Enemy/Animation/Boss/Overclock_Heat_Cast.png) · [클립](../../Assets/Scenes/4.Enemy/Animation/Boss/Overclock_Heat.anim)

~~~text
Use case: stylized-concept. Draw ONE sprite atlas of an original boss performing TWO DIFFERENT stationary spells in the supplied pixel art style. Use supplied idle sprite as design reference. TRANSPARENT background. Portrait 1024 x 1536 image with exactly 3 columns and 4 rows of equal SQUARE cells, TWELVE whole body drawings of the same creature equally spaced. Centers at x=17%,50%,83% and y=12.5%,37.5%,62.5%,87.5%. Leave transparent gutters around every sprite, no cell lines, no lettering, no ground, no shadow. Keep same scale, palette, proportions and LEFT-facing side view throughout. Sharp arcade pixel clusters, limited colors, dark outline. Fully redraw every pose with convincing weight shifts and follow-through. No travel. All extremities fully visible. Masked male office executive in long dark suit and split tails, white swept hair, featureless black mask with orange streak, segmented red RAM halo and orange flame. Keep clipboard in screen RIGHT arm pressed to chest every frame. Only free black-gloved arm on screen LEFT casts.
Top two rows, read left to right six poses: Power up: bow and pull free hand low; hunch, clench fist at waist; coil fist over heart and bend knees, fire small; straighten and thrust fist straight overhead with flame erupting behind him and halo ablaze; spread free arm to side and lower; return to upright rest.
Bottom two rows, second sequence read left to right six poses: Heat curse: lean back drawing open hand to shoulder; lift and hold spark above head; twist torso sharply back on right; flick free hand horizontally LEFT open palm out with a small flame at fingertips, torso bent left, coat whips back; arc arm down; stand upright like start.
No large magic effects, those are a separate layer. Each sequence's fourth pose (first cell of row two or four) is the climax. Strong silhouettes.
~~~

### 언렌더드.RAW 인간형

- 원본 [시트](Masters/Motion/UnrenderedRender_Cast.png)
- [Copy](../../Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedRender_Copy_Cast.png) · [클립](../../Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedRender_Copy.anim)
- [Collapse](../../Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedRender_Collapse_Cast.png) · [클립](../../Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedRender_Collapse.anim)

~~~text
Use case: stylized-concept. Draw ONE sprite atlas of an original boss performing TWO DIFFERENT stationary spells in the supplied pixel art style. Use supplied idle sprite as design reference. TRANSPARENT background. Portrait 1024 x 1536 image with exactly 3 columns and 4 rows of equal SQUARE cells, TWELVE whole body drawings of the same creature equally spaced. Centers at x=17%,50%,83% and y=12.5%,37.5%,62.5%,87.5%. Leave transparent gutters around every sprite, no cell lines, no lettering, no ground, no shadow. Keep same scale, palette, proportions and LEFT-facing side view throughout. Sharp arcade pixel clusters, limited colors, dark outline. Fully redraw every pose with convincing weight shifts and follow-through. No travel. All extremities fully visible. Floating female hacker with black wavy flowing hair, dark eye mask, violet hoodie and skirt, boots, one normal hand, one purple glowing mesh arm. Keep both hands anatomically clear.
Top two rows, read left to right six poses: Copy buff: stretch open hand towards left; look down and cup both hands; gather purple polygon crystal closer to her chest, knees bent; dramatically arch up and absorb it into chest with arms wide hair and skirt lifted; lower hands and knees; rest like start.
Bottom two rows, second sequence read left to right six poses: Pixel curse: sway back; lift mesh hand overhead; gather a glitching cube at fingertips; bend and snap forward to LEFT pointing palm left, little violet pixels scatter between fingers; arm sweeps down with long hair lag; recover to hover.
No large magic effects, those are a separate layer. Each sequence's fourth pose (first cell of row two or four) is the climax. Strong silhouettes.
~~~

### 언렌더드.RAW 코뿔소형

- 원본 [시트](Masters/Motion/UnrenderedRhino_Cast.png)
- [Cooling](../../Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedRhino_Cooling_Cast.png) · [클립](../../Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedRhino_Cooling.anim)
- [Layer](../../Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedRhino_Layer_Cast.png) · [클립](../../Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedRhino_Layer.anim)

~~~text
Use case: stylized-concept. Draw ONE sprite atlas of an original boss performing TWO DIFFERENT stationary spells in the supplied pixel art style. Use supplied idle sprite as design reference. TRANSPARENT background. Portrait 1024 x 1536 image with exactly 3 columns and 4 rows of equal SQUARE cells, TWELVE whole body drawings of the same creature equally spaced. Centers at x=17%,50%,83% and y=12.5%,37.5%,62.5%,87.5%. Leave transparent gutters around every sprite, no cell lines, no lettering, no ground, no shadow. Keep same scale, palette, proportions and LEFT-facing side view throughout. Sharp arcade pixel clusters, limited colors, dark outline. Fully redraw every pose with convincing weight shifts and follow-through. No travel. All extremities fully visible. Enormous quadrupedal black purple armored rhino with single pale violet horn, angular black eye mask, glowing circuit tracery, mesh hindquarters. Consistent four legs. All poses face left.
Top two rows, read left to right six poses: Cooling: lower head slightly; sink to knees; tuck legs and dip horn close to floor; toss head HIGH venting small cyan ice vapor sparks up from back, hooves planted; head descends with mist trailing; stand like start.
Bottom two rows, second sequence read left to right six poses: Armor layering: brace stance wider; raise near front hoof; rear up both front feet; stamp in deep low planted stance with armor plates fanning upwards along back, violet ridges glowing; rise halfway as plates reattach; stand like start.
No large magic effects, those are a separate layer. Each sequence's fourth pose (first cell of row two or four) is the climax. Strong silhouettes.
~~~

### 언렌더드.RAW 호랑이형

- 원본 [시트](Masters/Motion/UnrenderedTiger_Cast.png)
- [Restore](../../Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedTiger_Restore_Cast.png) · [클립](../../Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedTiger_Restore.anim)
- [Bluescreen](../../Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedTiger_Bluescreen_Cast.png) · [클립](../../Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedTiger_Bluescreen.anim)

~~~text
Use case: stylized-concept. Draw ONE sprite atlas of an original boss performing TWO DIFFERENT stationary spells in the supplied pixel art style. Use supplied idle sprite as design reference. TRANSPARENT background. Portrait 1024 x 1536 image with exactly 3 columns and 4 rows of equal SQUARE cells, TWELVE whole body drawings of the same creature equally spaced. Centers at x=17%,50%,83% and y=12.5%,37.5%,62.5%,87.5%. Leave transparent gutters around every sprite, no cell lines, no lettering, no ground, no shadow. Keep same scale, palette, proportions and LEFT-facing side view throughout. Sharp arcade pixel clusters, limited colors, dark outline. Fully redraw every pose with convincing weight shifts and follow-through. No travel. All extremities fully visible. A full-sized quadrupedal purple and black striped tiger, black angular mask, long wireframe tail, glowing purple front paws. Consistent four legs.
Top two rows, read left to right six poses: Restore health: crouch; fold front legs, curl tail toward back; bow head to floor into very tight crouch; rise chest up and face raised left, triumphant roar, tiny lilac triangles reassembling along spine; relax jaw and head down; settle on four feet.
Bottom two rows, second sequence read left to right six poses: Digital curse: lean back; raise nearest front paw high; lean back even further as paw charges; swipe paw down and forward LEFT flinging tiny cyan blue square pixels from claw, mouth open tail whipping up; crouch in low stance; resume prowling stance.
No large magic effects, those are a separate layer. Each sequence's fourth pose (first cell of row two or four) is the climax. Strong silhouettes.
~~~
