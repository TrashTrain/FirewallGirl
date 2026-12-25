"""고른 관리자 그림의 얼굴 칸만 확대해 표정을 바꾼다. 프로젝트 루트에서 실행: python ConceptArt/Story/gen_admin_faces.py [Flash_Talk ...]"""
import os, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
from PIL import Image
sys.path.insert(0, 'ConceptArt'); from codex_image import draw
SRC = 'ConceptArt/Story/Masters/Administrators/'; OUT = SRC + 'Faces/'; S = 340  # 원화에서 잘라 내는 정사각형 한 변
CENTER = {'Archive': (485, 300), 'Flash': (507, 308), 'Tempo': (477, 298), 'Render': (507, 378), 'Core': (576, 258)}
E = {
 'Archive_Smile': 'a gentle warm smile: eyes softly curved and half closed, small upturned closed mouth, relaxed brows.',
 'Archive_Weak': 'exhausted and weak: eyelids heavy and half closed, gaze lowered, inner brows raised, mouth slightly open and small.',
 'Archive_Worry': 'worried: inner brows raised and tilted, eyes open looking left, small closed mouth curved slightly down.',
 'Flash_Talk': 'lively talking: eyes open and bright, confident brows, mouth open in a small cheerful grin.',
 'Flash_Soft': 'a soft sincere smile: relaxed eyelids, calm brows, small closed-mouth smile.',
 'Flash_Worry': 'worried and frustrated: brows drawn together with inner ends raised, eyes narrowed, mouth pressed into a small frown.',
 'Tempo_Stern': 'stern: visible brow sharply lowered toward the nose, visible eye narrowed, straight tight mouth.',
 'Tempo_Soft': 'softened: visible brow relaxed, visible eye gentle, faint closed smile.',
 'Tempo_Hurt': 'hurting: visible eye squeezed almost shut, brow drawn tight, teeth clenched in a small mouth.',
 'Render_Shy': 'shy: eyes looking down and away to the lower left, inner brows raised, light flat pink blush marks on the cheek. Keep the black mask.',
 'Render_Smile': 'a small happy smile: eyes gently curved, small smiling mouth, light flat pink blush. Keep the black mask.',
 'Render_Unmask': 'the black domino mask is REMOVED, showing bare skin around the same violet eyes, calm open eyes, tiny gentle smile.',
 'Core_Laugh': 'laughing kindly: eyes closed as downward-curved happy arcs, small open laughing mouth.',
 'Core_Serious': 'serious: brows lowered, eyes focused and slightly narrowed, straight closed mouth.',
 'Core_Weak': 'weakened: eyelids drooping, brows tilted with inner ends raised, tired small open mouth.'}
def box(n): x, y = CENTER[n]; return x - S // 2, y - S // 2, x + S // 2, y + S // 2
def run(k):
    n = k.split('_')[0]; im = Image.open(SRC + n + '.png').convert('RGBA').crop(box(n)); b = Image.new('RGBA', im.size, (170, 176, 190, 255)); b.alpha_composite(im)
    ref = tempfile.mkdtemp() + '/face.png'; b.convert('RGB').resize((1020, 1020), Image.LANCZOS).save(ref)
    return draw(k, 'EDIT the attached image. Return the same square image with exactly the same framing, position, scale, rotation, head outline, hair, ears, goggles, clothes, hand, background and colors, pixel aligned to the original. '
                'Change ONLY the eyes, eyebrows and mouth inside the face, in the same drawing style: flat colors, thick navy upper lash line, short lower lashes, thin short brows, tiny simple mouth line, no shading, no extra lines, no realistic lips. '
                'Opaque background as in the original. New expression: ' + E[k], [ref], OUT + k + '.png')
if __name__ == '__main__':
    with ThreadPoolExecutor(6) as ex: list(ex.map(run, sys.argv[1:] or E))
