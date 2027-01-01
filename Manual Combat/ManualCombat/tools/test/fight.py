"""fight.py: fast test driver for Manual Combat (one process, millisecond polling; the .ps1 scripts wait 100 ms a call).
  python fight.py start [--windowed|--no-gpu]   start the newest Meitou on mctest (drawn offscreen by default; --no-gpu: no drawing, quicker), wait for the load, check the mod is ready
  python fight.py <scenario>...           run scenarios (see SCENARIOS at the end), each a minute at most
  python fight.py quit
"""
import glob, json, os, re, socket, subprocess, sys, time
D = 'C:/Kenshi_Meitou/ctl'; ROOT = 'C:/Kenshi_Meitou'
def newest(): return max((d for d in glob.glob(ROOT + '/versions/*') if os.path.exists(d + '/MeitouClient.exe')), key=lambda d: os.path.getmtime(d + '/MeitouClient.exe'))
def text(p):
    try:
        with open(p, 'rb') as f: return f.read().decode('utf8', 'replace')
    except OSError: return ''
def put(path, body, wait=10):
    end = time.time() + wait
    while os.path.exists(path):
        if time.time() > end: raise SystemExit('channel busy: ' + path)
        time.sleep(.002)
    tmp = path + '.tmp'
    with open(tmp, 'w', newline='\n') as f: f.write(body)
    for _ in range(200):
        try: os.replace(tmp, path); return
        except OSError: time.sleep(.005)
PORT = 47611; _id = 0; _sock = None
def c(cmd, wait=30):
    """One agent command over the game's control port (Meitou 0.4x replaced the control folder with it)."""
    global _id, _sock
    if _sock is None: _sock = socket.create_connection(('127.0.0.1', PORT), 5); _sock.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1); c.buf = b''
    _id += 1; _sock.settimeout(wait); _sock.sendall(f'{_id} {cmd}\n'.encode()); end = time.time() + wait
    while time.time() < end:
        while b'\n' in c.buf:
            l, c.buf = c.buf.split(b'\n', 1)
            r = json.loads(l)
            if r.get('id') == _id: return r
        c.buf += _sock.recv(65536) or (_ for _ in ()).throw(SystemExit('the game closed the channel'))
    raise SystemExit('no answer: ' + cmd)
def mc(*lines, wait=5):
    n = text(D + '/mc.out').count('\n'); put(D + '/mc.cmd', '\n'.join(lines) + '\n'); end = time.time() + wait
    while time.time() < end:
        t = text(D + '/mc.out')
        if t.count('\n') >= n + len(lines): return t.split('\n')[n:-1]
        time.sleep(.003)
    raise SystemExit('no answer from the mod: ' + ' | '.join(lines))
def step(n=1):
    r = c(f'step {n}', 30)
    if not r.get('ok'): raise SystemExit('step: ' + json.dumps(r)[:300])
def rep(): return mc('report')[0]
def f(r, pat, d=None):
    m = re.search(pat, r); return m.group(1) if m else d
def inc(r):
    s = f(r, r'incoming (\w+)'); l = f(r, r'lands in (-?\d+)'); return s, int(l) if l else None
def blows(): return c('combat-status')['data']['blows30']
def modlog():
    t = text(newest() + '/log.txt'); t = t[max(0, t.rfind('manualcombat: patched CombatSystem.StartAttack') - 100):]   # this start's lines
    return [l for l in t.split('\n') if 'manualcombat' in l.lower()]

def start(mode='--headless'):
    for n in ('mc.cmd', 'mc.out', 'wasd.cmd', 'wasd.out'):
        if os.path.exists(f'{D}/{n}'): os.remove(f'{D}/{n}')
    v = newest(); env = dict(os.environ, KENSHI_PATH=r'C:\Steam Games\steamapps\common\Kenshi', MANUALCOMBAT_TEST_DIR=D.replace('/', '\\'), PZA_WASD_TEST_DIR=D.replace('/', '\\'))
    p = subprocess.Popen([v + '/MeitouClient.exe', mode, '--load', r'C:\Kenshi_Meitou\save\mctest', '--control-port', str(PORT)],
                         cwd=ROOT, env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, creationflags=0x01000008 if os.name == 'nt' else 0)
    open(D + '/game.pid', 'w').write(str(p.pid)); print('pid', p.pid, v); t = time.time()
    while time.time() - t < 540:
        if p.poll() is not None: print('GAME ENDED', p.returncode); return
        try:
            if c('state', 60).get('data', {}).get('screen') == 'world': break
        except OSError: pass
        time.sleep(1)
    print(f'loaded after {time.time() - t:.0f} s'); c('pause'); step(120)
    for l in modlog():
        if re.search(r'ready|OFF|not loaded|unavailable|not found|error|exception|turn-taking|left out|active', l, re.I): print(l[:230])
    print(rep()[:400])

