"""집행자.ZIP의 페이즈 2(ZippCoat)와 페이즈 3(ZippOpen) 모션 원본을 그린다. 프로젝트 루트에서 실행: python ConceptArt/BattleSprites/Tools/gen_zipp_forms.py [이름_시트...]
기준은 ConceptArt/Bosses/ZippPhases/A.png다. 전투용으로 줄이고 대기 모션을 만드는 것은 pack_zipp_forms.py가 한다."""
import os, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from PIL import Image
sys.path.insert(0, 'ConceptArt'); from codex_image import draw
OUT = 'ConceptArt/BattleSprites/Masters/ZippForms/'; BOSS = 'Assets/Scenes/4.Enemy/Enemy/Image/Boss/'
COMMON = '''Create ONE PIXEL ART ANIMATION SHEET of the EXACT SAME boss as attached image 1, for a retro 2D side-view battle game. Image 1 is the reference sprite of this form. {second}
Layout: {grid}. Invisible equal cells, exactly one complete figure centered in every cell, never touching or crossing into a neighbour cell, wide empty transparent gutters, nothing cropped at the edges. No grid lines, letters, numbers, ground line, shadow or scenery. TRUE TRANSPARENT background.
Identity lock in every pose: {who} He faces LEFT and floats, no ground contact. Same body scale, proportions and colors in all cells. The head is always a faceless dark smoke shape without eyes or mouth.
Style: same chunky 16-bit arcade pixel art as image 1, enlarged nearest-neighbor square pixels, dark navy 1-2 pixel contour, limited flat palette of indigo black, folder yellow, ochre and silver, no anti-alias, no gradients, no glow, no blur. Effects only as few chunky solid pixels close to the body. No blood, no gore. Poses must be strongly different, readable in a tenth of a second.
'''
WHO = {'ZippCoat': 'a tall slim human-like executioner made of dark indigo smoke, wearing a long yellow folder coat zipped shut from hem to high collar by a silver zipper with one big silver pull at the collar, flared coat hem, two thin claw hands, two thin pointed smoke legs, wispy smoke hair, two small yellow folders floating behind his head.',
       'ZippOpen': 'a big towering body of dark indigo smoke that has poured out of its ripped-open yellow folder coat, torn yellow coat strips edged with silver zipper teeth hanging on both sides like a ragged cape, open dark chest with a few small yellow folders inside, very long arms with big claw hands, smoke tail instead of legs, one silver zipper pull hanging at the lower left strip, two small yellow folders floating behind his head.'}
GRID = {'Rush': 'landscape canvas 3:2, exactly 4 columns by 3 rows, 12 figures',
        'Cast': 'portrait canvas 2:3, exactly 3 columns by 4 rows, 12 figures', 'Misc': 'portrait canvas 2:3, exactly 3 columns by 4 rows, 12 figures'}
