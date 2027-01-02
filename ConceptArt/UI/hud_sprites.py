"""선택된 전투 UI(C 유리 HUD)의 실제 게임용 그림을 만든다. 프로젝트 루트에서 실행하면 Assets/Resources/Hud에 저장한다."""
import math
from PIL import Image, ImageDraw, ImageEnhance
import ui_designs as u
O = 'Assets/Resources/Hud/'
def cut(name, size, c, fill, line, t):
    im = Image.new('RGBA', (size, size)); d = ImageDraw.Draw(im); m = size - 1
    p = [(c, 0), (m, 0), (m, m - c), (m - c, m), (0, m), (0, c)]
    d.polygon(p, fill=line)
    # 안쪽을 도형 그대로 줄여 테두리 두께를 고르게 한다
    k = c + t * (2 - math.sqrt(2)) ; q = m - t
    d.polygon([(k, t), (q, t), (q, m - k), (m - k, q), (t, q), (t, k)], fill=fill)
    im.save(O + name + '.png')
def hexagon(name, r, fill, ring):
    S = 4; im = Image.new('L', (r * 2 * S, r * 2 * S)); d = ImageDraw.Draw(im)
    pts = lambda R: [(r * S + R * S * math.cos(math.radians(60 * q - 90)), r * S + R * S * math.sin(math.radians(60 * q - 90))) for q in range(6)]
    d.polygon(pts(r), fill=255)
    if ring: d.polygon(pts(r - ring), fill=0)
    a = im.resize((r * 2, r * 2), 1); o = Image.new('RGBA', a.size, 'white'); o.putalpha(a); o.save(O + name + '.png')
if __name__ == '__main__':
    W = (255, 255, 255)
    cut('Panel', 64, 18, (10, 18, 46, 214), (96, 200, 255, 255), 3)
    cut('Slot', 40, 10, (*W, 42), (*W, 255), 3)      # 색을 입혀 쓴다
    cut('Button', 40, 12, (*W, 255), (*W, 255), 3)   # 색을 입혀 쓴다
    cut('ButtonLine', 40, 12, (0, 0, 0, 0), (*W, 255), 3)
    cut('Chip', 24, 0, (12, 20, 48, 225), (*W, 255), 3)
    hexagon('Hex', 64, 255, 0); hexagon('HexLine', 64, 255, 6)
    Image.new('RGBA', (8, 8), 'white').save(O + 'Fill.png')
    # 스테이지 화면: 아직 그려지지 않은 칸, 감염 화살표, 디스크 헤드
    m = Image.new('RGBA', (152, 152), (12, 20, 48, 170)); d = ImageDraw.Draw(m); c = (92, 128, 190, 150)
    d.rectangle((0, 0, 151, 151), outline=c, width=2); d.line((0, 0, 151, 151), fill=c, width=2); d.line((0, 151, 151, 0), fill=c, width=2)
    d.line((76, 0, 76, 151), fill=c, width=2); d.line((0, 76, 151, 76), fill=c, width=2); m.save(O + 'Mesh.png')
    a = Image.new('RGBA', (60, 60)); d = ImageDraw.Draw(a)
    p = [(4, 20), (30, 20), (30, 6), (56, 30), (30, 54), (30, 40), (4, 40)]
    d.polygon(p, fill=(*W, 255)); d.line(p + p[:1], fill=(20, 24, 50, 255), width=4); a.save(O + 'Arrow.png')
    h = Image.new('RGBA', (272, 72)); d = ImageDraw.Draw(h); p = [(2, 36), (96, 2), (269, 2), (269, 69), (96, 69)]
    d.polygon(p, fill=(10, 18, 46, 235)); d.line(p + p[:1], fill=(96, 200, 255, 255), width=3); h.save(O + 'Head.png')
    for who in ('Tempo', 'Flash', 'Render'): u.face(who, 128).save(O + 'Support_' + who + '.png')