# ---- fights ----
def enemies(r): return f(r, r'enemies: ([^;]*)', '')
def me(r): return f(r, r'#\d+: (\w+)')
def swing(r): return f(r, r'swing ([^,]+, blow \d|none)')
def pos():
    return json.dumps(c('observe --brief')['data'])[:900]
def calm(limit=150):
    """steps until the character is free with no blow coming; True when it is"""
    for _ in range(limit):
        r = rep()
        if me(r) == 'free' and inc(r)[0] == 'none': return True
        step()
    return False
def wait_blow(before, sides=('left', 'right', 'overhead', 'thrust'), limit=500):
    for t in range(limit):
        r = rep(); s, l = inc(r)
        if s in sides and l is not None and 0 < l <= before: return s, l, r
        step(3 if s == 'none' else max(1, l - before) if l is not None else 1)   # nothing coming: skip on (a wind-up is longer than 3 ticks)
    return None, None, rep()
def num(r, k): return int(f(r, k + r' (\d+)', '0'))
def outcome(b0, r0):
    b, r = blows(), rep()
    return ', '.join(f'{k} +{b[k] - b0[k]}' for k in b if isinstance(b[k], (int, float)) and b[k] != b0[k]) + \
        ''.join(f', {k} +{num(r, k) - num(r0, k)}' for k in ('parries', 'clashes', 'chambers') if num(r, k) != num(r0, k))
def here():
    d = c('observe --brief')['data']; s = json.dumps(d)
    m = re.search(r'"pos": ?\[(-?[\d.]+), (-?[\d.]+)(?:, (-?[\d.]+))?', s)
    return (float(m[1]), float(m[2])) if m else None
def foe(n=1, *more):
    """fresh Dust Bandits beside the character; it is ordered to attack the first"""
    x, z = here(); c(f'kill --radius 40'); ids = []
    for k in range(n):
        r = c(f'spawn-at {x + 14 + 6 * k:.0f} {z + 6 * k:.0f} --aggro'); s = json.dumps(r)
        m = re.search(r'c:\d+\.\d+', s); ids.append(m[0] if m else s[:200])
    c('select ' + LEAD); c('heal'); c('order attack ' + ids[0])
    for _ in range(12):
        step(10)
        if 'target none' not in rep(): break
    return ids
def bout(name, go, n=4, count=1):
    for k in range(n):
        if f(rep(), r'target (\w+)') == 'none' or me(rep()) == 'down': foe(count)
        c('heal'); mc('block off', 'move off'); print(f'{name} {k + 1}:', go())
def s_idle():
    foe(2); b0 = blows(); thrown = 0; was = set(); hits = 0
    for t in range(300):
        step(); e = enemies(rep())
        now = {i for i, p in enumerate(e.split(' | ')) if 'swinging' in p}   # one entry an enemy
        thrown += len(now - was); was = now
        if t % 60 == 0: c('heal')
    print('idle 10 s, 2 bandits: enemy swings started', thrown, '|', enemies(rep()))
def s_attack():
    def go(d=iter(['left', 'right', 'overhead', 'thrust'] * 9)):
        d = next(d); calm(); r0 = rep(); b0 = blows(); mc('attack ' + d); t = 0
        while t < 45 and me(rep()) != 'swinging': step(); t += 1
        ok = me(rep()) == 'swinging'; step(35)
        return f'{d}: ' + (f'swing after {t} ticks, ' if ok else 'NO SWING, ') + outcome(b0, r0)
    bout('attack', go, 6)
def s_blow(mode, before, n=4):
    foe(1)   # one enemy: a second one's blows would be counted too
    def go():
        s, l, r0 = wait_blow(before, ('left', 'right') if mode in ('into', 'away') else ('left', 'right', 'overhead', 'thrust'))
        if not s: return 'no blow came'
        b0 = blows(); other = {'left': 'right', 'right': 'left'}.get(s, 'left')
        if mode == 'block': mc('aim ' + s, 'block on ' + s)
        elif mode == 'chamber': mc('aim ' + s, 'attack ' + s)
        elif mode == 'into': mc('dodge ' + s)
        elif mode == 'away': mc('dodge ' + other)
        step(max(l, 0) + 12); out = outcome(b0, r0); mc('block off'); step(20)
        return f'{mode}, {s} blow landing in {l}: {out}'
    bout(mode, go, n)
