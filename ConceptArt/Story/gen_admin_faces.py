"""새 그림을 쓰는 관리자(플래시)의 얼굴 칸만 확대해 성격에 맞는 표정을 그린다. 기본 얼굴을 먼저 만들고, 나머지는 새 기본 얼굴을 고쳐 만든다.
프로젝트 루트에서 실행: python ConceptArt/Story/gen_admin_faces.py Flash_Default 다음에 Flash_Talk ... (이름:폴더를 주면 그 폴더에 저장)"""
import os, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from PIL import Image
sys.path.insert(0, 'ConceptArt'); from codex_image import draw
SRC = 'ConceptArt/Story/Masters/Administrators/'; OUT = SRC + 'Faces/'; S = 340  # 원화에서 잘라 내는 정사각형 한 변
CENTER = {'Flash': (507, 308)}
WHO = {
 'Flash': 'Flash, a hyperactive, loud, big-hearted young racer who talks non-stop and shows every feeling on his face. Never blank, never cool or bored.'}
E = {
 'Flash_Default': 'a cocky, energetic wide grin showing one clean band of white teeth, bright wide-open eyes full of drive, thick brows raised in excitement and angled confidently.',
 'Flash_Talk': 'shouting with joy: big wide-open laughing mouth with upper teeth and tongue, sparkling wide-open eyes, brows thrown high.',
 'Flash_Soft': 'a rare sincere, touched smile: gentle warm eyes looking at a friend, relaxed brows with slightly raised inner ends, a broad soft closed-mouth smile, light cheek blush.',
 'Flash_Worry': 'panicking dramatically: wide-open eyes with smaller irises, brows shot up at the inner ends, mouth open in a wobbly troubled shape, one small sweat drop on the cheek.',}
def box(n): x, y = CENTER[n]; return x - S // 2, y - S // 2, x + S // 2, y + S // 2
def run(job):
    k, _, folder = job.partition(':'); n = k.split('_')[0]; ref = tempfile.mkdtemp() + '/face.png'; base = OUT + n + '_Default.png'
    im = Image.open(SRC + n + '.png').convert('RGBA').crop(box(n)); b = Image.new('RGBA', im.size, (170, 176, 190, 255)); b.alpha_composite(im); b = b.convert('RGB').resize((1020, 1020), Image.LANCZOS)
    if not k.endswith('Default'): b = Image.open(base).convert('RGB').resize((1020, 1020), Image.LANCZOS)
    b.save(ref)
    return draw(k, 'EDIT the attached image. Return the same square image with exactly the same framing, position, scale, rotation, face outline, chin, nose, hair, ears, goggles, clothes, hand, background and colors, pixel aligned to the original. '
                'Change ONLY the eyes, eyebrows and mouth inside the face. '
                'Character: ' + WHO[n] + ' The face must act: readable at a small size, natural, charming, professional 2D game dialogue portrait. '
                'Both eyes must look at the same point and share one perspective. Each open eye has a rounded pupil, a darker upper iris, a lighter lower iris and one or two crisp white highlights, so it looks alive; never a thin slit pupil, never a flat empty iris. '
                'Eyebrows are clearly visible solid strokes in a darker hair color. The mouth is a clean, confident shape sized for a real face, correctly placed for this three-quarter view. '
                'Same drawing style as the image: navy ink lines, flat cel colors, thick upper lash line, no gradients, no realistic lips. The whole image is fully opaque with the plain gray background. New expression: ' + E[k], [ref], (folder + '/' if folder else OUT) + k + '.png', 'opaque')
if __name__ == '__main__':
    with ThreadPoolExecutor(10) as ex: list(ex.map(run, sys.argv[1:] or [k for k in E if not k.endswith('Default')]))
