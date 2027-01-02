"""웜의 새 그림 후보. 프로젝트 루트에서 실행: python ConceptArt/Monsters/gen_worm.py"""
import os, sys
sys.path[:0] = ['ConceptArt', 'ConceptArt/Monsters']
from concurrent.futures import ThreadPoolExecutor
from codex_image import draw; from gen_mobs import COMMON
from PIL import Image
E = 'Assets/Scenes/4.Enemy/Enemy/Image/'; import tempfile
MOOD = ' Serious, sinister and mechanical like the attached monsters. Absolutely no cartoon grin, no big round white eyes, no cute or comedic face, no plain bright lime body.'
V = {'A': 'COMPUTER WORM. An armored cyber centipede-worm crawling LEFT with its front third raised to strike: overlapping dark gunmetal navy plates with zipper-teeth edges, toxic green light only in the narrow gaps between the plates, eyeless wedge head with one thin green eye slit and a pair of black mandibles, short needle legs, cable-like tail ending in a plug at the RIGHT.',
     'B': 'COMPUTER WORM. A burrowing lamprey worm: thick dark olive and black segmented body rising out in an S curve, round mouth ring at the LEFT full of inward metal teeth around a glowing green core, no eyes, torn yellow folder scraps impaled on small back spikes, dripping two chunky drops of dark green acid.',
     'C': 'COMPUTER WORM. A skeletal data serpent-worm made of black vertebra-like square chips linked by green wires, bony pale skull-like mask with narrow slanted green eye holes at the LEFT, ribs shaped like connector pins, the RIGHT end of the tail dissolving into green square pixels.'}
def run(k):
    refs = []
    for n in ('BombVirus', 'ErrorVirus', 'SsdRootkit'):
        i = Image.open(f'{E}Monster/{n}_Left.png').convert('RGBA'); p = tempfile.mkdtemp() + f'/{n}.png'; i.resize((i.width * 6, i.height * 6), 0).save(p); refs.append(p)
    return draw('Worm_' + k, COMMON.replace('are the stage boss', 'are other monsters of the same game') + V[k] + MOOD, refs, f'ConceptArt/Monsters/WormDesigns/Worm_{k}.png')
with ThreadPoolExecutor(3) as ex: list(ex.map(run, sys.argv[1:] or V))
