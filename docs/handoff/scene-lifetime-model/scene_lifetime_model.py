"""Scene の寿命の設計（SCENE_LIFETIME_DESIGN.md）の、動く言明。規則の番号は文書の §3 の物。

設計の規則をそのまま書き、環境（要求・取り下げ・撤去・失敗・hook の中からの操作）の
全部の順を総当たりして、止まる状態と不変条件の違反を数える。Unity も C# も使わない。

  python3 -I scene_lifetime_model.py            既定の 27 場面と、await してはいけない完了、検査の検査（約 6 分、memory 約 0.8 GB）
  python3 -I scene_lifetime_model.py full       大きい場面 3 つを足す（さらに約 8 分、memory 約 2.5 GB）
  python3 -I scene_lifetime_model.py trace      4 つの使い手の hook の順を 1 本ずつ出す

個体（世代）が持つ協調の状態は 2 つである: clo（どの閉鎖に属するか。1 回だけ代入）と、
own（NecessaryAlways の子への Remove が、親の Ready を待っている）。
"""
import sys
from collections import deque

# ── 個体の field の位置 ─────────────────────────────────────────────
PC, CLO, PRE, ENT, ONL, VIEW, READY, BODY, RELFAIL, OWN = range(10)
ABSENT = ('absent', None, False, False, False, False, False, 0, False, False)
# body: 0 未開始 / 1 走っている / 2 撤去の完了を await している / 4 await から戻って続きを走っている / 3 戻った
UNWINDING = ('u0', 'pu', 'b1', 'ue', 'b2', 'ua', 'uend')
PAST_PREUNLOAD = ('b1', 'ue', 'b2', 'ua', 'uend', 'end')
PAST_UNLOAD = ('b2', 'ua', 'uend', 'end')


class Scenario:
    """gens: (名前, 親の個体の番号 or None, 'root'|'OD'|'NA'|'IA')。同じ名前の 2 個目は次の世代。
    ops: 環境の操作（各 1 回まで）。hooks: hook の中からの操作 {(個体, 'onl'|'body'|'pu'): ('remove_self',) | ('remove', 他の個体) | ('await_remove', 祖先)}"""

    def __init__(self, title, gens, ops, init=(), faults=1, io_faults=0, hooks=None, mutate=None):
        self.title, self.gens, self.ops, self.init = title, gens, tuple(ops), tuple(init)
        self.faults, self.io_faults, self.hooks, self.mutate = faults, io_faults, hooks or {}, mutate
        self.n = len(gens)
        self.names = sorted({g[0] for g in gens})
        self.kids = [[c for c in range(self.n) if gens[c][1] == p] for p in range(self.n)]
        self.sub = [self._sub(g) for g in range(self.n)]
        self.prev = [max([o for o in range(g) if gens[o][0] == gens[g][0]], default=None) for g in range(self.n)]
        self.reqs = [i for i, op in enumerate(self.ops) if op[0] in ('add', 'join')]

    def _sub(self, g):
        out = []
        for c in self.kids[g]:
            out += [c] + self._sub(c)
        return out

    def anc(self, g):
        p = self.gens[g][1]
        return [] if p is None else [p] + self.anc(p)


class Violation(Exception):
    pass


