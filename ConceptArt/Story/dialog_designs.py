"""대화창 디자인 제시안과 게임에 쓰는 대화창 그림. 프로젝트 루트에서 실행한다.
제시안은 실제 배경과 초상 위에 그려 ConceptArt/Story/DialogDesigns에 저장한다.
고른 1안(시스템 창)은 9분할 그림으로 Assets/Scenes/7.DialogScene/Images에 저장한다. 테두리 폭은 각 .meta의 spriteBorder와 같아야 한다."""
import sys
from PIL import Image, ImageDraw, ImageFont
C = 'Assets/Resources/Characters/'; B = 'Assets/Resources/Backgrounds/'; O = 'ConceptArt/Story/DialogDesigns/'
W, H = 1240, 210
font = lambda s: ImageFont.truetype('Assets/Galmuri14.ttf', s)
def new(w, h): im = Image.new('RGBA', (w, h)); return im, ImageDraw.Draw(im)
def chamfer(w, h, c, i=0): return [(c, i), (w - 1 - i, i), (w - 1 - i, h - 1 - c), (w - 1 - c, h - 1 - i), (i, h - 1 - i), (i, c)]
def steps(d, x0, y0, x1, y1, u, fill):  # 모서리를 도트 계단으로 깎은 사각형
    d.rectangle((x0 + 2 * u, y0, x1 - 2 * u, y1), fill=fill); d.rectangle((x0 + u, y0 + u, x1 - u, y1 - u), fill=fill); d.rectangle((x0, y0 + 2 * u, x1, y1 - 2 * u), fill=fill)
# 각 안은 (상자, 이름 칸, 이름 칸의 상자 기준 위치, 이름색, 글자색, 다음 표시 색)을 돌려준다.
def window(W=W, H=H):  # 1안: 게임의 BATTLE.exe 창, 프롤로그의 창과 같은 옛 윈도우 창
    b, d = new(W, H); d.rectangle((8, 8, W - 1, H - 1), fill=(4, 10, 30, 150)); d.rectangle((0, 0, W - 9, H - 9), fill=(236, 241, 252), outline=(22, 30, 70), width=4)
    d.rectangle((4, 4, W - 13, 32), fill=(38, 66, 190)); d.rectangle((4, 32, W - 13, 34), fill=(22, 30, 70))
    for k in range(3): x = W - 42 - k * 30; d.rectangle((x, 9, x + 21, 28), fill=(214, 222, 244), outline=(22, 30, 70), width=2)
    x = W - 42; d.line((x + 6, 14, x + 15, 23), fill=(22, 30, 70), width=3); d.line((x + 15, 14, x + 6, 23), fill=(22, 30, 70), width=3)
    d.rectangle((x - 24, 14, x - 15, 23), outline=(22, 30, 70), width=2); d.line((x - 54, 22, x - 45, 22), fill=(22, 30, 70), width=3)
    n, d = new(190, 46); d.rectangle((0, 0, 189, 45), fill=(236, 241, 252), outline=(22, 30, 70), width=4); d.rectangle((4, 4, 13, 41), fill=(72, 146, 255))
    return b, n, (20, -42), (22, 30, 70), (24, 32, 66), (38, 66, 190)
def hud():  # 2안: 반투명 남색 유리와 하늘색 선
    b, d = new(W, H); d.polygon(chamfer(W, H, 22), fill=(10, 18, 46, 214)); d.line(chamfer(W, H, 22, 1) + [(22, 1)], fill=(96, 190, 255, 255), width=3)
    d.rectangle((40, 0, 200, 5), fill=(96, 220, 255)); d.rectangle((W - 160, H - 6, W - 50, H - 1), fill=(96, 220, 255))
    for k in range(3): d.rectangle((W - 60 + k * 14, 14, W - 53 + k * 14, 21), fill=(96, 190, 255, 200))
    n, d = new(200, 46); d.polygon([(14, 0), (199, 0), (185, 45), (0, 45)], fill=(72, 146, 255, 255))
    return b, n, (32, -36), (255, 255, 255), (238, 246, 255), (96, 220, 255)
def dots():  # 3안: 아이의 윤곽선과 색을 그대로 쓴 도트 말풍선
    u = 5; b, d = new(W, H); steps(d, 0, 0, W - 1, H - 1, u, (36, 36, 54)); steps(d, u, u, W - 1 - u, H - 1 - u, u, (250, 251, 255))
    d.rectangle((2 * u, H - 4 * u, W - 1 - 2 * u, H - 2 * u - 1), fill=(214, 226, 246))
    n, d = new(200, 54); steps(d, 0, 0, 199, 53, 4, (36, 36, 54)); steps(d, 4, 4, 195, 49, 4, (72, 146, 255)); d.rectangle((8, 40, 191, 45), fill=(62, 78, 160))
    return b, n, (36, -34), (255, 255, 255), (36, 36, 54), (72, 146, 255)
