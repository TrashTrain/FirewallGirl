"""일반 몬스터와 보스가 쓰러지는 3자세를 한 장에 그린다. 프로젝트 루트에서 실행: python ConceptArt/Monsters/gen_fall.py [이름...]
칸 순서: 마지막 피격, 무너짐, 쓰러짐. 전투에서 쓰는 방법은 README.md에 있다."""
import json, os, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from PIL import Image
sys.path.insert(0, 'ConceptArt'); from codex_image import draw
OUT = 'ConceptArt/Monsters/Masters/Fall/'; MOB = 'Assets/Scenes/4.Enemy/Enemy/Image/Monster/'; BOSS = 'Assets/Scenes/4.Enemy/Enemy/Image/Boss/'
COMMON = '''Create ONE PIXEL ART POSE SHEET of the EXACT SAME monster as the attached sprite, for a retro 2D side-view battle game. It shows the monster being DEFEATED.
Layout: wide landscape canvas 3:2, invisible 3 columns in ONE row, exactly 3 separate poses, one centered in each equal column, all standing on the same ground height. Wide empty transparent gaps between neighbours; nothing crosses into another column. No grid lines, labels, letters, numbers, ground line, shadow or scenery. TRUE TRANSPARENT background.
Identity lock: same body parts, proportions, colors, materials, face, props and LEFT-facing side view as the attached sprite in every pose. Same body scale in every pose. Change only the pose and the small effects described.
Style: same chunky 16-bit arcade pixel art as the attached sprite, enlarged nearest-neighbor square pixels, dark navy 1-2 pixel contour, limited flat palette, no anti-alias, no gradients, no glow, no blur. Effects are few chunky solid pixel shapes attached close to the body. No blood, no gore.
The hit comes from the LEFT, so the body is thrown back to the RIGHT. Poses must be strongly different and readable in a tenth of a second. The third pose must be LOW and FLAT on the ground, clearly lifeless, less than half the standing height.
'''
M = {
 'Troy': 'neck and front wheels thrown up and back, a wooden plank cracking off. 2 COLLAPSE: one wheel snapped off, cart tilted, horse head dropping. 3 DOWN: toppled over on its side, wheels in the air, neck limp on the ground, flank hatch hanging open, eyes dark.',
 'Worm': 'head whipped back to the right, mouth ring open in pain, one spike flying. 2 COLLAPSE: raised body folding down, head falling. 3 DOWN: whole body stretched limp and flat on the ground, mouth ring slack, inner light off.',
 'BombVirus': 'body knocked back on one foot, chain snapping, fuse bent. 2 COLLAPSE: falling backwards, feet up, crystals breaking off. 3 DOWN: rolled over on its back, fuse burnt out with a small grey smoke puff, red cracks turned dark, broken chain on the ground. It does NOT explode.',
 'ErrorVirus': 'hood thrown back, mask cracking, cyan shard flying from the hand. 2 COLLAPSE: cloak sinking down, arms limp, mask tilted. 3 DOWN: an empty flat heap of the green cloak on the ground with the cracked mask lying on it, cables limp, few dark square pixels.',
 'MemoryLeak': 'body flipped up, legs in the air, chip shell cracking. 2 COLLAPSE: legs buckling, body dropping on its side. 3 DOWN: upside down on its shell, legs curled up, small magenta puddle, eyes dark.',
 'SsdRootkit': 'drill horn thrown up and back, white plates cracking. 2 COLLAPSE: roots giving way, horn dropping. 3 DOWN: flat on the ground, broken drill horn tip lying beside it, roots limp, eye dark.',
 'Ransomware': 'shackle popping open, both arms flung back, chains loose. 2 COLLAPSE: falling to its knees, keyhole eye dimming. 3 DOWN: lying flat on its back, shackle open, limp chains on the ground, keyhole dark, yellow folder released beside it.',
 'RamLeak': 'RAM bell knocked back to the right, orange drops flying. 2 COLLAPSE: sinking to the ground, tentacles folding under it. 3 DOWN: RAM bell lying tilted on the ground, tentacles melted into a flat orange puddle, windows dark.',
 'Fragment': 'shard knocked spinning backwards, legs up. 2 COLLAPSE: falling on its side. 3 DOWN: shard lying flat and broken in two pieces on the ground, eye dark, orange veins gone out.',
 'FragmentEnhanced': 'chest blown back, shoulder shard breaking loose. 2 COLLAPSE: falling to its knees, shards separating, orange core dim. 3 DOWN: a low heap of separate red RAM shards on the ground, no light.',
 'BufferOverflow': 'body thrown back, belly container cracking with orange liquid. 2 COLLAPSE: front legs buckle, RAM bars sliding off the back. 3 DOWN: lying flat on its belly deflated, jaw open on the ground, empty belly container, flat orange puddle.',
 'CoolerFan': 'front legs lifted off the ground, head thrown back, one fan blade broken. 2 COLLAPSE: legs buckling, fins drooping. 3 DOWN: rolled over on its back shell, legs limp in the air, stopped dark fan.',
 'VramBuffer': 'torso knocked back, memory cells flickering off, one block breaking away. 2 COLLAPSE: on its knees, one arm fallen off. 3 DOWN: a low heap of collapsed purple blocks on the ground, all cells dark.',
 'HeatThrottle': 'head thrown back, back plates breaking off. 2 COLLAPSE: legs buckling, body sinking. 3 DOWN: lying flat on its side, tongue out, plates cold and grey, one small smoke puff.',
 'Zipp': 'black body bent backwards, folder jacket flying open, folders scattered. 2 COLLAPSE: black body dissolving into chunky dark pixels, the jacket sinking down. 3 DOWN: only the empty yellow zipper jacket lying flat on the ground as a crumpled heap, zipper wide open, few dark pixels leaking out, one folder beside it.',
 'Null': 'scythe arm thrown up, chest vortex cracking with white cracks. 2 COLLAPSE: body falling, vortex shrinking, one scythe stuck in the ground. 3 DOWN: lying flat, both scythe arms limp on the ground, vortex closed and dark, scattered cyan shards.',
 'Overclock': 'body arched back, RAM gauge ring shattering, flames blown away. 2 COLLAPSE: fallen on both knees, head down, arms hanging, last small flame, no ring. 3 DOWN: the white-haired man in the navy coat lying face-down and unconscious on the ground, coat spread out, no fire, thin grey smoke.',
 'UnrenderedRhino': 'horned head thrown up, front legs off the ground, purple shards flying. 2 COLLAPSE: front knees buckled, head hitting the ground. 3 DOWN: lying heavily on its side, legs limp, large part of the back turned into thin wireframe, circuits dark.',
 'UnrenderedTiger': 'twisted backwards in the air, mouth open. 2 COLLAPSE: crashing on its shoulder, legs folding. 3 DOWN: lying flat on its side with legs stretched limp and tail on the ground, large part of the body turned into thin wireframe, stripes dark.',
 'UnrenderedGorilla': 'chest blown back, both arms flung out, purple shards flying. 2 COLLAPSE: on its knees, one fist holding the ground, head down. 3 DOWN: lying flat face-down, arms stretched limp, large part of the back turned into thin wireframe with loose shards, circuits dark.',
 'RootkitZero': 'golden halo crown shattering, body arched back, red strings snapping. 2 COLLAPSE: robe sinking to the ground, thin black hand reaching up. 3 DOWN: the empty black, red and gold robe lying flat as a crumpled heap, broken halo pieces and the snapped strings beside it, red eye dark.',
}
def run(n):
    left = (MOB if os.path.exists(MOB + n + '_Left.png') else BOSS) + n + '_Left.png'
    i = Image.open(left).convert('RGBA'); i = i.crop(i.getbbox()); ref = tempfile.mkdtemp() + '/ref.png'; i.resize((i.width * 6, i.height * 6), 0).save(ref); refs = [ref]
    for r in json.load(open('ConceptArt/ArtReferences.json', encoding='utf-8'))['references']:
        if r['id'] == n: refs.append(r['file'])
    extra = '' if len(refs) == 1 else 'The second attached image is only the original design for details. Draw in the pixel art style of the first image.\n'
    return draw(n, COMMON + extra + 'POSES, left to right. 1 LAST HIT: ' + M[n], refs, OUT + n + '.png')
if __name__ == '__main__':
    with ThreadPoolExecutor(7) as ex: list(ex.map(run, sys.argv[1:] or M))
