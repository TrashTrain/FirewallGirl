# 아이의 전투 동작

> 2026-12-17부터 공격, 피격, 행동은 핵심 포즈 방식으로 재생한다. 현재 시간과 구성은 [Handoff.md](Handoff.md)를 따른다.

[미리 보기](Preview/Ai_Idle.gif) · [기본 자세](../../Assets/Scenes/Character/Image/Ai_Right.png) · [대기 시트](../../Assets/Scenes/Character/Animation/Ai_Idle.png) · [Unity 클립](../../Assets/Scenes/Character/Animation/Ai_Idle.anim)

아이는 오른쪽을 바라보고 두 발을 고정한 채 총구를 낮게 유지한다. 가볍게 숨을 쉬면서 머리카락과 총이 조금 늦게 따라 움직인다. 한 주기에 한 번 눈을 깜빡인다.

- 투명 배경, 셀당 160×160픽셀, 100 PPU, 중앙 피벗, Point 필터를 사용한다. GIF에만 감색 배경이 있다.
- 640×640 시트에서 왼쪽 위부터 오른쪽으로 한 줄씩 읽는다. 첫 칸과 기본 자세 PNG는 동일하다.
- 16프레임이 초당 10프레임으로 1.6초마다 반복된다. 클립은 Animator와 같은 오브젝트의 SpriteRenderer를 제어한다.
- 다른 프로젝트로 옮길 때는 `Assets/Scenes/Character`의 `Image`와 `Animation`에 있는 아이의 PNG, 애니메이션 클립과 각 파일의 `.meta`를 함께 복사한다.

전투 씬의 Player는 Ai.controller를 사용한다. 스테이지 패널의 UI Image에는 같은 시트를 사용하는 Ai_Map.controller와 Ai_Map_Idle.anim을 연결했다.

## 사격과 피격

[현재 사격과 피격](Preview/RootkitPatterns.gif) · [이전 12포즈 사격](Preview/Ai_Pulse.gif) · [이전 ⅓배속과 완전 방어](Preview/Ai_Pulse_Slow.gif) · [보스 크기 비교](Preview/BossScale.png)

양발을 고정한 채 무릎을 굽히고 총을 올린다. 총구가 수평일 때 사격하고 반동으로 총을 들어 올린 뒤 자세를 되찾는다. 헤일로를 포함해 그린 전신 12장 중 조준, 발사, 반동의 변화가 큰 7장을 사용한다. [클립](../../Assets/Scenes/Character/Animation/Ai_Attack.anim)은 기존 GUID를 유지한다.

| 경과 시간 | 그림 | 동작 |
|---|---|---|
| 0~0.20초 | 01, 03, 04 | 총을 들고 조준한다. |
| 0.20~0.267초 | 05 | 총구 끝의 로컬 좌표 (0.65, 0)에서 사격한다. 피해와 명중 표시가 동시에 발생한다. |
| 0.267~0.55초 | 07, 08, 10 | 반동을 받아내고 총을 내린다. |

[PlayerManager.cs](../../Assets/Scenes/4.BattleScene/Scripts/Manager/PlayerManager.cs)가 사격 시점과 다음 사격 간격을 제어한다. 피격은 6포즈에서 4포즈(03, 06, 09, 12)로 줄여 0.30초 동안 재생한다. 마지막 사격이 끝나고 기본 1.5초가 지나면 첫 적이 행동한다. 조준 중에는 발사를 우선한다.

[공유 이펙트](../../Assets/Scenes/Character/Animation/Ai_Shot.asset)에 총구와 명중 시트를 연결했다. [CombatImpact.cs](../../Assets/Scenes/MainGameLogic/CombatImpact.cs)는 0.21초 동안 총구 섬광을, 0.34초 동안 육각형 폭발을 재생한다. 완전 방어 시 명중 폭발을 생략하고 청록색 방어 표시를 남긴다. 공격력과 방어 계산은 기존 규칙을 따른다.

## 캐릭터 크기

아이의 전투 배율은 2.54다. 대기 첫 그림의 불투명 영역 높이에 월드 배율을 곱해 비교했다. 헤일로, 발끝, 꼬리, 장식을 포함하므로 동작 중에는 조금씩 달라진다.

| 보스 | 아이 대비 높이 | 크기 조절 위치 |
|---|---:|---|
| 집행자 | 1.18배 | BossZipp 프리팹 |
| 망각 | 1.21배 | BossNull 프리팹 |
| 오버클럭 | 1.04배 | BossOverClock 프리팹 |
| 언렌더드 인간형 | 1.02배 | BossUnrendered 프리팹 |
| 코뿔소형 | 1.15배 | beastScale.x |
| 호랑이형 | 1.20배 | beastScale.y |
| 고릴라형 | 1.32배 | beastScale.z |
| 루트킷 | 1.22배 | BossRootkitZero 프리팹 |

