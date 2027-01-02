"""관리자 대화 그림 제시안을 아이의 그림체로 그린다. 프로젝트 루트에서 실행: python ConceptArt/Story/gen_admins.py [Flash_A ...]"""
import os, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from PIL import Image
sys.path.insert(0, 'ConceptArt'); from codex_image import draw
A = 'ConceptArt/Administrators/'; OUT = 'ConceptArt/Story/AdminDesigns/'
STYLE = '''Create ONE visual novel character standing portrait for a Japanese 2D game. Image 1 is the heroine of the game and defines the ART STYLE. Image 2 is an older design of the character to draw.
The new portrait must look as if the SAME ARTIST who drew image 1 drew it, so that both can stand side by side in one scene. Copy from image 1: crisp flat cel colors with no gradients; only ONE hard-edged shadow tone per color; warm peach-orange skin shadow; clean slightly pixel-stepped dark navy (#24243A) contour of medium-thin even weight around the silhouette and hair masses with only a few thin inner lines; large simple uncluttered shapes; slim elongated stylized anime proportions with small head, long limbs; small delicate pointed face, tiny nose mark, no lip rendering; eyes drawn as in image 1 with thick navy upper lash line, flat iris, small navy pupil, a few short lower lashes; short double-dash eyebrows; hair as big smooth flat locks with sharp tapered tips.
Do NOT use realistic muscle anatomy, painterly shading, glossy highlights, fabric wrinkles, thick shonen comic inking, or realistic noses and lips.
Do NOT copy the heroine's hairstyle, outfit or face identity.
Pose: front three-quarter view, face and gaze turned to the LEFT side of the picture. Framed from slightly above the head down to mid-thigh, cropped by the bottom edge, whole width in frame with margin at left and right.
Canvas: portrait, TRUE TRANSPARENT background, including all gaps between hair locks and limbs. No white halo, no shadow, no text, letters, numbers, frame, second character or extra variants.
Character: '''
FLASH = 'FLASH, administrator of the SSD zone, a quick, confident, cheerful young man. Keep his identity: short tousled brown hair, amber eyes, red racing goggles pushed up on the forehead, red and black racing suit, red gloves, belt with a small red SSD card case with gold pins, long red ribbon tails trailing from the waist. '
C = {
 'Flash_A': ('02-SSD-Flash', FLASH + 'Keep the outfit and the pose of image 2 (one hand lifting the goggles, one arm out) but redraw everything in the style of image 1, with a slimmer build and simplified suit panels.'),
 'Flash_B': ('02-SSD-Flash', FLASH + 'Redesign as a lean teenage speedster about the same age and height as the heroine: oversized open red windbreaker jacket with a tall stand collar covering his mouth and chin, black fitted inner suit, both hands in jacket pockets, relaxed slouch, sharp amused eyes.'),
 'Flash_C': ('02-SSD-Flash', FLASH + 'Redesign as a sleek cyber courier: hair swept back to the right by the wind with a few sharp spikes, goggles worn around the neck, sleeveless red vest over a black turtleneck suit, large simple red forearm gauntlets with white blocks, long red scarf with two flowing tails, two fingers raised to the temple in a casual salute, small closed-mouth grin.'),
 'Flash_D': ('02-SSD-Flash', FLASH + 'Redesign as a calm ace racer: slightly longer brown hair tied in a short low ponytail with loose bangs, white-red-black asymmetrical racing jacket with a high collar zipped to the chin, large flat color blocks and one white stripe, helmet held under one arm, other hand on the hip, composed half-lidded confident look.'),
}
ARCH = 'ARCHIVE, administrator of the HDD zone, a gentle, quiet, caring woman. Keep her identity: very long pale ice-blue hair, blue eyes, round silver hard-disk ear ornament, white dress with blue lines, wide detached sleeves, three floating pale blue folders above her raised left-side palm. '
TEMPO = 'TEMPO, administrator of the RAM zone, a strict, punctual, tired young man. Keep his identity: ash-gray hair parted over one eye, gray eyes, navy long coat with light blue lines, white shirt, navy tie, dark gloves, small RAM module badge on the sleeve, clipboard and pen. '
RENDER = 'RENDER, administrator of the GPU zone, a shy artist girl. Keep her identity: long messy wavy black-violet hair with one big curled ahoge, violet eyes, black domino mask, oversized black hoodie with violet circuit lines, dark pleated skirt, drawing tablet hugged in one arm, small floating violet triangle outlines. '
CORE = 'CORE, administrator of the CPU zone, the graceful elegant leader. Keep his identity: blond hair, golden eyes, golden yellow suit over a black turtleneck, long white cape with cyan accents, small floating golden CPU chip above his raised left-side palm. '
KEEP = 'Keep the outfit and pose of image 2 but redraw everything in the style of image 1 with simplified shapes.'
C.update({
 'Archive_A': ('01-HDD-Archive', ARCH + KEEP + ' Hair falls in a few big clean locks. No ring around the body.'),
 'Archive_B': ('01-HDD-Archive', ARCH + 'Redesign: hair gathered into one enormous loose low braid over the shoulder with straight bangs, tall white-blue collar covering her chin, short capelet, long simple dress, holding one glowing folder to her chest with both hands, soft half-lidded smile.'),
 'Tempo_A': ('03-RAM-Tempo', TEMPO + KEEP),
 'Tempo_B': ('03-RAM-Tempo', TEMPO + 'Redesign: sharper asymmetrical bob, coat worn over the shoulders like a cape with a tall collar, large simple digital wristwatch, one hand adjusting his tie, clipboard tucked under the arm, cold sidelong look.'),
 'Render_A': ('04-GPU-Render', RENDER + KEEP),
 'Render_B': ('04-GPU-Render', RENDER + 'Redesign: hood half up over messy bangs, very long hoodie sleeves covering the hands, hair in two loose low side tails with sharp tips, tablet pen behind the ear, peeking shyly over the top of the tablet held in front of her mouth.'),
 'Core_A': ('05-CPU-Core', CORE + KEEP),
 'Core_B': ('05-CPU-Core', CORE + 'Redesign: longer blond hair in a low tail over the shoulder, slim double-breasted golden coat with a high collar, asymmetric short white cape on one shoulder, one hand behind the back, serene confident half-lidded look.'),
})
def run(n):
    src, text = C[n]; return draw(n, STYLE + text, [REF, A + src + '.png'], OUT + n + '.png')
if __name__ == '__main__':
    im = Image.open('Assets/Resources/Characters/AI_Default.png').convert('RGBA').crop((100, 40, 552, 480)); b = Image.new('RGBA', im.size, 'white'); b.alpha_composite(im)
    REF = tempfile.mkdtemp() + '/ai.png'; b.convert('RGB').resize((1356, 1320), 0).save(REF)
    with ThreadPoolExecutor(6) as ex: list(ex.map(run, sys.argv[1:] or C))
