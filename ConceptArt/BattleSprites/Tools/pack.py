import sys,os,numpy as np
from PIL import Image
from scipy import ndimage as nd
S=os.path.dirname(os.path.abspath(__file__)); G=S+'/gen/'
GROUND={'UnrenderedRhino','UnrenderedTiger','UnrenderedGorilla','Ai'}
CW,CH=256,160
def idle(c):
    p='Assets/Scenes/Character/Image/Ai_Right.png' if c=='Ai' else f'Assets/Scenes/4.Enemy/Enemy/Image/Boss/{c}_Left.png'
    return Image.open(p).convert('RGBA')
def big(a):  # 가장 큰 덩어리(몸체)의 경계
    l,n=nd.label(a,np.ones((3,3))); s=nd.sum(a,l,range(1,n+1)); m=l==(1+int(np.argmax(s))); y,x=np.where(m); return x.min(),y.min(),x.max()+1,y.max()+1
FREE={'Null_Destruct'}
def poses(im,free=False):
    a=np.array(im.getchannel('A'))>=128; H,W=a.shape
    l,n=nd.label(a,np.ones((3,3))); idx=np.arange(1,n+1); size=nd.sum(a,l,idx); com=np.array(nd.center_of_mass(a,l,idx)); bb=nd.find_objects(l)
    main={}; warn=[]
    for k in np.argsort(-size):
        c=(min(3,int(com[k][0]*4/H)),min(3,int(com[k][1]*4/W)))
        w=bb[k][1].stop-bb[k][1].start; h=bb[k][0].stop-bb[k][0].start
        if size[k]>H*W/16*.04 and c not in main: main[c]=k
        if w>W/4*1.35 or h>H/4*1.3: warn.append(f'merged?{c}')
    if len(main)<16: warn.append(f'only {len(main)} poses')
    own=np.full(n+1,-1); cells=[(r,c) for r in range(4) for c in range(4)]
    # 몸에서 떨어진 조각은 실제 몸 윤곽까지의 거리로 배정하고, 같은 칸이면 우선한다
    D=np.stack([nd.distance_transform_edt(l!=main[c]+1) if c in main else np.full(l.shape,1e9) for c in cells])
    for k in range(n):
        if size[k]<6: continue
        m=l[bb[k]]==k+1; ds=np.array([d[bb[k]][m].min() for d in D]); cy,cx=com[k]
        for i,(r,c) in enumerate(cells):
            if r==min(3,int(cy*4/H)) and c==min(3,int(cx*4/W)): ds[i]*=.5
        own[k+1]=int(np.argmin(ds))
    for i,c in enumerate(cells):
        if c in main: own[main[c]+1]=i
    if free:  # 몸이 흩어지는 모션은 칸 그대로 나눈다
        for k in range(n): own[k+1]=min(3,int(com[k][0]*4/H))*4+min(3,int(com[k][1]*4/W)) if size[k]>=6 else -1
    return own[l],cells,warn
