"""카드 종류와 증강 아이콘을 32칸 도트로 그린다. 프로젝트 루트에서 실행하면 게임용(32칸)을 Assets에, 크게 본 그림을 ConceptArt/UI/Icons에 저장한다."""
import math
from PIL import Image, ImageDraw
O = 'ConceptArt/UI/Icons/'; N = 32
INK = (24, 30, 62)
R, B, G, Y, P, W, K, S, OR, BR, C = (232, 78, 62), (72, 120, 255), (82, 190, 104), (255, 205, 72), (156, 112, 232), (244, 247, 255), (62, 72, 104), (158, 172, 206), (255, 150, 50), (168, 104, 60), (112, 214, 255)
class Pen:
    def __init__(s): s.im = Image.new('RGBA', (N, N)); s.d = ImageDraw.Draw(s.im)
    def p(s, c, *q): s.d.polygon(q, fill=c)
    def r(s, c, x, y, w, h): s.d.rectangle((x, y, x + w - 1, y + h - 1), fill=c)
    def e(s, c, x, y, w, h): s.d.ellipse((x, y, x + w - 1, y + h - 1), fill=c)
    def ring(s, c, x, y, w, h, t): s.d.ellipse((x, y, x + w - 1, y + h - 1), outline=c, width=t)
    def l(s, c, t, *q): s.d.line(q, fill=c, width=t)
    def arc(s, c, x, y, w, a, b, t): s.d.arc((x, y, x + w - 1, y + w - 1), a, b, fill=c, width=t)
    def cut(s, *q): s.d.polygon(q, fill=(0, 0, 0, 0))
    def up(s, c, x, y): s.p(c, (x, y + 4), (x + 4, y), (x + 8, y + 4)); s.r(c, x + 3, y + 5, 3, 4)
    def done(s):
        """윗변은 밝게, 아랫변은 어둡게 한 뒤 바깥에 짙은 선을 두른다."""
        a = s.im.load(); o = Image.new('RGBA', (N, N)); q = o.load(); at = lambda x, y: a[x, y] if 0 <= x < N and 0 <= y < N else (0, 0, 0, 0)
        for y in range(N):
            for x in range(N):
                c = at(x, y)
                if c[3]:
                    k = 38 if at(x, y - 1) != c and at(x, y - 1)[:3] != INK else -34 if at(x, y + 1) != c else 0
                    q[x, y] = c if c[:3] == INK else tuple(max(0, min(255, v + k)) for v in c[:3]) + (255,)
                elif any(at(x + i, y + j)[3] for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))): q[x, y] = INK + (255,)
        return o
def heart(s, c, x, y, w):
    h = w // 2; s.e(c, x, y, h + 1, h + 1); s.e(c, x + w - h - 1, y, h + 1, h + 1); s.p(c, (x, y + h // 2 + 1), (x + w - 1, y + h // 2 + 1), (x + w // 2, y + w - 2)); s.r(c, x + 3, y + h // 2, w - 6, 3)
