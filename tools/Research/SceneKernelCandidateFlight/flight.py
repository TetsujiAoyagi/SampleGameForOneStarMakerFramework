"""参照フライトの記録の照合（判定 C）。期待値は HANDOFF の §3.1・§5.3・§5.4 の表から作り、製品の code を読まない。

使い方: python flight.py <run の evidence の directory> [--plan-width N]
値は dict で返す。合否は {"ok": bool, "why": [...]}。
"""
import json, re, sys, glob, os, math, collections

LEGS = [  # §3.1（版 rf-1）: 名前, 始点, 終点, 秒
    ("fill", (125., 1125.), (125., 1125.), 10.),
    ("approach", (125., 1125.), (125., 750.), 375 / 42.),
    ("cross", (125., 750.), (2125., 750.), 2000 / 42.),
    ("boost", (2125., 750.), (125., 750.), 2000 / 100.8),
    ("teleport", (2125., 125.), (2125., 125.), 10.),
    ("still", (125., 1125.), (125., 1125.), 20.),
]
NAMES = [l[0] for l in LEGS]
HEIGHT, LOAD, UNLOAD, STEP, FAR = 28., 375., 550., 0.2, 400.
PROBES3 = ("ContentSceneLoad", "UpdateActivationGate", "SceneLoadPeriod")
PROBES4 = PROBES3 + ("FrameIntervalSummary",)
VERBOSE_ONLY = ("ScenePhase", "SceneRequest", "ProfilerSummary", "CameraSystemSnapshot")
CATEGORY = "SampleGame.InGame.Player.ReferenceFlightDriver"
# 幅の実効値の行。B-2 の実際の文言が決まったら、判定 W の担当がここだけを合わせて、合成の場合を流し直す。
WIDTH_ROW = re.compile(r"contentSceneLoadWidth\w*\s*[=:]\s*(\d+)")


def res(why, **more):
    return dict(ok=not why, why=why, **more)


def elapsed_us(r):
    return round(r["elapsedMs"] * 1000)


def pl(r):
    return r.get("payload") or {}


def obs(r):
    return pl(r).get("observationMicroseconds")


class Run:
    def __init__(self, tel, logs, diag, centers, plan=None, name="", others=()):
        self.name, self.plan, self.diag, self.centers = name, plan or {}, diag, centers
        self.others = set(others)  # この content の季節ではないセル。要求されてはいけない
        fl = [r for r in logs if r.get("category") == CATEGORY and "[ReferenceFlight] event=" in r.get("message", "")]
        sid = fl[0]["sessionId"] if fl else None
        self.session = sid
        self.other_sessions = sorted({r.get("sessionId") for r in tel + logs} - {sid, None})
        self.tel = sorted((r for r in tel if r.get("sessionId") == sid), key=lambda r: r["producerSequence"])
        self.logs = sorted((r for r in logs if r.get("sessionId") == sid), key=lambda r: r["producerSequence"])
        self.flight = []
        for r in sorted((r for r in fl if r["sessionId"] == sid), key=lambda r: r["producerSequence"]):
            f = dict(re.findall(r"(\w+)=(\S+)", r["message"]))
            f["seq"], f["us"], f["fr"] = r["producerSequence"], int(f["observationUs"]), int(f["frame"])
            self.flight.append(f)
        self.starts = [f for f in self.flight if f["event"] == "start"]
        self.completes = [f for f in self.flight if f["event"] == "complete"]
        self.start = self.starts[0] if len(self.starts) == 1 else None
        self.complete = self.completes[0] if len(self.completes) == 1 else None
        self.bounded = bool(self.start and self.complete and self.start["seq"] < self.complete["seq"])

    def rng(self, rows):
        return [r for r in rows if self.start["seq"] <= r["producerSequence"] <= self.complete["seq"]]

    def named(self, name, inside=True):
        rows = [r for r in self.tel if r["name"] == name]
        return self.rng(rows) if inside and self.bounded else rows

    def phase(self, lap, name):
        return next((f for f in self.flight if f["event"] == "phase" and f["phase"] == name and int(f["lap"]) == lap), None)

    def lap_end(self, lap):
        return next((f for f in self.flight if f["event"] == "lap-end" and int(f["lap"]) == lap), None)

    def lap_begin(self, lap):
        return self.start if lap == 1 else self.lap_end(lap - 1)


