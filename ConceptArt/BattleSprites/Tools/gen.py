import sys,os,subprocess,json,glob,shutil,time
from concurrent.futures import ThreadPoolExecutor
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from sheets import *
from PIL import Image
S=os.path.dirname(os.path.abspath(__file__)); R=os.getcwd(); OUT=S+'/gen'
L=R+'/Assets/Scenes/4.Enemy/Enemy/Image/Boss/%s_Left.png'
def refs(c):
    p=R+'/Assets/Scenes/Character/Image/Ai_Right.png' if c=='Ai' else L%c
    u=f'{OUT}/ref_{c}.png'
    if not os.path.exists(u):
        i=Image.open(p).convert('RGBA'); i.resize((i.width*6,i.height*6),0).save(u)
    r=[u]
    if c=='Ai': r.append(R+'/ConceptArt/BattleSprites/Masters/Ai-Halo.png')
    else: r.append(R+'/ConceptArt/'+ID[c][1][1])
    return r
def run(n):
    key=n.split('@')[0]; c,t=A[key]; extra=''
    fx=f'{S}/fix_{n}.txt'
    if os.path.exists(fx): extra='\n'+open(fx,encoding='utf-8').read()
    prompt=COMMON+ID[c][0]+'\n'+t+extra
    open(f'{OUT}/{n}.prompt.txt','w',encoding='utf-8').write(prompt)
    msg='Call your built-in image generation tool exactly once, with the attached images as references and a transparent background, using the prompt below verbatim. Do not run commands, do not read files, do not retry. Then reply only DONE, or the error text.\n\nPROMPT:\n'+prompt
    cmd=['codex','exec','--json','--skip-git-repo-check','-s','read-only','-c','model_reasoning_effort="low"','-C',OUT]
    for r in refs(c): cmd+=['-i',r]
    cmd+=['-']
    t0=time.time()
    try: p=subprocess.run(cmd,input=msg.encode(),capture_output=True,timeout=900,shell=False,executable=shutil.which('codex'))
    except subprocess.TimeoutExpired: print(n,'TIMEOUT',flush=True); return
    o=p.stdout.decode('utf-8','replace'); tid=None; last=''
    for l in o.splitlines():
        try:d=json.loads(l)
        except: continue
        if d.get('type')=='thread.started': tid=d['thread_id']
        if d.get('item',{}).get('type')=='agent_message': last=d['item'].get('text','')
        if d.get('type') in('error','turn.failed'): last=json.dumps(d)[:400]
    open(f'{OUT}/{n}.log','w',encoding='utf-8').write(o+p.stderr.decode('utf-8','replace'))
    g=sorted(glob.glob(os.path.expanduser(f'~/.codex/generated_images/{tid}/*.png')),key=os.path.getmtime)
    if g: shutil.copy(g[-1],f'{OUT}/{n}.png'); print(n,'OK',Image.open(g[-1]).size,round(time.time()-t0),'s',last[:60],flush=True)
    else: print(n,'FAIL',tid,last[:400],p.stderr.decode('utf-8','replace')[-300:],flush=True)
with ThreadPoolExecutor(3) as ex: list(ex.map(run,sys.argv[1:]))
