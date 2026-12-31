"""고른 제시안 A.png에서 페이즈 2, 3의 160x160 대기 도트를 만든다. 프로젝트 루트에서 실행한다."""
import numpy as np
from PIL import Image
from scipy import ndimage as nd
O = 'Assets/Scenes/4.Enemy/Enemy/Image/Boss/'
p = np.array(Image.open('ConceptArt/Bosses/ZippPhases/A.png').convert('RGBA')); a = p[..., 3] >= 128; w = a.shape[1]
l, n = nd.label(a, np.ones((3, 3))); size = np.bincount(l.ravel()); com = nd.center_of_mass(a, l, range(1, n + 1))
main = [max((j for j in range(1, n + 1) if (com[j - 1][1] >= w / 2) == c), key=lambda j: size[j]) for c in (False, True)]
d = np.stack([nd.distance_transform_edt(l != m) for m in main]); own = np.full(n + 1, -1)
for j in range(1, n + 1):
    if size[j] >= 24: own[j] = d[:, l == j].min(1).argmin()
for c, (name, h) in enumerate((('ZippCoat', 148), ('ZippOpen', 156))):
    m = own[l] == c; y, x = np.where(m); q = p.astype(float)[y.min():y.max() + 1, x.min():x.max() + 1]; k = m[y.min():y.max() + 1, x.min():x.max() + 1]
    s = min(h / q.shape[0], 156 / q.shape[1]); W, H = round(q.shape[1] * s), round(q.shape[0] * s)
    f = lambda z: np.array(Image.fromarray(z.astype('float32')).resize((W, H), Image.BOX)); al = f(k * 1.); on = al >= .46
    rgb = np.dstack([f(q[..., i] * k) / np.maximum(al, .01) for i in range(3)]).clip(0, 255).astype('uint8'); rgb[~on] = 0
    rgb = np.array(Image.fromarray(rgb).quantize(40, Image.MAXCOVERAGE, kmeans=4, dither=Image.NONE).convert('RGB'))
    im = Image.fromarray(np.dstack([rgb * on[..., None], on * 255]).astype('uint8')); c2 = Image.new('RGBA', (160, 160)); c2.paste(im, ((160 - W) // 2, 158 - H)); c2.save(O + name + '_Left.png'); print(name, W, H)