def _machine(sc):
    G, kids, sub = sc.gens, sc.kids, sc.sub
    slot_of = [sc.names.index(g[0]) for g in G]
    mut = sc.mutate

    def initial():
        gens = [ABSENT] * sc.n
        slots = [('E', -1, False)] * len(sc.names)
        for g in sc.init:                      # 始めから Ready の個体
            gens[g] = ('live', None, True, True, True, True, True, 3, False, False)
            slots[slot_of[g]] = ('P', g, True)
        return (tuple(gens), tuple(slots), tuple(0 for _ in sc.ops), sc.faults, sc.io_faults)

    # 1 つの状態から出る全部の遷移を返す: (label, 次の状態, 環境の操作か)
    def successors(S):
        gens0, slots0, ops0, faults, io_faults = S
        out = []

        class M:      # 1 つの遷移の中で書き換える作業用の写し
            def __init__(self):
                self.g, self.s, self.o = list(gens0), list(slots0), list(ops0)
                self.f, self.io = faults, io_faults

            def set(self, g, **kw):
                t = list(self.g[g])
                for k, v in kw.items():
                    t[{'pc': PC, 'clo': CLO, 'pre': PRE, 'ent': ENT, 'onl': ONL, 'view': VIEW,
                       'ready': READY, 'body': BODY, 'relfail': RELFAIL, 'own': OWN}[k]] = v
                self.g[g] = tuple(t)

            def freeze(self):
                return (tuple(self.g), tuple(self.s), tuple(self.o), self.f, self.io)

        def emit(label, fn, env=False):
            m = M()
            fn(m)
            out.append((label, m.freeze(), env))

        def exists(m, g): return m.g[g][PC] != 'absent'
        def ended(m, g): return m.g[g][PC] in ('absent', 'end')
        def is_open(m, g): return exists(m, g) and m.g[g][CLO] is None and m.g[g][PC] != 'end'

        # ── 規則 2: 閉じる。外から個体へ入る唯一の入力。1 回だけ立ち、部分木へ同じ区間で届く ──
        def outside(x, g):         # 検査の検査用: x と g の間に IncrementalAlways の辺が有るか
            while x != g:
                if G[x][2] == 'IA':
                    return True
                x = G[x][1]
            return False

        def close(m, g, why='removed'):
            if not is_open(m, g):
                return
            for x in [g] + sub[g]:
                if mut == 'ia_outside_closure' and outside(x, g):
                    continue
                if is_open(m, x):
                    m.set(x, clo=g)
                    if m.g[x][PC] == 'queue':          # まだ何も取っていない個体は、その場で終わる
                        m.set(x, pc='end')
                    for i in sc.reqs:                  # 要求は、Ready か「閉じた」で 1 回だけ決着する。値は閉じた原因
                        if m.o[i] == 1 and sc.ops[i][1] == x:
                            m.o[i] = 5 if (why == 'failed' and x == g and mut != 'fail_as_removed') else 3
            reevaluate(m)

        # ── 規則 7: 需要は、個体の部分木の中の「取り下げられていない要求」である ──
        def has_demand(m, x):
            return any(m.o[i] in (1, 2) and is_open(m, sc.ops[i][1]) and sc.ops[i][1] in [x] + sub[x] for i in sc.reqs)

        def wanted(m, x):          # 木が自動で作る子（NecessaryAlways・IncrementalAlways）は、親が開いている間は求められている
            if mut == 'ia_outside_closure' and G[x][2] == 'IA':
                return not ended(m, G[x][1])
            return has_demand(m, x) or x in sc.init or (G[x][2] in ('NA', 'IA') and is_open(m, G[x][1]))

        def reevaluate(m):         # Ready の前の個体は、需要が無くなったら閉じる
            for x in range(sc.n):
                if is_open(m, x) and not m.g[x][READY] and not wanted(m, x) and mut != 'no_demand':
                    close(m, x)
                    return

        # ── 失敗も閉じるだけ。NecessaryAlways の子の失敗は、Ready の前の親の失敗 ──
        def fail(m, g):
            was_open = is_open(m, g)
            pending = [i for i in sc.reqs if was_open and m.o[i] == 1 and sc.ops[i][1] == g]
            close(m, g, 'failed')
            if any(m.o[i] != 5 for i in pending):
                raise Violation(f'失敗で閉じた個体の、取り下げていない要求が、元の失敗で決着しなかった（C4）: {G[g][0]}#{g}')
            p = G[g][1]
            if was_open and G[g][2] == 'NA' and p is not None and is_open(m, p) and not m.g[p][READY] and mut != 'na_fail_stays':
                fail(m, p)

        # ── Remove。外からでも hook の中からでも同じ入口を通る ──
        def remove(m, g):
            if not is_open(m, g):
                return                                  # 終わったか閉じ始めた個体へは合流するだけ
            p = G[g][1]
            if G[g][2] == 'NA' and is_open(m, p) and not m.g[p][READY] and mut != 'allow_na_remove':
                m.set(g, own=True)                      # 親の Ready までは親の一部。親の Ready（か親の閉じ）の時に効く
            else:
                close(m, g)

        def removal_done(m, y):       # Remove(y) の await が戻る条件: 部分木の全員の終わり。全員が、借りた実体が無くなってから終わる
            members = [y] + sub[y]
            if mut == 'wait_current_slot':
                return all(ended(m, x) for x in members) and all(m.s[slot_of[x]][0] in ('E', 'B') for x in members if exists(m, x))
            return all(ended(m, x) for x in members)

        def start_hook(m, g, what):
            if not is_open(m, g):
                raise Violation(f'閉じた個体で登りの hook を始めた: {G[g][0]}#{g} {what}')

        def to_unwind(m, g):
            m.set(g, pc='u0')

        # ── 環境の操作 ───────────────────────────────────────────────
        for i, op in enumerate(sc.ops):
            if ops0[i] != 0 and not (op[0] == 'withdraw'):
                continue
            if op[0] == 'add':            # 個体を作る（祖先が無ければ作り、NecessaryAlways の子孫も同じ区間で作る）
                g = op[1]
                chain = [a for a in reversed(sc.anc(g)) if gens0[a][PC] == 'absent'] + [g]
                pv = sc.prev[g]
                if gens0[g][PC] != 'absent' or (pv is not None and (gens0[pv][PC] == 'absent' or (gens0[pv][CLO] is None and gens0[pv][PC] != 'end'))):
                    continue              # 次の世代は、前の世代が閉じた後の Add が作る（開いていれば合流）
                if any(gens0[a][PC] == 'absent' and sc.prev[a] is not None and gens0[sc.prev[a]][PC] not in ('end',) for a in sc.anc(g)):
                    continue              # 祖先を作り直すのは、その名前の前の世代が終わった後だけ
                if any(gens0[a][PC] != 'absent' and (gens0[a][CLO] is not None or gens0[a][PC] == 'end') for a in sc.anc(g)):
                    continue              # 閉じ始めた祖先の下には作らない（Rejected）
                if any(slots0[slot_of[x]][0] == 'B' for x in [g] + sc.anc(g)):
                    continue              # 解放に失敗した名前と、その下は断る（Rejected。今の契約のまま）

                def f(m, g=g, i=i, chain=chain):
                    for x in chain:
                        m.set(x, pc='queue')
                        stack = [c for c in kids[x] if G[c][2] in ('NA', 'IA')]
                        while stack:
                            c = stack.pop()
                            m.set(c, pc='queue')
                            stack += [d for d in kids[c] if G[d][2] in ('NA', 'IA')]
                    m.o[i] = 1
                emit(f'Add({G[g][0]}#{g})', f, env=True)
            elif op[0] == 'join':         # 開いた個体へ、もう 1 つの要求が合流する
                g = op[1]
                if gens0[g][PC] in ('absent', 'end') or gens0[g][CLO] is not None:
                    continue
                emit(f'Join({G[g][0]}#{g})', lambda m, g=g, i=i: m.o.__setitem__(i, 2 if m.g[g][READY] else 1), env=True)
            elif op[0] == 'withdraw':     # 要求の取り下げ。個体には需要の計算を通してだけ届く
                r = op[1]
                if ops0[i] != 0 or ops0[r] != 1:
                    continue

                def f(m, r=r, i=i):
                    m.o[i] = 9
                    m.o[r] = 4
                    reevaluate(m)
                emit(f'Withdraw(req {r})', f, env=True)
            elif op[0] == 'remove':
                g = op[1]
                if gens0[g][PC] in ('absent', 'end') or gens0[g][CLO] is not None or gens0[g][OWN]:
                    continue

                def f(m, g=g, i=i):
                    m.o[i] = 9
                    remove(m, g)
                emit(f'Remove({G[g][0]}#{g})', f, env=True)

        # ── 枠（名前ごとに 1 つ）。借り手が居るかだけを見る。木も hook も要求も知らない ──
        #    (状態, その実体を読ませた個体, その個体がまだ求めているか)
        for si, (st, who, live) in enumerate(slots0):
            nm = sc.names[si]
            if st == 'L':
                if live:
                    emit(f'[{nm}] 読込が済む', lambda m, si=si, who=who: m.s.__setitem__(si, ('P', who, True)))
                else:
                    emit(f'[{nm}] 読込が済む。返されているので外す', lambda m, si=si, who=who: m.s.__setitem__(si, ('U', who, False)))
                if io_faults:
                    def f(m, si=si, who=who, live=live):
                        m.io -= 1
                        m.s[si] = ('E', -1, False)
                        if live:
                            fail(m, who)
                            if m.g[who][PC] == 'borrow':
                                to_unwind(m, who)
                    emit(f'[{nm}] 読込が失敗', f)
            elif st == 'U':
                emit(f'[{nm}] 解放が済む', lambda m, si=si: m.s.__setitem__(si, ('E', -1, False)))
                if io_faults:
                    def f(m, si=si, who=who):
                        m.io -= 1
                        m.s[si] = ('B', -1, False)
                        if m.g[who][PC] == 'ue':          # 返した個体は ReleaseFailed で終わる（今の契約のまま、後始末の hook は呼ばない）
                            m.set(who, pc='uend', relfail=True, pre=False)
                    emit(f'[{nm}] 解放が失敗', f)

        # ── 個体の手順（個体ごとに 1 本。その個体の hook を呼ぶのはこの手順だけ） ──
        for g in range(sc.n):
            pc, clo, pre, ent, onl, view, ready, body, relfail, own = gens0[g]
            if pc in ('absent', 'end') and body not in (1, 2, 4):
                continue
            nm, par, kind = G[g]
            tag = f'{nm}#{g}'
            closed = clo is not None
            si = slot_of[g]
            hook = sc.hooks

            # body（OnStabled）は手順が待たない。戻りは Ready の成立にだけ使う
            if body in (1, 4) and pc != 'body':
                emit(f'{tag} OnStabled が戻る（外された後）', lambda m, g=g: m.set(g, body=3))
                if faults:                    # 外された後の例外は、要求へは返らない（要求は「外された」で決着済み）。log に出すだけ
                    def f(m, g=g):
                        m.f -= 1
                        m.set(g, body=3)
                    emit(f'{tag} OnStabled が投げる（外された後。log に出すだけ）', f)
            if body == 2:
                y = hook[(g, 'body')][1]
                m0 = M()
                if removal_done(m0, y):       # 自分が外されていなければ、OnStabled の続きを走る
                    emit(f'{tag} OnStabled の中の await Remove({G[y][0]}) が戻る',
                         lambda m, g=g: m.set(g, body=4 if m.g[g][PC] == 'body' and m.g[g][CLO] is None else 3))
            if pc in ('absent', 'end'):
                continue
            if own and not closed and gens0[par][READY]:
                emit(f'{tag} 親が Ready に着いたので、待っていた Remove が効く', lambda m, g=g: close(m, g))

            def boundary(next_fn, label, g=g):
                """段の境目。閉じていれば先へ進まず、済ませた段を戻し始める（規則 3）。"""
                def f(m):
                    if m.g[g][CLO] is not None:
                        to_unwind(m, g)
                    else:
                        next_fn(m)
                emit(label, f)

            if pc == 'queue':                 # 同名の前の世代と枠、親の節目を待つ
                earlier = [o for o in range(g) if G[o][0] == nm]
                if mut == 'only_prev':
                    earlier = earlier[-1:]
                prev_gone = all(gens0[o][PC] in ('absent', 'end') for o in earlier)
                st = slots0[si][0]
                if kind == 'root':
                    parent_ok = True
                elif kind == 'OD':                # 親が Active（Stable）に着いてから。親の OnStabled の途中でも始まる
                    parent_ok = gens0[par][PC] in ('body', 'live') and gens0[par][CLO] is None
                else:
                    parent_ok = gens0[par][PC] in ('borrow', 'kids', 'onl', 'view', 'body', 'live') and gens0[par][CLO] is None
                if prev_gone and parent_ok and st == 'B':
                    def f(m, g=g):
                        fail(m, g)
                        if m.g[g][PC] != 'end':
                            m.set(g, pc='end')
                    emit(f'{tag} 枠が壊れているので失敗', f)
                elif prev_gone and parent_ok and st == 'E':
                    def f(m, g=g):
                        start_hook(m, g, 'PreLoad')
                        for o in range(sc.n):
                            if o != g and G[o][0] == G[g][0] and m.g[o][PC] not in ('absent', 'queue', 'end'):
                                raise Violation(f'同じ名前の 2 つの個体が同時に生きている: {tag}')
                        m.set(g, pc='pre', pre=True)
                    emit(f'{tag} PreLoad を始める', f)
            elif pc == 'pre':
                boundary(lambda m, g=g: m.set(g, pc='gate'), f'{tag} PreLoad が戻る')
                if faults:
                    def f(m, g=g):
                        m.f -= 1
                        fail(m, g)
                        to_unwind(m, g)
                    emit(f'{tag} PreLoad が投げる', f)
            elif pc == 'gate':                # NecessaryAlways の子は、親が実体を持つのを待つ
                if closed:
                    emit(f'{tag} 閉じたので戻る', lambda m, g=g: to_unwind(m, g))
                elif kind not in ('NA', 'IA') or gens0[par][ENT]:
                    def f(m, g=g, si=si):
                        if m.s[si][0] != 'E':
                            raise Violation(f'空でない枠で読込を始めた: {tag} {m.s[si]}')
                        m.s[si] = ('L', g, True)
                        m.set(g, pc='borrow')
                    emit(f'{tag} 枠を借りる', f)
            elif pc == 'borrow':              # 借りる待ちは、いつでもやめられる
                if closed:                    # 借りた枠は、戻しの中で（待ち合わせ 1 の後に）返す
                    emit(f'{tag} 閉じたので戻る（読込の完了を待たない）', lambda m, g=g: to_unwind(m, g))
                elif slots0[si] == ('P', g, True):
                    emit(f'{tag} 実体を受け取る', lambda m, g=g: m.set(g, pc='kids', ent=True))
            elif pc == 'kids':                # NecessaryAlways の子の Ready を待つ
                na = [c for c in kids[g] if G[c][2] == 'NA']
                if closed:                    # 子を待っている間は hook の中ではないので、その場で戻しへ入る（子の OnStabled の戻りを待たない）
                    if mut != 'seam_waits_flight' or not any(gens0[c][BODY] in (1, 2, 4) for c in na):
                        emit(f'{tag} 閉じたので戻る', lambda m, g=g: to_unwind(m, g))
                elif all(gens0[c][READY] for c in na):
                    def f(m, g=g):
                        start_hook(m, g, 'OnLoaded')
                        m.set(g, pc='onl')
                    emit(f'{tag} OnLoaded を始める', f)
            elif pc == 'onl':
                def ok(m, g=g):
                    m.set(g, onl=True)
                    h = hook.get((g, 'onl'))
                    if h == ('remove_self',):
                        remove(m, g)
                    elif h and h[0] == 'remove':
                        remove(m, h[1])
                    if m.g[g][CLO] is not None and mut != 'no_boundary_read':
                        to_unwind(m, g)
                    else:
                        start_hook(m, g, 'ViewIn')
                        m.set(g, pc='view', view=True)
                emit(f'{tag} OnLoaded が戻る', ok)
                if faults:
                    def f(m, g=g):
                        m.f -= 1
                        fail(m, g)
                        to_unwind(m, g)
                    emit(f'{tag} OnLoaded が投げる', f)
            elif pc == 'view':
                def ok(m, g=g):
                    if m.g[g][CLO] is not None:
                        to_unwind(m, g)
                    else:
                        start_hook(m, g, 'OnStabled')
                        m.set(g, pc='body', body=1)
                emit(f'{tag} ViewIn が戻る', ok)
                if faults:
                    def f(m, g=g):
                        m.f -= 1
                        fail(m, g)
                        to_unwind(m, g)
                    emit(f'{tag} ViewIn が投げる', f)
            elif pc == 'body':                # OnStabled の実行中。閉じたら、戻りを待たずに戻し始める
                if closed and mut != 'wait_body':
                    emit(f'{tag} 閉じたので戻る（OnStabled の戻りを待たない）', lambda m, g=g: to_unwind(m, g))
                elif closed and body == 3:
                    emit(f'{tag} 閉じたので戻る', lambda m, g=g: to_unwind(m, g))
                if body in (1, 4):
                    h = hook.get((g, 'body')) if body == 1 else None
                    if h == ('remove_self',) and not closed and not own:
                        emit(f'{tag} OnStabled の中で自分を Remove', lambda m, g=g: remove(m, g))
                    elif h and h[0] == 'await_remove' and not closed and gens0[h[1]][PC] != 'absent':   # 居る個体だけを外して待つ
                        def f(m, g=g, y=h[1]):
                            remove(m, y)
                            m.set(g, body=2)
                        emit(f'{tag} OnStabled の中で Remove({G[h[1]][0]}) を await', f)
                    else:
                        def ok(m, g=g):
                            m.set(g, body=3)
                            if m.g[g][CLO] is None:   # Ready の成立点: OnStabled が戻り、閉じていない
                                for a in sc.anc(g):
                                    if not is_open(m, a):
                                        raise Violation(f'閉じた祖先の下で Ready: {tag}')
                                if not all(m.g[c][READY] for c in kids[g] if G[c][2] == 'NA'):
                                    raise Violation(f'NecessaryAlways の子より先に Ready: {tag}')
                                if not wanted(m, g):
                                    raise Violation(f'需要の無い個体が Ready に達した: {tag}')
                                m.set(g, pc='live', ready=True)
                                for i in sc.reqs:
                                    if m.o[i] == 1 and sc.ops[i][1] == g:
                                        m.o[i] = 2
                        emit(f'{tag} OnStabled が戻る', ok)
                        if faults and not closed:
                            def f(m, g=g):
                                m.f -= 1
                                m.set(g, body=3)
                                fail(m, g)
                            emit(f'{tag} OnStabled が投げる', f)
            elif pc == 'live':
                if closed:
                    emit(f'{tag} 閉じたので戻る', lambda m, g=g: to_unwind(m, g))

            # ── 戻し（Remove・取り下げ・親の撤去・失敗で共通。原因で分岐しない） ──
            elif pc == 'u0':
                root = clo == g
                if not root or all(gens0[c][PC] in ('absent', 'end') for c in kids[g]) or mut == 'root_first':
                    def f(m, g=g, root=root, nxt='pu' if view or onl else 'b1'):
                        if root and any(m.g[x][CLO] == g and x != g and m.g[x][PC] != 'end' for x in range(sc.n)):
                            raise Violation(f'閉鎖の根が、閉鎖の他の個体の終わりより先に片付けを始めた: {tag}')
                        m.set(g, pc=nxt)
                    emit(f'{tag} ViewOut・PreUnload を始める' if view or onl else f'{tag} （戻す表示と OnLoaded は無い）', f)
            elif pc == 'pu':
                def f(m, g=g):
                    h = hook.get((g, 'pu'))
                    if h and h[0] == 'remove':     # 片付けの hook の中から、別の個体を外す（await しない）
                        remove(m, h[1])
                    m.set(g, pc='b1', view=False, onl=False)
                emit(f'{tag} PreUnload が戻る', f)
            elif pc == 'b1':                  # 待ち合わせ 1: 閉鎖の、根を除く全員の PreUnload が済むまで、誰も実体を返さない（根は子の終わりの後に 1 人で進む）
                members = [x for x in range(sc.n) if x != g and x != clo and gens0[x][CLO] == clo]
                others = [c for c in kids[g] if gens0[c][CLO] != clo and gens0[c][PC] not in ('absent', 'end')]
                ok1 = all(gens0[x][PC] in PAST_PREUNLOAD for x in members) or mut == 'no_barrier1'
                if ok1 and not others:
                    def f(m, g=g, si=si, clo=clo):
                        for x in range(sc.n):
                            if x != clo and m.g[x][CLO] == clo and (m.g[x][VIEW] or m.g[x][ONL]) and m.g[x][PC] != 'end':
                                raise Violation(f'兄弟の PreUnload の前に実体を返した: {tag} が {G[x][0]}#{x} より先')
                        st, who, live = m.s[si]
                        if who == g and live:             # 借りた枠を返す。読込の途中でも返せる（枠が読み終えてから外す）
                            m.s[si] = ('U' if st == 'P' else st, g, False)
                            m.set(g, pc='ue', ent=False)
                        else:
                            m.set(g, pc='b2')
                    loan = slots0[si][1] == g and slots0[si][2]
                    emit(f'{tag} 実体を返す' if ent else f'{tag} 読込中の枠を返す' if loan else f'{tag} （返す実体は無い）', f)
            elif pc == 'ue':                  # 借りた実体は、無くなるまで待つ（今その名前の枠に居る次の世代は待たない）
                if slots0[si][1] != g:
                    emit(f'{tag} 実体が無くなった', lambda m, g=g: m.set(g, pc='b2'))
            if mut == 'ia_outside_closure' and kind == 'IA' and not closed and ready and gens0[par][CLO] is not None:
                emit(f'{tag} 親の片付けが、ロードの済んだ子を引き取る', lambda m, g=g: close(m, g))
            elif pc == 'b2':                  # 待ち合わせ 2
                members = [x for x in range(sc.n) if x != g and x != clo and gens0[x][CLO] == clo]
                if all(gens0[x][PC] in PAST_UNLOAD for x in members):
                    if pre:
                        emit(f'{tag} AfterUnload を始める', lambda m, g=g: m.set(g, pc='ua'))
                    else:
                        emit(f'{tag} （PreLoad は始めていない）', lambda m, g=g: m.set(g, pc='uend'))
            elif pc == 'ua':
                emit(f'{tag} AfterUnload が戻る', lambda m, g=g: m.set(g, pc='uend', pre=False))
            elif pc == 'uend':                # 子が全部終わってから終わる
                if all(gens0[c][PC] in ('absent', 'end') for c in kids[g]) or mut == 'no_wait_kids':
                    def f(m, g=g):
                        t = m.g[g]
                        if t[PRE] or t[ENT] or t[ONL] or t[VIEW]:
                            raise Violation(f'戻していない段を残して終わった: {tag} {t}')
                        for c in kids[g]:
                            if m.g[c][PC] not in ('absent', 'end'):
                                raise Violation(f'子が親より長く残った: {G[c][0]}#{c} > {tag}')
                        m.set(g, pc='end')
                    emit(f'{tag} 終わり', f)
        return out

    return initial, successors


