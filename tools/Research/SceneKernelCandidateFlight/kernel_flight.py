"""今と候補の中核の飛行の集計。式・余裕・答えの写しは docs/handoff/SCENE_KERNEL_CANDIDATE_FLIGHT.md の §2.3・§2.4 をそのまま写した物。

使い方:
  python kernel_flight.py check   <evidence の directory>...          照合だけ（W2。F1〜F6 は出さない）
  python kernel_flight.py metrics <evidence の directory>...          値だけ（PR #363 の 6 本で §2.3 の表を出し直す）
  python kernel_flight.py margins <ledger.json> [出力.json]            W3 の 4 本から余裕を出す
  python kernel_flight.py answer  <ledger.json> <margins.json> [出力.json]   W4 の答え
  python kernel_flight.py reached <今の directory> <候補の directory>   Verbose の 1 組の、届いた数

ledger は、起動した飛行を全部並べた表: [{"dir","name","stage","use","outsideCause"}]。
outsideCause は、完走しない・記録が揃わない飛行の原因が、動いた側の外に在ると記録で示せた時だけ書く。
値は全部、整数か分数で比べる（線ちょうどを、丸めで落とさない）。
"""
import collections, json, math, os, re, sys
from fractions import Fraction
import flight as F

FLIGHT_LEGS = ("approach", "cross", "boost", "teleport")
FLOORS = dict(F1=Fraction(50), F2=Fraction(500), F3=Fraction(8300), F4=Fraction(8300))  # µs
F5_MARGIN, NEEDED = 2, 4
SIDE_ROW = re.compile(r"^\[KernelWiring\] side=(\w+) lifetimeSpans=(\w+)\s*$", re.M)
WIRING_ROW = re.compile(r"^\[KernelWiring\](?! side=).*$", re.M)
SPAN_ROWS = ("SceneLoad", "SceneUnload")
FAR_ROW = "cells: 届かないセルが要求された "


class Evidence:
    """飛行 1 本。run は flight.Run、log は Player の log の全文。"""
    def __init__(self, run, name, side, log, level="Summary", environment=None, errors=(), outside_cause=None, stage="", place="", outcome=None):
        self.run, self.name, self.side, self.log, self.level = run, name, side, log or "", level
        self.environment, self.errors, self.outside_cause = environment or {}, list(errors), outside_cause
        self.stage, self.place, self.outcome = stage, place, outcome or {}


# ───────── §2.4 の分類 ─────────
def cell_failures(run):
    """セルの到達の不成立。1 件ずつの鍵（周・区間・セル、boost は列）。"""
    out = []
    for w in F.e3(run)["why"]:
        if w.startswith(FAR_ROW): out += [FAR_ROW + i for i in re.findall(r"'([^']+)'", w)]
        elif w.startswith("cells:"): out.append(w)
    return out


def record_problems(e):
    """記録か経路が揃っていない理由。セルの到達は入れない（F6 に数える）。"""
    r = e.run
    if r is None or r.session is None: return ["飛行の行が 1 つも無い"]
    why = [] if r.bounded else ["開始と完了の行が揃わない"]
    why += [w for w in F.e3(r)["why"] if not w.startswith("cells:")]
    why += F.e6(r)["why"] if r.start else []
    if e.level == "Summary": why += F.level_ok(r)["why"]
    elif not r.start or r.start.get("level") != e.level: why.append(f"開始の行の Level が {e.level} でない")
    return why


def classify(e):
    """状態は 有効・無効・候補の失敗・要判断。最初に側を見る。"""
    sides = SIDE_ROW.findall(e.log)
    out = lambda state, *why: dict(state=state, why=list(why), sides=sides)
    if not sides: return out("無効", "側が確かめられない")
    if len(sides) != 1 or sides[0][0] != e.side: return out("無効", f"側の行 {sides}、計画 {e.side}")
    # 候補の悪い結果を先に見る。無効の条件に当たるかは、その後で見る。
    problems = record_problems(e)
    if problems and not e.outside_cause:
        return out("候補の失敗" if e.side == "candidate" else "無効", *problems)
    if problems: return out("無効", "側の外の原因: " + e.outside_cause, *problems)
    wiring = WIRING_ROW.findall(e.log)
    if wiring: return out("要判断", *wiring[:5])
    why = []
    if "OSM_SPIKE_KERNEL_RECORD" in e.environment: why.append("OSM_SPIKE_KERNEL_RECORD が置かれている")
    if sides[0][1] != "off": why.append("寿命の span が止まっていない")
    n = {k: len(e.run.named(k, False)) for k in SPAN_ROWS}
    if any(n.values()): why.append(f"SceneLoad・SceneUnload の行が在る {n}")
    why += [x for x in e.errors if "Another Unity process" in x]
    return out("無効", *why) if why else out("有効")