# ───────── 期待（経路と格子だけから） ─────────
def grid():
    return {(i, j): (125. + 250 * i, 125. + 250 * j) for i in range(9) for j in range(6)}


def samples():
    """周の中の (区間, 区間の秒, x, z)。0.2 秒ごと。"""
    for k, (n, a, b, sec) in enumerate(LEGS):
        c = int(math.floor(sec / STEP + 1e-9))
        for s in range(c + 1):
            t = s * STEP
            yield k, t, a[0] + (b[0] - a[0]) * t / sec, a[1] + (b[1] - a[1]) * t / sec


SAMPLES = list(samples())


def expectations():
    """区間ごとに Stable を求めるセル、boost の列ごとのセル、届かないセル。"""
    stable, boost, far = [], collections.defaultdict(list), []
    for cell, (cx, cz) in grid().items():
        d = [math.hypot(x - cx, z - cz) for _, _, x, z in SAMPLES]
        if min(d) > FAR:
            far.append(cell)
        for k in range(len(LEGS)):
            ix = [i for i, s in enumerate(SAMPLES) if s[0] == k]
            best, run = None, None
            for i in ix:
                if d[i] <= LOAD:
                    run = run or [i, i]
                    run[1] = i
                    if SAMPLES[i][1] - SAMPLES[run[0]][1] >= 5 - 1e-6:
                        best = best or run
                else:
                    run = None
            if not best:
                continue
            first = next(i for i in ix if d[i] <= LOAD)
            if NAMES[k] == "boost":
                end_cross = max(i for i, s in enumerate(SAMPLES) if NAMES[s[0]] == "cross")
                if math.hypot(2125 - cx, 750 - cz) > UNLOAD:
                    boost[cx].append(cell)
                continue
            away = [i for i in range(first) if d[i] > UNLOAD]
            stable.append((k, cell, away[-1] if away else None))
    return stable, dict(boost), far


STABLE, BOOST, FARCELLS = expectations()


def identity_of(run):
    """cell -> identity。格子と合わなければ fixture の前提の不一致。"""
    why, m = [], {}
    g = {v: k for k, v in grid().items()}
    for c in run.centers:
        n = re.match(r".*_(\d+)_(\d+)$", c["identity"])
        cell = g.get((round(c["x"], 2), round(c["z"], 2)))
        if cell is None or not n or (int(n[1]), int(n[2])) != cell:
            why.append(f"fixture: {c['identity']} の中心 ({c['x']},{c['z']}) が格子と違う")
        else:
            m[cell] = c["identity"]
    if len(m) != 54:
        why.append(f"fixture: 格子に合うセルが {len(m)}/54")
    return m, why


# ───────── E3 ─────────
def expected_events():
    lap = lambda n: [("phase", p, n) for p in NAMES + ["leave", "rest"]] + [("lap-end", None, n)]
    return [("start", None, None)] + lap(1) + lap(2) + [("complete", None, None)]


