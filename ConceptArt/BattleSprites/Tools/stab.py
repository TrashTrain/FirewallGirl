# 연속 프레임의 정지 부위를 맞춰 위치 흔들림을 잰다. --apply 시트명 으로 보정한다.
import sys,os,numpy as np
from PIL import Image
S=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,S); CW,CH=256,160
from sheets import A
pick=dict(l.split() for l in open(S+'/pick.txt')); pick.update({'Null_Attack':'Null_Attack@2','UnrenderedRender_Attack':'UnrenderedRender_Attack@2','Ai_Hit':'Ai_Hit@2'})
def frames(n): s=np.array(Image.open(f'{S}/gen/{n}_sheet.png')); return [s[i//8*CH:i//8*CH+CH,i%8*CW:i%8*CW+CW].astype(np.int32) for i in range(16)]
def sh(f,dx,dy):
    o=np.zeros_like(f); H,W=f.shape[:2]
    o[max(0,dy):H+min(0,dy),max(0,dx):W+min(0,dx)]=f[max(0,-dy):H+min(0,-dy),max(0,-dx):W+min(0,-dx)]; return o
def reg(a,b,r=34,ry=4):
    best=None
    for dy in range(-ry,ry+1):
        for dx in range(-r,r+1):
            c=sh(b,dx,dy); on=(a[...,3]>0)|(c[...,3]>0); d=np.abs(a-c).sum(-1); e=np.minimum(d,160)[on].mean()+.02*(abs(dx)+abs(dy))
            if best is None or e<best[0]: best=(e,dx,dy)
    return best[1:]
def offs(F):
    p=[(0,0)]
    for i in range(1,16): dx,dy=reg(F[i-1],F[i]); p.append((p[-1][0]+dx,p[-1][1]+dy))
    return np.array(p,float)
ap='--apply' in sys.argv; names=[x for x in sys.argv[1:] if x[0]!='-'] or list(A)
for k in names:
    n=pick.get(k,k)
    if not os.path.exists(f'{S}/gen/{n}_sheet.png'): print(k,'없음'); continue
    F=frames(n); p=offs(F); j=np.abs(np.diff(p[:,0],2)).mean()
    print(f'{k:28s} 흔들림 {j:4.1f}',p[:,0].astype(int).tolist(),flush=True)
    if ap:
        q=p-np.linspace(0,1,16)[:,None]*(p[-1]-np.array(reg(F[0],F[15]),float)); q=np.rint(q).astype(int)
        o=np.zeros((CH*2,CW*8,4),np.uint8)
        for i in range(16): o[i//8*CH:i//8*CH+CH,i%8*CW:i%8*CW+CW]=sh(F[i],*q[i])
        Image.fromarray(o).save(f'{S}/gen/{n}_sheet.png'); b=Image.new('RGBA',(2048,320),(70,74,96,255)); b.alpha_composite(Image.fromarray(o)); b.convert('RGB').save(f'{S}/gen/{n}_sv.png')