# ───────── 値 ─────────
def p99(v):
    s = sorted(v)
    return s[(99 * len(s) + 99) // 100 - 1]


def median4(v):
    s = sorted(v)
    assert len(s) == NEEDED, len(s)
    return Fraction(s[1] + s[2], 2)


def windows(run):
    """開始から完了までに全体が入る窓。前の窓の終わりを始まりとして読む。"""
    marks = []
    for lap in (1, 2):
        marks.append((run.lap_begin(lap)["us"], "入場", lap))
        marks += [(run.phase(lap, n)["us"], n, lap) for n in F.NAMES + ["leave", "rest"]]
    seg = lambda us: [(n, lap) for t, n, lap in marks if us >= t][-1]
    _, rows = F.windows_check(run)
    first = F.pl(rows[0])["firstFrame"]
    before = [F.obs(x) for x in run.named("FrameIntervalSummary", False) if F.pl(x).get("lastFrame") == first - 1]
    prev, out = (before[0] if before else None), []
    for r in rows:
        p = F.pl(r); end = F.obs(r)
        begin = max(prev, marks[0][0]) if prev is not None else marks[0][0]
        out.append(dict(begin=prev, end=end, first=p["firstFrame"], frames=p["lastFrame"] - p["firstFrame"] + 1, max=p["maxIntervalMicroseconds"],
                        over16=p["framesAtLeast16667"], start=seg(begin), seg=seg(end)))
        prev = end
    return out


def metrics(run):
    w = windows(run)
    fly = [x for x in w if x["seg"][0] in FLIGHT_LEGS]
    leave = []
    for lap in (1, 2):
        a, b = run.phase(lap, "leave")["us"], run.lap_end(lap)["us"]
        leave += [x for x in w if x["end"] >= a and x["begin"] < b]
    return dict(F1=Fraction(sum(x["end"] - x["begin"] for x in fly), sum(x["frames"] for x in fly)), F2=p99([x["max"] for x in fly]),
                F3=max(x["max"] for x in leave), F4=max(x["max"] for x in fly), F5=sum(x["over16"] for x in w),
                F6=cell_failures(run),
                crossing=[dict(first=x["first"], max=x["max"], start=f"{x['start'][1]}/{x['start'][0]}", end=f"{x['seg'][1]}/{x['seg'][0]}") for x in leave if x["start"] != x["seg"]],
                over50=[dict(first=x["first"], max=x["max"], seg=f"{x['seg'][1]}/{x['seg'][0]}") for x in w if x["max"] >= 50000], windows=len(w))


def side_values(run):
    """合否に使わず、並べて返す値。"""
    fly = [r for r in run.named("ContentSceneLoad") if F.pl(r).get("stage") == "Completed"]
    ms = lambda k: F.stat([F.pl(r)[k] / 1000 for r in fly if F.pl(r).get(k) is not None])
    periods = collections.Counter(F.pl(r)["stage"] for r in run.named("SceneLoadPeriod"))
    mem = [f for f in run.flight if "nativeBytes" in f]
    memory = "欠測"
    if mem:
        last = [f for f in mem if f["phase"] == "rest"]
        memory = dict(rows=len(mem), nativeMax=max(int(f["nativeBytes"]) for f in mem), managedMax=max(int(f["managedBytes"]) for f in mem),
                      rest=[dict(lap=f["lap"], native=int(f["nativeBytes"]), managed=int(f["managedBytes"])) for f in last])
    return dict(loadMs=F.stat([r["elapsedMs"] for r in fly]), queueMs=ms("queueMicroseconds"), nativeMs=ms("nativeMicroseconds"),
                gateMs=F.stat([r["elapsedMs"] for r in run.named("UpdateActivationGate")]), periods=dict(periods),
                removedDuringLoad=sum(v for k, v in periods.items() if k != "Stable"), memory=memory)


# ───────── §2.3 ─────────
def margins(values):
    """W3 の今 4 本から余裕を出す。F3・F4 の幅は、最も大きい 1 本を除く。"""
    assert len(values) == NEEDED, len(values)
    out = {}
    for k, floor in FLOORS.items():
        s = sorted(v[k] for v in values)
        width = Fraction((s[-2] if k in ("F3", "F4") else s[-1]) - s[0])
        m = max(width, floor)
        out[k] = dict(width=width, floor=floor, margin=m, usable=m <= 3 * floor)
    return out


def judge_lines(margin, current, candidate):
    """W4 の 4 組。値ごとの答え。"""
    out = {}
    for k in FLOORS:
        a, b, m = median4([v[k] for v in current]), median4([v[k] for v in candidate]), margin[k]
        out[k] = dict(current=a, candidate=b, difference=b - a, margin=m["margin"],
                      answer="比べられない" if not m["usable"] else "線の内" if b <= a + m["margin"] else "線の外")
    a, b = (sum(v["F5"] for v in s) for s in (current, candidate))
    out["F5"] = dict(current=a, candidate=b, difference=b - a, margin=F5_MARGIN, answer="線の内" if b <= a + F5_MARGIN else "線の外")
    a, b = (collections.Counter(x for v in s for x in v["F6"]) for s in (current, candidate))
    worse = {k: dict(current=a[k], candidate=n) for k, n in sorted(b.items()) if n > a[k]}
    out["F6"] = dict(current=sum(a.values()), candidate=sum(b.values()), onlyCandidate=worse, margin=0, answer="線の外" if worse else "線の内")
    return out


def answer(margin, evidences):
    """W4 の本番の飛行（取り直しを含む、起動した順）から Q1 の答えと判定を出す。判定は R1〜R4 が成り立つ時の物。"""
    states = [(e, classify(e)) for e in evidences]
    listed = [dict(name=e.name, side=e.side, place=e.place, **c) for e, c in states]
    base = dict(runs=listed)
    if any(c["state"] == "要判断" for _, c in states): return dict(base, q1=None, verdict=None, why="[KernelWiring] の Error の扱いを先に決める")
    failed = [dict(name=e.name, why=c["why"]) for e, c in states if c["state"] == "候補の失敗"]
    if failed: return dict(base, q1="線の外と同じ（候補が原因の飛行の失敗）", verdict="GO", failures=failed)
    reasons = [c["why"] if c["state"] == "無効" else None for _, c in states]
    if any(a and a == b == ["側が確かめられない"] for a, b in zip(reasons, reasons[1:])): return dict(base, q1=None, verdict=None, why="側が確かめられない飛行が 2 回続いた")
    good = [e for e, c in states if c["state"] == "有効"]
    names = [e.name for e in good]
    if len(set(names)) != len(names): return dict(base, q1=None, verdict=None, why="同じ名前の有効な飛行が 2 本在る")
    side = {s: [metrics(e.run) for e in good if e.side == s] for s in ("current", "candidate")}
    if any(len(v) != NEEDED for v in side.values()): return dict(base, q1=None, verdict=None, why="有効な 4 組が揃っていない（取り直す）", valid={k: len(v) for k, v in side.items()})
    lines = judge_lines(margin, side["current"], side["candidate"])
    got = {v["answer"] for v in lines.values()}
    q1 = "線の外" if "線の外" in got else "材料が足りない" if "比べられない" in got else "線の内"
    return dict(base, q1=q1, verdict="CONDITIONAL ACCEPT" if q1 == "材料が足りない" else "GO", lines=lines, outside=[k for k, v in lines.items() if v["answer"] == "線の外"])


# ───────── 届いた数（Verbose の 1 組） ─────────
def reached(run):
    """セルごとの、個体・要求の Ready・Stable の数。届かなかった個体と、記録が無くて分からない個体を分ける。"""
    cells = {c["identity"] for c in run.centers}
    out = {c: dict(instances=0, ready=0, stable=0, ended=0, unknown=0) for c in cells}
    seen, period = set(), {}
    for r in run.tel:
        p = F.pl(r); k = (p.get("targetIdentity"), p.get("instanceSequence"))
        if k[0] not in cells: continue
        if r["name"] in ("ScenePhase", "SceneRequest", "SceneLoadPeriod") and k[1]: seen.add(k)
        if r["name"] == "SceneLoadPeriod": period.setdefault(k, []).append(p["stage"])
        if r["name"] == "SceneRequest" and p.get("stage") == "Ready": out[k[0]]["ready"] += 1
    for k in seen:
        o = out[k[0]]; o["instances"] += 1; s = period.get(k)
        o["unknown" if not s or len(s) != 1 else "stable" if s[0] == "Stable" else "ended"] += 1
    return out


# ───────── 読み込み ─────────
def load(directory, name=None, outside_cause=None, stage=""):
    j = lambda n: json.load(open(os.path.join(directory, n), encoding="utf-8-sig"))
    c, o = j("conditions.json"), j("outcome.json") if os.path.exists(os.path.join(directory, "outcome.json")) else {}
    p = os.path.join(directory, "player.log")
    log = open(p, encoding="utf-8-sig", errors="replace").read().replace("\r\n", "\n") if os.path.exists(p) else ""
    r = c["run"]
    if name and name != r["name"]: raise SystemExit(f"{directory}: ledger の名前 {name} と記録の名前 {r['name']} が違う")
    return Evidence(F.load(directory), r["name"], r.get("side"), log, r["level"], c.get("environment"), o.get("errors") or [], outside_cause, stage, directory, o)


def plain(x):
    if isinstance(x, Fraction): return int(x) if x.denominator == 1 else round(float(x), 3)
    if isinstance(x, dict): return {str(k): plain(v) for k, v in x.items()}
    if isinstance(x, (list, tuple)): return [plain(v) for v in x]
    return x


def emit(value, path=None):
    text = json.dumps(plain(value), ensure_ascii=False, indent=1)
    if path: open(path, "w", encoding="utf-8", newline="\n").write(text + "\n")
    print(text)


def exact(m):
    return {k: {n: (str(v) if isinstance(v, Fraction) else v) for n, v in o.items()} for k, o in m.items()}


def rows_of(ledger, stage):
    base = os.path.dirname(os.path.abspath(ledger))
    return [load(os.path.join(base, r["dir"]), r["name"], r.get("outsideCause"), r["stage"]) for r in json.load(open(ledger, encoding="utf-8")) if r["stage"] == stage and r["use"] == "本番"]


def detail(e):
    m = metrics(e.run)
    return dict(name=e.name, side=e.side, place=e.place, startedUtc=e.outcome.get("startedUtc"), metrics=m, values=side_values(e.run))


def main(a):
    if a[0] == "check":
        for d in a[1:]:
            e = load(d); c = classify(e); r = e.run
            emit(dict(name=e.name, side=e.side, **c, cells=cell_failures(r) if r.bounded else None, E3=F.e3(r)["ok"], E6=F.e6(r)["ok"] if r.start else None,
                      memory=side_values(r)["memory"] if r.bounded else None, periods=side_values(r)["periods"] if r.bounded else None,
                      stableCells=F.e3(r)["stableCells"], errors=e.errors, exit=e.outcome.get("applicationExit")))
    elif a[0] == "metrics":
        emit({os.path.normpath(d): metrics(F.load(d)) for d in a[1:]})
    elif a[0] == "margins":
        es = rows_of(a[1], "W3"); cs = [classify(e) for e in es]; good = [e for e, c in zip(es, cs) if c["state"] == "有効"]
        if len(good) != NEEDED: raise SystemExit(f"有効な今の飛行が {len(good)} 本: {[(e.name, c['state'], c['why'][:2]) for e, c in zip(es, cs)]}")
        m = margins([metrics(e.run) for e in good])
        emit(dict(unit="µs", margins=m, exact=exact(m), runs=[detail(e) for e in good]), a[2] if len(a) > 2 else None)
    elif a[0] == "answer":
        saved = json.load(open(a[2], encoding="utf-8"))["exact"]
        m = {k: {n: (Fraction(v) if isinstance(v, str) else v) for n, v in o.items()} for k, o in saved.items()}
        es = rows_of(a[1], "W4"); o = answer(m, es)
        o["details"] = [detail(e) for e in es if classify(e)["state"] == "有効"]
        emit(o, a[3] if len(a) > 3 else None)
    elif a[0] == "reached":
        x, y = (load(d) for d in a[1:3]); p, q = reached(x.run), reached(y.run)
        emit(dict(states=[classify(x), classify(y)], E5=[F.e5(x.run, True), F.e5(y.run, True)], total={s: {k: sum(c[k] for c in v.values()) for k in next(iter(v.values()))} for s, v in (("current", p), ("candidate", q))},
                  onlyCandidateMissing=[c for c in sorted(p) if p[c]["stable"] and not q[c]["stable"]], different={c: dict(current=p[c], candidate=q[c]) for c in sorted(p) if p[c] != q[c]}, cells={c: dict(current=p[c], candidate=q[c]) for c in sorted(p)}))
    else: raise SystemExit(__doc__)


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    main(sys.argv[1:] or [""])
