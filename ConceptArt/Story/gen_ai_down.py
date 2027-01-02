"""게임 오버 화면에 쓰는 주저앉은 아이. 대화 그림의 얼굴과 옷, 전투 원화의 양말과 신발을 따른다."""
import os, sys
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
sys.path.insert(0, 'ConceptArt')
from codex_image import draw

PROMPT = '''Full-body illustration of the same android girl as in reference images 1 and 2, sitting slumped on the floor, exhausted and dejected after losing a battle.
STYLE: match reference 1 exactly: clean thin dark navy outlines, flat cel shading with one shadow tone, crisp anime game dialogue portrait. Not pixel art, no painterly texture, no gradients.
CHARACTER (keep identical to reference 1): same face shape, orange eyes with tiny dots below them, long white twin tails with thin antenna-like strands at the top and pale blue tips, black headset on one ear with a dangling cable, tall blue high collar, sleeveless white and blue cropped top with white stripes, white shorts with blue side stripes, black long gloves with blue trim and a white band. From reference 2 take only the white knee-high socks with a blue line and the white shoes with black and blue soles. No gun, no wings, no garter straps.
POSE: {pose}
COMPOSITION: one figure only, whole body, all hair and headset inside the frame with a margin on every side. Transparent background, no floor, no shadow, no text, no effects.'''

# 지금 게임에 있는 그림(Masters/AI_Down.png)은 kneel 자세다(gen_redraw.py의 AI_A). hug은 2026-12-30까지 쓰던 자세다.
POSES = {
    'hug': '''Three-quarter view facing left. Sitting on the floor with both knees drawn up together in front of her and slightly to one side, arms loosely wrapped around her shins, shoulders dropped, head bowed and tilted a little. Eyes half closed looking down, eyebrows tilted sadly, small closed mouth hidden by or just above the collar. Twin tails fall down and pool on the floor around her. A few small scuff marks on the gloves and shoes. The mood is tired and sad but gentle. Modest, wholesome, all-ages.''',
    'kneel': '''she has collapsed to her knees. Three-quarter view facing left, camera at her eye level. Kneeling and sitting back on her folded lower legs, knees together on the floor pointing left, white socks and shoes folded behind and beside her. Both gloved hands rest limply on the floor in front of her knees, arms straight and tired, covering her lap. Shoulders dropped, back rounded, head bowed and tilted a little. Eyes half closed looking down, eyebrows tilted sadly, small closed mouth hidden by or just above the collar. Twin tails fall down and pool on the floor around her. A few small scuff marks on the gloves and shoes. The mood is tired and sad but gentle. Modest, wholesome, all-ages.''',
}

if __name__ == '__main__':
    pose = sys.argv[1] if len(sys.argv) > 1 else 'kneel'
    draw('AI_Down_' + pose, PROMPT.replace('{pose}', POSES[pose]), ['Assets/Resources/Characters/AI_Sad.png', 'ConceptArt/BattleSprites/Masters/Ai.png'],
         f'ConceptArt/Story/Masters/AI_Down_{pose}.png')