def s_held():
    foe(1); calm(); b0 = blows(); r0 = rep(); mc('attack hold overhead'); started = 0; was = False
    for t in range(150):
        step(); e = 'swinging' in enemies(rep()); started += e and not was; was = e
        if t in (5, 20, 60): print('  t', t, 'mine', swing(rep()), f(rep(), r'attack held ([^,]+)'), '| enemy', enemies(rep())[:80])
        if t % 50 == 0: c('heal')
    print('held 5 s: enemy swings started', started, '|', outcome(b0, r0)); mc('release'); step(25); print('released:', outcome(b0, r0))
def s_walk():
    foe(1); calm(); mc('attack hold overhead'); step(12); p = here(); mc('move left'); up = ''
    for _ in range(20):
        step(); up = up or (f(json.dumps(c('anim-layers')), r'"([^"]*\[upper\][^"]*)"', ''))
    q = here(); print('walk while holding: moved', round(((p[0] - q[0]) ** 2 + (p[1] - q[1]) ** 2) ** .5, 1), '| upper layer:', up or 'NONE', '|', f(rep(), r'attack held ([^,]+)')); mc('move off', 'release'); step(20)
def s_whiff():
    foe(1); x, z = here(); calm()
    mc('move back'); step(45); mc('move off'); r0 = rep(); mc('attack overhead'); t = 0
    while t < 45 and me(rep()) != 'swinging': step(); t += 1
    print('attack stepping away:', enemies(r0)[:90], '->', me(rep()), 'after', t, 'ticks')
