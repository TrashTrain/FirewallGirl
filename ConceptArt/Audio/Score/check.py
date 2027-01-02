"""Audit the delivered PCM files independently of compose.py.
Use -B check.py --report to refresh the measured section of NOTES.md.
"""
import sys
from pathlib import Path
from fractions import Fraction
import numpy as np
import soundfile as sf
from scipy import fft, signal

ROOT = Path(__file__).resolve().parent
SR = 44100
# key, tempo, bars, beats per bar, permitted duration range
EXPECT = dict(gloom=('Am',68,20,4,60,75), comic=('F',112,28,4,50,65),
              depart=('D',104,28,4,55,70), uneasy=('Em',80,24,4,60,75),
              omen=('Cm',72,16,4,45,60), crisis=('Dm',138,32,4,50,65),
              hope=('D',132,36,4,55,70), restored=('G',88,24,4,60,75),
              core=('Bm',92,32,3,60,75), farewell=('C',76,24,4,70,85))
NAMES = 'C C# D D# E F F# G G# A A# B'.split()
FLATS = 'C Db D Eb E F Gb G Ab A Bb B'.split()

def pitch_profile(audio,key):
    # Stereo power avoids cancelling antiphase components. Hann windows ~372 ms,
    # hop ~93 ms. Parabolic peak interpolation on a zero-padded log spectrum.
    small = signal.resample_poly(audio,1,8,axis=0,padtype='wrap')
    frames = np.lib.stride_tricks.sliding_window_view(small,2048,axis=0)[::512]
    hist = np.zeros(12)
    win = np.hanning(2048).astype('f')
    for j in range(0,len(frames),80):
        power = np.sum(abs(fft.rfft(frames[j:j+80]*win,8192))**2,axis=1)
        power = power[:,:2100]
        p = power[:,1:-1]
        rows,idx = np.where((p>power[:,:-2]) & (p>=power[:,2:]) &
                            (p>p.max(axis=1,keepdims=True)*.025))
        idx += 1
        a,b,c = np.log(1.e-12+power[rows[:,None],idx[:,None]+np.arange(-1,2)]).T
        freq = (idx+.5*(a-c)/np.minimum(a-2*b+c,-1e-8))*(SR/8/8192)
        midi = 69+12*np.log2(freq/440)
        pc = np.rint(midi).astype(int)%12
        ok = (freq>=43)&(freq<=1397)&(abs(midi-np.rint(midi))<=.4)
        hist += np.bincount(pc[ok],weights=np.sqrt(power[rows,idx][ok]),minlength=12)
    hist /= max(hist.sum(),1e-12)
    scale = [0,2,3,5,7,8,10] if key.endswith('m') else [0,2,4,5,7,9,11]
    diatonic = (NAMES.index(key[0])+np.array(scale))%12
    names = FLATS if key in ('Cm','F','Dm') else NAMES
    top = ' · '.join(f'{names[i]} {hist[i]*100:.1f}' for i in np.argsort(-hist)[:4])
    return hist[diatonic].sum()*100, top

def minimum_half_second(x):
    # Every possible 500 ms window, including those crossing the loop join.
    length = SR//2
    energy = .5*(x[:,0]**2+x[:,1]**2)
    acc = np.cumsum(np.concatenate(([0.],energy,energy[:length-1])),dtype='d')
    lowest = np.min(acc[length:]-acc[:-length])/length
    return 10*np.log10(max(lowest,1e-20))

def audit(name,path):
    key,bpm,bars,m,lo,hi = EXPECT[name]
    expected = round(Fraction(SR*60*bars*m,bpm))
    info = sf.info(path)
    if (info.format,info.subtype,info.channels,info.samplerate)!=('WAV','PCM_16',2,SR):
        raise ValueError(f'{name}: wrong PCM format')
    x,_ = sf.read(path,dtype='float32')
    duration = len(x)/SR
    level = 10*np.log10(np.mean(x*x,dtype='d'))
    peak = np.max(abs(x))
    dc = abs(x.mean(axis=0,dtype='d')).max()
    floor = minimum_half_second(x)
    # Compare seam step against both a fixed limit and ordinary within-track
    # differences. Also catch a cusp with a small step but a large slope change.
    step = np.max(abs(x[0]-x[-1]))
    reference = np.quantile(abs(np.diff(x,axis=0))[::8],.999)
    cusp = abs(np.diff(np.vstack((x[-2:],x[:2])),n=2,axis=0)).max()
    ratio,top = pitch_profile(x,key)
    tests = dict(length=lo<=duration<=hi and len(x)==expected,
                 rms=abs(level+22)<.01, peak=peak<=.89, dc=dc==0,
                 stereo=not np.array_equal(x[:,0],x[:,1]),
                 join=step<.02 and step<reference and cusp<.025,
                 silence=floor> -60, pitch=ratio>0)
    fail = [label for label,ok in tests.items() if not ok]
    return (f'| {name} | {len(x)} | {duration:.3f} | {level:.3f} | {peak:.4f} | '
            f'{step:.5f} | {floor:.1f} | {key} | {ratio:.1f} | {top} |'),fail

def main():
    files = {f.stem:f for f in (ROOT/'out').glob('*.wav')}
    if set(files)!=set(EXPECT):
        sys.exit(f'Unexpected or missing files: {set(files)^set(EXPECT)}')
    rows = []
    errors = {}
    for name in EXPECT:
        row,fail = audit(name,files[name])
        print(row.replace('·',','),flush=True)
        rows.append(row)
        if fail: errors[name]=fail
    if errors: sys.exit(str(errors))
    print('PASS: 10 stereo PCM16 loops, 44100 Hz, zero DC on both channels.')
    if '--report' in sys.argv:
        notes = ROOT/'NOTES.md'
        title = '## WAV 실측'
        intro = notes.read_text(encoding='utf-8-sig').split(title)[0].rstrip()
        details = """10곡 모두 44,100 Hz, 스테레오 16비트 PCM이며 양쪽 채널의 표본 합은 각각 0이다. 길이는 마디 수와 BPM으로 계산하고 가장 가까운 샘플로 반올림했다. RMS는 두 채널 전체의 dBFS, 피크와 경계 차이는 풀스케일을 1로 둔 절댓값이다.

| 곡 | 채널당 샘플 | 초 | RMS | 피크 | 경계 차이 | 최저 0.5초 | 조성 | 음계 안 % | 주요 음고 네 개와 비율 % |
|---|---:|---:|---:|---:|---:|---:|:---:|---:|---|"""
        method = """경계 차이는 마지막 샘플과 첫 샘플 차이 중 큰 채널 값이다. 전 곡에서 0.02와 곡 내부 인접 차이의 99.9백분위보다 작다. 경계 양쪽의 2차 차이도 0.025 미만이다. 경계를 걸치는 구간을 포함해 매 샘플에서 시작하는 0.5초의 RMS를 비교했다. −60 dBFS 이하인 구간은 없다.

음고는 완성된 WAV의 좌우 스펙트럼을 합쳐 약 93 ms 간격으로 추정했다. 43~1,397 Hz에서 각 프레임 최고 전력의 2.5%를 넘고 평균율 음에서 40센트 이내인 봉우리를 골라 진폭으로 가중했다. 옥타브를 합산하며 단조는 자연단음계를 기준으로 했다. 화성단음계의 이끎음, 차용화음, 타악기와 배음도 수치에 영향을 준다."""
        notes.write_text(intro+'\n\n'+title+'\n\n'+details+'\n'+'\n'.join(rows)+'\n\n'+method+'\n',encoding='utf8')

if __name__=='__main__':
    main()