def shield(s, c, x, y, w, h): s.p(c, (x, y + 3), (x + w // 2, y), (x + w - 1, y + 3), (x + w - 1, y + h // 2), (x + w // 2, y + h - 1), (x, y + h // 2))
def star(s, c, x, y, r, k=.45): s.p(c, *[(round(x + (r if i % 2 == 0 else r * k) * math.sin(i * math.pi / 5)), round(y - (r if i % 2 == 0 else r * k) * math.cos(i * math.pi / 5))) for i in range(10)])
def bolt(s, c, x, y): s.p(c, (x + 8, y), (x, y + 12), (x + 5, y + 12), (x + 2, y + 22), (x + 13, y + 8), (x + 7, y + 8), (x + 12, y))
def syringe(s, c, o=0):
    s.l(S, 1, 3 + o, 28, 9 + o, 22); s.l(W, 7, 9 + o, 22, 20 + o, 11); s.l(c, 5, 9 + o, 22, 15 + o, 16); s.l(S, 3, 21 + o, 10, 25 + o, 6); s.l(K, 3, 16 + o, 6, 25 + o, 15); s.l(K, 3, 22 + o, 3, 28 + o, 9)
def plaster(s, c, o=0): s.l(c, 11, 8 + o, 23, 23 + o, 8); s.e(c, 2 + o, 18, 11, 11); s.e(c, 18 + o, 3, 11, 11); s.p(W, (11 + o, 16), (16 + o, 11), (20 + o, 15), (15 + o, 20)); [s.r(INK, x + o, y, 1, 1) for x, y in ((15, 13), (13, 16), (16, 16), (18, 15), (7, 21), (9, 24), (22, 7), (24, 10))]
def term(s, c): s.r(c, 3, 5, 26, 22); s.r(INK, 5, 10, 22, 15); [s.l(W, 1, *q) for q in ((13, 12, 11, 22), (19, 12, 17, 22), (9, 15, 22, 15), (8, 19, 21, 19))]; s.r(W, 5, 7, 2, 1); s.r(W, 8, 7, 2, 1)
def card(s, c, x, y, w=13, h=18): s.r(INK, x - 1, y - 1, w + 2, h + 2); s.r(W, x, y, w, h); s.r(c, x + 2, y + 2, w - 4, h // 2 - 1); s.r(S, x + 2, y + h - 5, w - 4, 1); s.r(S, x + 2, y + h - 3, w - 6, 1)
def plus(s, c, x, y, r=3): s.r(c, x - r, y - 1, r * 2 + 1, 3); s.r(c, x - 1, y - r, 3, r * 2 + 1)
def gear(s, c, x, y, r):
    for i in range(8): a = i * math.pi / 4; s.l(c, 4, round(x), round(y), round(x + (r + 3) * math.cos(a)), round(y + (r + 3) * math.sin(a)))
    s.e(c, x - r, y - r, r * 2 + 1, r * 2 + 1); s.e(INK, x - r // 2, y - r // 2, r // 2 * 2 + 1, r // 2 * 2 + 1)
def aug(n, s):
    if n == 1: s.ring(Y, 7, 2, 18, 7, 2); star(s, Y, 16, 19, 11); s.e(W, 14, 17, 4, 4)
    if n == 2: s.p(R, (3, 13), (10, 4), (17, 13)); s.r(R, 7, 13, 7, 13); s.p(B, (15, 19), (22, 28), (29, 19)); s.r(B, 19, 6, 7, 13)
    if n == 3: s.r(Y, 15, 4, 3, 22); s.r(Y, 9, 26, 15, 3); s.r(Y, 4, 7, 25, 2); s.r(S, 6, 9, 1, 9); s.r(S, 25, 9, 1, 9); s.p(R, (2, 18), (11, 18), (8, 22), (5, 22)); s.p(B, (21, 18), (30, 18), (27, 22), (24, 22))
    if n == 4: s.p(W, (16, 3), (28, 9), (16, 15), (4, 9)); s.p(S, (4, 10), (15, 16), (15, 29), (4, 22)); s.p((206, 216, 240), (28, 10), (17, 16), (17, 29), (28, 22)); s.e(R, 13, 7, 6, 4); [s.r(INK, x, y, 2, 3) for x, y in ((7, 14), (11, 21), (20, 23), (24, 13), (22, 18))]
    if n == 5: s.p(R, (16, 2), (22, 10), (24, 8), (27, 18), (24, 26), (16, 29), (8, 26), (5, 18), (9, 10), (12, 13)); s.p(OR, (16, 10), (21, 18), (20, 26), (16, 28), (11, 26), (10, 19), (13, 19)); s.p(Y, (16, 18), (19, 23), (16, 28), (13, 23))
    if n == 6: shield(s, B, 4, 3, 24, 26); shield(s, C, 8, 7, 16, 18); s.r(W, 11, 9, 2, 7)
    if n == 7: heart(s, R, 4, 5, 24); s.r(W, 9, 9, 3, 2); plus(s, G, 23, 23, 5)
    if n == 8: s.r(G, 2, 11, 28, 12); [s.r(K, x, 13, 5, 6) for x in (4, 10, 17, 23)]; [s.r(Y, x, 23, 2, 4) for x in range(4, 29, 3) if x != 16]; plus(s, W, 16, 6, 4)
    if n == 9: syringe(s, OR, -1); s.up(R, 21, 19)
    if n == 10: plaster(s, G, -1); s.up(R, 21, 19)
    if n == 11: term(s, P); s.up(R, 20, 19)
    if n == 12: [(s.r(S, 5, y, 20, 5), s.e(S, 5, y + 2, 20, 6), s.e(W, 5, y - 3, 20, 7)) for y in (22, 15, 8)]; plus(s, G, 24, 23, 5)
    if n == 13: s.r(BR, 4, 15, 24, 12); s.p(BR, (4, 13), (6, 7), (25, 7), (27, 13)); s.r(Y, 4, 13, 24, 3); s.r(Y, 13, 11, 6, 8); s.r(INK, 15, 14, 2, 3); s.r(Y, 6, 16, 2, 11); s.r(Y, 24, 16, 2, 11); star(s, Y, 24, 5, 4)
    if n == 14: s.d.rounded_rectangle((3, 14, 17, 22), 4, outline=S, width=3); s.d.rounded_rectangle((14, 9, 28, 17), 4, outline=C, width=3); star(s, Y, 8, 7, 5); star(s, Y, 24, 25, 5)
    if n == 15: card(s, OR, 2, 8); card(s, G, 17, 8); card(s, P, 9, 5, 14, 21)
    if n == 16: card(s, B, 7, 4, 18, 24); s.p(W, (13, 7), (13, 15), (20, 11))
    if n == 17:
        for i in range(8): a = i * math.pi / 4; x, y = 14 + 11 * math.cos(a), 17 + 11 * math.sin(a); s.l(G, 2, 14, 17, round(x), round(y)); s.e(G, round(x) - 1, round(y) - 1, 4, 4)
        s.e(G, 6, 9, 17, 17); s.e(INK, 10, 13, 3, 3); s.e(INK, 16, 16, 4, 4); s.e(INK, 11, 20, 2, 2); s.p(OR, (22, 5), (28, 9), (22, 13)); s.r(OR, 18, 8, 4, 3)
    if n == 18:
        [s.p(S, (x, 12), (x + 3, 3), (x + 6, 12)) for x in (3, 9, 16, 22)]
        for j, y in enumerate((12, 17, 22)): s.r((206, 92, 70), 3, y, 26, 5); s.r(INK, 3, y + 4, 26, 1); [s.r(INK, x, y, 1, 4) for x in ((11, 20) if j % 2 else (7, 16, 25))]
    if n == 19: heart(s, P, 2, 6, 24); s.l(INK, 2, 14, 9, 11, 14, 16, 18, 13, 24); s.up(R, 21, 18); s.r(R, 24, 24, 3, 4)
    if n == 20: s.r(S, 7, 11, 18, 17); s.r(S, 5, 7, 22, 3); s.r(S, 13, 4, 6, 3); [s.r(K, x, 14, 2, 11) for x in (11, 15, 19)]; s.up(G, 21, 17); s.r(G, 24, 24, 3, 4)
    if n == 21: gear(s, S, 11, 12, 7); gear(s, B, 21, 21, 6)
    if n == 22: shield(s, B, 3, 2, 24, 26); s.ring(Y, 15, 11, 10, 11, 2); s.r(Y, 13, 17, 14, 11); s.r(INK, 19, 20, 2, 4)
    if n == 23: s.r(K, 12, 2, 8, 3); s.r(K, 7, 5, 18, 24); s.r(R, 9, 7, 14, 20); bolt(s, Y, 9, 6)
    if n == 24: [s.d.pieslice((3, 3, 28, 28), a, a + 90, fill=c) for a, c in ((180, OR), (270, G), (0, S), (90, P))]; s.e(W, 11, 11, 10, 10); star(s, Y, 16, 16, 5)
    if n == 25: s.p(Y, (16, 3), (29, 27), (2, 27)); s.r(INK, 15, 11, 3, 8); s.r(INK, 15, 21, 3, 3)
    if n == 26: s.e(R, 3, 3, 26, 26); [s.d.pieslice((3, 3, 28, 28), a, a + 36, fill=W) for a in (27, 117, 207, 297)]; s.e((0, 0, 0, 0), 11, 11, 10, 10)
    if n == 27: s.ring(P, 1, 9, 16, 14, 4); s.ring(C, 15, 9, 16, 14, 4); s.l(P, 4, 13, 12, 18, 19)
    if n == 28: s.p(Y, (3, 9), (10, 15), (16, 5), (22, 15), (29, 9), (26, 25), (6, 25)); s.r(Y, 6, 26, 21, 3); s.e(R, 14, 18, 5, 5); s.e(C, 8, 19, 3, 3); s.e(C, 22, 19, 3, 3); [s.e(Y, x, y, 4, 4) for x, y in ((1, 6), (14, 2), (27, 6))]
    if n == 29: shield(s, B, 6, 1, 20, 17); s.r(W, 11, 5, 2, 7); [s.r((206, 92, 70), 2, y, 28, 4) for y in (18, 23)]; [s.r(INK, x, y, w, h) for x, y, w, h in ((2, 22, 28, 1), (2, 27, 28, 1), (11, 18, 1, 4), (20, 18, 1, 4), (7, 23, 1, 4), (16, 23, 1, 4), (25, 23, 1, 4))]
def kind(k, s):
    if k == 'Vaccine': syringe(s, OR)
    if k == 'Patch': plaster(s, G)
    if k == 'Root': term(s, P)
    if k == 'Special': bolt(s, Y, 9, 5); star(s, W, 5, 7, 4); star(s, W, 26, 25, 4)
def draw(f, n): s = Pen(); f(n, s); return s.done()
if __name__ == '__main__':
    names = ['Vaccine', 'Patch', 'Root', 'Special']; ims = [draw(kind, k) for k in names] + [draw(aug, n) for n in range(1, 30)]
    for im, n in zip(ims, ['Type_' + k for k in names] + [f'AUG_{n:03}' for n in range(1, 30)]): im.resize((128, 128), 0).save(O + n + '.png')
    for im, k in zip(ims, names): im.save(f'Assets/Resources/CardIcons/{k}.png')
    for n, im in enumerate(ims[4:], 1): im.save(f'Assets/UI/AugmentIcons/AUG_{n:03}.png')
