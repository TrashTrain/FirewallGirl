# 집행자, 망각, 언렌더드의 돌진 공격

[집행자와 망각](Preview/DiskRush.gif) · [언렌더드 네 형태](Preview/UnrenderedRush.gif) · [여섯 공격 ⅓배속](Preview/BossRush_Slow.gif) · [회수, 박살 2연타, 완전 방어](Preview/RushExtras.gif)

## 전투 타이밍

| 보스 | 동작과 명중 효과 | 준비 | 돌진 | 도착해서 치켜듦 | 스미어 | 명중 시점 | 타격 정지 | 전체 |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| 집행자.ZIP 페이즈 1 | 팔을 치켜들었다가 발톱으로 찌른다. 금빛 지퍼가 갈라지며 파일이 튄다. | 0.20 | 0.10 | 0.14 | 0.06 | 0.50 | 0.07 | 0.80 |
| 집행자.ZIP 페이즈 2 | 긴 팔을 치켜들었다가 내지른다. | 0.18 | 0.10 | 0.14 | 0.06 | 0.48 | 0.07 | 0.78 |
| 집행자.ZIP 페이즈 3 | 커다란 손을 치켜들었다가 할퀸다. | 0.22 | 0.11 | 0.18 | 0.06 | 0.57 | 0.10 | 0.94 |
| 망각.NULL | 두 낫을 치켜들었다가 휘두른다. 붉은 소용돌이가 생긴다. | 0.24 | 0.11 | 0.16 | 0.06 | 0.57 | 0.08 | 0.91 |
| 오버클럭.BIOS | 불꽃을 치켜들었다가 내지른다. | 0.22 | 0.12 | 0.15 | 0.06 | 0.55 | 0.09 | 0.90 |
| 언렌더드 인간형 | 주먹을 뒤로 당겼다가 폴리곤 팔로 내지른다. 보라색 삼각망이 깨진다. | 0.18 | 0.11 | 0.13 | 0.06 | 0.48 | 0.07 | 0.78 |
| 코뿔소형 | 고개를 낮췄다가 뿔로 쳐올린다. 연보라색 결정이 솟는다. | 0.26 | 0.15 | 0.18 | 0.06 | 0.65 | 0.10 | 1.04 |
| 호랑이형 | 앞발을 들었다가 내리긋는다. 자홍색 발톱 자국 세 줄이 남는다. | 0.18 | 0.13 | 0.13 | 0.06 | 0.50 | 0.07 | 0.80 |
| 고릴라형 | 주먹을 높이 들었다가 내지른다. 번개와 함께 큐브가 튄다. | 0.26 | 0.13 | 0.20 | 0.06 | 0.65 | 0.11 | 1.05 |
| 고릴라형의 리소스 회수 | 도착해서 손을 뻗어 움켜쥔다. | 0.24 | 0.11 | 0.16 | - | 0.57 | 0.08 | 0.89 |