def e3(run):
    why, note = [], []
    got = [(f["event"], f.get("phase"), int(f["lap"]) if "lap" in f and f["event"] != "failure" else None) for f in run.flight]
    if got != expected_events():
        why.append(f"flight: 区間の行の順が違う（{len(got)} 行）")
    if any(f.get("route") != "rf-1" for f in run.flight):
        why.append("flight: 経路の版が rf-1 でない")
    if run.start and run.start.get("laps") != "2":
        why.append("flight: laps が 2 でない")
    ids, fx = identity_of(run)
    why += fx
    dur, off = {}, 0.
    start_of = {n: a for n, a, _, _ in LEGS}
    start_of["leave"] = LEGS[-1][2]
    for f in run.flight:
        if f["event"] == "phase" and f["phase"] in start_of:
            p = start_of[f["phase"]]
            if "x" not in f:
                why.append(f"flight: 周 {f['lap']} {f['phase']} に実位置が無い"); continue
            e = math.dist((float(f["x"]), float(f["y"]), float(f["z"])), (p[0], HEIGHT, p[1]))
            off = max(off, e)
            if e > 1:
                why.append(f"flight: 周 {f['lap']} {f['phase']} の実位置が経路と {e:.1f} m 違う")
    periods = run.named("SceneLoadPeriod", False)
    checked = 0
    for lap in (1, 2):
        ph = [run.phase(lap, n) for n in NAMES + ["leave"]]
        begin = run.lap_begin(lap)
        if None in ph or not begin:
            why.append(f"flight: 周 {lap} の区間が揃わず、セルの期待を当てられない"); continue
        for k, n in enumerate(NAMES):
            dur[f"{lap}/{n}"] = (ph[k + 1]["us"] - ph[k]["us"]) / 1e6
            if abs(dur[f"{lap}/{n}"] - LEGS[k][3]) > 1:
                note.append(f"周 {lap} {n} の所要 {dur[f'{lap}/{n}']:.2f} 秒（表は {LEGS[k][3]:.2f}）")
        at = lambda i: ph[SAMPLES[i][0]]["us"] + SAMPLES[i][1] * 1e6
        for k, cell, away in STABLE:
            lo = at(away) if away is not None else begin["us"]
            hi = ph[min(k + 2, len(NAMES))]["us"]
            checked += 1
            if not any(pl(r).get("targetIdentity") == ids.get(cell) and pl(r).get("stage") == "Stable" and lo < obs(r) <= hi for r in periods):
                why.append(f"cells: 周 {lap} {NAMES[k]} の {ids.get(cell, cell)} が Stable にならない")
        for cx, cells in sorted(BOOST.items()):
            checked += 1
            names = {ids.get(c) for c in cells}
            if not any(pl(r).get("targetIdentity") in names and ph[3]["us"] <= obs(r) - elapsed_us(r) < ph[4]["us"] for r in periods):
                why.append(f"cells: 周 {lap} boost の列 x={cx:.0f} に新しい個体が無い")
    far = {ids.get(c) for c in FARCELLS} | run.others
    hit = sorted({pl(r).get("targetIdentity") for r in run.tel if r["name"] in ("SceneRequest", "SceneLoadPeriod", "ContentSceneLoad")} & far)
    if hit:
        why.append(f"cells: 届かないセルが要求された {hit}")
    return res(why, note=note, legSeconds=dur, maxOffsetMeters=off, cellChecks=checked, farCells=len(far),
               stableCells=len({pl(r).get("targetIdentity") for r in periods if pl(r).get("stage") == "Stable"} & set(ids.values())))


# ───────── E6 ─────────
def gaps(seq):
    s = set(seq)
    return len(seq) - len(s), (sorted(set(range(min(s), max(s) + 1)) - s) if s else [])


def windows_check(run):
    why = []
    s, c = run.start["fr"], run.complete["fr"]
    w = sorted((r for r in run.tel if r["name"] == "FrameIntervalSummary" and pl(r).get("firstFrame") is not None
                and pl(r)["firstFrame"] >= s and pl(r)["lastFrame"] <= c), key=lambda r: pl(r)["firstFrame"])
    if not w:
        return ["窓が 1 つも無い"], w
    for r in w:
        p = pl(r)
        b = [p.get(k) for k in ("framesUnder25000", "framesUnder41667", "framesUnder58333", "framesAtLeast58333")]
        a, z = p.get("framesAtLeast16667"), p.get("framesAtLeast33334")
        at = f"窓 {p['firstFrame']}"
        if p["lastFrame"] - p["firstFrame"] != 119: why.append(at + " の範囲が 120 frame でない")
        if (p.get("expectedSlots"), p.get("validSlots"), p.get("missingSlots")) != (120, 120, 0): why.append(at + " に欠測")
        if None in b or sum(b) != p.get("validSlots"): why.append(at + " の桶の合計が違う"); continue
        if a is None or z is None: why.append(at + " に追加の件数が無い"); continue
        if not (sum(b[1:]) <= a <= sum(b) and sum(b[2:]) <= z <= sum(b[1:]) and z <= a): why.append(at + " の追加の件数が桶と矛盾")
    for x, y in zip(w, w[1:]):
        if pl(y)["firstFrame"] != pl(x)["lastFrame"] + 1: why.append(f"窓 {pl(x)['lastFrame']} の次が {pl(y)['firstFrame']}")
    if pl(w[0])["firstFrame"] - s > 120: why.append("最初の窓が開始から 120 frame より後")
    if c - pl(w[-1])["lastFrame"] > 120: why.append("最後の窓が完了の 120 frame より前")
    return why, w