def pack(n,c,out,cw=CW):
    im=Image.open(G+n+'.png').convert('RGBA'); W,H=im.size; arr=np.array(im); lab,cells,warn=poses(im,n in FREE)
    ref=idle(c); rb=big(np.array(ref.getchannel('A'))>=128); rh=rb[3]-rb[1]; rw=rb[2]-rb[0]
    B=[big(lab==i) if (lab==i).any() else None for i in range(16)]
    if n in FREE: B=[B[0]]*16
    hs=np.mean([B[0][3]-B[0][1],B[15][3]-B[15][1]]); ws=np.mean([B[0][2]-B[0][0],B[15][2]-B[15][0]])
    s=np.sqrt(rh/hs*rw/ws)
    def anchor(i):
        r,q=cells[i]; b=B[i]; return (b[0]+b[2])/2-q*W/4,b[3]-r*H/4
    a0=anchor(0); a1=a0 if n in FREE else anchor(15)
    tx=(cw/2-80)+(rb[0]+rb[2])/2; ty=rb[3]
    fr=[]; 
    for i in range(16):
        r,q=cells[i]; m=lab==i; y,x=np.where(m); x0,x1,y0,y1=x.min(),x.max()+1,y.min(),y.max()+1
        t=i/15; ax=a0[0]*(1-t)+a1[0]*t+q*W/4; ay=a0[1]*(1-t)+a1[1]*t+r*H/4
        if c in GROUND and i not in AIR.get(n,()): ay=B[i][3]
        ax-=SHIFT.get(n,{}).get(i,0)/s
        p=arr.copy().astype(float); p[...,3]=np.where(m,np.where(p[...,3]>=128,255,0),0)
        cell=np.zeros((CH,cw,4))
        # 면적 평균으로 줄인 뒤 반투명 경계를 제거한다
        K=4; pr=p.copy(); pr[...,:3]*=pr[...,3:]/255
        src=[Image.fromarray(pr[...,k].astype('float32'),'F') for k in range(4)]
        box=(ax-tx/s,ay-ty/s,ax+(cw-tx)/s,ay+(CH-ty)/s)
        ch=[np.array(z.transform((cw*K,CH*K),Image.AFFINE,(1/s/K,0,box[0],0,1/s/K,box[1]),Image.NEAREST)).reshape(CH,K,cw,K).mean((1,3)) for z in src]
        al=ch[3]; on=al>=118; rgb=np.stack([np.where(on,ch[k]*255/np.maximum(al,1),0) for k in range(3)],-1)
        o=np.zeros((CH,cw,4),np.uint8); o[...,:3]=np.clip(rgb,0,255); o[...,3]=np.where(on,255,0)
        l=(x0-ax)*s+tx; rr=(x1-ax)*s+tx; tt=(y0-ay)*s+ty; bbm=(y1-ay)*s+ty
        if l<0 or rr>cw or tt<0 or bbm>CH: warn.append(f'f{i+1} clip L{l:.0f} R{rr-cw:.0f} T{tt:.0f} B{bbm-CH:.0f}')
        fr.append(Image.fromarray(o))
    sh=Image.new('RGBA',(cw*8,CH*2))
    for i,f in enumerate(fr): sh.paste(f,(i%8*cw,i//8*CH))
    al=np.array(sh.getchannel('A')); q=np.array(sh.convert('RGB').quantize(128,Image.MAXCOVERAGE,kmeans=4,dither=Image.NONE).convert('RGB'))
    sh=Image.fromarray(np.dstack([np.where(al[...,None]>0,q,0),al]).astype(np.uint8)); sh.save(out)
    f8=np.array(sh)[CH:CH*2,:cw,3]>0; left=np.where(f8.any(0))[0]
    print(n,'scale %.3f'%s,'reach L',cw/2-left.min(),'R',left.max()-cw/2,warn)
    return sh
# 크게 뻗는 프레임이 셀 밖으로 나가지 않도록 오른쪽으로 민다
SHIFT={'UnrenderedGorilla_Recover':{4:4,5:8,6:13,7:18,8:18,9:18,10:15,11:12,12:9,13:6,14:3},'UnrenderedRender_Collapse':{9:2,10:6,11:6,12:3}}
AIR={'UnrenderedTiger_Attack':(6,7,8,9),'UnrenderedRhino_Attack':(7,8),}
def gif(sh,out,ms=50,hold=6,ref=None,cw=CW):
    fs=[]
    for i in range(16):
        b=Image.new('RGBA',(cw,CH),(44,48,70,255)); b.alpha_composite(sh.crop((i%8*cw,i//8*CH,i%8*cw+cw,i//8*CH+CH))); fs.append(b.resize((cw*2,CH*2),0).convert('RGB'))
    fs[0].save(out,save_all=True,append_images=fs[1:],duration=ms,loop=0)
if __name__=='__main__':
    sys.path.insert(0,S); from sheets import A
    for n in sys.argv[1:]:
        k=n.split('@')[0]; sh=pack(n,A[k][0],G+n+'_sheet.png'); gif(sh,G+n+'.gif')
        b=Image.new('RGBA',sh.size,(70,74,96,255)); b.alpha_composite(sh); b.convert('RGB').save(G+n+'_sv.png')