T = {
'ZippCoat_Rush': '''A cold execution strike to the LEFT.
Row 1: 1 idle as image 1. 2 lowers the pointing arm, folds both claws to his chest. 3 leans far BACK to the right, one claw raised high behind the head like an axe. 4 coils, coat wrapped tight around him, head low.
Row 2: 5 tips forward to the left, claw still held back. 6 flies horizontally to the left like a spear, coat streaming straight back to the right. 7 shoulder forward, arm unrolling. 8 IMPACT: one very long arm fully stretched far to the LEFT at chest height, claws spread at the extreme left, body leaning steeply behind it.
Row 3: 9 claw cuts down to the lower left, coat kicks up. 10 low bent follow-through. 11 rises upright, claws drawn in. 12 idle as image 1.''',
'ZippCoat_Cast': '''TWO separate spells, six poses each, cast on the spot.
Rows 1-2, UNZIP SUMMON: 1 grips the zipper pull at his collar with one claw. 2 bends back a little, pulls the zipper down to the waist. 3 hunches over, coat bulging with something inside. 4 CLIMAX: throws both coat halves wide open to the sides, dark inside with a burst of yellow folders flying out to the left. 5 coat still open, arms spread, last folders leaving. 6 coat closed again, idle as image 1.
Rows 3-4, COMPRESS AND HEAL: 7 crosses both arms over his chest. 8 squeezes together, collar pulled over the head. 9 folded tight into a small upright yellow zipped cocoon. 10 CLIMAX: springs out tall, arms thrown up high, coat flaring wide. 11 arms sink slowly, hem settling. 12 idle as image 1.''',
'ZippCoat_Misc': '''THREE separate sequences.
Rows 1-2, TRANSFORMATION from the first form (image 2) into this form (image 1): 1 the old form of image 2, crumpled forward in pain, jacket open. 2 the loose jacket strips wrap around the smoke body in a spiral. 3 curled into a tight yellow bundle, zipper half closed. 4 CLIMAX: snaps upright to full height, zipper racing shut up to the collar, coat hem flaring wide, arms spread down. 5 straightens the collar with one claw. 6 idle as image 1, pointing to the left.
Row 3, HIT from the left: 7 body bent sharply backwards to the right, head thrown back, arms flung forward. 8 doubled over, one claw on the chest. 9 almost upright again.
Row 4, DEFEAT, blown to the right: 10 thrown back, zipper teeth and folders breaking off. 11 fallen on his knees, smoke leaking out of the collar, head dropped. 12 the empty yellow coat lying LOW and FLAT on the ground with only thin smoke wisps, less than a quarter of his height, wide.''',
'ZippOpen_Rush': '''A wild heavy claw attack to the LEFT.
Row 1: 1 idle as image 1. 2 swells up, both claws lifted. 3 rears far BACK to the right, one giant claw raised high behind the head, strips swinging forward. 4 hunches deep like a beast ready to jump.
Row 2: 5 lunges low to the left, claw dragged behind. 6 streaks horizontally to the left as a stretched smoke mass, strips streaming to the right. 7 shoulder forward, giant claw swinging in. 8 IMPACT: one very long thick arm fully stretched far to the LEFT at chest height, huge claws spread at the extreme left, body leaning steeply behind it.
Row 3: 9 the claw tears down to the lower left. 10 low crouched follow-through, strips kicked up. 11 rises, claws drawn in. 12 idle as image 1.''',
'ZippOpen_Cast': '''TWO separate spells, six poses each, cast on the spot.
Rows 1-2, VIRUS DRAIN: 1 both claws reach out to the left. 2 leans forward, open chest widening like a mouth. 3 arms curl in, dark square pixels streaming from the left into the chest. 4 CLIMAX: arches back, claws clenched at the sides, open chest full of dark pixels and folders, body swollen. 5 shudders, pixels sinking in. 6 idle as image 1.
Rows 3-4, FREE UP SPACE (armor): 7 tears a strip off his own coat with one claw. 8 hunches, yellow folder plates gather around him. 9 crouched behind crossed arms covered with folder plates. 10 CLIMAX: rises huge, both fists raised, angular yellow folder plates locked on shoulders and forearms. 11 plates fold back into the strips. 12 idle as image 1.''',
'ZippOpen_Misc': '''THREE separate sequences.
Rows 1-2, TRANSFORMATION from the zipped coat form (image 2) into this form (image 1): 1 the zipped form of image 2 doubled over, trembling, claws at the zipper. 2 the coat swells round, smoke squeezing out between the zipper teeth. 3 bent backwards, zipper bursting from the collar down. 4 CLIMAX: coat ripped open from top to bottom, a huge indigo smoke body erupts upward with both arms thrown wide, zipper teeth and folders flying. 5 leans forward over the torn coat, claws hanging. 6 idle as image 1.
Row 3, HIT from the left: 7 body bent sharply backwards to the right, head thrown back, claws flung forward. 8 doubled over, smoke breaking off its back. 9 almost upright again.
Row 4, DEFEAT, blown to the right: 10 thrown back, body tearing into smoke pieces. 11 collapsed forward, arms propped, body half dissolved. 12 torn yellow strips lying LOW and FLAT on the ground with a thin dark smoke puddle and the silver zipper pull, less than a quarter of his height, wide.'''}
def big(p, out): i = Image.open(p).convert('RGBA'); i.resize((i.width * 7, i.height * 7), 0).save(out); return out
def main(names):
    tmp = tempfile.mkdtemp(); r = {n: big(BOSS + n + '_Left.png', f'{tmp}/{n}.png') for n in ('Zipp', 'ZippCoat', 'ZippOpen')}
    def run(k):
        n, s = k.split('_'); refs = [r[n]]; second = 'Image 2 is the original character art, only for materials.'
        if s == 'Misc': refs.append(r['Zipp' if n == 'ZippCoat' else 'ZippCoat']); second = 'Image 2 is the earlier form he transforms from, used only in the first poses.'
        else: refs.append('ConceptArt/Bosses/01-HDD-ZIPP.png')
        return draw(k, COMMON.format(second=second, grid=GRID[s], who=WHO[n]) + T[k], refs, OUT + k + '.png')
    with ThreadPoolExecutor(6) as ex: list(ex.map(run, names or T))
if __name__ == '__main__': main(sys.argv[1:])