def s_hold():
    """on the Hold order, a fight it did not pick (Meitou 0.54+ stands a holder whose target is over 40 away): the keys must still step it"""
    c('kill --radius 60'); step(10); c('stance hold on'); x, z = here(); c(f'spawn-at {x + 75:.0f} {z:.0f} --aggro'); t = 0
    while f(rep(), r'target (\w+)') == 'none' and t < 300: step(); t += 1
    near = enemies(rep())[:60]; p = here(); step(8); q = here(); mc('move left'); step(20); mc('move off'); r = here()
    d = lambda a, b: round(((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2) ** .5, 1)
    print('on Hold: fight after', t, 'ticks |', near, '| no key: moved', d(p, q), '| key held: moved', d(q, r), '|', enemies(rep())[:60]); c('stance hold off')
def lines_since(n, pat):
    return [l.split('manualcombat: ', 1)[-1][:150] for l in modlog()[n:] if re.search(pat, l)]
def s_combo():
    foe(1); n = len(modlog())
    for k in range(3):
        c('heal'); calm(); b = blows()['landed']; mc('attack left')
        for _ in range(40):
            step()
            if blows()['landed'] > b: break
        step(2); mc('attack right'); step(30)
        if f(rep(), r'target (\w+)') == 'none': foe(1)
    print('combo:', lines_since(n, 'combo|refused'))
def s_slip():
    """fists: the weapon is put away for the test (never saved)"""
    c('kill --radius 150'); c('stance ranged off'); worn = lambda: [i['name'] for i in c('observe')['data']['squad'][0]['inventory']['items'] if i['slot'] in ('hip', 'back')]
    c('strip-inventory'); step(3)   # the test world is never saved
    print('weapons worn:', worn())
    foe(1); n = len(modlog())
    for k in range(4):
        if f(rep(), r'target (\w+)') == 'none': foe(1)
        c('heal'); s, l, r = wait_blow(8, ('left', 'right'), 150)
        if not s: print('no blow', r[:300]); continue
        print('  blow', s, l)
        mc('attack ' + {'left': 'right', 'right': 'left'}[s]); step(35)
    print('slip:', lines_since(n, '[Ss]lip'), 'swings:', lines_since(n, 'swing started|refused|ran out')[:4])
def s_crossbow():
    c('kill --radius 150'); c('strip-inventory'); step(3)   # the crossbow needs the back free
    print(json.dumps(c('give 95724-Dialogue.mod 1 80 --equip'))[:160], json.dumps(c('give 96014-rebirth.mod 10'))[:120]); c('give Katana 1 80 --equip')
    print('  worn:', [(i['name'], i['slot']) for i in c('observe')['data']['squad'][0]['inventory']['items'] if i['slot'] in ('hip', 'back')])
    foe(1); n = len(modlog()); step(10)
    if 'crossbow yes' not in rep(): mc('swap'); step(15)
    print('crossbow out:', f(rep(), r'crossbow (\w+[^)]*)'), '|', f(rep(), r'reload ([^,]+)'))
    mc('reload on'); t = 0
    while 'reload loaded' not in rep() and t < 400: step(5); t += 5
    print('reload', t, 'ticks:', f(rep(), r'reload ([^,]+)')); p = here(); mc('move left'); step(20); mc('move off'); q = here()
    print('walks with it out:', round(((p[0] - q[0]) ** 2 + (p[1] - q[1]) ** 2) ** .5, 1)); mc('attack'); step(20); print('shot:', f(rep(), r'crossbow (\w+[^)]*)')); mc('reload off', 'swap'); step(20)
    print('back to melee:', f(rep(), r'crossbow (\w+)'), lines_since(n, 'bolt|shot|swap')[:5])
def s_picture():
    foe(1); wait_blow(12); mc('aim left'); c('camera focus ' + LEAD); c('camera set --zoom 40 --pitch 12'); p = D + '/shot.png'; print(json.dumps(c('screenshot ' + p))[:200])
def s_letgo():
    """a block let go before the blow lands stops nothing (Meitou 0.59 keeps an ended block for its own fighters)"""
    foe(1)
    def go():
        s, l, r0 = wait_blow(12, ('left', 'right'))
        if not s: return 'no blow came'
        b0 = blows(); mc('aim ' + s, 'block on ' + s); step(max(1, l - 6)); mc('block off'); step(18)
        return f'{s} blow landing in {l}, let go 6 ticks before: {outcome(b0, r0)}'
    bout('let go', go, 3)
def s_animal():
    """an animal's slowed wind-up: its blow must land when the slowed clip says so (the game going by another length would hit early)"""
    c('kill --radius 60'); x, z = here(); print(json.dumps(c(f'spawn-at {x + 14:.0f} {z:.0f} Bonedog --aggro'))[:140]); n = len(modlog())
    for k in range(3):
        c('heal'); s, l, r = wait_blow(6, limit=200)
        if not s: print('no blow', enemies(r)[:90]); continue
        b0 = blows()['takenHits']; t = 0
        while blows()['takenHits'] == b0 and t < 20: step(); t += 1
        print(f'animal: {s} blow said to land in {l}, hit after {t} ticks')
        step(8)
    print(lines_since(n, 'animal swing')[:4])
def hand(r=None): return f(r or rep(), r"in hand (.*? (?:drawn \([^)]*\)|away))", '?')
def pza(line):
    """one line to the test hook of PZA's mod"""
    n = text(D + '/wasd.out').count('\n'); put(D + '/wasd.cmd', line + '\n'); end = time.time() + 5
    while time.time() < end:
        t = text(D + '/wasd.out')
        if t.count('\n') > n: return t.split('\n')[n][:200]
        time.sleep(.003)
    return "no answer from PZA's mod"
def try_swing(what, n=40):
    calm(); m = len(modlog()); mc('attack overhead'); how = ''
    for t in range(n):
        step(); r = rep()
        if me(r) == 'swinging': how = f(r, r"technique ('[^']*'|none)"); break
    print(f'  {what}:', f'swings {how}' if how else f'NO SWING ({me(r)}, enemies {enemies(r)[:80]}, {lines_since(m, "attack")[-2:]})', '|', hand(), '|', f(rep(), r"message ('[^;]*')")); step(25)
def s_drawn():
    """the weapon must be out in a fight without waiting for the player's attack: put on in the fight, up again after a knockdown"""
    c('stance ranged off'); foe(1); print('  fight begun:', hand())
    c('strip-inventory'); step(5); print('  stripped:', hand()); c('give Katana 1 80 --equip'); step(3); print('  put on in the fight, 3 ticks later:', hand())
    s, l, _ = wait_blow(5, limit=60)
    if s: mc('aim ' + s, 'block on ' + s); step(3); print('  blocking:', me(rep()), hand()); mc('block off'); step(15)
    try_swing('attack'); c('heal'); c('ko 2 --id ' + LEAD); step(5); print('  knocked out:', me(rep()), hand()); c('wake --id ' + LEAD); c('heal')
    for t in range(60):
        step(5); r = rep()
        if me(r) == 'free' and 'target none' not in r: break
    print('  up again:', me(rep()), hand())
def s_fists():
    """why no weapon or no attack: PZA's weapon pick, the BLOCK order, only a crossbow. The message must say so"""
    c('stance ranged off'); c('strip-inventory'); step(3); c('give Katana 1 80 --equip'); foe(1)
    print('  PZA:', pza('weapon fists')); step(3); try_swing("PZA's pick on Fists"); pza('weapon auto'); step(3); try_swing('back on Auto')
    c('kill --radius 60'); step(5); foe(1); c('stance block on'); step(3); try_swing('BLOCK order on'); c('stance block off'); step(3); try_swing('BLOCK order off')
    c('kill --radius 60'); c('strip-inventory'); step(3); c('give 95724-Dialogue.mod 1 80 --equip'); foe(1); try_swing('only a crossbow')
    c('strip-inventory'); step(3); c('give Katana 1 80 --equip'); c('stance ranged on')
def s_click():
    """the real mouse path: a click at the screen's centre in a fight must swing"""
    foe(1); calm(); n = len(modlog()); print('  ', rep()[:170])
    for b in ('left', 'right'):
        r = c(f'press 960 540 --button {b}'); step(4); x = rep(); print(f'  {b} down:', json.dumps(r)[:140], '|', me(x), f(x, r'(block held \w+)'), f(x, r'(attack held \w+)'), f(x, r"technique ('[^']*'|none)"))
        c(f'release 960 540 --button {b}'); step(30)
def s_lock():
    """a target locked by the mod (switched): it stays through the other's blows and blocks, and when it goes down the fight goes on with the other"""
    c('kill --radius 60'); step(10); ids = foe(2); T = r'target (\w+[^,]*#\d+)'
    for k in range(4):
        a = f(rep(), T); mc('target'); step(2); b = f(rep(), T); print(f'  switch {k}: {a} -> {b}, locked', f(rep(), r'locked (\w+)'))
    seen = {}; mc('block on left')
    for t in range(150):
        step(); x = f(rep(), T); seen[x] = seen.get(x, 0) + 1
        if t % 40 == 0: c('heal')
    mc('block off'); print('  5 s blocking, ticks on each target:', seen)
    slot = f(rep(), r'target [^,]*#(\d+)'); who = next((i for i in ids if i.startswith(f'c:{slot}.')), None); print('  down goes the locked one:', who, json.dumps(c(f'kill --id {who}'))[:90])
    for t in range(60):
        step()
        if t in (0, 2, 10, 59): print('   tick', t, f(rep(), T), 'in fight', f(rep(), r'in fight (\w+)'), 'locked', f(rep(), r'locked (\w+)'))
def s_swings():
    """a swing must end by itself: how long the character stays in it, and the wait before the next one"""
    for d in ('left', 'overhead', 'thrust'):
        foe(1); calm(); mc('attack ' + d); a = b = None
        for t in range(150):
            step(); m = me(rep())
            if a is None and m == 'swinging': a = t
            if a is not None and m != 'swinging': b = t; break
        r = rep(); print(f'  {d}: swinging from tick {a} to {b} |', f(r, r'(timers: [^,]*)'))
SCENARIOS = {'lock': s_lock, 'swings': s_swings, 'drawn': s_drawn, 'fists': s_fists, 'click': s_click, 'letgo': s_letgo, 'animal': s_animal, 'idle': s_idle, 'attack': s_attack, 'block': lambda: s_blow('block', 5), 'chamber': lambda: s_blow('chamber', 4), 'into': lambda: s_blow('into', 8, 2),
             'away': lambda: s_blow('away', 8, 3), 'held': s_held, 'walk': s_walk, 'whiff': s_whiff, 'hold': s_hold, 'combo': s_combo, 'slip': s_slip, 'crossbow': s_crossbow, 'picture': s_picture}
LEAD = 'c:0.0'
if __name__ == '__main__':
    for a in sys.argv[1:]:
        t = time.time()
        if a == 'start': start(next((m for m in ('--windowed', '--no-gpu') if m in sys.argv), '--headless'))
        elif a == 'quit': print(c('quit'))
        elif a in SCENARIOS: SCENARIOS[a](); print(f'[{a}: {time.time() - t:.1f} s]')
        elif a.startswith('--'): pass
        else: print('unknown', a)
