"""주저앉은 아이와 플래시 기본 그림의 새 제시안. 프로젝트 루트에서 실행: python ConceptArt/Story/gen_redraw.py [이름 ...]"""
import os, sys
from concurrent.futures import ThreadPoolExecutor
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
sys.path[:0] = ['ConceptArt', 'ConceptArt/Story']
from codex_image import draw
from gen_ai_down import PROMPT, POSES
OUT = 'ConceptArt/Story/RedrawDesigns/'
AI = ['Assets/Resources/Characters/AI_Sad.png', 'ConceptArt/BattleSprites/Masters/Ai.png']
FL = ['Assets/Resources/Characters/AI_Default.png', 'ConceptArt/Story/Masters/Administrators/Flash.png']
SAD = ' Shoulders dropped. Eyebrows tilted sadly, small closed mouth just above or hidden by the collar. Slim pointed chin, not a round face. Twin tails fall down and pool on the floor. A few small scuff marks on gloves and shoes. Tired and sad but gentle mood. Modest, wholesome, all-ages.'
DOWN = {
 'AI_A': POSES['kneel'],
 'AI_B': 'She has collapsed to her knees. Three-quarter view facing left. Sitting on the floor with both folded legs swept together to one side, knees together. One straight arm props her up with the gloved hand flat on the floor beside her, the other gloved hand rests on her lap. Head turned down and away, eyes half closed.' + SAD,
 'AI_C': 'She has collapsed to her knees. Three-quarter view facing left. Kneeling and sitting back on her heels, knees together. Both gloved hands held together at her chest, back slightly rounded, but her face is lifted a little toward the upper left, eyes open and glistening, looking up with a last bit of hope.' + SAD,
}
FLASH = '''Create ONE visual novel character standing portrait for a Japanese 2D game. Image 2 is the current portrait of the character: keep his identity, hairstyle, outfit design and colors. Image 1 is the heroine who stands next to him in the same scenes: match her drawing style.
CHARACTER: FLASH, administrator of the SSD zone, a quick, cheerful, talkative, confident young man. Tousled brown hair with one ahoge, tied in a short low ponytail; amber eyes; red racing goggles; white-red-black asymmetrical racing jacket with high zipped collar; red gloves; belt with a small SSD card case with gold pins; red ribbon tails trailing from the waist.
STYLE: crisp flat cel colors, no gradients, one hard-edged shadow tone per color, clean medium-thin even dark navy (#24243A) outlines, few inner lines, large simple shapes, slim elongated anime proportions, small delicate pointed face, tiny nose mark, thick navy upper lash line, flat iris, a few short lower lashes. No muscle rendering, glossy highlights, painterly texture. Hands must have exactly five well-formed fingers.
FRAMING: front three-quarter view, face and gaze turned to the LEFT side of the picture. From slightly above the head down to mid-thigh, cropped by the bottom edge, everything else inside the frame with margin left and right. Face unobstructed.
Canvas: portrait, TRUE TRANSPARENT background, including gaps between hair locks and limbs. No white halo, shadow, text, letters, numbers, frame or second character.
NEW POSE AND MOOD (clearly different from image 2): '''
FLASHES = {
 'Flash_E': 'mid-conversation and lively: leaning slightly forward, one open hand held out to the left as if explaining something exciting, other hand on the hip, bright open smile, goggles on the forehead. No helmet.',
 'Flash_F': 'just arrived at full speed: body leaning back as he brakes, hair, ponytail and ribbon tails blown to the right, one hand pushing the goggles up on the forehead, other arm relaxed at his side, grin with one raised eyebrow. No helmet.',
 'Flash_G': 'relaxed and friendly: helmet slung over his shoulder held by the strap with one hand, other hand in the jacket pocket, weight on one leg, jacket collar unzipped a little showing a black inner suit, easy closed-mouth smile, goggles worn around the neck.',
 'Flash_H': 'ready to start: upright, pulling the cuff of one red glove tight with the other hand in front of his chest, chin slightly down, sharp focused eyes and a confident small smirk, goggles on the forehead. No helmet.',
}
def run(n):
    if n in DOWN: return draw(n, PROMPT.replace('{pose}', DOWN[n]), AI, OUT + n + '.png')
    return draw(n, FLASH + FLASHES[n], FL, OUT + n + '.png')
if __name__ == '__main__':
    with ThreadPoolExecutor(7) as ex: list(ex.map(run, sys.argv[1:] or [*DOWN, *FLASHES]))