[언렌더드](../../Assets/Scenes/4.Enemy/Scripts/FSMSystem/VirusKind/BossUnrendered.cs)의 짐승형 배율은 인간형에 곱한다. 페이즈가 바뀌어도 이전 배율이 누적되지 않는다. 분신의 배율과 스테이지 맵은 그대로 유지했다. [상태 표시](../../Assets/Scenes/0.IntegratedScene/Script/BattleStatusFollow.cs)는 짐승형 머리 위의 빈 공간을 제외하고 행동 아이콘을 배치한다.

## 새 사격 원본과 제작 문구

내장 이미지 생성 도구에 대기 원화를 제공해 전신 동작을 제작하고 효과는 별도의 투명 시트로 제작했다.

- [동작 원본](Masters/Attack/Ai_Pulse.png) · [전투 시트](../../Assets/Scenes/Character/Animation/Ai_Pulse.png)
- [효과 원본](Masters/Attack/Ai_PulseFX.png) · [총구 섬광](../../Assets/Scenes/Character/Animation/Ai_Muzzle.png) · [명중 폭발](../../Assets/Scenes/Character/Animation/Ai_Impact.png)

~~~text
Use case: stylized-concept. Draw a production pixel art animation sprite sheet for this original character Ai in Firewall Girl. The image is the EXACT idle character design reference. Redraw the entire body for each distinct pose, one powerful cannon shot with dramatic anticipation and kickback, both feet always planted at the SAME distance, side-on facing RIGHT. Each hand grips the same long heavy blue white cylindrical cannon, rear grip and front support under the barrel. Preserve original size proportions and details, golden eyes, white long silver ponytails, floating tilted black halo with blue rim above her head in EVERY frame, little mechanical white wing fins, vivid blue scarf, dark gloves and white boots. Navy pixel outlines and crisp limited palette. No effects, flashes or projectiles, those are layered separately. TRANSPARENT background, landscape 1536x1024. EXACTLY FOUR COLUMNS and THREE ROWS, 12 isolated full-body drawings evenly spaced, drawn on fixed equally sized cells. Transparent margins between all sprites, do not crop hair, halo, boots, or gun. No ground, shadows, text, dividers or labels.
Row one: 1 standing gun low angled 35 degrees down-right, like reference. 2 begins dipping knees and pulling the gun back. 3 crouch deeper, start raising muzzle. 4 shoulder the weapon and lean forward, barrel almost horizontal.
Row two: 5 brace and line up sight looking along level barrel at chest height. 6 FIRES RIGHT in a low planted stance arms driving forward, cannon perfectly HORIZONTAL to the right, ponytail lifted behind. 7 sudden violent recoil! body rocks back, cannon pushed back, barrel tips UP, hair and fins fly left. 8 peak recoil, head thrown slightly back, barrel angled UP-RIGHT 45 degrees, both boots remain planted.
Row three: 9 settles weight over feet, cannon still tipped up 20 degrees, hair drifting. 10 bends knees to catch heavy cannon horizontal at waist height. 11 swings muzzle down-right and straightens knees. 12 back to ready pose muzzle down like reference. Match consistent anatomy and weapon in all 12 drawings.
~~~

~~~text
Use case: stylized-concept. Original hand-drawn pixel art visual effects sprite sheet for a cyberpunk railgun in a side view battle game. A PORTRAIT 1024 x 1536 sheet: precisely THREE COLUMNS and FOUR ROWS, 12 clean separated equally spaced cells on transparent background. Leave margins within each cell. No characters or gun, no text, no symbols or labels, no borders. Electric cobalt, cyan and white-hot bright pixel cores with navy accents. Sharp, high contrast arcade pixel art with geometric pixels, no smoke. TWO DISTINCT 6-frame animations, left to right.
TOP TWO ROWS = six stages of one directional gun muzzle flash blasting towards the RIGHT from a consistent origin on LEFT, a small vertical oval blue energy ring at the base. 1 tiny star, 2 strong pointy white blue jet to right with side spikes, 3 expanded blue jagged plasma plume and bright luminous oval rim, 4 tapering blue rays shooting right, 5 short scattered cyan energy streaks, 6 few tiny dissipating sparks.
BOTTOM TWO ROWS = six stages of a brilliant CYBER IMPACT explosion, centered on the middle of EACH cell. 1 tiny cross spark, 2 larger white jagged impact star, 3 spectacular large white star blast ring of broken glowing cyan hexagon segments and cobalt digital blocks around it, 4 expanding cracked hexagon with hollow center bright sparks and electric blue rays, 5 separating ring shards and digital pixel fragments, 6 final scattered tiny cyan bits. Clear expansion from small beginning to peak then dissipation. All cels entirely contained within their square with space around every sprite.
~~~

