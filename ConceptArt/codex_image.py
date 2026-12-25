"""Codex 내장 이미지 도구로 그림 한 장을 만든다. 다른 생성 스크립트가 함께 쓴다."""
import glob, json, os, shutil, subprocess, tempfile, time
def draw(name, prompt, refs, out, background='transparent'):
    msg = ('Call your built-in image generation tool exactly once, with the attached images as references and ' + ('a transparent' if background == 'transparent' else 'an OPAQUE') + ' background, using the prompt below verbatim. '
           'Do not run commands, do not read files, do not retry. Then reply only DONE, or the error text.\n\nPROMPT:\n' + prompt)
    tmp = tempfile.mkdtemp(); cmd = ['codex', 'exec', '--json', '--skip-git-repo-check', '-s', 'read-only', '-c', 'model_reasoning_effort="low"', '-C', tmp]
    for r in refs: cmd += ['-i', os.path.abspath(r)]
    t = time.time()
    try: p = subprocess.run(cmd + ['-'], input=msg.encode(), capture_output=True, timeout=560, executable=shutil.which('codex'))
    except subprocess.TimeoutExpired: print(name, 'TIMEOUT', flush=True); return False
    tid = None; last = ''
    for l in p.stdout.decode('utf-8', 'replace').splitlines():
        try: d = json.loads(l)
        except ValueError: continue
        if d.get('type') == 'thread.started': tid = d['thread_id']
        if d.get('item', {}).get('type') == 'agent_message': last = d['item'].get('text', '')
        if d.get('type') in ('error', 'turn.failed'): last = json.dumps(d)[:400]
    g = sorted(glob.glob(os.path.expanduser(f'~/.codex/generated_images/{tid}/*.png')), key=os.path.getmtime)
    if g: os.makedirs(os.path.dirname(out), exist_ok=True); shutil.copy(g[-1], out)
    print(name, 'OK' if g else 'FAIL', round(time.time() - t), 's', last[:300], '' if g else p.stderr.decode('utf-8', 'replace')[-300:], flush=True)
    return bool(g)