시간은 초 단위다. [BossStrike.cs](../../Assets/Scenes/4.Enemy/Scripts/VirusData/BossStrike.cs)가 공격마다 준비 시간, 도약 높이, 타격점과 정지 시간을 지정한다. [Virus.cs](../../Assets/Scenes/4.Enemy/Scripts/VirusData/Virus.cs)의 CoStrike는 준비 네 장, 돌진 05, 도착해서 치켜드는 한 장, [스미어](README.md#타격-직전-스미어), 접촉 07, 마무리 08~11 순서로 재생하고 시작 위치로 즉시 복귀한다. 돌진하는 동안에는 공격 자세를 쓰지 않는다. 한 걸음 앞에 멈춰 치켜든 뒤 스미어와 함께 나머지 거리를 파고든다. 치켜드는 그림은 `Tools/pack_smear.py`의 `POSES`가 정한다. 정규화 시간 0.5에 접촉과 피해 판정을 맞춘다. 전역 시간 배율은 바꾸지 않는다.

[StrikeEffects.cs](../../Assets/Scenes/4.Enemy/Scripts/VirusData/StrikeEffects.cs)는 돌진 중의 전신 잔상과 0.36초짜리 명중 효과를 재생한다. 언렌더드 프리팹의 기본 효과는 인간형이며 추가 배열 순서는 코뿔소, 호랑이, 고릴라다. 박살은 두 차례 타격하고 리소스 회수는 기존 Recover 동작에 고릴라형 명중 효과를 쓴다. 완전 방어 시 돌진 잔상과 방어 표시만 남는다. 가짜 공격에는 피해, 잔상, 폭발과 화면 효과가 없다.

## 리소스와 검증

- [시트와 클립](../../Assets/Scenes/4.Enemy/Animation/Boss) 중 Rush는 4열 3행, 셀 256×192다. Burst는 3열 2행, 셀 256×256이다. 클립의 60Hz는 키 편집 기준이다. 각 형태의 실제 재생 시간과 그림 크기는 [목록](BossSprites.json)의 개별 attackSettings를 따른다. [오버클럭과 분신](OverclockFlare.md)은 기존 Flare를 사용한다. 루트킷은 이번 변경에서 제외했다.
- Unity 2022.3.62f3 복사본에서 실제 프리팹과 스테이지별 배경, 스폰 위치를 사용해 30fps와 60fps로 12개 전투 사례씩 검사했다. 공격 코루틴을 직접 호출해 타격 횟수와 포즈, 방어, 효과 소멸, 원위치 복귀를 확인했다. 30fps 카메라 녹화에는 카드, 상태 표시와 가장자리 효과가 포함되지 않는다. 전체 스테이지 진행과 빌드 검증은 포함하지 않았다.

## 이미지 생성 기록

내장 이미지 생성 도구로 전신 동작과 효과를 그렸다. 아래 원본 경로와 전투용 경로는 프로젝트 루트 기준이다. 효과 원본의 위 두 행은 각 쌍의 첫 형태, 아래 두 행은 두 번째 형태에 해당한다.

### 집행자.ZIP

- ConceptArt/BattleSprites/Masters/Attack/Zipp_Rush.png
- Assets/Scenes/4.Enemy/Animation/Boss/Zipp_Rush.png
- Assets/Scenes/4.Enemy/Animation/Boss/Zipp_Rush.anim

~~~text
Draw ONE professional animation sprite sheet of the single original boss from the supplied idle sprite, part of the indie cyber game Firewall Girl. Reference is only the design. Newly draw 12 different whole-body action cels from scratch, no reused fragments. STRICT FOUR COLUMNS by THREE ROWS, exactly 12 isolated sprites on a 1536x1024 transparent landscape canvas. One full figure within each equal 384x341 cell. Entire silhouette and accessories fully inside its own cell, leaving clear empty gutters and margins. Fully transparent background, no ground, shadow, text, panels, frame numbers, grids, dividers, other actors or separate FX. All sprites face LEFT throughout, seen side view, never mirrored. Same body size across all frames. Use crisp chunky Japanese arcade fighting game pixel art matching reference, dark navy stepped outlines, sharply defined limited ramps of cel shaded colors. No blur, no watercolor, no gradient. Extremely readable full-body action with forceful line of action and big differences in silhouette. Match character, costume and colors throughout all twelve frames. Do not draw the explosion or victim as this game generates hit FX separately.
ZIPP the HDD executioner: a hovering dark purple-black faceless living shadow with black flame tuft, slim tapering smoky legs with no feet, two long black claw hands, bright yellow oversized high collar open jacket with silver zipper, streaming yellow zipper belts, a couple tiny folder icons flying behind. The attack uncoils like a spring and lashes a claw towards the left.
Row 1: 1 idle hovering left. 2 Raise the front claw, twist jacket open. 3 Lean BACK deeply, claw raised high overhead, flowing belts swing forward. 4 Curl up tight in midair like compressed file, one elbow out, head low.
Row 2: 5 Dive low to left, forward tilted head, pulled back claw. 6 horizontal fast swoop left, coat streams far back right. 7 shoulder rolls forward, arm starts uncoiling. 8 IMPACT: long fully stretched horizontal dark claw arm slashes far left at chest height, fingers spread at extreme left, yellow sleeve follows, body angled steeply forward, two belts flying straight back to right.
Row 3: 9 claw continues down-left, body follows through, coat kicks high. 10 Low swooping crouch, claw down. 11 arc up into hover, claws tuck in. 12 settle into upright hovering idle similar to start.
~~~

### 망각.NULL

- ConceptArt/BattleSprites/Masters/Attack/Null_Rush.png
- Assets/Scenes/4.Enemy/Animation/Boss/Null_Rush.png
- Assets/Scenes/4.Enemy/Animation/Boss/Null_Rush.anim

~~~text
Draw ONE professional animation sprite sheet of the single original boss from the supplied idle sprite, part of the indie cyber game Firewall Girl. Reference is only the design. Newly draw 12 different whole-body action cels from scratch, no reused fragments. STRICT FOUR COLUMNS by THREE ROWS, exactly 12 isolated sprites on a 1536x1024 transparent landscape canvas. One full figure within each equal 384x341 cell. Entire silhouette and accessories fully inside its own cell, leaving clear empty gutters and margins. Fully transparent background, no ground, shadow, text, panels, frame numbers, grids, dividers, other actors or separate FX. All sprites face LEFT throughout, seen side view, never mirrored. Same body size across all frames. Use crisp chunky Japanese arcade fighting game pixel art matching reference, dark navy stepped outlines, sharply defined limited ramps of cel shaded colors. No blur, no watercolor, no gradient. Extremely readable full-body action with forceful line of action and big differences in silhouette. Match character, costume and colors throughout all twelve frames. Do not draw the explosion or victim as this game generates hit FX separately.
NULL the forgetfulness virus. Precisely the reference: a floating black purple alien phantom of dark data fragments spiralling into a vivid magenta and red black hole in its chest, swept pointed armored angular dragon helm facing left, TWO massive curved black scythe blade arms with vivid red cutting edges, teal pixels in the wisp tail, no legs. Nonhuman. Animate a distinct rotation into a ferocious leftward horizontal scythe sweep.
Row 1: 1 idle, one scythe down one back. 2 Head rises, both sickles open wide. 3 Body leans far back as front scythe arcs up above head. 4 Compress into tight coil with both sickles wrapped around the spiral.
Row 2: 5 Pitch low, scythes fold back, windup. 6 Streak horizontally left with both scythes trailing behind. 7 Front scythe sweeps down & forward. 8 IMPACT fully extend the single long leading arm and its crescent cutting blade as far LEFT as possible at torso height, other blade high behind, torso torqued sideways, fragments trail to the right.
Row 3: 9 cut follows down left almost to ground, back scythe lifted. 10 low curled forward pose finishing swing. 11 recoil lift head, untwist both blades. 12 hover like start.
~~~

### 언렌더드.RAW 인간형

- ConceptArt/BattleSprites/Masters/Attack/UnrenderedRender_Rush.png
- Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedRender_Rush.png
- Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedRender_Rush.anim

~~~text
Draw ONE professional animation sprite sheet of the single original boss from the supplied idle sprite, part of the indie cyber game Firewall Girl. Reference is only the design. Newly draw 12 different whole-body action cels from scratch, no reused fragments. STRICT FOUR COLUMNS by THREE ROWS, exactly 12 isolated sprites on a 1536x1024 transparent landscape canvas. One full figure within each equal 384x341 cell. Entire silhouette and accessories fully inside its own cell, leaving clear empty gutters and margins. Fully transparent background, no ground, shadow, text, panels, frame numbers, grids, dividers, other actors or separate FX. All sprites face LEFT throughout, seen side view, never mirrored. Same body size across all frames. Use crisp chunky Japanese arcade fighting game pixel art matching reference, dark navy stepped outlines, sharply defined limited ramps of cel shaded colors. No blur, no watercolor, no gradient. Extremely readable full-body action with forceful line of action and big differences in silhouette. Match character, costume and colors throughout all twelve frames. Do not draw the explosion or victim as this game generates hit FX separately.
Unrendered in humanoid form. Original young adult female cyber sorcerer with long curly dark purple hair, black eye mask, violet eyes, oversized black purple circuit hoodie, purple pleated skirt, black tights and small violet sneakers. Her ONE glowing attacking arm is faceted violet polygon wireframe, her other normal arm in a dark oversized sleeve kept back. Violet polygon wire-mesh dissolves from hair tips. Hovering. Draw a strong lunging straight punch with the neon mesh fist.
Row 1: 1 hover upright facing left. 2 bend knees, clench luminous wire fist. 3 draw attacking elbow back dramatically beside ribcage, twist torso away. 4 compress into crouch with leading knee up, glowing fist cocked back.
Row 2: 5 lean into dash head forward. 6 take off flying almost horizontal left with trailing leg straight, curls streaming right. 7 twist shoulder forward, fist halfway out. 8 IMPACT: strongly extended punch perfectly straight to the LEFT of the screen at shoulder height with a big foreshortened luminous purple wireframe fist, entire arm stretched out, rear arm clearly held back. Deep left lunge, one knee raised, trailing leg extended to right. Hair lashes to right.
Row 3: 9 overextend as fist follows down left. 10 swing glowing arm down toward ground and bend forward. 11 draw it back, recoil into hover, knees bent and hair rising. 12 return to upright idle facing left.
~~~

### 언렌더드.RAW 코뿔소형

- ConceptArt/BattleSprites/Masters/Attack/UnrenderedRhino_Rush.png
- Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedRhino_Rush.png
- Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedRhino_Rush.anim

~~~text
Draw ONE professional animation sprite sheet of the single original boss from the supplied idle sprite, part of the indie cyber game Firewall Girl. Reference is only the design. Newly draw 12 different whole-body action cels from scratch, no reused fragments. STRICT FOUR COLUMNS by THREE ROWS, exactly 12 isolated sprites on a 1536x1024 transparent landscape canvas. One full figure within each equal 384x341 cell. Entire silhouette and accessories fully inside its own cell, leaving clear empty gutters and margins. Fully transparent background, no ground, shadow, text, panels, frame numbers, grids, dividers, other actors or separate FX. All sprites face LEFT throughout, seen side view, never mirrored. Same body size across all frames. Use crisp chunky Japanese arcade fighting game pixel art matching reference, dark navy stepped outlines, sharply defined limited ramps of cel shaded colors. No blur, no watercolor, no gradient. Extremely readable full-body action with forceful line of action and big differences in silhouette. Match character, costume and colors throughout all twelve frames. Do not draw the explosion or victim as this game generates hit FX separately.
Unrendered gigantic armored DARK VIOLET RHINOCEROS, big crystal lilac upcurving nasal horn and small horn, black mask, narrow glowing lavender eye, geometric low-poly purple armor, glowing circuitry and polygon motif on flank, bright wireframe fragments making up part of the rump. Always in side profile on FOUR short stocky legs, heavy, no rider. Attack is a brutal low charging headbutt followed by upwards horn scoop. Keep feet on consistent ground line bottom of each cell. Keep the same mass and head size, no clipping.
Row 1: 1 idle on four feet. 2 paws the ground lifting a forefoot. 3 rear up slightly lifting head and chest high, forefeet lifted. 4 head dives down into a deep crouch with forefeet far forward, horn lowered.
Row 2: 5 shoulders compress very low, braced for charge. 6 charges horizontally left head down, extended gallop, back feet flying back. 7 forelegs gather under belly, horn level with ground pointed left. 8 IMPACT thrust head and crystal horn far left and upwards towards torso height of invisible opponent, shoulder drives low forward, powerful rear legs stretched behind.
Row 3: 9 violently toss head UP horn raised with forelegs off ground. 10 heavy front foot landing and shoulders sinking. 11 shakes head up and braces. 12 standing on four feet like start.
~~~

### 언렌더드.RAW 호랑이형

- ConceptArt/BattleSprites/Masters/Attack/UnrenderedTiger_Rush.png
- Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedTiger_Rush.png
- Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedTiger_Rush.anim

~~~text
Draw ONE professional animation sprite sheet of the single original boss from the supplied idle sprite, part of the indie cyber game Firewall Girl. Reference is only the design. Newly draw 12 different whole-body action cels from scratch, no reused fragments. STRICT FOUR COLUMNS by THREE ROWS, exactly 12 isolated sprites on a 1536x1024 transparent landscape canvas. One full figure within each equal 384x341 cell. Entire silhouette and accessories fully inside its own cell, leaving clear empty gutters and margins. Fully transparent background, no ground, shadow, text, panels, frame numbers, grids, dividers, other actors or separate FX. All sprites face LEFT throughout, seen side view, never mirrored. Same body size across all frames. Use crisp chunky Japanese arcade fighting game pixel art matching reference, dark navy stepped outlines, sharply defined limited ramps of cel shaded colors. No blur, no watercolor, no gradient. Extremely readable full-body action with forceful line of action and big differences in silhouette. Match character, costume and colors throughout all twelve frames. Do not draw the explosion or victim as this game generates hit FX separately.
Unrendered tiger. Huge fierce purple and black striped cyber tiger, lavender cheek fur, black eye mask, bared fangs, pointed ears, glowing lilac stripes, violet circuit mesh on ONE front lower leg and tip of long curled striped tail. Nonhumanoid feline, exact FOUR legs. Dynamic bounding pounce towards LEFT then claw rake, very clear differences in silhouette. Keep entire curled tail in each cell. Consistent floor baseline.
Row 1: 1 prowl left. 2 lower shoulders, head forward, tail raises. 3 rock weight back with forepaws lifted, gathering hind legs. 4 pounce crouch extremely low, haunches high and front paws forward.
Row 2: 5 spring off hind feet angled up-left, tuck forepaws. 6 fly left high arching pounce airborne with hind legs trailing. 7 twist chest leading paw raised to swipe. 8 IMPACT extreme silhouette: midair stretched horizontally left, ONE giant luminous mesh forepaw reaches FAR LEFT past head with claws extended raking left at midheight, other paw curled under, hind legs straight back, roaring mouth open.
Row 3: 9 follow through slashing paw downward to left toward ground. 10 lands in extremely low crouch, back legs still in air, tail high. 11 gathers feet, rising back up. 12 standing prowl like start.
~~~

### 언렌더드.RAW 고릴라형

- ConceptArt/BattleSprites/Masters/Attack/UnrenderedGorilla_Rush.png
- Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedGorilla_Rush.png
- Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedGorilla_Rush.anim

~~~text
Draw ONE professional animation sprite sheet of the single original boss from the supplied idle sprite, part of the indie cyber game Firewall Girl. Reference is only the design. Newly draw 12 different whole-body action cels from scratch, no reused fragments. STRICT FOUR COLUMNS by THREE ROWS, exactly 12 isolated sprites on a 1536x1024 transparent landscape canvas. One full figure within each equal 384x341 cell. Entire silhouette and accessories fully inside its own cell, leaving clear empty gutters and margins. Fully transparent background, no ground, shadow, text, panels, frame numbers, grids, dividers, other actors or separate FX. All sprites face LEFT throughout, seen side view, never mirrored. Same body size across all frames. Use crisp chunky Japanese arcade fighting game pixel art matching reference, dark navy stepped outlines, sharply defined limited ramps of cel shaded colors. No blur, no watercolor, no gradient. Extremely readable full-body action with forceful line of action and big differences in silhouette. Match character, costume and colors throughout all twelve frames. Do not draw the explosion or victim as this game generates hit FX separately.
Unrendered gorilla form. An absolutely enormous muscular gorilla in black and dark-purple angular faceted armor-like fur, black angular brow mask, luminous violet eyes, violet circuit lines down the huge forearms, polyhedron symbol on shoulder and back partly disintegrating into violet wireframe triangles. One pair of giant gorilla fists and 2 short legs. Huge power and weight, in a knuckle-walking broad stance. Throws a massive horizontal haymaker leftwards. Keep same floor baseline and consistent bulk.
Row 1: 1 idle bent forward knuckles down. 2 straighten and lift fists to chest. 3 stand tall pounding chest, open roaring mouth. 4 pull one massive attacking arm up behind head, other fist low, twist torso far back.
Row 2: 5 sink low in deep crouch pushing off knuckles. 6 charge forward to left, fist behind back, huge hunched shoulders. 7 swing one shoulder forward with bent elbow, knuckles halfway forward. 8 IMPACT huge straight punch: massive forearm and closed fist FULLY EXTEND horizontally toward far LEFT at chest height of enemy, head behind punch, other arm tucked back across hip, legs splayed grounding huge force.
Row 3: 9 keep punch extended following through lower left. 10 fist slams down into floor as gorilla hunches very low, back raised. 11 lift head, straighten on knuckles. 12 ready pose like start.
~~~

### Disk 효과

- ConceptArt/BattleSprites/Masters/Attack/Disk_Bursts.png
- Assets/Scenes/4.Enemy/Animation/Boss/Zipp_Burst.png
- Assets/Scenes/4.Enemy/Animation/Boss/Null_Burst.png

~~~text
Create a transparent pixel art game FX spritesheet. PORTRAIT 1024 wide x 1536 tall layout: precisely THREE COLUMNS by FOUR ROWS. EXACTLY TWELVE isolated non-overlapping impact explosions at 12 evenly spaced cell centers. Two distinct elemental attacks, SIX frames each. No characters, no limbs, no animals, no weapons, only hit effects. Each frame stays in its own square cell. Leave 10% clear margin around each effect. True transparent background. No shadows, labels, numbers, grid, borders, outline around cells or floor. Hard-edged anime arcade fighting game pixel art, crisp chunky pixels, intense contrast, sharp ivory cores, nested vibrant colors, sweeping angular streaks and digital sparks. No blurry halo. All energy travels towards left. The effects must be legible on dark backgrounds.
For each 6-frame effect draw from left to right in 2 rows of 3: frame 1 tight small four point ignition at center; 2 large brilliant white-hot starburst and signature motif; 3 powerful fully expanded signature shape with a transparent opening appearing in the center; 4 broken apart open thin shockwave with large hollow center and outward flying debris; 5 a few radiating slivers and small glowing pieces drifting outward, mostly empty; 6 only a handful of tiny sparkling pixels and shards fading away.
TOP HALF, rows ONE and TWO: bright sunny YELLOW GOLD zipper rip, a fast slashing diagonal gold lightning blade splitting open in two symmetrical curving lines of flying gold ZIPPER TEETH. Little golden pixel folder icons and white flecks as the zipper breaks, vivid amber orange edges.
BOTTOM HALF rows THREE and FOUR: dark CRIMSON and hot-pink VORTEX. Two magenta sickle arcs slice in a whirling spiral around a black hole, deep wine shadow, sharp pink-red cut lines, a few teal data shards.
~~~

### Mesh 효과

- ConceptArt/BattleSprites/Masters/Attack/Mesh_Bursts.png
- Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedRender_Burst.png
- Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedRhino_Burst.png

~~~text
Create a transparent pixel art game FX spritesheet. PORTRAIT 1024 wide x 1536 tall layout: precisely THREE COLUMNS by FOUR ROWS. EXACTLY TWELVE isolated non-overlapping impact explosions at 12 evenly spaced cell centers. Two distinct elemental attacks, SIX frames each. No characters, no limbs, no animals, no weapons, only hit effects. Each frame stays in its own square cell. Leave 10% clear margin around each effect. True transparent background. No shadows, labels, numbers, grid, borders, outline around cells or floor. Hard-edged anime arcade fighting game pixel art, crisp chunky pixels, intense contrast, sharp ivory cores, nested vibrant colors, sweeping angular streaks and digital sparks. No blurry halo. All energy travels towards left. The effects must be legible on dark backgrounds.
For each 6-frame effect draw from left to right in 2 rows of 3: frame 1 tight small four point ignition at center; 2 large brilliant white-hot starburst and signature motif; 3 powerful fully expanded signature shape with a transparent opening appearing in the center; 4 broken apart open thin shockwave with large hollow center and outward flying debris; 5 a few radiating slivers and small glowing pieces drifting outward, mostly empty; 6 only a handful of tiny sparkling pixels and shards fading away.
TOP HALF rows 1-2 neon PURPLE wireframe punch: violet concentric polygonal hexagon shock ring, rotating lavender triangulated glowing wire-frame meshes shattering into violet triangular bits, tiny cyan and magenta glitch pixels.
BOTTOM HALF rows 3-4 icy LAVENDER crystal horn impalement: a violent leftward horizontal lance of ivory and blue-lilac amethyst crystal spikes erupting outwards in jagged straight diagonal spears, blue-indigo and violet faceted prism debris.
~~~

### Beast 효과

- ConceptArt/BattleSprites/Masters/Attack/Beast_Bursts.png
- Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedTiger_Burst.png
- Assets/Scenes/4.Enemy/Animation/Boss/UnrenderedGorilla_Burst.png

~~~text
Create a transparent pixel art game FX spritesheet. PORTRAIT 1024 wide x 1536 tall layout: precisely THREE COLUMNS by FOUR ROWS. EXACTLY TWELVE isolated non-overlapping impact explosions at 12 evenly spaced cell centers. Two distinct elemental attacks, SIX frames each. No characters, no limbs, no animals, no weapons, only hit effects. Each frame stays in its own square cell. Leave 10% clear margin around each effect. True transparent background. No shadows, labels, numbers, grid, borders, outline around cells or floor. Hard-edged anime arcade fighting game pixel art, crisp chunky pixels, intense contrast, sharp ivory cores, nested vibrant colors, sweeping angular streaks and digital sparks. No blurry halo. All energy travels towards left. The effects must be legible on dark backgrounds.
For each 6-frame effect draw from left to right in 2 rows of 3: frame 1 tight small four point ignition at center; 2 large brilliant white-hot starburst and signature motif; 3 powerful fully expanded signature shape with a transparent opening appearing in the center; 4 broken apart open thin shockwave with large hollow center and outward flying debris; 5 a few radiating slivers and small glowing pieces drifting outward, mostly empty; 6 only a handful of tiny sparkling pixels and shards fading away.
TOP HALF rows 1-2 ferocious bright MAGENTA and violet TIGER CLAW CUTS. Three extremely distinct parallel curving diagonal slash trails like a /// swipe with bright pink-white core and dark violet graphic speed shards, torn magenta ribbons.
BOTTOM HALF rows 3-4 giant deep VIOLET heavy ground-shaking concussive impact with circular jagged lilac thunder shockwave and explosive blocky solid dark purple obsidian CUBES flying radially, light purple lightning cracks and square digital debris.
~~~
