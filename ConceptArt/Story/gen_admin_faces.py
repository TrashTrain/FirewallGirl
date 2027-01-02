"""새 그림을 쓰는 관리자(플래시)의 얼굴 칸만 확대해 성격에 맞는 표정을 그린다. 기본 얼굴은 원화를 그대로 쓰고, 나머지는 원화의 얼굴을 고쳐 만든다.
프로젝트 루트에서 실행: python ConceptArt/Story/gen_admin_faces.py [Flash_Talk ...] (이름:폴더를 주면 그 폴더에 저장)"""
import os, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from PIL import Image
sys.path.insert(0, 'ConceptArt'); from codex_image import draw
SRC = 'ConceptArt/Story/Masters/Administrators/'; OUT = SRC + 'Faces/'; S = 340  # 원화에서 잘라 내는 정사각형 한 변
CENTER = {'Flash': (510, 290)}
WHO = {
 'Flash': 'Flash, a hyperactive, loud, big-hearted young racer who talks non-stop and shows every feeling on his face. Never blank, never cool or bored.'}
E = {
 'Flash_Talk': 'shouting with joy: big wide-open laughing mouth with upper teeth and tongue, sparkling wide-open eyes, brows thrown high.',
 'Flash_Soft': 'a rare sincere, touched smile: gentle warm eyes looking at a friend, relaxed brows with slightly raised inner ends, a broad soft closed-mouth smile, light cheek blush.',
 'Flash_Worry': 'panicking dramatically: wide-open eyes with smaller irises, brows shot up at the inner ends, mouth open in a wobbly troubled shape, one small sweat drop on the cheek.',
 'Flash_Concern': 'calm, sincere worry for a hurt friend, sad and gentle, NOT angry or annoyed: the inner end of each eyebrow (nearest the nose) is raised HIGH and the outer end slopes DOWN, softened upper lids, steady open eyes, small closed mouth with corners slightly down. No sweat, no tears.',}
def box(n): x, y = CENTER[n]; return x - S // 2, y - S // 2, x + S // 2, y + S // 2
def run(job):
    k, _, folder = job.partition(':'); n = k.split('_')[0]; ref = tempfile.mkdtemp() + '/face.png'
    im = Image.open(SRC + n + '.png').convert('RGBA').crop(box(n)); b = Image.new('RGBA', im.size, (170, 176, 190, 255)); b.alpha_composite(im); b = b.convert('RGB').resize((1020, 1020), Image.LANCZOS)
    b.save(ref)
    return draw(k, 'EDIT the attached image. Return the same square image with exactly the same framing, position, scale, rotation, face outline, chin, nose, hair, ears, goggles, clothes, hand, background and colors, pixel aligned to the original. '
                'Change ONLY the eyes, eyebrows and mouth inside the face. '
                'Character: ' + WHO[n] + ' The face must act: readable at a small size, natural, charming, professional 2D game dialogue portrait. '
                'Both eyes must look at the same point and share one perspective. Keep the iris color, pupil style, thick upper lash and short lower lashes of the attached image, and make the eyes look alive. '
                'Eyebrows are clearly visible solid strokes in a darker hair color. The mouth is a clean, confident shape sized for a real face, correctly placed for this three-quarter view. '
                'Same drawing style as the image: navy ink lines, flat cel colors, thick upper lash line, no gradients, no realistic lips. The whole image is fully opaque with the plain gray background. New expression: ' + E[k], [ref], (folder + '/' if folder else OUT) + k + '.png', 'opaque')
if __name__ == '__main__':
    with ThreadPoolExecutor(10) as ex: list(ex.map(run, sys.argv[1:] or E))