def _first(sc):
    return _machine(sc)[0]()


def _succ(sc, S):
    return _machine(sc)[1](S)


def explore(sc):
    G = sc.gens
    initial, successors = _machine(sc)
    s0 = initial()
    seen = {s0: None}
    queue = deque([s0])
    stuck, violations = [], {}
    coord = set()
    while queue:
        S = queue.popleft()
        try:
            succ = successors(S)
        except Violation as v:
            violations.setdefault(str(v), S)
            continue
        gens, slots, ops, _, _ = S
        for g in range(sc.n):
            if gens[g][PC] not in ('absent', 'end'):
                c = gens[g][CLO]
                coord.add((g, None if c is None else ('self' if c == g else c), gens[g][OWN]))
        if not [x for x in succ if not x[2]]:      # 内部の遷移が無い = 落ち着いた状態。全部が片付いているか
            bad = []
            for g in range(sc.n):
                pc, clo, pre, ent, onl, view, ready, body, _, _ = gens[g]
                if pc in ('absent', 'end'):
                    if body in (1, 2, 4):
                        bad.append(f'{G[g][0]}#{g} の OnStabled が戻らない')
                    continue
                if not (clo is None and ready and pc == 'live'):
                    if not (clo is None and pc == 'queue' and G[g][2] == 'OD' and gens[G[g][1]][CLO] is None):
                        bad.append(f'{G[g][0]}#{g} が {pc} で止まった')
            bad += [f'枠 {sc.names[i]} が {st} で止まった' for i, (st, who, live) in enumerate(slots) if st in ('L', 'U') or not live and st == 'P']
            bad += [f'要求 {i} が決着しない' for i in sc.reqs if ops[i] == 1 and not any(
                gens[g][PC] == 'queue' for g in [sc.ops[i][1]])]
            if bad:
                stuck.append((S, bad))
        for label, T, _ in succ:
            if T not in seen:
                seen[T] = (S, label)
                queue.append(T)
    return seen, stuck, violations, coord


