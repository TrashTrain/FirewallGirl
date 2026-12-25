"""일반 몬스터 도트 원본을 Codex 내장 이미지 도구로 만든다. 프로젝트 루트에서 실행: python ConceptArt/Monsters/gen_mobs.py [이름...]"""
import glob, json, os, shutil, subprocess, sys, tempfile, time
from concurrent.futures import ThreadPoolExecutor
from PIL import Image
R = os.getcwd(); OUT = R + '/ConceptArt/Monsters/Masters/'
COMMON = '''Create ONE authentic low-resolution PIXEL ART ENEMY SPRITE for a retro 2D side-view battle game about computer viruses. The attached images are the stage boss: use them ONLY as the reference for pixel style, outline, palette family and world. Design a NEW small minion, clearly NOT the boss itself.
Camera: side view facing LEFT. Face and gaze point to the LEFT edge of the screen, back to the right. Neutral idle battle pose.
Style: genuine hand-clustered 16-bit Japanese arcade RPG monster about 110 logical pixels tall, enlarged with nearest neighbor so obvious square pixel steps show throughout. Flat chunky pixel art, dark navy 1-2 pixel contour, limited 16-color palette, 2-3 flat shades per color, few crisp highlights. No anti-alias, no gradients, no bloom, no soft glow, no painting texture. Bold simple silhouette that stays readable when small.
Canvas: square, TRUE TRANSPARENT background, one complete creature entirely in frame with a clear margin on every side. No shadow, ground, scenery, text, letters, numbers, UI, frame, sprite sheet or variants. It is a non-human monster, not a cute cat mascot.
Subject: '''
M = {  # 이름: (참조 보스 도트, 참조 원화, 설명)
 'Troy': ('Zipp', '01-HDD-ZIPP', 'TROJAN HORSE. A wheeled wooden trojan horse seen strictly from the side with its head at the LEFT: warm brown planks with visible seams, a square hatch on its flank slightly ajar with two sinister yellow eyes and black shadow leaking out of it, a yellow folder-gold bridle, a silver zipper running along its belly, four legs on a low cart with two chunky wooden wheels.'),
 'Worm': ('Zipp', '01-HDD-ZIPP', 'COMPUTER WORM. A fat segmented bright lime green worm crawling to the LEFT, its front third raised like a cobra, round head with a wide mischievous toothy grin and big round eyes looking LEFT, darker green segment bands, small black data-eating mandibles, a few bitten yellow folder crumbs stuck near its tail at the RIGHT.'),
 'BombVirus': ('Zipp', '01-HDD-ZIPP', 'INFECTED BOMB FILE. A living time bomb: a cracked round black core with glowing red-hot fissures and jagged red crystal spikes bursting out of the back at the RIGHT, wrapped in one steel chain, a small dark digital timer panel with two blank red bars and no digits strapped on its side, angry red eye slit at the LEFT, a few thick cut cables with a red spark as its fuse on top, two stubby black feet.'),
 'ErrorVirus': ('Zipp', '01-HDD-ZIPP', 'ERROR CODE. A hovering hooded ghost of corrupted code facing LEFT: tattered dark teal cloak breaking into square pixel blocks at the hem, pale blank doll mask with hollow dark eyes, thin red cables trailing to the RIGHT, one hand at the LEFT holding a cracked cyan shield fragment, the other hand holding a small red glowing broken heart-shaped core. Non-gory.'),
 'MemoryLeak': ('Null', '02-SSD-Null', 'MEMORY LEAK. A hunched slug-like parasite whose body is a cracked dark SSD memory chip with small gold contact legs. Magenta liquid data drips and leaks from the crack in its back. A wide hungry mouth at the LEFT gnaws on a small glowing cyan energy cell. One narrow pink eye slit.'),
 'SsdRootkit': ('Null', '02-SSD-Null', 'ROOTKIT. A stealthy low predator shaped like a burrowing mole-spider: a smooth obsidian plated shell like a closed shield, one long crimson-edged drill spear horn pointing LEFT for piercing armor, and thick twisted dark plant ROOTS with crimson tips as its legs, trailing to the RIGHT. One pink eye slit under the shell.'),
 'Ransomware': ('Null', '02-SSD-Null', 'RANSOMWARE. A menacing living PADLOCK monster: big heavy dark purple steel padlock body with a crimson keyhole as its single eye facing LEFT, jagged teeth along the lower edge, a thick silver shackle on top. Two short clawed arms made of chain links; the LEFT one reaches out palm up demanding payment, the RIGHT one drags a small chained yellow data folder.'),
 'RamLeak': ('Overclock', '03-RAM-Overclock', 'RAM LEAK. A small floating jellyfish-like creature whose bell is a broken red RAM module stick with gold contact pins along its bottom edge. Glowing orange liquid leaks through the pins and forms dripping tentacles. A sharp orange zigzag eye on the LEFT side. Small, sly, hovering.'),
 'Fragment': ('Overclock', '03-RAM-Overclock', 'MEMORY FRAGMENT. One tiny swarm unit: a single jagged broken shard of a red RAM board, shaped like an angular arrowhead creature pointing LEFT, with one gold pin row, one bright orange eye, two tiny pointed legs and a small orange spark at the broken edge. Very simple and compact, since up to six copies will overlap on screen.'),
 'FragmentEnhanced': ('Overclock', '03-RAM-Overclock', 'MERGED FRAGMENT. A bulky golem assembled from about six jagged broken red RAM board shards locked together, gold pin rows as ribs and knuckles, orange molten energy in the seams between shards. Small angular head with one bright orange eye at the LEFT, shoulder lowered to charge LEFT, two massive shard fists, two short legs.'),
 'BufferOverflow': ('Overclock', '03-RAM-Overclock', 'BUFFER OVERFLOW. A stout tank-like toad creature with navy armor plates, its round belly is a cracked glass container overfilled with bright orange liquid energy, stacked red RAM segments on its back like gauge bars, pressure bursting out of the top as a few chunky orange splashes. Clenched wide jaw at the LEFT, ready to explode. Four short legs.'),
 'CoolerFan': ('UnrenderedRhino', 'Unrendered/02-Rhinoceros', 'COOLER FAN. A stocky armored turtle-like beast whose large round shell is a GPU cooling fan seen from the side at three quarter, with clear curved violet fan blades and a round hub inside a thick dark ring, silver heatsink fins along its back. Short sturdy legs, small masked head with a lilac eye at the LEFT.'),
 'VramBuffer': ('UnrenderedGorilla', '04-GPU-Unrendered', 'VRAM BUFFER. A heavy block-shaped golem made of stacked square dark memory chips, with glowing violet storage cells in rows on its torso, some cells filled and some empty, thick rectangular arms held as a guard in front at the LEFT. Small flat head with a lilac eye. One upper RIGHT corner dissolves into a violet triangle wireframe.'),
 'HeatThrottle': ('UnrenderedTiger', 'Unrendered/03-Tiger', 'HEAT THROTTLE. A squat armored salamander-like lizard facing LEFT, dark violet heatsink fin plates standing along its back that are glowing from violet to hot orange at the tips, orange heat cracks across its flank, a copper heat pipe tail curling at the RIGHT, small chunky puffs of steam. Heavy eyelid over a tired orange eye. Four short legs.'),
}
def run(n):
    b, art, text = M[n]; tmp = tempfile.mkdtemp()
    i = Image.open(f'{R}/Assets/Scenes/4.Enemy/Enemy/Image/Boss/{b}_Left.png').convert('RGBA'); ref = tmp + '/ref.png'
    i.resize((i.width * 6, i.height * 6), 0).save(ref)
    msg = ('Call your built-in image generation tool exactly once, with the attached images as references and a transparent background, using the prompt below verbatim. '
           'Do not run commands, do not read files, do not retry. Then reply only DONE, or the error text.\n\nPROMPT:\n' + COMMON + text)
    cmd = ['codex', 'exec', '--json', '--skip-git-repo-check', '-s', 'read-only', '-c', 'model_reasoning_effort="low"', '-C', tmp, '-i', ref, '-i', f'{R}/ConceptArt/Bosses/{art}.png', '-']
    t = time.time()
    try: p = subprocess.run(cmd, input=msg.encode(), capture_output=True, timeout=540, executable=shutil.which('codex'))
    except subprocess.TimeoutExpired: print(n, 'TIMEOUT', flush=True); return
    tid = None; last = ''
    for l in p.stdout.decode('utf-8', 'replace').splitlines():
        try: d = json.loads(l)
        except ValueError: continue
        if d.get('type') == 'thread.started': tid = d['thread_id']
        if d.get('item', {}).get('type') == 'agent_message': last = d['item'].get('text', '')
        if d.get('type') in ('error', 'turn.failed'): last = json.dumps(d)[:400]
    g = sorted(glob.glob(os.path.expanduser(f'~/.codex/generated_images/{tid}/*.png')), key=os.path.getmtime)
    if g: shutil.copy(g[-1], OUT + n + '.png')
    print(n, 'OK' if g else 'FAIL', round(time.time() - t), 's', last[:300], '' if g else p.stderr.decode('utf-8', 'replace')[-300:], flush=True)
if __name__ == '__main__':
    with ThreadPoolExecutor(5) as ex: list(ex.map(run, sys.argv[1:] or M))
