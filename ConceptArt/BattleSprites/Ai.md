# 아이의 전투 동작

> 2026-12-17부터 공격, 피격, 행동은 핵심 포즈 방식으로 재생한다. 현재 시간과 구성은 [Handoff.md](Handoff.md)를 따른다.

[미리 보기](Preview/Ai_Idle.gif) · [기본 자세](../../Assets/Scenes/Character/Image/Ai_Right.png) · [대기 시트](../../Assets/Scenes/Character/Animation/Ai_Idle.png) · [Unity 클립](../../Assets/Scenes/Character/Animation/Ai_Idle.anim)

아이는 오른쪽을 바라보고 두 발을 고정한 채 총구를 낮게 유지한다. 가볍게 숨을 쉬면서 머리카락과 총이 조금 늦게 따라 움직인다. 한 주기에 한 번 눈을 깜빡인다.

- 투명 배경, 셀당 160×160픽셀, 100 PPU, 중앙 피벗, Point 필터를 사용한다. GIF에만 감색 배경이 있다.
- 640×640 시트에서 왼쪽 위부터 오른쪽으로 한 줄씩 읽는다. 첫 칸과 기본 자세 PNG는 동일하다.
- 16프레임이 초당 10프레임으로 1.6초마다 반복된다. 클립은 Animator와 같은 오브젝트의 SpriteRenderer를 제어한다.
- 다른 프로젝트로 옮길 때는 `Assets/Scenes/Character`의 `Image`와 `Animation`에 있는 아이의 PNG, 애니메이션 클립과 각 파일의 `.meta`를 함께 복사한다.

전투 씬의 Player는 Ai.controller를 사용한다. 스테이지 패널의 UI Image에는 같은 시트를 사용하는 Ai_Map.controller와 Ai_Map_Idle.anim을 연결했다.

## 공격과 피격

[사격 미리 보기](Preview/Motion/Ai_Attack.gif) · [피격 미리 보기](Preview/Motion/Ai_Hit.gif) · [제작 문구](MotionPrompts.md)

두 모션 모두 256×160 셀 16프레임을 20fps로 0.8초 동안 한 번 재생한다.

- 사격: 제자리에서 총을 앞으로 내밀어 조준한다. 08에서 발사하며 피해가 들어가고, 09~12에서 반동으로 총구가 위로 튀었다가 내려온다. 적에게 이동하던 동작은 없앴다.
- 피격: 몸을 움츠리며 얼굴을 조금 정면으로 돌리고 한쪽 눈을 찡그린다. 체력이 실제로 줄었을 때만 재생하고, 방어도로 모두 막으면 재생하지 않는다.
- 조준 중에 맞으면 발사가 먼저다. 발사한 뒤에 맞으면 반동을 끊고 피격 모션을 재생한다.

[PlayerManager.cs](../../Assets/Scenes/4.BattleScene/Scripts/Manager/PlayerManager.cs)의 `CoShoot`과 `PlayHitMotion`에서 제어한다.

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