def path(seen, S):
    out = []
    while seen[S]:
        S, label = seen[S]
        out.append(label)
    return out[::-1]


# ── 場面 ─────────────────────────────────────────────────────────────
TREE = [('Session', None, 'root'), ('Season', 0, 'OD'), ('Lighting', 1, 'NA'), ('Cell', 1, 'OD'), ('Env', 3, 'OD')]
DEEP = [('P', None, 'root'), ('A', 0, 'IA'), ('M', 0, 'IA'), ('L', 2, 'IA')]
FLOW = [('Main', None, 'root'), ('InGame', 0, 'OD'), ('HUD', 1, 'NA'), ('Result', 1, 'OD'), ('Title', 0, 'OD')]


def scenarios():
    S = Scenario
    yield S('streaming: 季節の下でセルと環境を出し、どの時点でも外す・取り下げる',
            TREE, [('add', 1), ('add', 3), ('add', 4), ('remove', 3), ('remove', 4), ('withdraw', 1), ('remove', 1)],
            init=[0], faults=1)
    yield S('streaming: 同じ名前のセルを外して、すぐ求め直す（次の世代）。読込と解放の失敗つき',
            [('Session', None, 'root'), ('Cell', 0, 'OD'), ('Cell', 0, 'OD'), ('Env', 1, 'OD'), ('Env', 2, 'OD')],
            [('add', 1), ('add', 3), ('remove', 1), ('add', 2), ('add', 4), ('remove', 2), ('withdraw', 3)],
            init=[0], faults=1, io_faults=2)
    yield S('遷移: Result が OnStabled の中で祖先 InGame の撤去を await し、Title が後から来る',
            FLOW, [('add', 1), ('add', 3), ('add', 4), ('remove', 3)], init=[0], faults=1, io_faults=1,
            hooks={(3, 'body'): ('await_remove', 1)})
    yield S('遷移: hook の中から自分を外す（OnLoaded の中、OnStabled の中）、片付けの中から他を外す',
            FLOW, [('add', 1), ('add', 3), ('add', 4), ('join', 3), ('remove', 1)], init=[0], faults=1,
            hooks={(3, 'onl'): ('remove_self',), (4, 'body'): ('remove_self',), (2, 'pu'): ('remove', 4)})
    yield S('失敗の回収: NecessaryAlways が 2 段。失敗 2 回、要求の合流と取り下げ',
            [('Root', None, 'root'), ('Mid', 0, 'NA'), ('Leaf', 1, 'NA'), ('Side', 0, 'OD')],
            [('add', 0), ('join', 0), ('withdraw', 0), ('withdraw', 1), ('add', 3), ('remove', 0)], faults=2)
    yield S('失敗の回収: IncrementalAlways の子の失敗と撤去は、親に作用しない',
            [('Root', None, 'root'), ('Bg', 0, 'IA'), ('Side', 0, 'OD')],
            [('add', 0), ('add', 2), ('remove', 1), ('remove', 0)], faults=2, io_faults=1)
    yield S('失敗の回収: 名前だけの Add が作った祖先は、要求が失敗・取り下げで消えたら残らない',
            [('A', None, 'root'), ('B', 0, 'OD'), ('C', 1, 'OD'), ('N', 2, 'NA')],
            [('add', 2), ('withdraw', 0), ('join', 1), ('withdraw', 2)], faults=2, io_faults=1)
    yield S('親の撤去: 子がどの段に居ても部分木が閉じる。先に始まった子の撤去とも重なる（hook の失敗つき）',
            TREE, [('add', 1), ('add', 3), ('add', 4), ('remove', 3), ('remove', 1)], init=[0], faults=1)
    yield S('親の撤去: 同じ形で、読込と解放の失敗つき',
            TREE, [('add', 1), ('add', 3), ('add', 4), ('remove', 3), ('remove', 1)], init=[0], faults=0, io_faults=1)
    yield S('親の撤去: 同名の次の世代の親と、その下の子',
            [('Session', None, 'root'), ('Season', 0, 'OD'), ('Lighting', 1, 'NA'), ('Season', 0, 'OD'), ('Lighting', 3, 'NA'), ('Cell', 3, 'OD')],
            [('add', 1), ('remove', 1), ('add', 3), ('add', 5), ('remove', 3), ('remove', 2)], init=[0], faults=1, io_faults=1)
    yield S('同名: Result の形（OnStabled の中で祖先の撤去を await）と、撤去中に来た同じ名前の次の世代',
            [('P', None, 'root'), ('C', 0, 'OD'), ('P', None, 'root'), ('C', 2, 'OD')],
            [('add', 1), ('add', 2), ('add', 3), ('remove', 2)], init=[0], faults=1, io_faults=1,
            hooks={(1, 'body'): ('await_remove', 0)})
    yield S('同名: 3 世代。前の世代が PreLoad の途中でも、次の次の世代は重ならない',
            [('X', None, 'root')] * 3,
            [('add', 0), ('remove', 0), ('add', 1), ('remove', 1), ('add', 2), ('remove', 2), ('withdraw', 4)], faults=1, io_faults=1)
    yield S('NecessaryAlways の子が、hook の中から自分を外す・外から外される（親の Ready の後に効く）',
            [('P', None, 'root'), ('N', 0, 'NA'), ('M', 0, 'NA')],
            [('add', 0), ('remove', 2), ('remove', 0), ('withdraw', 0)], faults=1,
            hooks={(1, 'onl'): ('remove_self',)})
    yield S('OnDemand の子は、親の OnStabled の途中でも始まる（親が後から失敗・撤去されても閉じる）',
            [('Session', None, 'root'), ('Season', 0, 'OD'), ('Lighting', 1, 'NA'), ('Cell', 1, 'OD')],
            [('add', 0), ('add', 1), ('add', 3), ('remove', 0), ('withdraw', 0)], faults=2)


    yield S('PR 309 の外部レビューの反例 1: IncrementalAlways の子が OnStabled の中で、Ready の前の親の撤去を await する',
            [('P', None, 'root'), ('N', 0, 'NA'), ('I', 0, 'IA')],
            [('add', 0), ('remove', 0), ('withdraw', 0)], faults=1, io_faults=1,
            hooks={(2, 'body'): ('await_remove', 0)})
    yield S('第 1 段の継ぎ目: NecessaryAlways の子が OnStabled の中で、Ready の前の親の撤去を await する',
            [('P', None, 'root'), ('N', 0, 'NA'), ('M', 0, 'NA')],
            [('add', 0), ('remove', 0), ('withdraw', 0)], faults=1, io_faults=1,
            hooks={(1, 'body'): ('await_remove', 0)})
    yield S('組み合わせ: 需要の取り下げと、同じ名前の次の世代',
            [('A', None, 'root'), ('C', 0, 'OD'), ('C', 0, 'OD'), ('N', 2, 'NA')],
            [('add', 1), ('withdraw', 0), ('remove', 1), ('add', 2), ('withdraw', 3), ('join', 2)], faults=1, io_faults=1)
    yield S('組み合わせ: IncrementalAlways の子と、同じ名前の次の世代',
            [('P', None, 'root'), ('I', 0, 'IA'), ('P', None, 'root'), ('I', 2, 'IA')],
            [('add', 0), ('remove', 0), ('add', 2), ('remove', 2)], faults=1, io_faults=1, hooks={(1, 'body'): ('await_remove', 0)})
    yield S('組み合わせ: NecessaryAlways の子への遅らせた Remove と、解放の失敗',
            [('P', None, 'root'), ('N', 0, 'NA'), ('K', 0, 'OD')],
            [('add', 0), ('remove', 1), ('add', 2), ('remove', 0)], faults=1, io_faults=2, hooks={(2, 'pu'): ('remove', 1)})
    yield S('組み合わせ: 親の OnStabled の途中で始まった OnDemand の子が、親の撤去を await する',
            [('S', None, 'root'), ('C', 0, 'OD'), ('D', 1, 'OD')],
            [('add', 0), ('add', 1), ('add', 2), ('withdraw', 0)], faults=1, io_faults=1, hooks={(1, 'body'): ('await_remove', 0)})
    yield S('組み合わせ: 親の OnStabled が、途中で始まった OnDemand の子の撤去を await する',
            [('S', None, 'root'), ('C', 0, 'OD'), ('D', 1, 'OD')],
            [('add', 0), ('add', 1), ('add', 2), ('remove', 0)], faults=1, io_faults=1, hooks={(0, 'body'): ('await_remove', 1)})
    yield S('親子 2 個: 親を外す。子が終わってから、親が片付けを始める',
            [('P', None, 'root'), ('C', 0, 'OD')], [('add', 0), ('add', 1), ('remove', 0), ('withdraw', 1)], faults=1, io_faults=1)
    yield S('await してよい完了: NecessaryAlways が 2 段の時、孫が OnStabled の中で根の撤去を await する',
            [('P', None, 'root'), ('N', 0, 'NA'), ('M', 1, 'NA')], [('add', 0), ('remove', 0)], faults=1,
            hooks={(2, 'body'): ('await_remove', 0)})
    yield S('await してよい完了: NecessaryAlways の個体の OnDemand の子が、その個体の撤去を await する（親の Ready の後に効いて、戻る）',
            [('P', None, 'root'), ('N', 0, 'NA'), ('C', 1, 'OD')], [('add', 0), ('add', 2), ('remove', 0)], faults=1,
            hooks={(2, 'body'): ('await_remove', 1)})
    yield S('await してよい完了: NecessaryAlways の個体の IncrementalAlways の子が、その個体の撤去を await する',
            [('P', None, 'root'), ('N', 0, 'NA'), ('I', 1, 'IA')], [('add', 0), ('remove', 0)], faults=1,
            hooks={(2, 'body'): ('await_remove', 1)})
    yield S('await してよい完了: 根が OnStabled の中で、自分の撤去を await する',
            [('P', None, 'root'), ('N', 0, 'NA')], [('add', 0)], faults=1, hooks={(0, 'body'): ('await_remove', 0)})
    yield S('PR 309 の外部レビューの反例 2・3: Ready の前の親を外す。撤去中の子、Ready の枝、深い枝が重なる',
            DEEP, [('add', 0), ('remove', 1), ('remove', 0)], faults=0)