## 헤일로

[헤일로가 적용된 원본](Masters/Ai-Halo.png) · [헤일로 레이어](Masters/Ai_Halo.png)

내장 이미지 생성 도구로 아이의 첫 번째 원화에 있는 기울어진 고리를 별도로 그렸다. 게임용 레이어는 32×15픽셀로, 기본 자세의 왼쪽 위를 기준으로 (61, 6)에 배치했다. 머리카락 뒤에서 호흡에 맞춰 위아래로 떠 있다.

### 헤일로 제작 프롬프트

Extract and redraw ONLY Ai's floating mechanical HALO as a transparent sprite layer for her idle animation. Image 1 is the design reference: the small tilted dark grey ring above her white hair near the very top center. Image 2 is the base sprite for the matching pixel-art style only. Draw the ring alone, the whole unoccluded elliptical hoop, nothing else. No character, no hair, no other items. This is a small, simple, chunky futuristic charcoal graphite metal ring hovering in air, tilted up toward the right, its long axis at about 20 degrees counterclockwise from horizontal (left end lower, right end higher), seen in foreshortened perspective from slightly above. Open transparent elliptical center, continuous dark indigo outline. Matte slate grey upper surface, navy underside, two subtle radial seams and a tiny bright cobalt blue rectangular indicator on the upper right rim as in ref 1. Minimal, no glow. Keep it slender, about 3 times as wide as tall before the tilt. Hand-pixelled Japanese game pixel art as in image 2, at the visual scale of a 32 by 15 pixel sprite enlarged in crisp nearest-neighbor pixel steps, with a 1 pixel deep indigo outline. Very few colors, no gradient, no lighting effects, no shadow, no text. A single isolated complete halo centered, fully inside the frame, on a genuinely transparent background.

## 원화와 제작 프롬프트

사용자가 제공한 아이 원화 두 장으로 외형을 정하고, 언렌더드 인간형 전투 스프라이트로 도트 크기와 명암을 맞췄다. [내장 이미지 생성 도구의 원본](Masters/Ai.png)을 게임용 해상도로 줄이고 눈과 움직임을 픽셀 단위로 조정했다.

Produce ONE finished in-game pixel art sprite for the heroine Ai of the original game Firewall Girl. Images 1 and 2 are her exact character design references. Image 3 is another sprite in this game for the chunky pixel size, crispness, simplified proportions and cel-shaded style ONLY. No purple corruption or mask.
POSE IS ESSENTIAL: full body, SIDE VIEW FACING THE RIGHT EDGE OF SCREEN (looking to 3 o'clock), calm alert idle pose. Ai stands firmly with both boots planted apart on the same baseline, knees a little bent and poised for battle, upright torso, head high, eyes looking horizontally RIGHT. She is cradling her single chunky fictional white, dark navy and cobalt-blue cyber cannon with both gloved hands LOW across her waist. Its large white round end points unmistakably DIAGONALLY DOWN toward the ground to the LOWER RIGHT, well below her hands, near knee height, clear of her legs. She is resting, not firing. Keep her face and blue collar visible.
Preserve her recognizable long silver-white twin high ponytails with pale blue shaded tips sweeping behind to the LEFT, two tufts of hair on top, black ear pads, warm orange-gold anime eye, blue and white tall scarf collar, navy and silver sci-fi outfit with sporty shorts, long charcoal futuristic gloves, white thigh-high boots with cobalt trim and navy soles. Include a small folded fan of white geometric mechanical wing fins with blue tips on her back, like reference 1. Two clearly defined flowing tails give the silhouette life. Modest, age-appropriate heroic fantasy character, nonsexual pose.
Art direction: authentic Japanese arcade RPG sprite on a coarse square pixel grid at about 120 logical pixels tall, like a small handmade pixel sprite enlarged using nearest neighbor; deliberate stair steps all around, thin dark indigo pixel outline, flat opaque connected color clusters, simple 2-tone shadows and few glints, limited palette, no blurry edges, no gradients, no shiny 3D, no airbrush. Full body in square transparent canvas, from uppermost hair tips to soles showing, keep ample transparent margins on all four sides, including hair, feet and cannon. No shadows, glow, fx, text, logos, labels or floor. A single character only, no sprite sheet.
