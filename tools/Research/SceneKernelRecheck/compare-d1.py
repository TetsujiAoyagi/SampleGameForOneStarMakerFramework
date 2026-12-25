"""D1 の突き合わせ。引数なしの run の出力 2 本を、検査の id ごとに比べる。
使い方: python compare-d1.py <a.txt> <b.txt> [--cycles]
比べる物: PASS/FAIL と、行に在る states / transitions / c1 / quiescent / prunes / effects の全部の出現（--cycles なら cycles も）。"""
import re, sys
keys = ['states', 'transitions', 'c1', 'quiescent', 'prunes', 'effects'] + (['cycles'] if '--cycles' in sys.argv else [])
pat = re.compile(r'\b(%s)=(\S+)' % '|'.join(keys))
def load(p):
    rows = {}
    for line in open(p, encoding='utf-8', errors='replace'):
        m = re.match(r'(PASS|FAIL|INCOMPLETE) (\S+)', line)
        if m: rows[m.group(2)] = (m.group(1), pat.findall(line))
    return rows
a, b = load(sys.argv[1]), load(sys.argv[2])
bad = [k for k in sorted(set(a) | set(b)) if a.get(k) != b.get(k)]
n = sum(len(v[1]) for v in a.values())
c = sum(1 for v in a.values() for x in v[1] if x[0] == 'cycles')
print('D1 ids=%d/%d pass=%d/%d numbers=%d cycles=%d differing=%d' % (len(a), len(b), sum(v[0] == 'PASS' for v in a.values()), sum(v[0] == 'PASS' for v in b.values()), n, c, len(bad)))
for k in bad[:10]: print('  ', k, a.get(k), b.get(k))
sys.exit(1 if bad else 0)
