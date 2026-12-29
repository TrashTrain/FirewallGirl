"""Ten dialogue cues. Run with ../venv/Scripts/python.exe compose.py [cue ...].
No samples. Time in the score API is in quarter notes unless explicitly marked.
"""
from pathlib import Path
import sys
import time
import re
import math
from functools import lru_cache
import numpy as np
from scipy import signal
import soundfile as sf

OUT = Path(__file__).resolve().parent / 'out'
SR = 44100
# tempo, measures, quarters per measure, tonal centre
PLAN = dict(gloom=(68,20,4,'Am'), comic=(112,28,4,'F'), depart=(104,28,4,'D'),
            uneasy=(80,24,4,'Em'), omen=(72,16,4,'Cm'), crisis=(138,32,4,'Dm'),
            hope=(132,36,4,'D'), restored=(88,24,4,'G'), core=(92,32,3,'Bm'),
            farewell=(76,24,4,'C'))
TWOPI = 2*math.pi
TARGET = 10**(-22/20)
PC = dict(c=0,d=2,e=4,f=5,g=7,a=9,b=11)

# In scored lines, c=C4, C=C5, c,=C3, +/- are accidentals. Lengths in 16ths.
# The 5->9 leap, its smaller answer, then a high sixth on the last downbeat.
AI = 'e3 g1 D6 C2 g4 | b6 a2 g6 -2 | e3 g1 C4 E3 D1 C2 g2 | a6 g2 C7 -1'
MINOR = 'e-3 g1 D5 C1 -2 g4 | b-5 a-1 -2 g3 f1 -2 d2 | e-3 g1 C4 E-3 D1 C2 g2 | a-5 -1 g2 b6 -2'

def note(s):
    return (60 + PC[s[0].lower()] + 12*s[0].isupper()
            + s.count('+') - s.count('-') + 12*(s.count("'") - s.count(',')))

def concert(s):
    return 12*(int(s[-1])+1) + PC[s[0].lower()] + s.count('#') - s.count('b')

def filt(x, hz, typ='lowpass', order=2):
    sos = signal.butter(order, hz, typ, fs=SR, output='sos').astype('f')
    return signal.sosfilt(sos, x, axis=-1)

def loop_filter(x, hz, typ='lowpass', order=2):
    return filt(np.concatenate((x[..., -SR:],x),axis=-1),hz,typ,order)[...,SR:].copy()

def noise(t, seed):
    return np.random.default_rng(seed).standard_normal(t.size, dtype='f')

def onset(t, sec):
    return 1-np.exp(-t/sec)

# Release from key-up to silence. Decay while held belongs to the instrument.
REL = dict(ep=.94, felt=1.48, cel=1.32, glyph=.42, glass=1.34, tri=.25,
           air=.39, pipe=.27, pick=.23, pizz=.15, pad=1.38, silk=.83,
           bow=.36, bass=.20, low=.31, bite=.105, mallet=.28, spinet=.38)
SIN = np.sin
EXP = np.exp

def harmonics(p, hz, weights, cutoff, stretch=0.):
    y = np.zeros_like(p)
    for i,amp in enumerate(weights,1):
        if amp and i*hz < min(17000,cutoff*2.7):
            y += (amp/(1+(i*hz/cutoff)**4))*SIN(p*(i*(1+stretch*(i*i-1))))
    return y