def big_scenarios():
    """同じ形に、失敗と操作を足した大きい場面。"""
    S = Scenario
    yield S('親の撤去: 祖先の撤去も重ねる（hook の失敗つき）',
            TREE, [('add', 1), ('add', 3), ('add', 4), ('remove', 3), ('remove', 1), ('remove', 0)], init=[0], faults=1)
    yield S('PR 309 の外部レビューの反例 2・3 に、hook の失敗を足す', DEEP, [('add', 0), ('remove', 1), ('remove', 0)], faults=1)
    yield S('PR 309 の外部レビューの反例 2・3 に、読込と解放の失敗を足す', DEEP, [('add', 0), ('remove', 1), ('remove', 0)], faults=0, io_faults=1)


def forbidden():
    """await してはいけない完了（§05 §5.14 の「自分の Ready に依存する完了」）。契約のとおり止まる事を確かめる。
    親の Ready の前の NecessaryAlways の個体の撤去は、親の Ready まで遅れる。その個体と、NecessaryAlways だけで
    繋がる子孫は、Ready がその親の Ready の手前に在るので、OnStabled の中でその撤去の完了を待つと輪になる。"""
    S = Scenario
    yield S('NecessaryAlways が 2 段の時、孫が OnStabled の中で直親（NecessaryAlways）の撤去を await する',
            [('P', None, 'root'), ('N', 0, 'NA'), ('M', 1, 'NA')], [('add', 0)], faults=0,
            hooks={(2, 'body'): ('await_remove', 1)})
    yield S('親の Ready の前の NecessaryAlways の個体が、OnStabled の中で自分の撤去を await する',
            [('P', None, 'root'), ('N', 0, 'NA')], [('add', 0)], faults=0, hooks={(1, 'body'): ('await_remove', 1)})


