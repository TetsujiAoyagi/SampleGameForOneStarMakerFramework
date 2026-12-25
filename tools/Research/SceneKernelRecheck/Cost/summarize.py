"""(b) の答え。起動ごとの中央値の、3 回の真ん中どうしを割る。使い方: python summarize.py <timing-*.txt の directory>"""
import re, sys, os
d = sys.argv[1]
def load(v):
    runs = []
    for i in (1, 2, 3):
        m = {}
        for line in open(os.path.join(d, f'timing-{v}-{i}.txt'), encoding='utf-8'):
            x = re.match(r'TIMING (\S+) median_ms=(\S+) median_frame=\S+ p95_ms=(\S+)', line)
            if x: m[x.group(1)] = (float(x.group(2)), float(x.group(3)))
        runs.append(m)
    return runs
b, f = load('Baseline'), load('Fixed')
mid = lambda xs: sorted(xs)[1]
print('scene,now_median_ms(3 launches),now_middle,fixed_median_ms(3 launches),fixed_middle,ratio,now_p95_middle,fixed_p95_middle')
for s in b[0]:
    bm = [r[s][0] for r in b]; fm = [r[s][0] for r in f]
    print('%s,%s,%.4f,%s,%.4f,%.3f,%.4f,%.4f' % (s, '/'.join('%.4f' % x for x in bm), mid(bm), '/'.join('%.4f' % x for x in fm), mid(fm),
          mid(fm) / mid(bm), mid([r[s][1] for r in b]), mid([r[s][1] for r in f])))
r = mid([x['L1'][0] for x in f]) / mid([x['L1'][0] for x in b])
print('ANSWER L1 ratio=%.4f %s' % (r, '内（0.14 以下）' if r <= 0.14 else '外（0.14 を超えた）'))
