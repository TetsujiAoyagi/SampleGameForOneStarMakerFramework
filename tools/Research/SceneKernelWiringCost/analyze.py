"""所要の CSV から、計画 §2.5 の答えを計算する（統計は 2 と同じ: 順位で取る中央値と p95、3 回の起動の真ん中、丸める前に比べる）。

使い方: analyze.py <timing の CSV の directory> [最初の起動の番号]
"""
import csv, os, sys
from collections import defaultdict

LINES = {"C1": 0.5, "C2": 0.5, "C3": 8.3}
SAMPLES = {"C1": 200, "C2": 200, "C3": 100, "C4": 100, "C5": 10, "K2": 200, "K3": 100}
folder = sys.argv[1]
first = int(sys.argv[2]) if len(sys.argv) > 2 else 1


def rank(values, percent):
    v = sorted(values)
    return v[(len(v) * percent + 99) // 100 - 1]


def middle(values):
    return sorted(values)[1]


data, errors, over = defaultdict(list), 0, defaultdict(int)
for side in ("control", "candidate"):
    for launch in range(first, first + 3):
        with open(os.path.join(folder, f"timing-{side}-{launch}.csv"), encoding="utf-8") as f:
            for r in csv.DictReader(f):
                errors += r["error"] != ""
                if int(r["sample"]) < 0:
                    continue
                ms = 1000.0 / int(r["frequency"])
                data[side, launch, r["scene"], r["part"]].append(
                    (int(r["sample"]), int(r["call_ticks"]) * ms, int(r["interval_ticks"]) * ms, int(r["gc"])))

for (side, launch, scene, part), rows in data.items():
    if sorted(x[0] for x in rows) != list(range(SAMPLES[scene])):
        errors += 1
        print("標本の抜けか重複:", side, launch, scene, part, len(rows))


def stat(side, scene, column, percent, part="all"):
    return middle([rank([x[column] for x in data[side, n, scene, part]], percent) for n in range(first, first + 3)])


print("errors", errors)
for scene in ("C1", "C2", "C3", "C4", "K2", "K3"):
    for side in ("control", "candidate"):
        for column, label in ((1, "call"), (2, "interval")):
            if column == 2 and scene in ("C2", "K2", "K3"):
                continue
            rows = [x for n in range(first, first + 3) for x in data[side, n, scene, "all"]]
            line = LINES.get(scene) if side == "candidate" and column == 1 else None
            print(f"{scene} {side} {label} median={stat(side, scene, column, 50):.4f} p95={stat(side, scene, column, 95):.4f}"
                  f" max={max(x[column] for x in rows):.4f} gc={sum(x[3] > 0 for x in rows)}"
                  + (f" line={line} over={sum(x[1] > line for x in rows)}/{len(rows)}" if line else ""))

medians = [stat("candidate", s, 1, 50) > l for s, l in LINES.items()]
tails = [stat("candidate", s, 1, 95) > l for s, l in LINES.items()]
print("線:", "線の外" if any(medians) else "割れ" if any(tails) else "線の内")
for scene in ("C3", "C4"):
    m, p = (stat("candidate", scene, 2, q) / stat("control", scene, 2, q) for q in (50, 95))
    verdict = "2 倍の外" if m > 2 else "割れ" if p > 2 else "2 倍の内"
    print(f"{scene} 区間の比 median={m:.4f} p95={p:.4f}", verdict if scene == "C4" else "（記録だけ）")
for side in ("control", "candidate"):
    launches = []
    for n in range(first, first + 3):
        head = {x[0]: x[1] for x in data[side, n, "C5", "first64"]}
        tail = {x[0]: x[1] for x in data[side, n, "C5", "last64"]}
        launches.append(rank([tail[k] / head[k] for k in head], 50))
    print(f"C5 {side} 比={middle(launches):.4f}", ("溜まる" if middle(launches) > 1.2 else "溜まらない") if side == "candidate" else "（記録だけ）",
          " ".join(f"{x:.4f}" for x in launches))
if errors:
    print("標本の誤りが在る: 答えは `測れない`（§2.5 の行 1）")