def load_columns(rows):
    bad = []
    for r in rows:
        p = pl(r)
        if not p.get("stage"): bad.append((r["producerSequence"], "stage"))
        elif p["stage"] == "Completed" and any(p.get(k) is None for k in ("queueMicroseconds", "nativeStartMicroseconds", "nativeMicroseconds")):
            bad.append((r["producerSequence"], "欄"))
    return bad


def e6(run):
    why = []
    if len(run.starts) != 1 or len(run.completes) != 1:
        why.append(f"(1) 開始 {len(run.starts)} 行、完了 {len(run.completes)} 行")
    info = {}
    if run.bounded:
        seq = [r["producerSequence"] for r in run.rng(run.tel) + run.rng(run.logs)]
        dup, miss = gaps(seq)
        info["producerRows"] = len(seq)
        if dup or miss: why.append(f"(1) producerSequence の欠番 {len(miss)} {miss[:5]}、重複 {dup}")
        pr = [pl(r).get("probeSequence") for n in PROBES3 for r in run.named(n)]
        if None in pr or not pr: why.append("(2) probeSequence が無い行が在る")
        else:
            dup, miss = gaps(pr)
            info["probeRows"] = len(pr)
            if dup or miss: why.append(f"(2) probeSequence の欠番 {len(miss)}、重複 {dup}")
        ww, w = windows_check(run)
        info["windows"] = len(w)
        why += ["(3) " + x for x in ww]
    d = (run.diag or {}).get("droppedQueueOverflowCount")
    if d != 0: why.append(f"(4) 溢れの件数 {d}")
    info["droppedBeforeSessionCount"] = (run.diag or {}).get("droppedBeforeSessionCount")
    for n in PROBES4:
        rows = run.named(n)
        info[n] = len(rows)
        if not rows: why.append(f"(5) {n} の行が無い")
        if any(pl(r).get("shape") in (None, "Unknown") for r in rows): why.append(f"(5) {n} の shape が Unknown")
    bad = load_columns(run.named("ContentSceneLoad"))
    if bad: why.append(f"(6) 欄の欠けた ContentSceneLoad が {len(bad)} 行")
    return res(why, **info)


# ───────── E5 ─────────
RESIDENT = {"Title", "OutGameScene"}


def e5(run, verbose, resident=RESIDENT):
    why, info = [], {}
    err = [r["message"][:160] for r in run.logs if r.get("rawLogLevel", 0) >= 4 and r.get("rawLogLevel") != 6]
    info["warnings"] = sorted({r["message"][:160] for r in run.logs if r.get("rawLogLevel") == 3})
    if err: why.append(f"Error・Critical {len(err)} 行: {err[:3]}")
    for lap in (1, 2):
        a, b = run.phase(lap, "still"), run.phase(lap, "leave")
        rows = [r for r in run.named("StreamingStats") if pl(r).get("stage") == "Summary" and a and b
                and run.lap_begin(lap) and run.lap_begin(lap)["seq"] < r["producerSequence"] < b["seq"]]
        last = pl(rows[-1]).get("outsideRetainResidentCount") if rows else None
        info[f"outsideRetain/{lap}"] = last
        if last != 0: why.append(f"周 {lap} の静止の終わりの retain 外の resident が {last}")
    laps = []
    for lap in (1, 2):
        a, b = run.lap_begin(lap), run.phase(lap, "leave")
        laps.append({pl(r).get("instanceSequence") for r in run.named("SceneLoadPeriod")
                     if pl(r).get("targetIdentity") == "InGameScene" and pl(r).get("stage") == "Stable"
                     and a and b and a["seq"] < r["producerSequence"] < b["seq"]})
    info["inGameInstances"] = [sorted(x) for x in laps]
    if len(laps[0]) != 1 or len(laps[1]) != 1 or laps[0] & laps[1]: why.append(f"InGame の個体が周ごとに 1 つずつ別でない {info['inGameInstances']}")
    if verbose:
        ph = run.named("ScenePhase", False)
        end = run.complete["seq"] if run.complete else 1 << 62
        life = {}
        for r in ph:
            p = pl(r)
            k = (p["targetIdentity"], p.get("instanceSequence"))
            v = life.setdefault(k, dict(first=r["producerSequence"], close=None, closes=0))
            if p["stage"] == "AfterUnloading": v["close"] = r["producerSequence"]; v["closes"] += 1
        for r in run.tel:  # phase の行を持たない個体も数える
            p = pl(r)
            if r["name"] in ("SceneLoadPeriod", "SceneLoad") and p.get("instanceSequence") and (p["targetIdentity"], p["instanceSequence"]) not in life:
                why.append(f"{p['targetIdentity']}#{p['instanceSequence']} に ScenePhase が無い")
        info["instances"] = len(life)
        alive = sorted({k for k, v in life.items() if v["first"] <= end and not (v["close"] and v["close"] <= end)})
        info["aliveAtComplete"] = [f"{a}#{b}" for a, b in alive]
        bad = [k for k in alive if k[0] not in resident]
        if bad: why.append(f"閉じない個体 {bad[:5]}")
        if len({a for a, _ in alive}) != len(alive): why.append("同じ identity の個体が 2 つ生きている")
        if any(v["closes"] > 1 for v in life.values()): why.append("AfterUnloading が 2 行の個体")
        by = collections.defaultdict(list)
        for (n, _), v in life.items(): by[n].append(v)
        over = 0
        for n, vs in by.items():
            vs.sort(key=lambda v: v["first"])
            for x, y in zip(vs, vs[1:]):
                if x["close"] is None or x["close"] > y["first"]: over += 1; why.append(f"{n} の寿命が重なる")
        info["overlaps"] = over
    return res(why, **info)


