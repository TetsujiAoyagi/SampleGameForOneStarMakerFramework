"""書き換えた test の run を読む。
  report.py run <name…>                       結果と記録の数、落ちた理由
  report.py seen <plan.md> <name>             §3 の「確かめる保証」と、記録の SEEN の突き合わせ（件ごと）
  report.py list <name>                       替えた言明（REPLACED）の一覧を markdown で出す
  report.py faults <plan.md> <m-G2=name …>    §3 の保証ごとに、当たる誤りで赤になった件の表
run は TestResults/kut/<name>/*/results.xml と <name>.record.txt。
"""
import collections, glob, io, os, re, sys
import xml.etree.ElementTree as E
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'TestResults', 'kut')
sys.stdout.reconfigure(encoding='utf-8')
G = r'G(?:1[01]|[1-9])(?!\d)'

def cases(name):
    f = glob.glob(f'{ROOT}/{name}/*/results.xml')
    if len(f) != 1: raise SystemExit(f'{name}: results.xml が {len(f)} 個')
    out = {}
    for c in E.parse(f[0]).getroot().iter('test-case'):
        out[c.get('fullname')] = (c.get('result'), ' '.join((c.findtext('.//message') or '').split()))
    return out

def record(name):
    rows = [l.split('\t') for l in io.open(f'{ROOT}/{name}.record.txt', encoding='utf-8').read().split('\n') if l]
    return rows

def split(full):  # -> (class.method, args)
    head, _, args = full.partition('(')
    return '.'.join(head.split('.')[-2:]), ('(' + args if args else '')

def base(method): return re.sub(r'_(Continued|Substitute)$', '', method)

def plan(path):
    """§3 の表: 行ごとに {class.method: 保証の集合}。"""
    text = io.open(path, encoding='utf-8').read()
    body = text[text.index('\n## 3. '):text.index('\n## 4. ')]
    out = {}
    for line in body.split('\n'):
        cells = [c.strip() for c in line.strip().strip('|').split('|')]
        if not line.startswith('|') or '`' not in line or len(cells) < 3: continue
        cls = None
        # 保証の欄の、括弧の中の説明と、行の後ろの注記は数えない。
        gs = re.split(r'[。]', re.sub(r'（[^（）]*(?:（[^（）]*）[^（）]*)*）', '', cells[-1]))[0]
        gs = set(re.findall(G, gs))
        test = next((c for c in cells if re.search(r'`(?:\w+Tests\.)', c)), '')
        prev = None
        for name in re.findall(r'`([^`]+)`', test):
            if name.startswith('…'): name = next(k for k in KNOWN if k.endswith(name[1:]) and k.startswith(cls))
            elif '.' in name: cls = name.split('.')[0]
            elif cls: name = cls + '.' + name
            if '.' in name: out[name] = set(gs)
        if 'PendingUnload_ConsumedAtReady_AutoCreatedAncestor' in test:
            for n in list(out):
                if 'PendingUnload_ConsumedAtReady' in n: out[n] = {'G2'} | ({'G1'} if 'AutoCreated' in n else set())
    return out

KNOWN = ['SceneDemandTests.PendingUnload_ConsumedAtReady_IncrementalChild']

def seen(name):
    out = collections.defaultdict(set)
    for r in record(name):
        if r[0] == 'SEEN': out[r[1]] |= set(re.findall(G, r[2]))
    return out

def cmd_run(names):
    for name in names:
        cs = cases(name); bad = {k: v for k, v in cs.items() if v[0] != 'Passed'}
        rows = record(name); k = collections.Counter(r[0] for r in rows)
        print(f'== {name}: {len(cs)} 件 失敗 {len(bad)}', {x: k.get(x, 0) for x in ('TEST', 'END', 'OLD', 'ERROR', 'REPLACED', 'PREMISE', 'SEEN')}, [r for r in rows if r[0] == 'SWITCH'])
        for n, (_, m) in bad.items(): c, a = split(n); print('  -', c + a, '|', m[:420])

def cmd_seen(path, name):
    want, got = plan(path), seen(name)
    cs = cases(name); by = collections.defaultdict(list)
    for n in cs: c, a = split(n); by[base(c)].append((c, a))
    print('計画の件', len(want), '走った件', len(by), '走っていない', sorted(set(want) - set(by)), '計画に無い', sorted(set(by) - set(want)))
    norm = collections.defaultdict(set)
    for t, g in got.items(): c, a = split(t); norm[(c, a)] |= g
    for t in sorted(want):
        args = sorted({a for _, a in by.get(t, [])})
        for a in args:
            parts = {c: norm.get((c, a), set()) for c, x in by[t] if x == a}
            union = set().union(*parts.values()) if parts else set()
            miss = want[t] - union
            if miss: print('  足りない', t + a, sorted(miss), {c.split('_')[-1]: sorted(g) for c, g in parts.items()})

def cmd_list(name):
    last = None
    print('| test | 言明 | 対照 | 候補 |\n|---|---|---|---|')
    done = set()
    for r in record(name):
        if r[0] not in ('REPLACED', 'PREMISE'): continue
        c, a = split(r[1]); con = r[5].split('=', 1)[1]; can = r[6].split('=', 1)[1]
        if r[0] == 'PREMISE' and con == can: continue
        key = (c, r[3], con, can)
        if key in done: continue
        done.add(key)
        esc = lambda s: s.replace('|', '\\|').replace('\n', ' ')[:160]
        print(f'| {"" if c == last else "`" + c + "`"} | {"前提: " if r[0] == "PREMISE" else ""}{esc(r[3])} | {esc(con)} | {esc(can)} |'); last = c

def cmd_faults(path, pairs):
    want = plan(path)
    for p in pairs:
        fault, name = p.split('='); g = fault.split('-')[1]; cs = cases(name); red = collections.defaultdict(list)
        for n, (res, m) in cs.items(): c, a = split(n); red[base(c)].append((c, a, res != 'Passed', m))
        print(f'== {fault} ({name}): {sum(x[2] for v in red.values() for x in v)}/{len(cs)} 件が赤')
        for t in sorted(want):
            if g not in want[t]: continue
            hit = [x for x in red.get(t, []) if x[2]]
            if len(hit) < len(red.get(t, [])):
                print(f'  {"一部" if hit else "赤なし"} {t}: 通った ' + ', '.join((c.split("_")[-1] + a) for c, a, b, _ in red[t] if not b))

c, a = sys.argv[1], sys.argv[2:]
{'run': lambda: cmd_run(a), 'seen': lambda: cmd_seen(*a), 'list': lambda: cmd_list(*a), 'faults': lambda: cmd_faults(a[0], a[1:])}[c]()
