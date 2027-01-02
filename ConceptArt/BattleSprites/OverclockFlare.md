# 오버클럭의 화염 장타

[실시간](Preview/Overclock_Flare.gif) · [1/3 속도](Preview/Overclock_Flare_Slow.gif) · [분신 명중과 본체 방어 판정](Preview/Overclock_Decoy_Block.gif)

[림버스 컴퍼니](https://store.steampowered.com/app/1973530/Limbus_Company/)의 근접전에서 공격하는 쪽의 실루엣과 충돌 지점이 강조되는 구성을 참고했다. 오버클럭의 한쪽 팔은 서류철을 가슴에 고정하고 다른 팔은 불꽃을 모아 손바닥으로 내지른다. 몸이 먼저 쏠리고 코트 자락이 따라오며, 타격 후 손을 아래로 쓸어내린다.

## 연결과 시간

- [전신 원본](Masters/Attack/Overclock_Flare.png)에서 전신 단위로 12장을 분리해 [게임 시트](../../Assets/Scenes/4.Enemy/Animation/Boss/Overclock_Flare.png)로 정렬했다. 각 칸은 256×160, 4열 3행이고 중앙 피벗을 쓴다. 기준 원화와 대기 스프라이트만 외형 참고로 넣었다.
- [폭발 원본](Masters/Attack/Overclock_Burst.png)은 [256×256, 3열 2행](../../Assets/Scenes/4.Enemy/Animation/Boss/Overclock_Burst.png)으로 묶었다. 붉은 계기판이 깨지며 바깥으로 번졌다가 잔불로 사라진다.
- 본체와 분신은 Overclock.controller의 BossAttack 상태에서 [Overclock_Flare.anim](../../Assets/Scenes/4.Enemy/Animation/Boss/Overclock_Flare.anim)을 재생한다. AttackTime이 0.5에 도달하면 07번 포즈의 손바닥과 피해 판정이 일치한다. 클립의 60Hz는 키 편집 기준이고 전투 시간은 [BossStrike.cs](../../Assets/Scenes/4.Enemy/Scripts/VirusData/BossStrike.cs)에서 조절한다.
- [StrikeEffects.cs](../../Assets/Scenes/4.Enemy/Scripts/VirusData/StrikeEffects.cs)는 전신 잔상과 0.36초 폭발을 표시한다. 완전히 방어하면 잔상과 방어 표시는 남고 폭발은 생략한다.

| 경과 시간 | 포즈 | 동작 |
|---|---|---|
| 0~0.22초 | 00, 01, 03, 04 | 불꽃을 키우고 몸을 접어 추진력을 모은다. |
| 0.22~0.34초 | 05 | 몸을 수평으로 뻗어 돌진한다. |
| 0.34~0.49초 | 02 | 아이 앞에 도착해 불꽃을 치켜든다. |
| 0.49~0.55초 | 스미어 | 불꽃의 궤적과 함께 파고든다. |
| 0.55~0.64초 | 07 | 손바닥으로 타격하고 충돌 자세를 잠깐 유지한다. |
| 0.64~0.90초 | 08~11 | 팔과 코트가 내려오며 자세를 회복한 뒤 원위치로 돌아간다. |

시간은 설계값이며 실제 시간은 렌더링 프레임 간격에 따라 달라진다. Unity 2022.3.62f3에서 테스트용 전투 씬으로 30fps와 60fps 재생을 확인했다. 캡처는 전투 카메라와 스테이지 스폰 위치를 사용했다. Canvas의 카드, 상태 표시, 붉은 가장자리 효과는 영상에 포함하지 않았다.

## 제작 프롬프트

내장 이미지 생성 도구를 사용했다. 전신 참고 이미지 순서는 [전투 대기 이미지](../../Assets/Scenes/4.Enemy/Enemy/Image/Boss/Overclock_Left.png), [기준 원화](../Bosses/03-RAM-Overclock.png)다.

### 전신

```text
Create a completely NEW animation spritesheet for Firewall Girl's original boss Overclock.BIOS. Both provided images are identity references only: image 1 is the existing tiny in-game idle for pixel style, proportions and colors, image 2 is the costume model. Newly draw each complete figure from scratch for this fight animation.

STRICT GRID: wide landscape 3:2 canvas, exactly FOUR columns by THREE rows of evenly spaced isolated sprites (12 poses). Each occupies one equal cell, including all boots, hair, coat tails, flames and floating ring. Everything stays inside its cell with a clear transparent gutter between poses. True transparent background. No floor, no shadows, no letters, no labels, no grid lines, no framing. Each sprite about 78% of cell height when standing. Same head size across the entire sheet. Smaller vertical extent in crouching or flying poses. Consistent pixel art sprites, crisp chunky stair-step outline in midnight purple, limited flat pixel clusters with bright colored rim highlights like an arcade fighting game. NO gradients, no blur.

One adult lean silver-haired male hovering office director consistently facing LEFT in every cell, black featureless face mask with a single amber pulse, dark navy formal pants, dark long split coat with orange and blue piping, black gloves, brown dress shoes, bright fragmented circular red RAM gauge floating directly behind his shoulders, flame streaks. IMPORTANT ACTING: one non-attacking arm grips a single small charcoal clipboard with a white paper tight against his chest the whole time, angled up to the right of his chest. Only the free hand on the viewer's LEFT attacks. Keep the two arms clearly separate. No other weapons. Strong, wildly distinct silhouette changes with a physical line of action. His special is a leftward dive into a brutally fast blazing open-palm thrust. Compact orange fire gathers in his free hand. The large explosion is a separate in-game effect, here only show the hand flame.

Top row 4 anticipation poses left to right:
1 Hover upright facing left, free arm reaching diagonally down left with fingers spread, long coat hangs down, ankles pointed.
2 Turn the upper body, bring that open palm up, ignite a small orange flame over it, lift one knee.
3 Lean backwards dramatically, drawing the blazing attacking hand up above shoulder height as if winding up to throw, coat fans forward. Keep clipboard held close.
4 Compress down hard in midair, leading knee tucked up, head lowered and shoulders twisted, elbow pulled back, fist incandescent.
Middle row 4 launch poses:
5 Pitch forward sharply, coiling over the raised knee, flame in the hand held close to chest.
6 Rocket headfirst horizontally LEFT, one knee bent and rear leg trailing, long coat tails streaming almost horizontally right.
7 Fly left and rotate the shoulder forward, unfold the attacking forearm halfway towards the left at chest height, other arm grips folder.
8 IMPACT. Very strong graphic silhouette: enormous reach, airborne full extension, shoulder lunging, striking arm perfectly straight horizontally left at chest height, black open vertical palm, small yellow fire at palm, torso almost horizontal, legs and split coat flying back to the right.
Bottom row 4 follow-through poses:
9 Power through, lean even lower, striking hand still stretched fully to left and slanting slightly downward, flame whips from wrist to left.
10 Follow through sweeping the attacking hand downward towards the lower left, knee swings under body, coat flies up.
11 Recoil curl, return to hovering with both knees bent, rising torso and windblown coat, smoking hand gradually pulled inward.
12 Return upright with attacking arm loosely lowered, clipboard secured and legs hanging down, fire settles, near first stance.
Keep the figure intact in each cell, clean separated frames in a precise 4x3 grid.
```

### 타격 효과

```text
Create a single 2D video game VFX spritesheet for one evolving, fierce fiery overclock combustion hit. Exactly SIX DISTINCT FX FRAMES arranged on a precise 3-column 2-row even grid on a wide 1536x1024 landscape canvas. The background must be genuinely 100% TRANSPARENT. Six fully separate compact effects each centered in its own square uniform cell with generous entirely transparent margins (minimum 12% of each cell width), none touching another. Each is a standalone explosion effect with NO character, NO hands, no environment, NO shadow or floor, NO typography, NO numbers, no UI boxes, no cell markers.

Dramatic highly graphic hand-drawn anime fighting game hit spark in chunky arcade pixel art. A fire-powered CPU breaking the speed limit. Crisp hard edged angular flame tongues, curved blade-like trailing licks of fire, bright white-hot ivory core with nested lemon yellow, bright amber, vivid vermilion, and blood red edges, a few dark maroon accent pixels. Fine fragments are square digital sparks. A BROKEN circular red segmented clocklike turbine gauge motif with gold tick stripes explodes around the flash. Side-view, centered at contact, main force travelling right to LEFT. Strong diagonals and starshaped lens-cut glints. Visually striking with bold shapes and sharp negative spaces. No blurry smoke, no haze. All stages originate from same center of each cell. Maximum diameter 78% cell width. Keep the compositions clean, impactful and easily readable over dark navy backgrounds.
TOP row, reading left to right:
1. Beginning: very tight small blazing angular white gold four point star, intense horizontal and sharp diagonal radiating shards, two thin orange arcs about to ignite, small ring.
2. PEAK: brilliant white central starburst erupting outward into a whirling, exploding circular sun of serrated flames, long diagonal spikes pointing lower left and upper right, red fragments of broken gauge visible around the outside.
3. Expansion: broken orange disk shockwave blooming in blades of flame, centrifugal red segmented ring spinning and ripping apart, a new small transparent opening in center.
BOTTOM row:
4. Dissipation: split open ring of intense angular swirling orange yellow flame curling into two big flicks, flying radially outward, generous TRANSPARENT hollow center.
5. Burnout: several slender detached curved flame streaks, red digital shards drifting outward across a nearly empty cell, mostly transparent, no remaining inner core or ring.
6. End: only a sparse handful of tiny fading angular orange sparks and floating glowing red square embers in a loose spiral, nearly gone.
All six effects are isolated cutouts on transparent background, no edge cropping.
```