# ───────── P2・W4 の条件 ─────────
def level_ok(run):
    """P2 の Level の条件（Summary の費用 run）。"""
    why = []
    if not run.start or run.start.get("level") != "Summary": why.append("開始の行の Level が Summary でない")
    for n in VERBOSE_ONLY:
        c = len(run.named(n, False))
        if c: why.append(f"Verbose だけの行 {n} が {c} 件")
    return res(why)


def native_overlaps(run):
    iv = sorted((pl(r)["nativeStartMicroseconds"], pl(r)["nativeStartMicroseconds"] + pl(r)["nativeMicroseconds"], pl(r)["targetIdentity"])
                for r in run.named("ContentSceneLoad")
                if pl(r).get("nativeStartMicroseconds") is not None and pl(r).get("nativeMicroseconds") is not None)
    same = diff = 0
    for i, x in enumerate(iv):
        for y in iv[i + 1:]:
            if y[0] >= x[1]: break
            if min(x[1], y[1]) > max(x[0], y[0]):
                if x[2] == y[2]: same += 1
                else: diff += 1
    return dict(different=diff, same=same)


def widths(run):
    return [int(m[1]) for r in run.logs for m in [WIDTH_ROW.search(r.get("message", ""))] if m]


def w4(run, plan):
    """幅の実効値と native の重なり。欄の欠けた run は、重なりを読めないので不成立。"""
    why, w, o = [], widths(run), native_overlaps(run)
    if w != [plan]: why.append(f"幅の実効値の行 {w}、計画 {plan}")
    if o["same"]: why.append(f"同じ identity の重なり {o['same']}")
    if plan == 1 and o["different"]: why.append(f"幅 1 で重なり {o['different']}")
    if plan == 2 and not o["different"]: why.append("幅 2 で重なりが 0")
    if load_columns(run.named("ContentSceneLoad")): why.append("ContentSceneLoad の欄が欠けている")
    return res(why, overlaps=o, widths=w)


def no_width(run):
    w, o = widths(run), native_overlaps(run)
    return res(([f"幅の行が在る {w}"] if w else []) + ([f"幅 1 で native の重なり {o}（読み方か実装の誤り）"] if o["different"] or o["same"] else []), overlaps=o)