def mutations():
    """検査の検査: 規則を 1 つ壊すと、検査がそれを捕まえる事。"""
    S = Scenario
    yield S('戻しが OnStabled の戻りを待つ', FLOW[:4], [('add', 1), ('add', 3)], init=[0], faults=0,
            hooks={(3, 'body'): ('await_remove', 1)}, mutate='wait_body')
    yield S('待ち合わせ 1 を外す', TREE, [('add', 1), ('add', 3), ('add', 4), ('remove', 1)], init=[0], faults=0, mutate='no_barrier1')
    yield S('親が子の終わりを待たずに終わる', TREE, [('add', 1), ('add', 3), ('add', 4), ('remove', 1)], init=[0], faults=0, mutate='no_wait_kids')
    yield S('NecessaryAlways の子の失敗を親へ伝えない', TREE, [('add', 1)], init=[0], faults=1, mutate='na_fail_stays')
    yield S('NecessaryAlways の子への Remove を、親の Ready を待たずに効かせる', TREE, [('add', 1), ('remove', 2)], init=[0], faults=0, mutate='allow_na_remove')
    yield S('Remove の await が、今その名前の枠に居る次の世代まで待つ（PR 310 の初版の誤り）',
            [('P', None, 'root'), ('C', 0, 'OD'), ('P', None, 'root')], [('add', 1), ('add', 2)], init=[0], faults=0,
            hooks={(1, 'body'): ('await_remove', 0)}, mutate='wait_current_slot')
    yield S('同じ名前の直前の世代だけを待つ（PR 310 の初版の誤り）',
            [('X', None, 'root')] * 3, [('add', 0), ('remove', 0), ('add', 1), ('remove', 1), ('add', 2)], faults=0, mutate='only_prev')
    yield S('親の閉じを IncrementalAlways の子へ届けず、親の片付けが子のロードの完了を待つ（PR 309 のスパイクの形）',
            [('P', None, 'root'), ('N', 0, 'NA'), ('I', 0, 'IA')], [('add', 0)], faults=0,
            hooks={(2, 'body'): ('await_remove', 0)}, mutate='ia_outside_closure')
    yield S('失敗で閉じた個体の要求を「外された」で決着させる（C4 を落とす）',
            [('Root', None, 'root'), ('Mid', 0, 'NA')], [('add', 0), ('join', 0)], faults=1, mutate='fail_as_removed')
    yield S('第 1 段の継ぎ目: 戻しが、登りの手順の完了（子の OnStabled の戻り）を待つ',
            [('P', None, 'root'), ('N', 0, 'NA')], [('add', 0)], faults=0,
            hooks={(1, 'body'): ('await_remove', 0)}, mutate='seam_waits_flight')
    yield S('第 1 段の継ぎ目: 登りが hook の戻りで「閉じた」を読まずに、次の hook を呼ぶ',
            TREE, [('add', 1), ('remove', 1)], init=[0], faults=0, mutate='no_boundary_read')
    yield S('閉鎖の根が、子の終わりを待たずに片付けを始める',
            [('P', None, 'root'), ('C', 0, 'OD')], [('add', 0), ('add', 1), ('remove', 0)], faults=0, mutate='root_first')
    yield S('需要が無くなっても閉じない', [('A', None, 'root'), ('B', 0, 'OD'), ('C', 1, 'OD'), ('N', 2, 'NA')],
            [('add', 2), ('withdraw', 0)], faults=0, mutate='no_demand')


