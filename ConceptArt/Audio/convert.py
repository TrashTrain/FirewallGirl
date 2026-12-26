# 원본 묶음에서 게임에 쓸 소리만 골라 음량을 맞추고 OGG로 저장한다.
# 사용: python convert.py <원본 폴더> <Assets/Resources/Sounds> (soundfile, numpy 필요)
import glob,os,sys
import numpy as np, soundfile as sf
SRC,OUT=sys.argv[1:3]
MUSIC={'title':'action/*Title*','battle1':'action/*Level 1*','battle2':'action/*Level 2*','battle3':'action/*Level 3*','ending':'action/*Ending*',
 'battle4':'adventure/*Stage 2*','boss':'adventure/*Boss Fight*','map':'adventure/*Stage Select*','final':'boss2/f*','story':'piano/f*','gameover':'tragic/f*'}
# 이름: (원본, 세기 dB)
SFX={'click':('iface/click_001',-24),'card_pick':('casino/card-place-2',-20),'card_back':('casino/card-slide-4',-22),'card_draw':('casino/card-fan-1',-22),
 'denied':('sfx512/sfx_sounds_error3',-23),'combine':('sfx512/sfx_sounds_powerup3',-19),'special':('sfx512/sfx_sounds_powerup13',-19),'turn':('sfx512/sfx_sounds_pause1_in',-22),
 'shoot':('sfx512/sfx_wpn_laser7',-20),'hit':('sfx512/sfx_exp_shortest_hard5',-18),'hurt':('sfx512/sfx_exp_shortest_hard4',-17),'block':('sfx512/sfx_sounds_impact11',-20),
 'buff':('sfx512/sfx_sounds_powerup6',-21),'guard':('sfx512/sfx_sounds_interaction18',-20),'heal':('sfx512/sfx_sounds_powerup17',-21),'debuff':('sfx512/sfx_sounds_error10',-22),
 'kill':('sfx512/sfx_exp_short_hard2',-18),'boss_down':('sfx512/sfx_exp_medium7',-16),'win':('sfx512/sfx_sounds_powerup2',-18),'lose':('sfx512/sfx_sound_shutdown1',-18),
 'reward':('sfx512/sfx_sounds_fanfare1',-20),'install':('sfx512/sfx_sounds_powerup8',-20),'glitch':('sfx512/sfx_sound_nagger2',-19),'talk':('sfx512/sfx_sounds_Blip7',-26),'page':('sfx512/sfx_menu_move3',-28)}
def find(pat):
    d,n=pat.split('/'); r=[p for p in glob.glob(f'{SRC}/{d}/**/{n}',recursive=True) if p.lower().endswith(('.wav','.ogg'))]
    if len(r)!=1: raise SystemExit(f'{pat}: {r}')
    return r[0]
def save(src,dst,db,music):
    d,r=sf.read(src,always_2d=True); m=d.mean(1); w=int(r*.05)
    level=np.sqrt((m**2).mean()) if music else max(np.sqrt((m[i:i+w]**2).mean()) for i in range(0,max(1,len(m)-w//2),w//2 or 1))
    d=d*min(10**(db/20)/level,.89/abs(d).max())
    if not music: d=d.mean(1,keepdims=True)
    quiet=np.nonzero(abs(m)>.003)[0]
    os.makedirs(os.path.dirname(dst),exist_ok=True)
    with sf.SoundFile(dst,'w',r,d.shape[1],format='OGG',subtype='VORBIS') as f:
        for i in range(0,len(d),8192): f.write(d[i:i+8192])
    e=sf.info(dst); print(f"{os.path.basename(dst):14}{e.duration:7.2f}s {os.path.getsize(dst)//1024:5}KB rms{20*np.log10(np.sqrt((d**2).mean())):.0f} pk{abs(d).max():.2f} 앞무음{quiet[0]/r:.2f} 뒤무음{(len(m)-quiet[-1])/r:.2f}  <- {os.path.basename(src)}")
only=sys.argv[3] if len(sys.argv)>3 else ''
if only!='music':
    for n,(p,db) in SFX.items(): save(find(p+'.*'),f'{OUT}/Sfx/{n}.ogg',db,False)
if only!='sfx':
    for n,p in MUSIC.items(): save(find(p),f'{OUT}/Music/{n}.ogg',-22,True)