@lru_cache(maxsize=240)
def oscillator(inst, key, length, touch):
    # Only the attack and held sound are cached. Individual releases are applied later.
    t = np.arange(length*SR,dtype='f')/SR
    hz = 440*2**((key-69)/12)
    p = t*(TWOPI*hz)
    if inst=='spinet':
        # A quiet plucked double course for the clock waltz.
        q = p+.18*onset(t,.006)
        a = harmonics(q,hz,[1,.53,.31,.09,-.076,-.108,-.083,-.054],3350)
        b = harmonics(q*1.0018+.21,hz,[1,.491,.36,.14,-.092,-.099],2700)
        return onset(t,.002)*(.58*a+.45*b+.21*SIN(q*.9991))*(
            .68*EXP(-t*1.89)+.51*EXP(-t*13))
    if inst == 'felt':
        # Three strings, slightly inharmonic partials with independent damping.
        f = (hz/330)**.38
        v = .75+.18*touch
        s = .000053*(1+hz/850)
        p += .045*onset(t,.022)
        y = np.zeros_like(t)
        for i,a in enumerate([1,.68,.36,.224,.15,.081,.059,.026,-.038,-.047,-.029,-.014],1):
            if hz*i > 10000: break
            d = f*(.33+.205*i**1.48)
            n = min(t.size,round(SR*math.log(16000*abs(a))/d))
            q = p[:n]*(i*(1+s*(i*i-1)))
            strings = SIN(q) + .37*SIN(q*1.00113+.31) + .29*SIN(q*.99858-.18)
            y[:n] += a*strings*(.69*EXP(-t[:n]*d)+.31*EXP(-t[:n]*(8+d)))*(v if i>1 else 1)
        h = t[:SR//6]
        y[:len(h)] += (.31*filt(noise(h,312+key),3950)+.13*SIN(536*h))*EXP(-h*48)
        return .70*onset(t,.0026)*y
    if inst == 'ep':
        v = .64+touch*.21
        p += .08*onset(t,.016)
        fm = v*(.72*EXP(-t*7)+.17*EXP(-t*1.6))*SIN(2.001*p+.15)
        y = SIN(p+fm) + .23*SIN(1.0019*p) + .21*SIN(2*p+.16)*EXP(-t*2)
        y += v*.105*SIN(5.013*p)*EXP(-t*12)
        return y*onset(t,.005)*(.76*EXP(-t*.76)+.24*EXP(-t*5))*(.95+.05*SIN(t*25))
    if inst in ('cel','glass','glyph'):
        # Bell, damaged signal and short UI light
        r,dec = {'cel':(3.008,1.33),'glass':(2.708,.88),'glyph':(4.015,4.55)}[inst]
        y = SIN(p+.31*EXP(-t*9)*SIN((r-1)*p)) + .33*SIN(p*1.0021)
        y += (.30*SIN(r*p)+.22*SIN(2*p))*EXP(-t*dec*2.4)
        y += .084*SIN(5.24*p)*EXP(-t*10)
        return .89*y*onset(t,.004)*EXP(-t*dec)
    if inst in ('pad','silk','bow'):
        # Independent stereo string choirs, with slow PWM-like changes in colour.
        attack,cut = {'pad':(.34,1480),'silk':(.119,2320),'bow':(.039,1240)}[inst]
        y = []
        for j in (-1,1):
            drift = .43*SIN((3.15+.28*j)*t+key)+.18*SIN((14.+key%3)*t)
            q = p*(1+j*.0024)+drift
            a = harmonics(q,hz,[1,.39,.23,.095,.087,.045,.033,.022],cut)
            b = harmonics(p*(1-j*.0048)-drift*.6+.8*j,hz,[1,.33,.17,.14,.09,.081],cut)
            tone = .69*a+.47*b+.32*SIN(p+.4)
            if inst != 'pad':
                tone += .22*harmonics(p*(1+j*.0067),hz,[1,.59,.37,.23,.16,.12,.1],cut)
            y.append(tone*onset(t,attack)*(.88+.12*SIN(t*3+key)))
        return np.array(y)
    if inst in ('air','pipe','tri','pick'):
        # Fourier synthesis, omit ALL harmonics above band limit.
        q = p + .0029*hz*onset(t,.065)*onset(t,.20)*SIN(t*31+key)*.45
        if inst == 'pick': q = p+.14*onset(t,.008)
        duty = dict(air=.36,pipe=.48,tri=.25,pick=.205)[inst]
        pulse = [math.sin(math.pi*duty*k)/k for k in range(1,20)]
        tri = [(-1)**(k//2)/k**2 if k%2 else 0 for k in range(1,16)]
        u = harmonics(q,hz,pulse,2850)
        w = harmonics(q,hz,tri,3600)
        if inst=='pick':
            return onset(t,.003)*(.86*u*EXP(-t*6)+.77*w*EXP(-t*3.65))
        if inst=='tri':
            return onset(t,.012)*(.92*w+.21*u)*(.73+.36*EXP(-t*5))
        if inst=='pipe':
            return onset(t,.011)*(.76*u+.29*w+.13*SIN(2*q))*EXP(-t*.61)
        return onset(t,.025)*(.56*u+.4*w+.27*SIN(q*.997+.3))*(
            .73+.23*EXP(-t*2)+.11*SIN(t*5))
    if inst in ('pizz','mallet'):
        q = p+.4*onset(t,.009)
        a = harmonics(q,hz,[1,.52,.42,.165,.19,.05,.04],3350)
        if inst=='pizz':
            return 1.48*onset(t,.002)*(.7*a*EXP(-t*14)+.59*SIN(q)*EXP(-t*6.7))
        return 1.32*onset(t,.002)*(.45*SIN(3.95*q)*EXP(-t*21)+SIN(q)*EXP(-t*5.8))
    if inst in ('bass','low','bite'):
        q = p+.17*onset(t,.027)
        a = harmonics(q,hz,[1,.46,.24,.09,.065,.047,.031,.023],820)
        if inst=='bite':
            return onset(t,.004)*(.51*SIN(q)+a*(.44+.51*EXP(-t*8)))*EXP(-t*.96)
        if inst=='low':
            return onset(t,.037)*(.58*SIN(q)+.48*a+.21*SIN(2.003*q))*EXP(-t*.125)
        return onset(t,.008)*(.64*SIN(q)+(.52+.49*EXP(-t*12))*a)*EXP(-t*.59)
    raise ValueError(inst)

@lru_cache(None)
def percussion(kind, variant):
    t = np.arange(int(SR*dict(swell=1.4,boom=2.6,wash=2.2,drum=1.5).get(kind,.55)),dtype='f')/SR
    n = noise(t,551+variant)
    def band(a,b):
        return filt(n,[a,b],'bandpass')
    def drop(f,x,d):
        return SIN(TWOPI*(f*t+x*d*onset(t,d)))
    if kind in ('kick','heart','drum','boom','tom'):
        f,x,d,k = dict(kick=(54,110,.019,10),heart=(59,50,.027,14),drum=(61,58,.039,2.65),
                       boom=(44,49,.075,1.88),tom=(100,73,.026,6))[kind]
        y = drop(f,x,d)*EXP(-t*k)
        y += (.35*drop(1.581*f,x,.017)+.4*band(110,1260))*EXP(-t*(k+4))
        y += .35*band(800,4300)*EXP(-t*85)
        if kind in ('drum','boom'):
            y += (.28*drop(2.17*f,x,.012)+.68*band(85,720))*EXP(-t*5)
    elif kind in ('sn','brush','rim'):
        y = (.51*drop(186,74,.009)+.26*drop(321,37,.01))*EXP(-t*22)
        y += (band(850,8050)*.67+band(480,2650)*.45)*EXP(-t*17)
        if kind=='brush': y = band(900,6200)*.78*onset(t,.012)*EXP(-t*10)
        if kind=='rim': y = (.66*SIN(t*TWOPI*481)+.39*SIN(t*TWOPI*746)+.65*band(920,4900))*EXP(-t*51)
    elif kind in ('tick','tock','pop'):
        f = dict(tick=1820,tock=1350,pop=685)[kind]
        y = (.64*drop(f,f*.32,.004)+.29*SIN(t*TWOPI*f*1.52)+.49*band(2000,6900))*EXP(-t*(46 if kind=='pop' else 93))
    else:
        k = dict(hat=35,open=12,sh=24,wash=2.3,swell=3.3)[kind]
        y = (.49*band(4900,11600)+.22*band(2600,7000))*EXP(-t*k)
        if kind=='sh': y *= onset(t,.018)*2
        if kind=='swell': y = y[::-1].copy()
    y *= np.minimum(1,t/.001)*np.minimum(1,(t[-1]-t)/.019)
    return y

def addloop(dest, start, wave):
    start %= dest.shape[-1]
    n = min(dest.shape[-1]-start,wave.shape[-1])
    dest[...,start:start+n] += wave[...,:n]
    if n < wave.shape[-1]:
        dest[...,:wave.shape[-1]-n] += wave[...,n:]

def room(bus, rt):
    # Diffuse stereo tail and asymmetric early reflections. Fold convolution end.
    n = bus.shape[1]
    t = np.arange(round(rt*SR),dtype='f')/SR
    ret = np.empty_like(bus)
    for j in range(2):
        diffuse = filt(noise(t,872+j),[190,5400],'bandpass')*EXP(-t*(6.8/rt))*onset(t,.04)
        ir = diffuse/np.linalg.norm(diffuse)*.86
        for ms,level in [(17,.34),(31,-.23),(55,.19),(79,-.14)]:
            ir[round((ms+j*4.5)*SR/1000)] += level
        w = signal.oaconvolve(.68*bus[j]+.32*bus[1-j],ir)
        ret[j] = w[:n]
        ret[j,:len(w)-n] += w[n:]
    return ret

def master(x):
    x = loop_filter(x,32,'highpass')
    x = loop_filter(x,11600,'lowpass')
    x -= x.mean(axis=1,keepdims=True,dtype='d').astype('f')
    x *= TARGET/np.sqrt(np.mean(x*x,dtype='d'))
    # Gently round transient peaks without squashing the crescendos.
    x = (.74*np.tanh(x/.74)).astype('d')
    x -= x.mean(axis=1,keepdims=True)
    x *= TARGET/np.sqrt(np.mean(x*x))
    assert np.max(np.abs(x)) <= .8899
    # Distribute the residual quantization error, enforcing a zero sum on each channel.
    pcm = np.rint(x*32768).astype('int16')
    for ch in pcm:
        err = int(ch.sum(dtype=np.int64))
        if err:
            ch[np.linspace(0,ch.size-1,abs(err),dtype=int)] -= np.sign(err).astype('int16')
    # At a noisy pickup (e.g. snare roll), place the cut on a gentle slope.
    # A rotation of at most 2 ms preserves all samples and the exact period.
    if np.max(abs(pcm[:,0].astype(int)-pcm[:,-1])) > 32:
        j = np.arange(-88,89)
        y = pcm[:,j].astype(np.int32)
        left = y-pcm[:,j-1]
        right = pcm[:,j+1]-y
        score = np.max(abs(left)+.18*abs(right-left)+.015*abs(y),axis=0)
        pcm = np.roll(pcm,-j[score.argmin()],axis=1)
    return pcm.T

class Score:
    def __init__(self,name, progression, shapes, wet=.29, rt=1.45, swing=0):
        self.name = name
        bpm,self.bars,self.m,_ = PLAN[name]
        self.q = 60/bpm
        self.n = round(self.bars*self.m*self.q*SR)
        self.rng = np.random.default_rng(31027+list(PLAN).index(name))
        self.main,self.send,self.echo = np.zeros((3,2,self.n),dtype='f')
        self.rt,self.wet,self.swing = rt,wet,swing
        self.shapes = {k:tuple(map(concert,v.split())) for k,v in shapes.items()}
        self.chart = [b.split('/') for b in progression.split()]
        assert len(self.chart)==self.bars
        self.changes = []
        for i,bar in enumerate(self.chart):
            for j,symbol in enumerate(bar):
                d = self.m/len(bar)
                self.changes.append((i,j*d,d,self.shapes[symbol]))

    def at(self,i,b=0):
        bar = self.chart[i%self.bars]
        return self.shapes[bar[int(b*len(bar)/self.m)]]

    def play(self,i,b,inst,key,d,v,pan=0,send=1,echo=0,shift=0):
        if v<=0: return
        r = self.rng
        sec = d*self.q
        swing = self.swing*(1-abs(2*(b%1)-1))
        beat = i*self.m+b+swing
        drum = key is None
        jitter = .0026 if drum else (.009 if inst in ('felt','ep','pad') else .005)
        sample = round(SR*(self.q*beat+r.normal(0,jitter)+shift+(.007 if drum else 0)))
        if drum:
            x = percussion(inst,int(r.integers(4)))
        else:
            if isinstance(key,str): key = note(key)
            off = round(SR*sec*r.uniform(.975,1.025))
            rel = round(REL[inst]*SR)
            size = off+rel
            touch = (0 if v<.23 else 1 if v<.47 else 2) if inst in ('felt','ep') else 0
            x = oscillator(inst,key,math.ceil(size/SR),touch)[...,:size].copy()
            x[...,off:] *= release(rel)
        pan = max(-.97,min(.97,pan+r.normal(0,.023)))
        gain = v*r.uniform(.93,1.065)
        stereo = np.array([[math.sqrt(1-pan)*gain],[math.sqrt(1+pan)*gain]],dtype='f')*x
        addloop(self.main,sample,stereo)
        if send: addloop(self.send,sample,stereo*send)
        if echo: addloop(self.echo,sample,stereo*echo)

    def hit(self,i,b,s,v,pan=0,send=.45):
        self.play(i,b,s,None,0,v,pan,send)

    def line(self,i,inst,music,v,trans=0,pan=0,gate=.91,echo=.08,send=1,shift=0):
        for k,bar in enumerate(music.split('|')):
            if bar.strip()=='.': continue
            u = 0
            for word in bar.split():
                key,units = re.fullmatch(r"([^0-9]+)([0-9]*)",word).groups()
                n = int(units or '2')
                if key!='-':
                    accent = (1 if u==0 else .94 if u%4==0 else .84 if n<=2 else .96)
                    if key.startswith('!'): accent=1.14;key=key[1:]
                    self.play(i+k,u/4,inst,note(key)+trans,n/4*gate,v*accent,pan,send,echo,shift)
                u += n
            assert u<=4*self.m, (self.name,i+k,bar,u)

    def chord(self,i,b,inst,keys,d,v,pan=0,width=.4,roll=0,send=1):
        for j,k in enumerate(keys):
            self.play(i,b,inst,k,d,v*(1-.055*j),pan+width*(2*j/(len(keys)-1 or 1)-1),send,shift=roll*j)

    def finish(self):
        for beats,vol in [(.75,1.),(1.5,.48),(2.25,.215)]:
            source = self.echo[::-1] if beats!=1.5 else self.echo
            self.main += np.roll(source,round(beats*self.q*SR),axis=1)*vol
        self.main += self.wet*room(self.send,self.rt)
        sf.write(OUT/(self.name+'.wav'),master(self.main),SR,subtype='PCM_16')
        oscillator.cache_clear()
        release.cache_clear()

@lru_cache(None)
def release(n):
    u = np.arange(n,dtype='f')/n
    return (1-u)**2*EXP(-u*3.2)


def gloom():
    s = Score('gloom', """
        A F Ce G   A F D E
        D G C F     H E A Gm/C7
        F Ce D E
    """,dict(
        A='A2 G3 C4 E4 B4', F='F2 A3 C4 E4 G4', Ce='E2 G3 C4 D4 G4',
        G='G2 A3 B3 D4 G4', D='D2 A3 C4 E4 F4', E='E2 G#3 B3 D4 F4',
        C='C2 G3 B3 D4 E4', H='B2 A3 D4 F4 A4',
        Gm='G2 Bb3 D4 F4 A4',C7='C2 Bb3 C4 E4 G4'),.39,1.92)
    p = s.play
    for i,b,d,(root,*c) in s.changes:
        middle = 8<=i<16
        p(i,b,'felt',root,d*.7,.42,-.13,.79)
        if middle or i>=16:
            p(i,b,'low',root-12 if root>=41 else root,d*.86,.145,0,.24)
        if middle or i in (3,7,17,19):
            s.chord(i,b,'pad',c[:3],d-.16,.108,width=.62)
        s.chord(i,b+.13 if i%4==0 else b+.48,'ep',c[:2],d*.55,.285,-.14,roll=.039)
        if i not in (3,7,15,19):
            p(i,2.52 if i%2 else 2.04,'ep',c[2],1.15,.235,.35)
            if middle or i in (1,5,16):
                p(i,3.5,'tri',c[1],.32,.121,.39,.9,.17)
    # The high note never makes it to the answer.
    s.line(0,'ep','-6 e3 g1 D5 | C6 -4 a3 g1 e2 | -4 d4 e6 | -8 b,3 d1',.52,echo=.14)
    s.line(4,'ep','e3 g1 D6 -6 | -2 C4 a2 g5 | f4 e2 d5 -3 a,2 | b,6 -2 g+,4',.49,echo=.12)
    s.line(8,'ep','-2 f3 a1 C4 a2 e4 | d6 b,2 -4 d2 g2 | b6 g2 e4 d4 | c4 -4 e2 g2 a2 c2',.51)
    s.line(12,'ep','d3 f1 a6 f2 d4 | -2 e3 f1 e4 d2 b,4 | c7 -1 b,2 c2 e4 | f4 d2 -2 e4',.54)
    s.line(9,'cel','-10 D4 | -6 B6 | -8 G6 | -10 F4 | -8 E4',.142,pan=.41,echo=.29)
    s.line(16,'ep','a6 g2 -2 e4 | -4 g3 e1 d5 | -6 e3 f1 e2 d3 | b,5 -3',.48,echo=.155)
    s.line(18,'glyph','-14 a,2 | b,2 -2 b,1',.103,pan=-.49,echo=.31)
    return s

def comic():
    s = Score('comic',"""
        F F7 B X Fd D7 G C
        F A7 Dm F7 B X F/C F
        G C Am D7 G Gb Cs C
        F D7 G/C F/C
    """,dict(F='F2 A3 C4 D4 F4',F7='F2 A3 C4 Eb4 F4',B='Bb2 Bb3 D4 F4 A4',
        X='Bb2 Bb3 Db4 F4 G4',Fd='A2 A3 C4 F4 A4',D7='D3 A3 C4 F#4 A4',
        G='G2 Bb3 D4 F4 A4',C='C3 Bb3 C4 E4 G4',Am='A2 A3 C4 E4 G4',
        A7='A2 A3 C#4 E4 G4',Dm='D3 A3 D4 F4 A4',Gb='Gb2 Bb3 Db4 E4 Gb4',
        Cs='C3 Bb3 D4 F4 G4'),.22,1.05,.098)
    p = s.play
    for i,b,d,(r,*c) in s.changes:
        if i in (7,15,23) and b==0:
            p(i,0,'pizz',r,.52,.64,0)
            s.chord(i,0,'pizz',c[:3],.45,.29)
            continue
        for k in range(0,int(d),2):
            j = b+k
            root = r if not k else (c[1]-12 if i%2 else c[0]-12)
            p(i,j,'bass',root-12 if root>46 else root,.49,.39,0,.32)
            p(i,j,'pizz',root,.38,.47,-.18)
            x = .5 if (i+k)%3 else 1.
            s.chord(i,j+x,'ep' if 16<=i<24 else 'pizz',c[:3],.28,.21,.18,.22,.008)
            if (i+k)%3==1: p(i,j+1.5,'pizz',c[1],.2,.28,.41)
        if 16<=i<22:
            s.chord(i,0,'pad',c[:3],3.57,.091)
    for i in range(28):
        if i%8==7:
            p(i,1.49,'mallet',s.at(i)[1]+12,.17,.164,-.51,.94,.225)
            for b in (2.5,3,3.5): s.hit(i,b,'pop',.16+.028*b,.44)
            continue
        for b in (1,3):
            s.hit(i,b,'rim',.196,-.31)
            if i>=4: s.hit(i,b-.5,'sh',.27,.34)
        if 8<=i<15 or i>=24:
            s.hit(i,0,'kick',.28)
            s.hit(i,2.5,'kick',.2)
    quip='-2 a2 C2 -1 a1 -2 D2 C2 a2 | -4 g1 a1 g2 e-4 c4 | d3 f1 -2 a2 f4 -2 d2 | d-3 c1 -2 b-,2 g,4'
    s.line(0,'pipe',quip,.385,gate=.60,pan=-.14)
    s.line(4,'mallet','a2 -2 a2 C1 D1 C2 a2 f4 | f+2 a2 -2 C2 -2 a2 f+2 d2 | g3 a1 b-2 d2 f2 -2 d2 b-,2 | c2 -2 -4 -2 g,2 c2 e2',.57,gate=.8,pan=.23)
    s.line(8,'pipe','-2 a2 C2 -1 a1 -2 F2 C2 a2 | g3 e1 -2 c+2 e2 g2 a4 | f2 a2 D2 -2 -1 C1 a2 f2 d2 | -2 c2 e-2 f2 a4 -2 C2',.37,gate=.64)
    s.line(12,'pizz','D3 C1 b-2 a2 -2 d2 f2 b-2 | D-3 C1 b-2 g2 -2 d-2 f2 g2 | a2 f2 c2 a,2 b-,2 c2 e2 g2 | f3',.56,gate=.64,pan=.17)
    s.line(16,'tri','b-6 a2 g4 -2 d2 | e3 f1 g4 -2 e2 c4 | a6 g2 e3 c1 -2 e2 | f+3 g1 a4 -4 C2 a2 | b-4 d2 -2 -2 f2 a2 b-2 | D-4 b-2 -2 g-2 e2 d-4 | f4 -2 d2 -2 g2 f4 | e3 -5 g,2 -2 c2 e2',.334,gate=.75)
    s.line(16,'glyph','-10 D2 F2 D2 | -12 C2 -1 G1 | -8 C2 -2 E4 | -8 D2 C2 | -12 D2 F2 | -8 G-2 -2 E2 D-2 | -2 C2 -2 C2 -2 C2',.23,pan=.56,gate=.48)
    s.line(24,'pipe',quip.split('|')[0]+'| -2 a2 C2 -1 a1 -2 F+2 D2 C2 | b-2 g2 d2 -2 e2 g2 b-3 g1 | f3 -5 -2 c2 -2 e2',.37,gate=.58)
    return s

# Common D major voicings, shared by the two different journeys.
DAY = dict(D='D2 A3 D4 E4 F#4 A4', A='A2 A3 C#4 E4 A4 B4', Ac='C#2 A3 C#4 E4 A4 B4',
    B='B1 A3 D4 F#4 A4 C#5', G='G2 B3 D4 F#4 A4 B4', F='F#2 A3 C#4 E4 F#4 A4',
    E='E2 G3 B3 D4 F#4 B4', Ds='F#2 A3 D4 F#4 A4 D5', S='A2 G3 D4 E4 A4 D5',
    A7='A2 G3 C#4 E4 A4 C#5', H='F#2 A#3 C#4 E4 F#4 A#4', X='G2 Bb3 D4 E4 G4 Bb4',
    C='C2 G3 C4 E4 G4 D5', Da='A2 A3 D4 F#4 A4 D5')

def depart():
    s = Score('depart',"""
        D Ac B G   D F G S/A
        E F G Ds   E B G S/A7
        B F G D    E Ds G A
        D Ac G S/A
    """,DAY,.265,1.36)
    p = s.play
    for i,b,d,(r,*c) in s.changes:
        mid = 8<=i<16
        p(i,b,'bass',r,1.34,.54,0,.24)
        if d>2:
            p(i,2 if i%4!=2 else 2.5,'bass',r+12 if i%2==0 else c[0]-12,.84,.335,0,.24)
        if i>=4 and i<24:
            s.chord(i,b,'pad',c[:3],d-.11,.135,0,.66)
        pattern = ([0,1,3,2,4,3,1,2],[0,2,3,1,2,4,3,1],[0,1,2,3,1,2,3,4])[i%3]
        for k,idx in enumerate(pattern[:int(d*2)]):
            if mid and k in (1,3,6) or i in (7,15,27) and k==3: continue
            p(i,b+.5*k,'ep' if mid or k%2==0 else 'pick',c[idx],.65 if not k%2 else .4,
              (.239 if k%2==0 else .153)*(.8 if 16<=i<24 else 1),-.36 if k%2==0 else .35,1,.12)
        if 16<=i<24:
            s.chord(i,b+.5,'ep',c[1:4],.68,.17,.14)
    for i in range(28):
        if 4<=i<24:
            s.hit(i,0,'kick',.395)
            s.hit(i,2.5 if i%2 else 2,'kick',.28)
            for b in (1,3): s.hit(i,b,'rim' if i<16 else 'sn',.23,-.09)
        if i<8 or i>=12:
            for k in range(4):
                s.hit(i,k+.5,'sh',.32 if k%2 else .245,.37)
        if i in (7,15,23): s.hit(i,3,'open',.24,-.25)
    s.line(0,'tri',AI,.418,2,echo=.139)
    s.line(4,'tri','-2 a2 D3 E1 F+4 E2 D2 | C+6 a2 -4 f+2 a2 | b3 a1 g2 f+2 d4 b,4 | e6 d2 c+4',.417,echo=.13)
    s.line(8,'ep','g3 b1 F+6 E2 b4 | a4 f+2 a2 C+4 -2 a2 | D3 C+1 b4 a2 b2 D4 | a6 f+2 -4 d4',.52,pan=-.08)
    s.line(12,'ep','e3 f+1 g4 b4 a2 g2 | f+4 d2 c+2 b,4 d2 f+2 | g4 a2 b2 D4 b4 | a6 e2 -4 a4',.53,pan=-.08)
    s.line(9,'cel','-8 e4 -2 f+2 | g6 | -8 a2 D2 E4 | -12 b4 | -10 a2 f+4 | -8 g2 a2 b4 | -8 C+4',.197,12,.42,echo=.215)
    s.line(16,'air',AI,.417,2,echo=.13)
    s.line(18,'cel','-8 E3 D1 C2 g2 | a6 g2 C6',.172,2,.36)
    s.line(20,'air','-2 g2 b3 D1 E4 D2 b2 | a4 f+4 d6 e2 | g3 f+1 g2 a2 b4 D4 | C+6 b2 a6',.435)
    s.line(24,'glyph','f+3 a1 E5 D1 -2 a2 f+2 | e3 f+1 a6 -2 e4 | d2 g2 b2 D2 -2 b2 g2 d2 | e4 -2 d2 c+4',.351,echo=.24)
    return s


def uneasy():
    s = Score('uneasy',"""
        E E C C   A F B S/B
        C D H E   A F S B
        E L C H   A C B S/B
    """,dict(E='E2 B3 E4 F#4 G4',C='C2 G3 B3 E4 F#4',A='A2 G3 B3 C4 E4',
        F='F#2 A3 C4 E4 F#4',B='B1 A3 C4 D#4 F#4',S='B1 A3 B3 E4 F#4',
        D='D2 A3 C4 D4 F#4',H='G2 B3 D4 F#4 G4',L='E2 A3 C4 E4 F4'),.43,1.86)
    p = s.play
    for i,b,d,(r,*c) in s.changes:
        p(i,b,'low',r,d*.86,.31,0,.29)
        s.chord(i,b,'pad',c[:3],d-.22,.147,width=.67)
        if 8<=i<16:
            s.chord(i,b+.51,'ep',c[1:],1.4,.175,.13,.29,.046)
        if i not in (3,7,15,23):
            for k in ([0,1.5,3] if i<8 else [0,.75,1.5,2.5,3.25]):
                p(i,k,'bite',r+12,.24,.254 if k==0 else .16,-.16,.36)
        if i in (3,7,11,15,21):
            s.hit(i,2.85,'swell',.205,-.34,1)
    for i in range(24):
        if i in (7,15,23): continue
        for b in [0,2] if i%4!=3 else [0]:
            s.hit(i,b,'heart',.49,0,.26)
            s.hit(i,b+.37,'heart',.235,.17,.39)
        if 8<=i<15 or i>=18:
            for n,b in enumerate([.5,1.25,2.75,3.5]):
                s.hit(i,b,'tick' if n%2 else 'tock',.067+.026*(i%3),(-1)**n*.64,.87)
    # Two senders disagree by a semitone. The next signal corrects it.
    s.line(0,'glass','-4 b4 -2 F+6 | -7 F1 F+4 | -6 E4 -2 b2 | -8 C1 b1 -2 g2',.234,pan=.36,echo=.31)
    s.line(4,'tri','-4 e6 -2 c4 | c4 b,2 -4 a,4 | -2 d+4 -2 f+3 e1 d+3 | e3 -5 d+2',.178,pan=-.26,echo=.27)
    s.line(6,'glass','-10 C2 b4 | -6 F+2 -6 D+2',.18,pan=.56,echo=.35)
    s.line(8,'air','g6 -2 b3 C1 b4 | a6 f+2 -4 d2 f+2 | g3 d1 -2 b,6 -2 d2 | e8 -4 f+2 g2 | a5 -1 g2 e5 -1 c2 | c4 b,2 a,2 -4 c4 | b,3 e1 -1 e3 f+4 e2 b,2 | d+5',.272,echo=.24)
    s.line(9,'glass','-12 C2 | -6 D4 | -10 b3 F1 F+2 | . | -6 C4 -3 C1 | -4 b2 -3 b1 -2 b1 | -12 D+1 E1',.18,pan=.44,echo=.27)
    s.line(16,'glass','-4 b4 -2 F+6 | F4 E2 -5 C2 | -2 b6 -2 E3 D1 | -6 b4 g4 | -4 a2 b2 C4 -2 E2 | -2 F+1 -1 F+1 -3 E4 b4 | -4 C3 b1 -3 F+2 | -6 E2 D+5',.225,pan=-.19,echo=.29)
    s.line(16,'ep','-8 e2 b,2 -2 g,2 | a,4 -4 c4 | e4 -2 b,2 -4 g,4 | d4 -6 b,4 | c8 -4 e4 | g4 -4 e6 | d+6 -2 c4 | b,4',.23,pan=.16)
    for i in (1,3,7,11,15,17,21,23):
        for j in range((i%3)+2):
            p(i,3+j*.1875,'pick',s.at(i,3)[2]+12,.083,.116,.52-j*.26,.87,.22)
    return s

def omen():
    s = Score('omen',"""
        C V C Z  U F V G
        L U F T  Z V S G
    """,dict(C='C2 G2 C3 Eb3 G3 D4',V='C2 Ab2 C3 Db3 F3 Ab3',
        Z='C2 Gb2 C3 Eb3 Gb3 Bb3',U='Ab1 Eb3 G3 Ab3 C4 Eb4',
        F='F2 C3 F3 Ab3 C4 Eb4',G='G1 D3 F3 G3 B3 Ab4',
        L='Eb2 Bb2 Eb3 G3 Bb3 D4',T='D2 Ab2 D3 F3 Ab3 C4',
        S='G1 D3 F3 G3 C4 D4'),.34,1.72)
    p = s.play
    for i,b,d,(r,*c) in s.changes:
        p(i,0,'low',r,3.88,.436,0,.32)
        s.chord(i,0,'pad',c[2:],3.88,.19,0,.52)
        if i in (7,15):
            seq=[(0,r,.91),(1.5,c[0],.36),(2,r,.64)]
        else:
            seq=[(0,r,.69),(.75,r,.21),(1.5,c[0],.44),(2.5,r,.46),(3,c[1],.33),(3.5,c[0],.32)]
        for j,(bt,key,dur) in enumerate(seq):
            p(i,bt,'bite',key,dur,.41 if j==0 else .297,-.04,.59)
            if 4<=i<14:
                p(i,bt,'bow',key+12,dur,.23 if j==0 else .159,.04,.89)
        if i>=8:
            s.chord(i,.21,'silk',c[1:4],2.54,.125,width=.73)
        if i%4==0:
            s.hit(i,0,'boom',.73,0,.87)
            s.hit(i,0,'wash',.32,.37,1)
        else: s.hit(i,0,'drum',.62,.04,.79)
        s.hit(i,2.5 if i%2==0 else 2,'drum',.43,-.28,.87)
        if i%4==3:
            s.hit(i,3,'tom',.44,.35,.91)
            s.hit(i,3.52,'tom',.34,-.37,.75)
            s.hit(i,2.32,'swell',.39,.17,.96)
        if i in (1,3,5,7,10,13,15):
            p(i,1.5,'glass',c[2]+24,1.57,.155,.43,1.3,.22)
    theme='g6 -2 c3 d1 e-4 | f5 e-1 d-2 c6 | -2 g2 C6 b-2 g4 | g-8 e-6'
    s.line(0,'bow',theme,.35,-12,-.16,gate=.94)
    s.line(4,'bow','e-6 g2 a-4 g2 e-2 | f6 c2 a-,6 -2 | d-3 c1 a-,4 f4 d-4 | b,8 -4 d4',.365,0,-.09)
    s.line(4,'pipe','-8 a-4 g2 e-2 | f6 | -8 f4 d-4 | b,8',.144,pan=.2)
    s.line(8,'silk','b-6 g2 e-2 d2 e-4 | c6 e-2 g4 a-4 | a-6 g2 f2 c2 e-4 | f4 -2 a-2 C6 a-2 | g-6 e-2 c4 b-,4 | a-,4 c2 d-2 f6 a-2 | g6 f2 d4 c4 | b,7 -1 d4',.357)
    s.line(9,'air','-8 e-4 c4 | c6 | -8 f4 e-4 | e-8 | -8 d-4 f4 | d6 -2 a,2 c2 d4 | d6',.153,pan=.23)
    return s

def crisis():
    s = Score('crisis',"""
        D B G A  D C B A
        G B F C  G D H S/A
        D C B A  B C D F7
        G C F B  H A S A
    """,dict(D='D2 A3 D4 F4 A4 E5',B='Bb1 Bb3 D4 F4 A4 D5',G='G2 Bb3 D4 F4 G4 Bb4',
        A='A1 A3 C#4 E4 G4 Bb4',C='C2 G3 C4 E4 G4 D5',F='F2 A3 C4 F4 A4 C5',
        H='E2 G3 Bb3 D4 E4 G4',S='A1 A3 D4 E4 G4 A4',F7='F2 A3 C4 Eb4 F4 A4'),.27,1.33)
    p = s.play
    for i,b,d,(r,*c) in s.changes:
        bridge = 8<=i<16
        if i>=4:
            s.chord(i,b,'silk' if 16<=i<28 else 'pad',c[:3],d-.08,.155,width=.68)
        if bridge:
            p(i,b,'low',r,d*.89,.427,0,.27)
            s.chord(i,b,'ep',c[:3],.9,.19,.13)
        for k in range(int(d*2)):
            pos = b+k*.5
            a = k in (0,3,6)
            if i==31 and k>3: continue
            if not bridge or a:
                key = r+12 if k in (3,7) else r
                p(i,pos,'bite',key,.346 if a else .252,.438 if a else .30,0,.22)
            if a or (16<=i<24 and k%2):
                p(i,pos,'bow',c[0] if k%3==0 else c[1],.32,.236,-.26,.78)
            if i>=4 and (k%2 or bridge):
                index = [0,2,1,3,0,1,3,2][k]
                p(i,pos,'pick',c[index],.26,.187 if not bridge else .14,.34,.8,.135)
        if i>=16 and i<28 and i%2==0: s.hit(i,0,'wash',.233,-.25)
    for i in range(32):
        if i in (0,8,16,24): s.hit(i,0,'boom',.45)
        if 8<=i<12:
            for b in (0,.46,2,2.46): s.hit(i,b,'heart',.56 if b%1==0 else .32)
            continue
        for b in ([0,1.5,2.5] if i%2 else [0,1.5,2,3.5]):
            if i==31 and b>=2: continue
            s.hit(i,b,'kick',.53 if b==0 else .417)
        for k in range(8):
            if i==31 and k>=4: break
            s.hit(i,k/2,'open' if k==7 and i%2 else 'hat',.188 if k%2 else .13,.34)
        if i!=31:
            for b in (1,3): s.hit(i,b,'sn',.365,-.08,.72)
        if i in (3,7,15,23,27,30,31):
            count = 16 if i in (15,31) else 8
            for k in range(count):
                amp = (.125+.22*k/count)*([1,.57,.81,.62][k%4])
                s.hit(i,4-(count-k)*.25,'sn',amp,-.23+.33*k/count,.61)
            s.hit(i,4-1.4/s.q,'swell',.32,.14,.85)
    s.line(0,'air','-2 a2 D3 E1 F4 E2 D2 | -2 a2 b-2 D2 F4 D4 | g3 a1 b-6 a2 g2 d2 | e6 d2 c+4 -2 a,2',.393)
    s.line(4,'air','f3 a1 E5 D1 -2 a2 f2 | e4 g4 -2 C2 b-2 g2 | f3 g1 b-4 D3 C1 b-2 f2 | e6 d2 c+6',.402)
    s.line(8,'ep','d3 g1 a4 b-6 a2 | f6 d2 -2 b-,2 d4 | c2 f2 a4 C6 a2 | g4 e4 -2 c2 e4 | g3 a1 b-4 D4 b-4 | a6 f2 d4 e2 f2 | g3 f1 e4 d4 b-,4 | a,6 d2 c+4',.52,echo=.21)
    s.line(10,'glass','-8 C6 | -2 g6 | -8 D6 | -4 a4 | -8 g4 -2 b-2 | a6 g2 e4',.174,12,.46)
    s.line(16,'air',MINOR,.465,2,echo=.128)
    s.line(16,'silk',MINOR,.24,-10,pan=-.13,gate=.94)
    s.line(20,'air','D3 E1 F6 D2 b-4 | E4 D2 C2 g4 e2 g2 | a3 D1 F4 A3 G1 F2 E2 | E-6 C2 a4 -2 f2',.445)
    s.line(24,'silk','g3 a1 b-4 D4 g4 | g4 C4 E6 D2 | C6 a2 f4 a2 C2 | D6 C2 b-6 a2 | g6 f2 e4 d4 | c+4 e2 g2 b-6 a2 | a6 g2 e4 d4 | c+6',.4)
    s.line(24,'tri','-8 b-4 d4 | e6 -2 g4 C4 | a6 f2 -4 f4 | f6 d2 -4 d4 | e6 d2 b-,6 | a,6 c+2 e4 g4 | e4 -2 d2 -2 a,2 d4 | e4',.244)
    return s


def hope():
    s = Score('hope',"""
        G A B Ac   D Ac B G   Ds F G S/A
        E F G Ds   E F G S/A
        B A G A    D A B G    G Ds E S/A7
        G X Da S/A
    """,DAY,.298,1.62)
    p = s.play
    for i,b,d,(r,*c) in s.changes:
        soft = 12<=i<16 or i>=32
        big = 24<=i<32
        p(i,b,'low',r,d-.16,.327 if not soft else .251,0,.23)
        s.chord(i,b,'silk' if big or i<4 else 'pad',c[:3],d-.067,.172,0,.62)
        if i<4 or 20<=i<32:
            s.chord(i,b,'ep',c[1:4],1.15,.204,.1,.39,.018)
        if not soft:
            for k in [0,1.5,2,3.5]:
                if k>=d or k==2 and i%2==1: continue
                p(i,b+k,'bass',r if k in (0,2) else r+12,.51,.343 if k==0 else .265,0,.27)
            for k in [.5,1.5,2.5,3.5]:
                if k>=d: continue
                s.chord(i,b+k,'bow',c[:2],.219,.143,-.2,.22,.006)
        pat = ([0,1,2,3,4,3,2,1],[0,2,3,1,2,3,4,2])[i%2]
        for k,j in enumerate(pat[:int(d*2)]):
            if i<4 and k<3 or i>=32 and k in (1,3,7): continue
            p(i,b+k*.5,'ep' if soft else 'pick',c[j],.64 if soft else .36,
              .233 if soft else .189,(-1)**k*.42,1,.119)
        if big:
            for k in (0,1.5,3):
                if k>=d: continue
                p(i,b+k,'glyph',c[1]+12,.41,.184,.39,1,.23)
    for i in range(36):
        if i in (0,4,12,20,24,32):
            s.hit(i,0,'wash',.52,.28,1)
            s.hit(i,0,'boom',.4)
        if i in (3,11,19,23,31):
            s.hit(i,4-1.4/s.q,'swell',.44,-.26,1)
            for k in range(4): s.hit(i,3+.25*k,'sn',.158+.041*k,.25-k*.15)
        if i>=32 or 12<=i<16: continue
        if i<4 or 20<=i<24:
            for b in (0,1.5,3): s.hit(i,b,'drum',.447 if b==0 else .288,-.17,.8)
            if i<2: continue
        for b in ([0,1.5,2.5] if i%2 else [0,2,2.75]):
            s.hit(i,b,'kick',.501 if b==0 else .39)
        for b in (1,3):
            s.hit(i,b,'sn',.392,-.12,.8)
            s.hit(i,b+.02,'brush',.33,.23)
        for k in range(8):
            s.hit(i,k/2,'open' if k in (1,5) else 'hat',.229 if k%2 else .15,.31)
    s.line(0,'silk','b6 a2 g4 d4 | e3 f+1 a6 -2 C+4 | D6 C+2 b4 f+2 a2 | C+4 E4 a6',.436,gate=.98)
    s.line(0,'cel','-4 D3 b1 -4 d4 | -4 E3 C+1 -4 e4 | -8 F+3 E1 D4 | E6 -2 a2 b2 C+4',.274,pan=.24)
    s.line(4,'air',AI,.499,2,echo=.17)
    s.line(4,'silk',AI,.274,-10,pan=-.19,gate=.96)
    s.line(8,'air','-2 a2 D3 E1 F+6 D2 | E4 C+4 -2 a2 f+2 a2 | b3 a1 b4 D3 C+1 b2 g2 | a6 e2 C+4 -2 a2',.47)
    s.line(8,'tri','f+6 a2 d6 | -4 e4 f+6 | g4 -4 f+4 d4 | e6 d2 c+4',.215,pan=.21)
    s.line(12,'felt','g6 b2 F+4 E4 | C+4 a4 -4 f+2 a2 | D3 C+1 b2 g2 -2 b2 D4 | a6 f+2 d4 -2 f+2',.569,echo=.174)
    s.line(16,'tri','g3 a1 b4 -2 b2 E4 | C+6 a2 f+4 a4 | b3 C+1 D4 F+3 E1 D2 b2 | a6 g2 e4',.427)
    s.line(14,'cel','-8 D4 F+4 | -8 a2 D2 F+4 | -10 b2 g4 | -8 a2 E2 C+4 | -4 b2 D2 -4 D4 | E6 D2 C+6',.207,pan=.46,echo=.267)
    s.line(20,'silk','f+3 a1 b6 D2 F+4 | E6 C+2 a6 e2 | g3 b1 D4 F+6 G2 | A6 E2 C+4 a4',.457,gate=.96)
    s.line(20,'air','d6 f+2 b4 a4 | a6 g2 e4 c+4 | b,4 d4 g4 b4 | C+6 b2 a6',.268,pan=.22)
    s.line(24,'air',AI,.541,2,echo=.14)
    s.line(24,'silk',AI,.298,2,pan=-.17,gate=.99,shift=.02)
    s.line(24,'tri',AI,.233,-10,.17)
    s.line(24,'cel','-8 a4 f+4 | -8 e2 f+2 a2 C+2 | -4 b2 a2 f+4 a4 | -8 g2 a2 b2 D2',.212,pan=.44)
    s.line(28,'air','G6 F+2 D4 b2 D2 | F+6 E2 D6 a2 | b3 D1 E6 D2 b2 g2 | a4 D4 C+6 a2',.492)
    s.line(28,'silk','b6 a2 g6 | a6 f+2 d4 f+4 | g4 b4 g4 d4 | e4 g4 a6',.296,pan=-.16)
    s.line(32,'felt','b6 a2 g4 D4 | b-6 a2 g4 e4 | f+3 a1 E6 D2 a4 | e6 d2 c+4',.48,echo=.213)
    return s

def restored():
    s = Score('restored',"""
        G P G S   G Df E C
        A D B E   A H E M/G7
        C D B E   A X Gd S/D
    """,dict(G='G2 B3 D4 E4 A4',P='G2 C4 E4 G4 B4',S='D2 C4 E4 G4 A4',
        Df='F#2 A3 D4 F#4 A4',E='E2 B3 D4 G4 B4',C='C2 G3 B3 E4 G4',
        A='A2 G3 C4 E4 B4',D='D2 A3 C4 F#4 B4',B='B2 A3 D4 F#4 B4',
        H='B1 A3 D#4 F#4 B4',M='D2 A3 C4 D4 F4',G7='G2 B3 D4 F4 A4',
        X='C2 G3 C4 Eb4 A4',Gd='D2 G3 B3 D4 G4'),.376,1.95)
    p = s.play
    for i,b,d,(r,*c) in s.changes:
        p(i,b,'low',r,d*.91,.287,0,.29)
        p(i,b,'ep',r+12 if r<42 else r,d*.64,.307,-.18)
        s.chord(i,b,'pad',c[:3],d-.04,.192,0,.71)
        if 8<=i<16:
            p(i,b+1.5,'bass',c[0]-12,.46,.227,.02,.29)
            for k in (.5,2.5):
                if k<d: s.chord(i,b+k,'ep',c[:3],.84,.185,-.03,.34,.013)
        else:
            for k,j in enumerate([0,1,3,2] if i%2 else [0,2,1,3]):
                if k+.5>=d: break
                p(i,b+.5+k,'ep',c[j],1.23,.212,(-1)**k*.35)
        if i in (2,5,7,10,13,17,19,22):
            for k in range(3):
                p(i,2.5+k*.5,'glyph',c[k]+12,.48,.112+.016*k,.56,1.15,.24)
    for i in range(8,20):
        s.hit(i,0,'heart',.251)
        s.hit(i,2,'brush',.294,-.3)
        for k in range(4):
            s.hit(i,.5+k,'sh',.174,.42)
    s.line(0,'cel','-2 d2 g3 a1 b6 | -4 g2 e2 d4 c4 | b,2 d2 g3 a1 D6 b2 | a4 g4 e6',.341,pan=.09,echo=.219)
    s.line(4,'cel',AI,.394,-5,echo=.21)
    s.line(4,'tri',AI,.148,7,.12,gate=.81)
    s.line(8,'ep','e3 g1 b6 a2 g4 | f+4 d2 e2 f+4 a4 | b6 a2 f+4 d4 | e6 g2 -4 b,2 d2',.47,echo=.137)
    s.line(12,'tri','c3 d1 e2 g2 b4 -2 a2 | f+4 d+2 b,2 -4 d+2 f+2 | g6 f+2 e6 b,2 | d4 f4 a4 g4',.312,echo=.132)
    s.line(10,'cel','-12 D4 | -6 b4 g4 | -8 e4 g4 | -6 f+2 -2 a2 b4 | -8 b4 -2 g2 | -10 b2 D4',.207,12,.36)
    s.line(16,'air',AI,.32,-5,-.09,gate=.97)
    s.line(16,'cel',AI,.284,7,.15,echo=.204)
    s.line(20,'cel','C6 b2 a3 g1 e4 | g6 e-2 c4 -2 a,2 | b,3 d1 a6 g2 d4 | e6 d2 f+6',.366,echo=.222)
    s.line(20,'ep','e6 d2 c6 | e-6 d2 c6 | -8 b,6 | -4 c4 a,4',.216,pan=-.25)
    return s


def core():
    s = Score('core',"""
        B F A E   G D C X
        B F A E   G H S X
        D A B U   G D H X
        B F A E   G C S X
    """,dict(B='B1 F#3 B3 D4 F#4',F='A#2 F#3 A#3 C#4 E4',
        A='A2 A3 C#4 E4 F#4',E='G#2 G#3 B3 D4 E4',G='G2 G3 B3 D4 F#4',
        D='D2 A3 D4 F#4 A4',C='C#2 G3 B3 E4 G4',X='F#2 A#3 C#4 E4 G4',
        H='E2 G3 B3 D4 F#4',S='F#2 F#3 B3 C#4 E4',U='F#2 A3 C#4 E4 F#4'),.297,1.35)
    p = s.play
    for i,b,d,(r,*c) in s.changes:
        p(i,0,'felt',r,1.46,.485,-.14)
        p(i,0,'bass',r,1.24,.298,0,.21)
        if i in (7,15,23,31):
            s.chord(i,.21,'ep',c[:3],1.71,.208,0,.33,.033)
        else:
            for k in (1,2):
                s.chord(i,k,'ep' if i<16 or i>=24 else 'pizz',c[k-1:k+2],.453,.182 if k==1 else .147,.04,.32,.009)
        if 8<=i<24 or i in (28,29,30):
            s.chord(i,0,'pad',c[:3],2.72,.142,width=.57)
        if 16<=i<24:
            for j in range(3):
                p(i,.5+j,'pick',c[[1,3,2][j]],.2,.151,.31,.84,.16)
        for j in range(3):
            left = (i+j)%2==0
            s.hit(i,j,'tick' if left else 'tock',.322 if j==0 else .26,-.46 if left else .46,.73)
            # Softer, delayed escapement behind each tick.
            s.hit(i,j+.056,'pop',.082 if left else .068,.19 if left else -.19,.31)
        if i%4==3:
            p(i,2.5,'mallet',c[0],.26,.284,-.43,1,.24)
        if i in (0,8,16,24):
            p(i,0,'glass',83 if i!=16 else 81,1.34,.113,.36,1.39,.19)
    question='-2 f+2 b3 a+1 b4 | C+3 b1 a+2 -2 f+4 | e4 -2 c+2 a,2 c+2 | d4 b,3 a,1 g+,4'
    s.line(0,'spinet',question,.458,pan=.11,gate=.8,echo=.12)
    s.line(4,'spinet','-2 b,2 d3 e1 f+4 | a4 f+2 -2 d4 | e3 f+1 g2 e2 c+4 | a+,6 -2 c+2 e2',.469,pan=.11,gate=.82)
    s.line(8,'tri','d3 c+1 b,2 d2 f+4 | e3 d1 c+2 -2 a+,2 c+2 | e2 f+2 a3 g1 f+4 | e4 d3 b,1 g+,4',.298,gate=.68)
    s.line(12,'tri','b,2 d2 g3 a1 b4 | g3 f+1 e2 -2 b,2 d2 | c+4 b,3 c+1 e4 | c+6 -2 a+,4',.297,gate=.77)
    s.line(9,'cel','-8 f+4 | -4 e4 | -8 b,4 | -4 d4 | -4 b,4 | -8 f+4 | -6 e2 c+4',.163,12,-.39,echo=.22)
    s.line(16,'air','f+6 e2 d4 | e3 f+1 a4 c+4 | d2 f+2 b6 a2 | f+6 e2 c+4 | d3 f+1 g4 b4 | a4 f+2 d2 a,4 | b,2 e2 g4 f+2 e2 | c+4 a+,4 -2 f+,2',.339,gate=.94)
    s.line(16,'felt','d4 a,4 -2 f+,2 | a,6 e2 a,4 | b,4 -2 d2 f+4 | a,4 -2 c+2 a,4 | b,4 d4 g,4 | f+,4 a,4 d4 | g,4 b,4 d4 | e6',.238,pan=-.26)
    s.line(24,'felt',question,.451,pan=.12,gate=.77)
    s.line(24,'tri','b,6 -2 f+4 | e4 -4 c+4 | c+4 -2 e2 f+4 | b,6 -2 e4',.161,12,-.34,gate=.55)
    s.line(28,'felt','b,2 d2 f+3 g1 b4 | g4 e3 d1 c+4 | -2 e2 f+3 e1 b,4 | a+,5 -1 c+2 f+,3',.456,pan=.09)
    return s

def farewell():
    s = Score('farewell',"""
        C G A F  Ce E D S/V
        F G E A  D H A M/K
        F E A F  D X T S/V
    """,dict(C='C2 G3 C4 D4 E4 G4',G='B1 G3 B3 D4 G4 A4',
        A='A1 E3 A3 C4 E4 G4',F='F2 C3 A3 C4 E4 G4',
        Ce='E2 G3 C4 E4 G4 C5',E='E2 B3 D4 G4 B4 D5',
        D='D2 A3 C4 E4 F4 A4',S='G2 G3 C4 D4 A4 C5', V='G2 G3 B3 D4 F4 A4',
        H='E2 G#3 B3 D4 F4 B4',M='G2 Bb3 D4 F4 A4 D5',K='C2 Bb3 C4 E4 G4 C5',
        X='F2 C3 Ab3 C4 D4 F4',T='G2 G3 C4 E4 G4 C5'),.378,2.12)
    p = s.play
    # Broken chords in the left hand. Allow the pads to enter in stages.
    for i,b,d,(r,*c) in s.changes:
        swell = min(1,max(0,(i-3)/10),max(0,(23-i)/3))
        p(i,b,'felt',r,d*.73,.451,-.17,.93)
        if i not in (7,15,23):
            # A fifth, then the third/tenth, then the hand rocks back.
            fifth = {1:38,4:43,9:38,22:48}.get(i,r+7)
            p(i,.515,'felt',fifth,1.75,.261,-.26)
            p(i,1.045,'felt',c[1],1.92,.237,-.13)
            p(i,1.52 if i%2==0 else 2.02,'felt',c[2],1.54,.202,.26)
            if i not in (3,11,19,21):
                p(i,2.54,'felt',c[0],1.13,.217,-.26)
                if i%4!=2:
                    p(i,3.52,'felt',c[1],.63,.164,.17)
        else:
            s.chord(i,b+.501,'felt',c[:3],1.187,.197,-.04,.31,.045)
        if swell>0:
            p(i,b,'low',r,d-.17,.171*swell,0,.19)
            s.chord(i,b,'pad',c[1:4],d-.028,.193*swell,width=.74)
        if 12<=i<21:
            p(i,b,'silk',c[2],d-.047,.11*swell,.29,1.19)
    s.line(0,'felt',AI,.55,pan=.09,gate=.957,echo=.063,shift=.021)
    s.line(4,'felt','-2 g2 C3 D1 E6 C2 | b6 a2 g6 e2 | f3 a1 D6 C2 a2 f2 | g6 d2 b,4',.529,pan=.096,gate=.935,shift=.027)
    s.line(5,'ep','-10 d2 e4 | -8 f4 e4 | d4 -4 g,6',.183,pan=-.34)
    s.line(8,'felt','a3 g1 a4 C3 D1 E4 | D6 C2 b4 -2 d2 | g3 b1 D6 b2 a4 | C6 b2 a4 e4',.575,pan=.076,gate=.954,shift=.017)
    s.line(12,'felt','f4 a2 C2 E3 D1 C2 a2 | b6 a2 g+4 e4 | e3 g1 C6 b2 a2 g2 | b-4 a2 g2 e6 c2',.573,pan=.1,gate=.951,shift=.017)
    s.line(8,'tri','-8 e4 g4 | g6 -2 d4 b,4 | b,6 -2 d4 e4 | e6 -2 c4 -2 b,2 | a,6 c2 f4 e4 | d6 -2 b,4 d4 | c4 -2 e2 -4 c4 | d6 -2 c6',.145,pan=-.36,echo=.14)
    s.line(12,'cel','-10 a2 g4 | -6 e2 -4 d4 | -8 e4 g4 | -10 g2 C4',.166,12,.43,echo=.18)
    s.line(16,'felt',AI,.615,pan=.07,gate=.985,shift=.017)
    s.line(16,'silk',AI,.218,0,-.13,gate=.988,echo=.07,shift=.052)
    s.line(16,'cel','-6 D6 -4 | -8 g6 | -8 E3 D1 C4 | -8 C6',.138,12,.47,echo=.221)
    s.line(20,'felt','a6 g2 f4 e2 d2 | a-6 g2 f4 c4 | e3 g1 D6 C2 g4 | c6 d2 b,4',.518,pan=.11,gate=.942,shift=.034)
    s.line(20,'ep','-8 d6 | -8 c6 | -8 e6 | -8 d4',.165,pan=-.31)
    return s

if __name__ == '__main__':
    OUT.mkdir(exist_ok=True)
    for name in sys.argv[1:] or PLAN:
        if name not in PLAN:
            sys.exit('Choose from: '+', '.join(PLAN))
        start = time.perf_counter()
        globals()[name]().finish()
        print(f'{name:10s} {time.perf_counter()-start:.2f} s',flush=True)