def report(sc):
    seen, stuck, viol, coord = explore(sc)
    print(f'{sc.title}\n   状態 {len(seen):,}  止まる状態 {len(stuck)}  違反 {len(viol)}')
    if stuck:
        S, bad = min(stuck, key=lambda b: len(path(seen, b[0])))
        print('   最短の停止:', ' → '.join(path(seen, S)), '|', '; '.join(bad))
    for v, S in viol.items():
        print('   違反:', v, '|', ' → '.join(path(seen, S)))
    return len(seen), len(stuck), len(viol)


# ── 4 つの使い手の、hook の順（1 本ずつ） ─────────────────────────────
def follow(sc, script):
    """script の語を順に含む遷移を選んで進み、残りは内部の遷移を名前順に最後まで進める。"""
    S = _first(sc)
    lines = []
    for want in script:
        succ = _succ(sc, S)
        hit = [x for x in succ if want in x[0]]
        if not hit:
            raise SystemExit(f'場面「{sc.title}」で「{want}」が選べない。選べるのは: ' + ' / '.join(x[0] for x in succ))
        lines.append(hit[0][0])
        S = hit[0][1]
    while True:
        succ = [x for x in _succ(sc, S) if not x[2]]
        if not succ:
            break
        succ.sort(key=lambda x: x[0].startswith('['))     # 個体の手順を先に、枠を後に進める
        lines.append(succ[0][0])
        S = succ[0][1]
    return lines