def terminal():  # 4안: 검은 명령창. 이름 칸 대신 첫 줄이 프롬프트가 된다
    b, d = new(W, H); d.rectangle((0, 0, W - 1, H - 1), fill=(8, 12, 16, 236), outline=(70, 230, 160), width=3)
    for y in range(6, H - 4, 4): d.line((4, y, W - 5, y), fill=(18, 28, 28, 236))
    d.rectangle((0, 0, 7, H - 1), fill=(70, 230, 160))
    n, d = new(180, 38); d.rectangle((0, 0, 179, 37), fill=(70, 230, 160))
    return b, n, (0, -38), (6, 24, 18), (206, 255, 232), (70, 230, 160)
DESIGNS = [('1_window', '1안  시스템 창', window), ('2_hud', '2안  유리 HUD', hud), ('3_dots', '3안  도트 말풍선', dots), ('4_terminal', '4안  명령창', terminal)]
def actor(key, flip):
    im = Image.open(C + key + '.png').convert('RGBA')
    if key.startswith('AI_'): im = im.crop((105, 44, 445, 444))
    im = im.resize((round(im.width * 1011 / im.height), 1011), 0 if key.startswith('AI_') else 1); return im.transpose(0) if flip else im
def scene(bg, left, right, make, name, lines, talk):
    im = Image.open(B + bg + '.png').convert('RGBA').resize((1920, 1080), 1)
    for key, x, flip, side in ((left, 455, True, 'L'), (right, 1465, False, 'R')):
        a = actor(key, flip)
        if talk not in (side, ''): r, g, b, al = a.split(); a = Image.merge('RGBA', (r.point(lambda v: v * .52), g.point(lambda v: v * .56), b.point(lambda v: v * .68), al))
        im.alpha_composite(a.crop((max(0, a.width // 2 - x), 0, a.width, a.height)), (max(0, x - a.width // 2), 69))
    box, plate, (nx, ny), nc, tc, arrow = make(); x, y = (1920 - W) // 2, 1080 - 40 - H
    im.alpha_composite(box, (x, y)); d = ImageDraw.Draw(im); top = 46 if make is window else 34
    if name: im.alpha_composite(plate, (x + nx, y + ny)); d.text((x + nx + plate.width / 2 + (5 if make is window else 0), y + ny + plate.height / 2 - (3 if make is dots else 0)), name, font=font(28), fill=nc, anchor='mm')
    for i, t in enumerate(lines): d.text((x + 44, y + top + i * 44), t, font=font(32), fill=tc)
    d.polygon([(x + W - 62, y + H - 42), (x + W - 38, y + H - 42), (x + W - 50, y + H - 28)], fill=arrow); return im.convert('RGB')
def main():
    board = Image.new('RGB', (1920, 4 * 590 + 20), (22, 24, 34)); d = ImageDraw.Draw(board)
    for i, (key, title, make) in enumerate(DESIGNS):
        a = scene('bg_SSD_Restored', 'AI_Smile', 'Flash_Default', make, '플래시', ['역시 네가 올 줄 알았어!', '이 구역은 내가 제일 잘 알아. 바이러스가 숨은 곳까지 안내할게.'], 'R')
        b = scene('bg_SSD_Restored', 'AI_Smile', 'Flash_Default', make, '', ['고마워. 그럼 바로 출발하자.'], '')
        a.save(f'{O}{key}.png'); y = 20 + i * 590; d.text((20, y + 4), title, font=font(28), fill='white'); d.text((980, y + 4), '사용자의 대사 (이름 없음)', font=font(28), fill=(170, 180, 205))
        board.paste(a.resize((940, 529), 1), (15, y + 44)); board.paste(b.resize((940, 529), 1), (965, y + 44))
    board.save(O + 'Compare.png')
def export():  # 늘어나는 가운데는 짧게 줄여 저장한다
    out = 'Assets/Scenes/7.DialogScene/Images/'; box, name, *_ = window(160, 90)
    box.save(out + 'DialogWindow.png'); name.crop((0, 0, 24, 46)).save(out + 'NameWindow.png')
    w = Image.open(out + 'NameWindow.png'); w.paste(name.crop((180, 0, 190, 46)), (14, 0)); w.save(out + 'NameWindow.png')
    n, d = new(26, 16)
    for y in range(0, 14, 2): d.rectangle((1 + y * 12 // 14, y + 1, 24 - y * 12 // 14, y + 2), fill=(38, 66, 190))
    n.save(out + 'DialogNext.png')
if __name__ == '__main__': main(); export()
