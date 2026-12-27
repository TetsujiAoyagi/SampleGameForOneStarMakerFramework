"""§4 の合成の記録を作り、kernel_flight.py の分類・値・答えを、計画の期待と比べる。World は PR #363 の照合の合成（synth.py）の写し。

使い方: python synth_kernel.py
"""
import copy, math, sys
from fractions import Fraction
import flight as F
import kernel_flight as K

CELLS = {c: f"Spring_Cell_{c[0]}_{c[1]}" for c in F.grid()}
CENTERS = [dict(identity=CELLS[c], x=x, z=z) for c, (x, z) in F.grid().items()]
FRAME = 5000  # 1 frame の µs


class World:
    """今の配線の、最小の模型。行は時刻の順に並べてから番号を振る。"""
    def __init__(self, verbose=False, width=None, parallel=False, pos=None, stop_after=None, laps=2, no_loads_after_boost=False):
        self.rows, self.verbose, self.width, self.parallel = [], verbose, width, parallel
        self.inst, self.stats = 0, 0
        self.pos, self.nlab = pos, no_loads_after_boost
        self.free = 0  # gate の空く時刻
        self.log(1_000_000, "boot", cat="App")
        if width: self.log(1_100_000, f"[AssetManagement] contentSceneLoadWidth={width}", cat="OneStarMaker")
        t = 1_200_000
        self.title = self.scene(t, "Title"); self.scene(t + 9000, "OutGameScene", keep=True)
        t = 6_500_000
        self.t0 = t
        self.flight(t, f"event=start route=rf-1 laps=2 level={'Verbose' if verbose else 'Summary'} profiler=True")
        for lap in range(1, laps + 1):
            t = self.lap(t, lap)
        if laps == 2: self.flight(t + 1, "event=complete route=rf-1 laps=2")
        self.end = t
        for k in range(0, (t + 2_000_000) // FRAME // 120):
            a = k * 120
            self.tel((a + 119) * FRAME + 10, "FrameIntervalSummary", dict(shape="FrameInterval", firstFrame=a, lastFrame=a + 119, expectedSlots=120, validSlots=120,
                missingSlots=0, maxIntervalMicroseconds=3000, framesUnder25000=120, framesUnder41667=0, framesUnder58333=0, framesAtLeast58333=0,
                framesAtLeast16667=0, framesAtLeast33334=0), kind="sample")

    def tel(self, t, name, p, ms=None, kind="span"):
        p.setdefault("observationMicroseconds", t)
        r = dict(name=name, kind=kind, payload=p, sessionId="S", level=1, t=t)
        if ms is not None: r["elapsedMs"] = ms
        self.rows.append(r); return r

    def log(self, t, msg, cat=F.CATEGORY, lv=2):
        self.rows.append(dict(message=msg, category=cat, rawLogLevel=lv, sessionId="S", t=t))

    def flight(self, t, body): self.log(t, f"[ReferenceFlight] {body} observationUs={t} frame={t // FRAME}" + (" nativeBytes=1000 managedBytes=100" if "event=phase" in body else ""))

    def scene(self, t, name, keep=False, cell=False):
        self.inst += 1; i = self.inst
        begin = max(t, self.free) + 3 if not self.parallel else t + 3
        nat = 1997 if cell else 2500
        obs = begin + 2 + nat + 5
        self.free = obs
        q = begin - t
        if self.verbose:
            self.tel(t, "ScenePhase", dict(shape="Lifecycle", targetIdentity=name, stage="PreLoading", instanceSequence=i), .01)
        self.tel(obs, "ContentSceneLoad", dict(shape="LoadProbe", targetIdentity=name, stage="Completed", queueMicroseconds=q,
                 nativeStartMicroseconds=begin + 2, nativeMicroseconds=nat), (obs - t) / 1000)
        self.tel(obs + 40, "SceneLoadPeriod", dict(shape="LoadProbe", targetIdentity=name, stage="Stable", instanceSequence=i), (obs + 40 - t + 1) / 1000)
        if self.verbose:
            self.tel(obs + 39, "ScenePhase", dict(shape="Lifecycle", targetIdentity=name, stage="Initializing", instanceSequence=i), .01)
            self.tel(obs + 42, "SceneRequest", dict(shape="Lifecycle", targetIdentity=name, stage="Ready", instanceSequence=i), (obs + 42 - t) / 1000)
        self.tel(obs + 44, "UpdateActivationGate", dict(shape="LoadProbe", stage="SceneAdded", gateClosedUpdates=1, activatedCount=0), .5)
        self.tel(obs + 46, "SceneLoad", dict(shape="TimingMemory", targetIdentity=name, stage="Completed", managedBeforeBytes=10, managedAfterBytes=20,
                 nativeBeforeBytes=100, nativeAfterBytes=200, instanceSequence=i), 2.)
        return (name, i)

    def close(self, t, s):
        self.tel(t, "SceneUnload", dict(shape="TimingMemory", targetIdentity=s[0], stage="Completed", managedBeforeBytes=20, managedAfterBytes=10,
                 nativeBeforeBytes=200, nativeAfterBytes=100, instanceSequence=s[1]), 1.)
        if self.verbose: self.tel(t + 1, "ScenePhase", dict(shape="Lifecycle", targetIdentity=s[0], stage="AfterUnloading", instanceSequence=s[1]), .01)

    def lap(self, t, lap):
        t += 10
        ing = self.scene(t, "InGameScene"); self.close(t + 10_000, self.title)
        t += 1_500_000
        live = {}
        for k, (n, a, b, sec) in enumerate(F.LEGS):
            pa = self.pos(n, a) if self.pos else a
            self.flight(t, f"event=phase route=rf-1 lap={lap} phase={n} x={pa[0]:.2f} y=28.00 z={pa[1]:.2f}")
            for s in range(int(sec / .2 + 1e-9) + 1):
                u = s * .2; now = t + int(u * 1e6) + 100
                x, z = a[0] + (b[0] - a[0]) * u / sec, a[1] + (b[1] - a[1]) * u / sec
                if self.pos: x, z = self.pos(n, (x, z))
                d = {c: math.hypot(x - q[0], z - q[1]) for c, q in F.grid().items()}
                for c in [c for c in live if d[c] > 550]: self.close(now, live.pop(c)); now += 10
                add = [c for c in sorted(d, key=d.get) if d[c] <= 375 and c not in live][:2]
                if self.nlab and n in ("teleport", "still"): add = []
                for j, c in enumerate(add): live[c] = self.scene(now + 5 + (0 if self.parallel else j * 5000), CELLS[c], cell=True)
            t += round(sec * 1e6)
            self.tel(t - 5, "StreamingStats", dict(shape="StreamingStats", stage="Summary", outsideRetainResidentCount=0), kind="sample")
        p = self.pos("still", F.LEGS[-1][1]) if self.pos else F.LEGS[-1][1]
        self.flight(t, f"event=phase route=rf-1 lap={lap} phase=leave x={p[0]:.2f} y=28.00 z={p[1]:.2f}")
        for c in list(live): t += 10; self.close(t, live.pop(c))
        self.close(t + 10, ing); self.title = self.scene(t + 100, "Title")
        t += 300_000
        self.tel(t - 10, "AssetRetention", dict(shape="AssetRetention", stage="Summary", liveTokens=4), kind="sample")
        self.flight(t, f"event=phase route=rf-1 lap={lap} phase=rest")
        t += 5_000_000
        self.flight(t, f"event=lap-end route=rf-1 lap={lap}")
        return t


def number(rows, seq=True):
    rows.sort(key=lambda r: r["t"])
    p = 0
    for i, r in enumerate(rows, 1):
        r["producerSequence"] = i
        if r.get("name") in F.PROBES3: p += 1; r["payload"]["probeSequence"] = p
    return rows


def mk(rows, overflow=0, plan=None):
    return F.Run([r for r in rows if "name" in r and r["name"] not in K.SPAN_ROWS], [r for r in rows if "message" in r],
                 dict(droppedQueueOverflowCount=overflow, droppedBeforeSessionCount=3), CENTERS, plan)



def renumber(rows):
    """span の行は止めてあるので、番号は残った行だけで振る。"""
    return number([r for r in rows if r.get("name") not in K.SPAN_ROWS])


BASE = renumber(World().rows)
MARGIN = K.margins([dict(F1=5000, F2=3000, F3=3000, F4=3000)] * 4)
SIDES = ("current", "candidate", "candidate", "current", "current", "candidate", "candidate", "current")
OFF = "Mono path\n[KernelWiring] side={0} lifetimeSpans=off\nUnityEngine.Debug:Log (object)\n"


def flight(name, side, change=None, log=None, **k):
    rows = copy.deepcopy(BASE)
    rows = (change(rows) or rows) if change else rows
    return K.Evidence(mk(rows), name, side, OFF.format(side) if log is None else log, **k)


def pairs(candidate=None, current=None, only=None):
    """4 組。change は側ごとに当てる。only を渡すと、その名前の 1 本にだけ当てる。"""
    out = []
    for i, side in enumerate(SIDES, 1):
        c = candidate if side == "candidate" else current
        out.append(flight(f"K4-{i}", side, c if only in (None, f"K4-{i}") else None))
    return out


def window_rows(rows):
    return [r for r in rows if r.get("name") == "FrameIntervalSummary"]


def stall(r, us=50000):
    p = r["payload"]
    p["maxIntervalMicroseconds"] = us
    p.update(framesUnder25000=119, framesUnder58333=1, framesAtLeast16667=1, framesAtLeast33334=1)


def at(rows, text):
    return next(r["t"] for r in rows if text in r.get("message", ""))


def window_over(rows, t):
    return next(r for r in window_rows(rows) if r["t"] >= t)


def slow_load_windows(rows):
    loads = [r["t"] for r in rows if r.get("name") == "ContentSceneLoad"]
    for a, b in zip(window_rows(rows), window_rows(rows)[1:]):
        if any(a["t"] < t <= b["t"] for t in loads): b["payload"]["maxIntervalMicroseconds"] += 1000


def stall_in_cross(rows): stall(window_over(rows, at(rows, "lap=1 phase=cross") + 5_000_000))
def stall_at_leave_end(rows): stall(window_over(rows, at(rows, "lap=2 phase=rest") - 1))
def all_max(us): return lambda rows: [r["payload"].update(maxIntervalMicroseconds=us) for r in window_rows(rows)] and None


def late(cell_index):
    """1 周目に 1 度だけ求められるセルの Stable を、期限の後へ動かす。"""
    def change(rows):
        name, hi = SINGLE[cell_index]
        r = next(r for r in rows if r.get("name") == "SceneLoadPeriod" and r["payload"]["targetIdentity"] == name)
        r["payload"]["observationMicroseconds"] = hi + 1
    return change


def singles():
    """期限の後へ動かすと、不成立がちょうど 1 件になるセル。"""
    out = []
    run = mk(BASE)
    for k, cell, away in F.STABLE:
        name = CELLS[cell]
        hi = run.phase(1, (F.NAMES + ["leave"])[min(k + 2, len(F.NAMES))])["us"]
        rows = copy.deepcopy(BASE)
        first = next((r for r in rows if r.get("name") == "SceneLoadPeriod" and r["payload"]["targetIdentity"] == name), None)
        if first is None: continue
        first["payload"]["observationMicroseconds"] = hi + 1
        if name not in [n for n, _ in out] and len(K.cell_failures(mk(rows))) == 1: out.append((name, hi))
        if len(out) == 2: return out
    raise SystemExit("1 件だけ不成立になるセルが無い")


SINGLE = singles()
def cut(rows):
    t = at(rows, "lap=2 phase=boost")
    return [r for r in rows if r["t"] < t]


bad = []
def check(name, got, want):
    ok = got == want
    print(("ok " if ok else "NG ") + name, got if ok else f"got={got} want={want}")
    if not ok: bad.append(name)


def ask(name, runs, want, margin=MARGIN):
    """want は (Q1 の答え, 判定, 線の外の値)。"""
    a = K.answer(margin, runs)
    check(name, (a["q1"], a["verdict"], a.get("outside")), want)
    return a


INSIDE, OUTSIDE = "線の内", "線の外"
FAILED = "線の外と同じ（候補が原因の飛行の失敗）"
state = lambda e: K.classify(e)["state"]

check("差が無い飛行の分類", K.classify(flight("a", "current")), dict(state="有効", why=[], sides=[("current", "off")]))
check("値", {k: v for k, v in K.metrics(mk(BASE)).items() if k in ("F1", "F2", "F3", "F4", "F5", "F6")}, dict(F1=Fraction(5000), F2=3000, F3=3000, F4=3000, F5=0, F6=[]))
check("memory", K.side_values(mk(BASE))["memory"]["rows"], 16)
ask("差が無い 4 組", pairs(), (INSIDE, "GO", []))

# 側
check("側の行が逆", (state(flight("a", "candidate", log=OFF.format("current"))), state(flight("a", "current", log=OFF.format("candidate")))), ("無効", "無効"))
check("側の行が 2 つ", state(flight("a", "candidate", log=OFF.format("candidate") * 2)), "無効")
check("側の行が無いが完走した", K.classify(flight("a", "candidate", log="x"))["why"], ["側が確かめられない"])
check("寿命の span が止まっていない", state(flight("a", "current", log=OFF.format("current").replace("off", "on"))), "無効")
check("記録の環境変数が在る", state(flight("a", "candidate", environment=dict(OSM_SPIKE_KERNEL_RECORD="x"))), "無効")
check("配線の Error", state(flight("a", "candidate", log=OFF.format("candidate") + "[KernelWiring] OLD_PATH: x\n")), "要判断")
check("他の Unity が現れた", state(flight("a", "candidate", errors=["Another Unity process appeared during the flight: 1"])), "無効")
spans = mk(BASE); spans.tel.append(dict(name="SceneUnload", kind="span", payload={}, sessionId="S", producerSequence=1 << 40, elapsedMs=1.))
check("SceneUnload の行が 1 つ在る", state(K.Evidence(spans, "a", "current", OFF.format("current"))), "無効")

# 線
at_line = K.margins([dict(F1=5000, F2=3000, F3=3000, F4=3000)] * 3 + [dict(F1=5000, F2=3900, F3=9000, F4=9000)])
check("F3・F4 の幅は最大の 1 本を除く", [at_line[k]["width"] for k in ("F2", "F3", "F4")], [900, 0, 0])
def f2_line(rows): all_max(3500)(rows)
ask("線ちょうど（F2 が今 + 0.5 ms）", pairs(f2_line), (INSIDE, "GO", []))
ask("線を 1 µs 超える", pairs(all_max(3501)), (OUTSIDE, "GO", ["F2"]))
wide = K.margins([dict(F1=5000, F2=v, F3=3000, F4=3000) for v in (3000, 3000, 3000, 4501)])
three = K.margins([dict(F1=5000, F2=v, F3=3000, F4=3000) for v in (3000, 3000, 3000, 4500)])
check("余裕が下限の 3 倍ちょうど・超える", (three["F2"]["usable"], wide["F2"]["usable"]), (True, False))
ask("余裕が下限の 3 倍を超える", pairs(), ("材料が足りない", "CONDITIONAL ACCEPT", []), wide)
ask("比べられない値と線の外の値が両方在る", pairs(stall_in_cross), (OUTSIDE, "GO", ["F4", "F5"]), wide)

# 候補の悪い結果
ask("ロードの在る窓だけが 1 ms 遅い", pairs(slow_load_windows), (OUTSIDE, "GO", ["F2"]))
a = ask("候補の毎 run に 1 回だけ 50 ms", pairs(stall_in_cross), (OUTSIDE, "GO", ["F2", "F4", "F5"] if K.metrics(flight("a", "candidate", stall_in_cross).run)["F2"] > 3500 else ["F4", "F5"]))
one = pairs(late(0), only="K4-3")
check("セル 1 つが期限の後: 無効にならない", (state(one[2]), len(K.cell_failures(one[2].run))), ("有効", 1))
ask("候補の 1 本でだけ、セル 1 つが期限の後", one, (OUTSIDE, "GO", ["F6"]))
ask("今はセル A だけ、候補はセル B だけが届かない", pairs(late(1), late(0)), (OUTSIDE, "GO", ["F6"]))
ask("今も候補も同じセルが届かない", pairs(late(0), late(0)), (INSIDE, "GO", []))
ask("今の側だけセルが届かない", pairs(None, late(0)), (INSIDE, "GO", []))
broken = pairs()[:2] + [flight("K4-3", "candidate", cut)]
check("候補の 1 本が完走しない", state(broken[2]), "候補の失敗")
ask("候補の 1 本が完走しない（4 組未満）", broken, (FAILED, "GO", None))
check("今の 1 本が完走しない", state(flight("a", "current", cut)), "無効")
check("候補が完走しないが、外の原因を示せた", state(flight("a", "candidate", cut, outside_cause="DebugStudio が止まった")), "無効")
silent = flight("K4-2", "candidate", lambda rows: [r for r in rows if "[ReferenceFlight]" not in r.get("message", "")], log="boot only")
check("側の行も完了の行も無い", K.classify(silent), dict(state="無効", why=["側が確かめられない"], sides=[]))
p = pairs()
ask("側の行も完了の行も無い 1 本を取り直した", p[:1] + [silent] + p[1:], (INSIDE, "GO", []))
ask("側が確かめられない飛行が 2 回続く", p[:1] + [silent, silent] + p[1:], (None, None, None))
ask("3 組しか無い", p[:6], (None, None, None))
dup = lambda rows: [r for r in rows if r is not next(x for x in rows if x.get("name") == "StreamingStats")]
check("候補の記録に欠番", state(flight("a", "candidate", dup)), "候補の失敗")

# leave の終わりの停止
m = [K.metrics(e.run) for e in pairs(stall_at_leave_end) if e.side == "candidate"]
check("leave の終わりの 50 ms: 各 run の F3・F5", [(x["F3"], x["F5"]) for x in m], [(50000, 1)] * 4)
check("その窓は rest へ跨ぐ内訳に出る", [(c["start"], c["end"]) for c in m[0]["crossing"] if c["max"] == 50000], [("2/leave", "2/rest")])
ask("leave の終わりの 50 ms が候補の 4 本に在る", pairs(stall_at_leave_end), (OUTSIDE, "GO", ["F3", "F5"]))
one = pairs(stall_at_leave_end, only="K4-6")
v = K.metrics(one[5].run)
check("同じ停止が 1 本だけ: F3・F5・50 ms 以上の窓", (v["F3"], v["F5"], len(v["over50"])), (50000, 1, 1))
ask("同じ停止が候補の 1 本だけ", one, (INSIDE, "GO", []))

# 届いた数
verbose = lambda change=None: mk(renumber(change(World(verbose=True).rows) if change else World(verbose=True).rows))
full = K.reached(verbose())
name = next(c for c, v in sorted(full.items()) if v["stable"])
n = full[name]["stable"]
gone = K.reached(verbose(lambda rows: [r for r in rows if not (r.get("name") == "SceneLoadPeriod" and r["payload"]["targetIdentity"] == name)]))
def closed(rows):
    for r in rows:
        if r.get("name") == "SceneLoadPeriod" and r["payload"]["targetIdentity"] == name: r["payload"]["stage"] = "Removed"
    return rows
check("届いた・記録が無い・閉じた", (full[name], gone[name], K.reached(verbose(closed))[name]),
      tuple(dict(dict(instances=n, ready=n, stable=0, ended=0, unknown=0), **{k: n}) for k in ("stable", "unknown", "ended")))

print("NG", bad)
sys.exit(bool(bad))