TRACES = [
    ('streaming: ロード中のセルを外す。OnLoaded も OnStabled も呼ばれず、枠が読込を終えて外す',
     Scenario('', TREE, [('add', 1), ('add', 3), ('remove', 3)], init=[0], faults=0),
     ['Add(Season', 'Season#1 PreLoad を始める', 'Season#1 PreLoad が戻る', 'Season#1 枠を借りる', '[Season] 読込が済む', 'Season#1 実体',
      'Lighting#2 PreLoad を', 'Lighting#2 PreLoad が', 'Lighting#2 枠', '[Lighting] 読込', 'Lighting#2 実体', 'Lighting#2 OnLoaded を',
      'Lighting#2 OnLoaded が', 'Lighting#2 ViewIn', 'Lighting#2 OnStabled が戻る', 'Season#1 OnLoaded を', 'Season#1 OnLoaded が',
      'Season#1 ViewIn', 'Season#1 OnStabled が戻る', 'Add(Cell', 'Cell#3 PreLoad を始める', 'Cell#3 PreLoad が戻る', 'Cell#3 枠を借りる',
      'Remove(Cell']),
    ('遷移: Result が OnStabled の中で祖先 InGame を外す遷移を await する',
     Scenario('', FLOW[:4], [('add', 1), ('add', 3)], init=[0], faults=0, hooks={(3, 'body'): ('await_remove', 1)}),
     ['Add(InGame', 'InGame#1 PreLoad を', 'InGame#1 PreLoad が', 'InGame#1 枠', '[InGame] 読込', 'InGame#1 実体', 'HUD#2 PreLoad を',
      'HUD#2 PreLoad が', 'HUD#2 枠', '[HUD] 読込', 'HUD#2 実体', 'HUD#2 OnLoaded を', 'HUD#2 OnLoaded が', 'HUD#2 ViewIn',
      'HUD#2 OnStabled が戻る', 'InGame#1 OnLoaded を', 'InGame#1 OnLoaded が', 'InGame#1 ViewIn', 'InGame#1 OnStabled が戻る',
      'Add(Result', 'Result#3 PreLoad を', 'Result#3 PreLoad が', 'Result#3 枠', '[Result] 読込', 'Result#3 実体', 'Result#3 OnLoaded を',
      'Result#3 OnLoaded が', 'Result#3 ViewIn', 'await']),
    ('失敗の回収: NecessaryAlways の子の OnLoaded が投げる。親が同じ戻しで終わり、Ready の祖先は残る',
     Scenario('', [('A', None, 'root'), ('B', 0, 'OD'), ('N', 1, 'NA')], [('add', 1)], faults=1),
     ['Add(B', 'A#0 PreLoad を', 'A#0 PreLoad が', 'A#0 枠', '[A] 読込', 'A#0 実体', 'A#0 OnLoaded を', 'A#0 OnLoaded が戻る', 'A#0 ViewIn が戻る',
      'A#0 OnStabled が戻る', 'B#1 PreLoad を', 'B#1 PreLoad が戻る', 'B#1 枠', '[B] 読込', 'B#1 実体', 'N#2 PreLoad を', 'N#2 PreLoad が戻る',
      'N#2 枠', '[N] 読込', 'N#2 実体', 'N#2 OnLoaded を', 'N#2 OnLoaded が投げる']),
    ('親の撤去: 季節を外す。Ready の子と、OnLoaded の途中の子が 1 つの閉鎖で戻る',
     Scenario('', TREE, [('add', 1), ('add', 3), ('remove', 1)], init=[0], faults=0),
     ['Add(Cell', 'Season#1 PreLoad を', 'Season#1 PreLoad が', 'Season#1 枠', '[Season] 読込', 'Season#1 実体', 'Lighting#2 PreLoad を',
      'Lighting#2 PreLoad が', 'Lighting#2 枠', '[Lighting] 読込', 'Lighting#2 実体', 'Lighting#2 OnLoaded を', 'Lighting#2 OnLoaded が',
      'Lighting#2 ViewIn', 'Lighting#2 OnStabled が戻る', 'Season#1 OnLoaded を', 'Season#1 OnLoaded が', 'Season#1 ViewIn',
      'Season#1 OnStabled が戻る', 'Cell#3 PreLoad を', 'Cell#3 PreLoad が', 'Cell#3 枠', '[Cell] 読込', 'Cell#3 実体', 'Cell#3 OnLoaded を',
      'Remove(Season']),
]


if __name__ == '__main__':
    if len(sys.argv) > 1 and sys.argv[1] == 'trace':
        for title, sc, script in TRACES:
            lines = follow(sc, script)
            start = len(script) - 1
            print(f'■ {title}\n   （前略） ' + ' → '.join(lines[start:]) + '\n')
        sys.exit(0)
    total = [0, 0, 0]
    print('== 設計の規則 ==')
    for sc in (list(scenarios()) + list(big_scenarios()) if sys.argv[1:] == ['full'] else scenarios()):
        r = report(sc)
        total = [a + b for a, b in zip(total, r)]
    print(f'合計: 状態 {total[0]:,}  止まる状態 {total[1]}  違反 {total[2]}')
    print('\n== await してはいけない完了（契約のとおり止まる。止まる状態が出るのが正しい） ==')
    for sc in forbidden():
        report(sc)
    print('\n== 検査の検査（規則を 1 つ壊す。止まる状態か違反が出れば、検査は働いている） ==')
    for sc in mutations():
        report(sc)