# ───────── 再分割の 4 ─────────
def contention(run):
    rows = run.named("ContentSceneLoad")
    unknown, wait, hold = [], [], []
    ms = [r["elapsedMs"] for r in rows if r.get("elapsedMs") is not None]
    rounded = bool(ms) and all(float(m).is_integer() for m in ms)
    for r in rows:
        p, e, end = pl(r), r.get("elapsedMs"), obs(r)
        q, ns, nl = p.get("queueMicroseconds"), p.get("nativeStartMicroseconds"), p.get("nativeMicroseconds")
        if rounded or e is None or end is None or abs(e * 1000 - round(e * 1000)) > 0.01 or (q is None and (ns is not None or nl is not None)):
            unknown.append(r["producerSequence"]); continue
        a = end - round(e * 1000)
        g = a + q if q is not None else None
        order = [x for x in (a, g, ns, ns + nl if ns is not None and nl is not None else None, end) if x is not None]
        if order != sorted(order): unknown.append(r["producerSequence"]); continue
        i = p["targetIdentity"]
        wait.append((a, g if g is not None else end, i))
        if g is not None: hold.append((g, end, i))
    n = sum(any(h[2] != w[2] and min(w[1], h[1]) > max(w[0], h[0]) for h in hold) for w in wait)
    return dict(contended=n, unknown=len(unknown), rows=len(rows))


def split4(runs):
    """段 2 の本番 6 run。True なら W を分ける条件に当たる。"""
    if len(runs) != 6 or not all(e3(r)["ok"] and e6(r)["ok"] for r in runs):
        return dict(verdict="未判定", hit=False)
    c = [contention(r) for r in runs]
    n, u = sum(x["contended"] for x in c), sum(x["unknown"] for x in c)
    return dict(verdict="当たらない" if n else "不明" if u else "当たる", hit=not n and not u, contended=n, unknown=u)


# ───────── P3 の値 ─────────
def stat(v):
    if not v: return dict(count=0, median="該当なし", p95="該当なし", max="該当なし")
    s = sorted(v); n = len(s)
    med = s[n // 2] if n % 2 else (s[n // 2 - 1] + s[n // 2]) / 2
    return dict(count=n, median=med, p95=s[max(0, math.ceil(0.95 * n - 1e-9) - 1)], max=s[-1])


def values(run):
    marks = []
    for lap in (1, 2):
        marks.append((run.lap_begin(lap)["us"], f"{lap}/入場"))
        for n in NAMES + ["leave", "rest"]: marks.append((run.phase(lap, n)["us"], f"{lap}/{n}"))
    end = run.complete["us"]
    def seg(us):
        k = None
        for t, n in marks:
            if us >= t: k = n
        return k if us <= end else None
    out = {n: dict(load=[], queue=[], native=[], periods=collections.defaultdict(list), gate=[], gateClosed=0, gateCross=0,
                   over16=0, over33=0, over50=0, coveredUs=0, windows=0, windowCross=0) for _, n in marks}
    for r in run.named("ContentSceneLoad"):
        o = out[seg(obs(r))]; p = pl(r)
        o["load"].append(r["elapsedMs"])
        for k, f in (("queue", "queueMicroseconds"), ("native", "nativeMicroseconds")):
            if p.get(f) is not None: o[k].append(p[f] / 1000)
    for r in run.named("SceneLoadPeriod"):
        out[seg(obs(r))]["periods"][pl(r)["stage"]].append(r["elapsedMs"])
    for r in run.named("UpdateActivationGate"):
        a = max(obs(r) - elapsed_us(r), marks[0][0]); o = out[seg(a)]
        o["gate"].append(r["elapsedMs"]); o["gateClosed"] += pl(r).get("gateClosedUpdates") or 0
        o["gateCross"] += seg(a) != seg(obs(r))
    _, w = windows_check(run)
    prev = None
    for r in w:
        p = pl(r); o = out[seg(p["observationMicroseconds"])]
        # 窓が覆った時間 = 前の窓の終わりから今の窓の終わり。最初の窓は前の窓の終わりを読む。
        if prev is None:
            before = [x for x in run.named("FrameIntervalSummary", False) if pl(x).get("lastFrame") == p["firstFrame"] - 1]
            prev = obs(before[0]) if before else None
        cov = obs(r) - prev if prev is not None else 0
        if prev is not None and seg(max(prev, marks[0][0])) != seg(obs(r)): o["windowCross"] += 1
        prev = obs(r)
        o["windows"] += 1; o["coveredUs"] += cov
        o["over16"] += p["framesAtLeast16667"]; o["over33"] += p["framesAtLeast33334"]; o["over50"] += p["maxIntervalMicroseconds"] >= 50000
    ab = [r for r in run.named("SceneLoadPeriod") if pl(r)["stage"] != "Stable"]
    mem = [pl(r) for n in ("SceneLoad", "SceneUnload") for r in sorted(run.named(n), key=lambda r: r["producerSequence"]) if pl(r).get("nativeAfterBytes")]
    memory = "欠測"
    if mem:
        memory = dict(nativeMax=max(max(p["nativeAfterBytes"], p["nativeBeforeBytes"]) for p in mem), managedMax=max(max(p["managedAfterBytes"], p["managedBeforeBytes"]) for p in mem))
        for lap in (1, 2):
            rows = [pl(r) for r in run.tel if r["name"] in ("SceneLoad", "SceneUnload") and pl(r).get("nativeAfterBytes") and r["producerSequence"] < run.lap_end(lap)["seq"]]
            memory[f"lapEnd{lap}"] = dict(native=rows[-1]["nativeAfterBytes"], managed=rows[-1]["managedAfterBytes"])
    table = {}
    for n, o in out.items():
        s = o["coveredUs"] / 1e6
        table[n] = dict(load=stat(o["load"]), queue=stat(o["queue"]), native=stat(o["native"]), periods={k: stat(v) for k, v in o["periods"].items()},
                        gate=dict(stat(o["gate"]), closedUpdates=o["gateClosed"], crossing=o["gateCross"]),
                        frame=dict(windows=o["windows"], coveredSeconds=s, crossing=o["windowCross"], over16667=o["over16"], over33334=o["over33"], windowsOver50000=o["over50"],
                                   per16667=o["over16"] / s if s else "該当なし", per33334=o["over33"] / s if s else "該当なし"))
    ret = [pl(r) for r in run.named("AssetRetention") if pl(r).get("stage") == "Summary"]
    return dict(segments=table, abandoned=dict(count=len(ab), loadMs=sum(r["elapsedMs"] for r in ab), text="得なし" if not ab else ""),
                memory=memory, retentionLast=ret[-1] if ret else "欠測", flightSeconds=(end - run.start["us"]) / 1e6)


# ───────── 読み込み ─────────
def read_rows(paths):
    out = []
    for p in sorted(paths):
        with open(p, encoding="utf-8-sig") as f:
            out += [json.loads(l) for l in f if l.strip()]
    return out


def read_diag(path):
    if not os.path.exists(path): return None
    t = open(path, encoding="utf-8-sig").read()
    def walk(x):
        if isinstance(x, dict):
            if "droppedQueueOverflowCount" in x: return x
            x = list(x.values())
        if isinstance(x, list):
            for y in x:
                z = walk(y)
                if z: return z
        if isinstance(x, str) and "droppedQueueOverflowCount" in x: return walk(json.loads(x))
    for c in [t] + t.splitlines():
        try: z = walk(json.loads(c))
        except ValueError: continue
        if z: return z


def load(directory):
    g = lambda p: glob.glob(os.path.join(glob.escape(directory), p))
    cells = json.load(open(os.path.join(directory, "cell-centers.json"), encoding="utf-8-sig"))
    cond = json.load(open(os.path.join(directory, "conditions.json"), encoding="utf-8-sig"))
    # 保存される対応は SceneMap の全季節（同じ格子に 4 季節）。content の季節のセルだけを照合に使う。
    season = cells["contentSet"].split("-")[0].capitalize() + "_"
    mine = [c for c in cells["cells"] if c["identity"].startswith(season)]
    return Run(read_rows(g("telemetry-*.ndjson")), read_rows(g("logs-*.ndjson")), read_diag(os.path.join(directory, "runtime-diagnostics.stdout.txt")),
               mine, cond["run"], cond["run"]["name"], [c["identity"] for c in cells["cells"] if c not in mine])


def judge(run):
    v = run.plan.get("level") == "Verbose"
    o = dict(run=run.name, session=run.session, E3=e3(run), E6=e6(run), E5=e5(run, v), width=no_width(run) if not run.plan.get("width") else w4(run, run.plan["width"]))
    if not v: o["level"] = level_ok(run)
    if run.bounded: o["contention"] = contention(run)
    return o


if __name__ == "__main__":
    r = load(sys.argv[1]); o = judge(r)
    if o["E3"]["ok"] and o["E6"]["ok"]: o["values"] = values(r)
    print(json.dumps(o, ensure_ascii=False, indent=1))
