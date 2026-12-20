#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Scene の寿命の中核（提案設計）の実行可能なモデルと、明示状態の全探索。

設計文書: docs/handoff/SCENE_SYSTEM_ARCHITECTURE_STUDY.md
使い方:   python scene_kernel_model.py --all          （全シナリオ + hook の待ちの地図 + 変異）
          python scene_kernel_model.py --scenario single --mutation slot_leak_on_fail --trace

モデルが表す物:
  - 個体 = 対になった段の stack の位置 (depth, dir, 進行中の段)。撤去は「完了した前進の逆順」の 1 本。
  - 入力は単調な事実（closed とその理由、遅らせた Remove）だけ。効果は再入しない pump が出す。
  - 始めた段は捨てない（完了を待ってから下りる）。OnStabled だけは切り離された hook。
  - 親子は局所の guard。撤去は「退場（論理）」と「解放（物理）」の 2 巡。
  - 名前の枠（slot）が同じ名前の排他と隔離を持つ。
  - pump は、閉じる規則（事実）を不動点まで適用してから、進める規則を 1 歩だけ適用する。これを繰り返す。
検査は 2 種類: 状態の検査（S・C・L。規則どうしが矛盾しないか）と、契約の例（入力列 → 期待する観測。
今の製品の test・仕様と同じ結果か）。
環境（非決定）: Add / Remove / 取り下げ / Dispose、各段の完了（成功・失敗・取消）、解放の失敗。
外部の code（hook・I/O）には「始めた段はいつか完了する」だけを仮定する。
"""
from __future__ import annotations

import argparse
import sys
import time
from collections import deque

# ── 個体の欄 ──────────────────────────────────────────────────────────────
(NAME, PAR, AUTO, DEPTH, DIR, FL, CREQ, CLOSED, CROOT, STAB, READY, END, SUBF,
 ENT, RET, PHX, AW, AWS, HOLDS, PEND, REMW, WANT, OUT, RELF, OUTC) = range(25)
NF = 25

# 段（depth = 入った段の数。段 k は depth k → k+1 で入り、k+1 → k で出る）
SLOT, SCOPE, PRE, PHYS, KIDS, LOGIC = range(6)
DMAX = 6
STAGE_NAMES = ["SLOT", "SCOPE", "PRE", "PHYS", "KIDS", "LOGIC"]

# 進行中の段
F_NONE, E_PRE, E_PHYS, E_LOGIC, X_LOGIC, X_PHYS, X_PRE, X_SCOPE = range(8)
FL_NAMES = ["-", "E:PreLoad", "E:PhysLoad", "E:Logic", "X:Retire", "X:PhysUnload", "X:Finalize", "X:ReleaseScope"]
USER_LOGICAL = (E_PRE, E_LOGIC, X_LOGIC)  # 親の退場が待つ、子の利用者 hook

# closed の理由 / 終わりの理由
C_NONE, C_REMOVED, C_PARENT, C_WITHDRAWN, C_FAILED = range(5)
END_NONE, END_REMOVED, END_PARENT, END_WITHDRAWN, END_FAILED, END_RELFAILED, END_DISPOSED = range(7)

# 名前の枠
S_FREE, S_HELD, S_POISON, S_HELD_RECLAIM, S_RECLAIM = range(5)

# 予算
B_ADD, B_REMOVE, B_WITHDRAW, B_FAIL, B_RELFAIL, B_DISPOSE = range(6)

# 撤去の順: root_last = 今の契約。子孫は 3 相（全員の退場 → 全員の unload → 全員の後始末）、
#                       閉鎖の根は、子孫が全部終わってから 1 人で片付ける
#           uniform   = 一様な入れ子の 2 巡（根も含めて全員の退場 → 深い方から、子が終わってから親の解放）
ORDERS = ("root_last", "uniform")

MUTATIONS = {
    "abandon_inflight": "閉じた時に進行中の物理ロードを待たずに下りる（始めた段を捨てる）",
    "parent_phys_no_wait_children": "子の終わりを待たずに親の物理の解放を始める",
    "no_cohort_gate": "同じ撤去の仲間の退場を待たずに物理の解放を始める（2 巡の関門を外す）",
    "forward_when_closing": "閉じた個体を Ready まで前進させてから外す（現行の保留の形）",
    "slot_leak_on_fail": "前進の失敗で、枠を返さずに終わる",
    "slot_no_exclusion": "枠が塞がっていても取る",
    "req_child_fail_ignored": "必須の子の失敗を親が無視して進む",
    "exit_failed_stage": "失敗した段（実体のロード・論理）を入った物として扱い、その出口を走らせる",
    "late_stabled_ready": "閉じた後に戻った OnStabled で Ready を立てる",
    "dispose_keeps_inflight": "Dispose の後も段の完了を処理する",
    "poison_ignored": "隔離した枠を取る",
    "retire_no_wait_children": "子孫が静かになるのを待たずに論理の退場を始める",
    "close_not_propagated": "close を子孫へ伝えない",
    "removal_settles_at_retire": "Remove の結果を、終わりではなく退場で確定する",
    "root_retires_early": "閉鎖の根が、子孫の終わりを待たずに退場を始める（root_last の順を破る）",
    "no_withdraw_close": "需要が無くなっても閉じない",
    "failure_settles_as_removed": "失敗で閉じた個体の要求を「外された」で決着させる",
    "required_remove_immediate": "必須の子への Remove を、親の Ready を待たずにすぐ効かせる",
    "unwind_waits_stabled": "戻しが OnStabled の戻りを待つ",
    "relfail_ends_before_children": "実体の解放に失敗した個体を、子の終わりを待たずに終わらせる",
    "after_unload_no_wait_cohort": "仲間の実体が外れるのを待たずに後始末の hook を始める（3 相目の関門を外す）",
    "slot_not_fifo": "名前の枠を世代の順に渡さない（待っている世代のどれが取ってもよい）",
    "deferred_remove_any_order": "遅らせた Remove を、祖先のそれより先に効かせてよい",
    # ── PR #315 のレビュー（対象 5296d27a）で見つかった誤りを、変異として残した物 ──
    "pump_interleaved": "閉じる規則と進める規則を、個体を見る順のまま混ぜて適用し、子を 1 つずつ作る（直す前の pump）",
    "pump_no_rescan": "pump が 1 巡で打ち切る（1 件進んだ後に見直さない）",
    "preload_cancel_skips_finalize": "PreLoad が失敗・取消で戻った時に、後始末（OnAfterUnLoaded と asset の解放）を飛ばす",
    "add_settles_at_close": "Add の結果を、個体の終わりではなく、閉じた時に渡す",
    "drop_cleanup_failure": "解放の失敗で終わった個体の要求へ、解放の例外を載せない",
    "demand_before_required_failure": "必須の子の失敗を親へ伝える前に、需要を見直す（親が「取り下げ」で閉じる）",
    "join_by_name_only": "Add が、親の個体を照合せずに名前だけで合流する",
    "phys_waits_direct_children_only": "実体のロードの前に待つ PreLoad を、直接の子だけにする（孫以下を待たない）",
    "holds_capped_at_two": "同じ個体への要求を 2 件までしか数えない",
}


class Violation(Exception):
    pass


class Prune(Exception):
    """世代の上限に当たった枝（探索の範囲の外）。"""


class Config:
    def __init__(self, name, defs, budgets, max_gen, addable=None, removable=None,
                 hook_await=None, detach=(), note=""):
        self.name = name
        self.names = list(defs.keys())
        self.idx = {n: k for k, n in enumerate(self.names)}
        self.parent = [(-1 if defs[n][0] is None else self.idx[defs[n][0]]) for n in self.names]
        self.kind = [defs[n][1] for n in self.names]  # 'root' | 'req' | 'inc' | 'dem'
        rng = range(len(self.names))
        self.req_children = [[c for c in rng if self.parent[c] == k and self.kind[c] == "req"] for k in rng]
        self.auto_children = [[c for c in rng if self.parent[c] == k and self.kind[c] in ("req", "inc")] for k in rng]
        self.budgets = tuple(budgets)
        self.max_gen = [max_gen.get(n, 2) for n in self.names]
        self.addable = [self.idx[n] for n in (addable if addable is not None else self.names)]
        self.removable = set(self.idx[n] for n in (removable if removable is not None else self.names))
        # hook_await: {(name, code): 'self'|'parent'|'root'|('named', 名前)}。
        # code は E_PRE/E_LOGIC/X_LOGIC/X_PRE か 'S'（OnStabled）。
        self.hook_await = {(self.idx[n], code): (t if isinstance(t, str) else (t[0], self.idx[t[1]]))
                           for (n, code), t in (hook_await or {}).items()}
        self.detach = set(self.idx[n] for n in detach)
        self.note = note


_SHARED: dict = {}


class W:
    """遷移を計算する間の可変の写し。"""
    __slots__ = ("inst", "slot", "phys", "orph", "bud", "disposed")

    def __init__(self, state):
        insts, slot, phys, orph, bud, disposed = state
        self.inst = [list(m) for m in insts]
        self.slot = list(slot)
        self.phys = list(phys)
        self.orph = list(orph)
        self.bud = list(bud)
        self.disposed = disposed

    def freeze(self):
        share = _SHARED
        return (tuple(share.setdefault(t, t) for t in map(tuple, self.inst)), tuple(self.slot), tuple(self.phys),
                tuple(self.orph), tuple(self.bud), self.disposed)


class Model:
    def __init__(self, cfg: Config, mutation: str | None = None, order: str = "root_last", confluence: bool = True):
        if mutation is not None and mutation not in MUTATIONS:
            raise ValueError("unknown mutation: " + mutation)
        if order not in ORDERS:
            raise ValueError("unknown order: " + order)
        self.cfg = cfg
        self.mutation = mutation
        self.order = order
        self.confluence = confluence
        self.prunes = 0

    def mut(self, name):
        return self.mutation == name

    # ── 補助 ──────────────────────────────────────────────────────────────
    def initial(self):
        n = len(self.cfg.names)
        return ((), (S_FREE,) * n, (0,) * n, (0,) * n, self.cfg.budgets, 0)

    @staticmethod
    def children(w, i):
        return [j for j, x in enumerate(w.inst) if x[PAR] == i]

    def descendants(self, w, i):
        out, stack = [], [i]
        while stack:
            k = stack.pop()
            for j in self.children(w, k):
                out.append(j)
                stack.append(j)
        return out

    @staticmethod
    def quiet(x):
        """論理的に静か: 論理の段を出たか入っておらず、利用者の論理の hook が走っていない（終わった個体は静か）。"""
        return x[END] != 0 or (x[DEPTH] <= 5 and x[FL] not in USER_LOGICAL)

    @staticmethod
    def released(x):
        """実体が外れている: 終わったか、閉じていて、実体を持たず、実体の出し入れが進行中でない。"""
        return x[END] != 0 or x[RELF] != 0 or (
            x[CLOSED] != 0 and x[DEPTH] <= PHYS and x[FL] not in (E_PHYS, X_PHYS))

    def new_instance(self, w, name, parent, auto):
        if sum(1 for x in w.inst if x[NAME] == name) >= self.cfg.max_gen[name]:
            raise Prune()
        m = [0] * NF
        m[NAME], m[PAR], m[AUTO] = name, parent, auto
        w.inst.append(m)
        return len(w.inst) - 1

    def label_of(self, w, i):
        return self._lbl(w.inst, i)

    def _lbl(self, insts, i):
        m = insts[i]
        gen = sum(1 for k in range(i) if insts[k][NAME] == m[NAME])
        return "%s#%d" % (self.cfg.names[m[NAME]], gen)

    def blocked(self, w, i):
        """必須の子への Remove が遅れる条件: 必須だけで繋がる鎖の上に、Ready の前の親が居る。"""
        m = w.inst[i]
        if self.cfg.kind[m[NAME]] != "req" or m[PAR] < 0:
            return False
        p = w.inst[m[PAR]]
        if p[END] or p[CLOSED]:
            return False
        return (not p[READY]) or self.blocked(w, m[PAR])

    @staticmethod
    def ancestor_wants(w, i):
        k = w.inst[i][PAR]
        while k >= 0:
            a = w.inst[k]
            if a[WANT] and not a[CLOSED] and not a[END]:
                return True
            k = a[PAR]
        return False

    # ── 事実の書き込み（同期。外部の code を呼ばない） ─────────────────────
    def close(self, w, i, reason):
        m = w.inst[i]
        if m[END] or m[CLOSED]:
            return
        self._mark_closed(m, reason, i)
        if not self.mut("close_not_propagated"):
            for j in self.descendants(w, i):
                x = w.inst[j]
                if not x[END] and not x[CLOSED]:
                    self._mark_closed(x, C_PARENT, i)
        p = m[PAR]
        # 必須の子の失敗は、Ready の前の親の失敗。需要の見直しより先に伝える
        # （先に需要を見ると、子の失敗で最後の需要が消えた親が「取り下げ」で閉じてしまう）。
        if (reason == C_FAILED and p >= 0 and self.cfg.kind[m[NAME]] == "req"
                and not self.mut("req_child_fail_ignored") and not self.mut("demand_before_required_failure")):
            pm = w.inst[p]
            if not pm[END] and not pm[CLOSED] and not pm[READY]:
                self.close(w, p, C_FAILED)
                return
        # 閉じた個体は親の需要に数えない。需要が変わった時点（事実を書いた時）に親の系列を見直す。
        if p >= 0:
            self.eval_demand(w, p)

    def _mark_closed(self, m, reason, root):
        m[CLOSED] = reason
        m[CROOT] = root + 1
        m[HOLDS] = 0  # 閉じた個体は需要に数えない
        if m[PEND]:
            if self.mut("add_settles_at_close"):
                m[OUT] = reason
                m[PEND] = 0
            else:
                # 理由はここで決まる。結果を待ち手へ渡すのは個体の終わり（回収の中の解放の結果を載せるため）
                m[PEND] = 1
        if m[FL] == E_PRE:
            m[CREQ] = 1  # 取消できる段へ取消を頼む（完了は待つ）

    def api_remove(self, w, i):
        m = w.inst[i]
        if m[END]:
            return
        if not m[CLOSED] and self.blocked(w, i) and not self.mut("required_remove_immediate"):
            m[WANT] = 1  # 受理して、鎖の上の親の Ready の後に効かせる
        else:
            self.close(w, i, C_REMOVED)
        m[REMW] = 1

    def settle_removals(self, w, i):
        m = w.inst[i]
        if m[REMW]:
            if not m[END]:
                raise Violation("S11 Remove の結果が個体の終わりの前に確定した: " + self.label_of(w, i))
            m[REMW] = 0

    @staticmethod
    def canon_ended(m):
        """終わった個体は、名前・親・閉じた理由・要求の結果・終わりの理由・部分木の失敗だけを残す。"""
        for f in (AUTO, DEPTH, DIR, FL, CREQ, CROOT, STAB, READY, ENT, RET, PHX, AW, AWS, HOLDS, PEND, REMW, WANT,
                  RELF):
            m[f] = 0

    def end(self, w, i, reason):
        m = w.inst[i]
        for j in self.descendants(w, i):
            if not w.inst[j][END]:
                raise Violation("S2 個体が、終わっていない子孫を残して終わった: %s（子孫 %s）"
                                % (self.label_of(w, i), self.label_of(w, j)))
        m[END] = reason
        if m[PEND]:
            out = m[CLOSED]
            if out == C_FAILED and self.mut("failure_settles_as_removed"):
                out = C_REMOVED
            m[OUT] = out
            if reason == END_RELFAILED and not self.mut("drop_cleanup_failure"):
                m[OUTC] = 1  # 解放の例外を、Ready に達しなかった原因と一緒に返す
            m[PEND] = 0
        if reason != END_RELFAILED and m[ENT]:
            raise Violation("S21 出口の要る段を残して終わった（%s）: %s" % (
                "・".join(STAGE_NAMES[k] for k in range(DMAX) if (m[ENT] >> k) & 1), self.label_of(w, i)))
        if reason == END_RELFAILED:
            m[SUBF] = 1
        if m[SUBF] and m[PAR] >= 0:
            w.inst[m[PAR]][SUBF] = 1
        self.settle_removals(w, i)
        self.canon_ended(m)

    def has_demand(self, w, i):
        m = w.inst[i]
        if m[HOLDS] > 0:
            return True
        for j in self.children(w, i):
            x = w.inst[j]
            if not x[END] and not x[CLOSED] and self.has_demand(w, j):
                return True
        return False

    def eval_demand(self, w, i):
        """需要は局所の数。Ready の前・定義の持ち物でない個体は、需要が 0 なら closed(Withdrawn) を入れる。"""
        if self.mut("no_withdraw_close"):
            return
        k = i
        while k >= 0:
            m = w.inst[k]
            if (not m[AUTO] and not m[READY] and not m[CLOSED] and not m[END]
                    and not self.has_demand(w, k)):
                self.close(w, k, C_WITHDRAWN)
            k = m[PAR]

    def assert_forward_allowed(self, w, i, what):
        if w.inst[i][CLOSED]:
            raise Violation("S5 閉じた個体が前進した（%s）: %s" % (what, self.label_of(w, i)))

    def start_hook_await(self, w, i, code, field):
        """hook が撤去を出して、その終わりを hook の中で await する（シナリオの設定がある時だけ）。"""
        m = w.inst[i]
        rel = self.cfg.hook_await.get((m[NAME], code))
        if rel is None:
            return
        t = i
        if isinstance(rel, tuple):
            xs = [j for j, x in enumerate(w.inst) if x[NAME] == rel[1] and not x[END]]
            if not xs:
                return
            t = xs[-1]
        elif rel == "parent":
            t = m[PAR] if m[PAR] >= 0 else i
        elif rel == "root":
            while w.inst[t][PAR] >= 0:
                t = w.inst[t][PAR]
        self.api_remove(w, t)
        m[field] = t + 1

    def required_ok(self, w, i, c):
        return any(x[NAME] == c and x[PAR] == i and x[READY] and not x[CLOSED] for x in w.inst)

    def subtree_preloaded(self, w, i, direct_only=False):
        """定義の持ち物の子孫（必須・逐次。孫以下を含む）の PreLoad が全部済んでいるか。閉じた子・終わった子は待たない。"""
        for c in self.cfg.auto_children[w.inst[i][NAME]]:
            ok = False
            for j, x in enumerate(w.inst):
                if x[NAME] != c or x[PAR] != i:
                    continue
                if x[CLOSED] or x[END] or (x[DEPTH] >= PHYS and (direct_only or self.subtree_preloaded(w, j))):
                    ok = True
                    break
            if not ok:
                return False
        return True

    @staticmethod
    def canon(w):
        """個体の番号（作った順）に依らない形。個体は (名前, その名前の中の世代) で指す。"""
        keys, seen = [], {}
        for m in w.inst:
            g = seen.get(m[NAME], 0)
            seen[m[NAME]] = g + 1
            keys.append((m[NAME], g))
        rows = []
        for k, m in zip(keys, w.inst):
            row = list(m)
            row[PAR] = keys[m[PAR]] if m[PAR] >= 0 else None
            for f in (CROOT, AW, AWS):
                row[f] = keys[m[f] - 1] if m[f] > 0 else None
            rows.append((k, tuple(row)))
        rows.sort(key=lambda r: r[0])
        return tuple(rows), tuple(w.slot), tuple(w.phys), tuple(w.orph), tuple(w.bud), w.disposed

    # ── pump: 事実の規則（閉じる側） ───────────────────────────────────────
    def fact(self, w, i):
        """事実の規則。効果を始める規則（step）より常に先に、不動点まで適用する。"""
        m = w.inst[i]
        if m[END] or w.disposed or m[CLOSED]:
            return False
        n = m[NAME]
        # 遅らせた Remove は、鎖の上の親が Ready に達した時に効く。祖先にも遅らせた Remove が在る間は、
        # 上の物が先に効く（下の個体は親の閉じで閉じる）。こうしないと、同時に効く順で理由と閉鎖の根が変わる。
        if m[WANT] and not self.blocked(w, i) and (
                self.mut("deferred_remove_any_order") or not self.ancestor_wants(w, i)):
            self.close(w, i, C_REMOVED)
            return True
        # 隔離された名前の個体は、枠を待たずに失敗する（前の世代の解放の失敗で、この名前は使えない）
        if m[DEPTH] == SLOT and w.slot[n] == S_POISON and not self.mut("poison_ignored"):
            self.close(w, i, C_FAILED)
            return True
        if self.mut("demand_before_required_failure") and not m[READY]:
            # 変異: 必須の子の失敗を、需要の見直しの後で親へ伝える（直す前の順）
            for c in self.cfg.req_children[n]:
                if any(x[NAME] == c and x[PAR] == i and x[CLOSED] == C_FAILED for x in w.inst):
                    self.close(w, i, C_FAILED)
                    return True
        return False

    # ── pump: 個体を 1 歩だけ進める ────────────────────────────────────────
    def step(self, w, i):
        m = w.inst[i]
        if m[END] or w.disposed:
            return False
        cfg = self.cfg
        n = m[NAME]
        p = w.inst[m[PAR]] if m[PAR] >= 0 else None

        if m[DIR] == 0 and m[CLOSED]:
            if self.mut("forward_when_closing") and not (m[DEPTH] == DMAX and m[STAB] == 2):
                pass  # 変異: Ready まで前進を続ける
            elif m[FL] == 0:
                if self.mut("unwind_waits_stabled") and m[STAB] == 1:
                    return False
                m[DIR] = 1
                return True
            elif self.mut("abandon_inflight") and m[FL] == E_PHYS:
                w.orph[n] += 1  # 捨てた物理ロードは、後で持ち主なしに完了する
                m[FL] = 0
                m[DIR] = 1
                return True
            else:
                return False  # 始めた段の完了を待つ

        if m[DIR] == 0:
            if m[FL]:
                return False
            d = m[DEPTH]
            if d == SLOT:
                if p is not None:
                    need = DMAX if cfg.kind[n] == "dem" else PHYS
                    if p[END] or p[DEPTH] < need:
                        return False
                # 枠は世代の順に渡す: 同じ名前の前の世代が全部終わってから（待つ世代が 2 つ在っても順が決まる）
                if not self.mut("slot_no_exclusion") and not self.mut("slot_not_fifo") and any(
                        x[NAME] == n and not x[END] for x in w.inst[:i]):
                    return False
                s = w.slot[n]  # 隔離された名前は、事実の規則（fact）が先に失敗にする
                if s == S_FREE or s == S_POISON or self.mut("slot_no_exclusion"):
                    self.assert_forward_allowed(w, i, "枠の取得")
                    if s == S_FREE:
                        w.slot[n] = S_HELD
                    m[DEPTH] = 1
                    m[ENT] |= 1 << SLOT
                    return True
                return False
            if d == SCOPE:
                self.assert_forward_allowed(w, i, "scope")
                m[DEPTH] = 2
                m[ENT] |= 1 << SCOPE
                return True
            if d == PRE:
                self.assert_forward_allowed(w, i, "OnPreLoaded")
                m[FL] = E_PRE
                m[ENT] |= 1 << PRE  # PreLoad の出口（後始末）は、始めた時から要る（途中まで確保した物を返す先）
                self.start_hook_await(w, i, E_PRE, AW)
                return True
            if d == PHYS:
                # 定義の持ち物の子（必須・逐次）を、1 歩で全部作る（1 つずつ作ると、作る順で結果が変わる）
                missing = [c for c in cfg.auto_children[n]
                           if not any(x[NAME] == c and x[PAR] == i for x in w.inst)]
                if missing:
                    for c in (missing[:1] if self.mut("pump_interleaved") else missing):
                        self.new_instance(w, c, i, 1)
                    return True
                # 今の順: 木の PreLoad が先、実体が後。孫以下を含む、定義の持ち物の子孫の全部を待つ
                if not self.subtree_preloaded(w, i, self.mut("phys_waits_direct_children_only")):
                    return False
                if p is not None and (p[END] or p[DEPTH] < KIDS):
                    return False  # 自分の実体のロードは、親の実体の後
                self.assert_forward_allowed(w, i, "物理ロード")
                if not self.subtree_preloaded(w, i):
                    raise Violation("S19 木の PreLoad が済む前に実体のロードを始めた: " + self.label_of(w, i))
                m[FL] = E_PHYS
                return True
            if d == KIDS:
                for c in cfg.req_children[n]:
                    if self.required_ok(w, i, c):
                        continue
                    if self.mut("req_child_fail_ignored") and any(
                            x[NAME] == c and x[PAR] == i and x[CLOSED] == C_FAILED for x in w.inst):
                        continue
                    return False
                self.assert_forward_allowed(w, i, "必須の子の関門")
                m[DEPTH] = 5
                m[ENT] |= 1 << KIDS
                return True
            if d == LOGIC:
                self.assert_forward_allowed(w, i, "OnInitialize/OnLoaded/ViewIn")
                m[FL] = E_LOGIC
                self.start_hook_await(w, i, E_LOGIC, AW)
                return True
            if d == DMAX and m[STAB] == 0:
                self.assert_forward_allowed(w, i, "OnStabled")
                m[STAB] = 1  # 切り離された hook（撤去はこの戻りを待たない）
                self.start_hook_await(w, i, "S", AWS)
                return True
            return False

        # ── 下り ──
        if m[FL]:
            return False
        if m[RELF]:
            # 実体の解放に失敗した個体は、残りの出口を走らせず、子が全部終わってから ReleaseFailed で終わる
            if not self.mut("relfail_ends_before_children") and any(
                    not w.inst[j][END] for j in self.children(w, i)):
                return False
            self.end(w, i, END_RELFAILED)
            return True
        d = m[DEPTH]
        root = m[CROOT] - 1
        root_last = self.order == "root_last"
        if d == DMAX:
            if root_last and i == root and not self.mut("root_retires_early"):
                if any(not w.inst[j][END] for j in self.children(w, i)):
                    return False
            elif not self.mut("retire_no_wait_children"):
                for j in self.descendants(w, i):
                    if not self.quiet(w.inst[j]):
                        return False
            for j in self.descendants(w, i):
                if not self.quiet(w.inst[j]):
                    raise Violation("S1 子孫が論理的に居るのに親が退場を始めた: %s（子孫 %s）"
                                    % (self.label_of(w, i), self.label_of(w, j)))
                if root_last and i == root and not w.inst[j][END]:
                    raise Violation("S14 閉鎖の根が、子孫の終わりの前に退場を始めた: %s（子孫 %s）"
                                    % (self.label_of(w, i), self.label_of(w, j)))
            self.check_entered(w, i, LOGIC)
            m[FL] = X_LOGIC
            m[RET] = 1
            self.start_hook_await(w, i, X_LOGIC, AW)
            if self.mut("removal_settles_at_retire"):
                self.settle_removals(w, i)
            return True
        # 終わり: 子が全部終わってから（どちらの順でも同じ guard）
        kids = self.children(w, i)
        if d == 0:
            if any(not w.inst[j][END] for j in kids):
                return False
            self.end(w, i, {C_REMOVED: END_REMOVED, C_PARENT: END_PARENT,
                            C_WITHDRAWN: END_WITHDRAWN, C_FAILED: END_FAILED}[m[CLOSED]])
            return True
        is_root = i == root
        # nested = 子が全部終わってから物理の解放へ進む個体。uniform では全員、root_last では閉鎖の根だけ
        # （root_last の子孫は、今の 3 相の順: 全員の退場 → 全員の unload → 全員の後始末）
        nested = (not root_last) or is_root
        if nested and not self.mut("parent_phys_no_wait_children"):
            if any(not w.inst[j][END] for j in kids):
                return False
        if not m[PHX]:
            if not (root_last and is_root):
                if not self.mut("no_cohort_gate"):
                    if not root_last and not self.quiet(w.inst[root]):
                        return False
                    if any(not self.quiet(w.inst[j]) for j in self.descendants(w, root)):
                        return False
                for j, x in enumerate(w.inst):
                    if x[CROOT] == m[CROOT] and not (root_last and j == root) and not self.quiet(x):
                        raise Violation("S6 同じ撤去の仲間が退場する前に物理の解放を始めた: %s（仲間 %s）"
                                        % (self.label_of(w, i), self.label_of(w, j)))
            if nested and any(not w.inst[j][END] for j in kids):
                raise Violation("S2 子が終わる前に親が物理の解放を始めた: " + self.label_of(w, i))
            m[PHX] = 1
        if d == 5:
            self.check_entered(w, i, KIDS)
            m[DEPTH] = 4
            m[ENT] &= ~(1 << KIDS)
            return True
        if d == 4:
            self.check_entered(w, i, PHYS)
            if n in cfg.detach:
                # 遅延解放: 物理の解放を枠へ渡し、個体は待たずに下りる
                w.slot[n] = S_HELD_RECLAIM
                m[DEPTH] = 3
                m[ENT] &= ~(1 << PHYS)
                return True
            m[FL] = X_PHYS
            return True
        if d == 3:
            if root_last and not is_root:
                # 3 相目: 同じ撤去の仲間（根を除く）の実体が全部外れてから、後始末の hook を始める
                mates = [j for j, x in enumerate(w.inst) if x[CROOT] == m[CROOT] and j != root]
                if not self.mut("after_unload_no_wait_cohort"):
                    if any(not self.released(w.inst[j]) for j in mates):
                        return False
                for j in mates:
                    if not self.released(w.inst[j]):
                        raise Violation("S16 同じ撤去の仲間の実体が外れる前に後始末を始めた: %s（仲間 %s）"
                                        % (self.label_of(w, i), self.label_of(w, j)))
            self.check_entered(w, i, PRE)
            m[FL] = X_PRE
            self.start_hook_await(w, i, X_PRE, AW)
            return True
        if d == 2:
            self.check_entered(w, i, SCOPE)
            m[FL] = X_SCOPE
            return True
        if d == 1:
            self.check_entered(w, i, SLOT)
            if w.slot[n] == S_HELD:
                w.slot[n] = S_FREE
            elif w.slot[n] == S_HELD_RECLAIM:
                w.slot[n] = S_RECLAIM
            m[DEPTH] = 0
            m[ENT] &= ~(1 << SLOT)
            return True
        return False

    def check_entered(self, w, i, stage):
        if not (w.inst[i][ENT] >> stage) & 1:
            raise Violation("S4 入っていない段の出口を走らせた（%s）: %s" % (STAGE_NAMES[stage], self.label_of(w, i)))

    def pump_order(self, w, reverse):
        if self.mut("pump_interleaved") or self.mut("pump_no_rescan"):
            # 変異: 直す前の pump（閉じる規則と進める規則を、個体を見る順のまま混ぜる）
            changed = True
            while changed and not w.disposed:
                changed = False
                k = 0
                while k < len(w.inst):
                    idx = (len(w.inst) - 1 - k) if reverse else k
                    if self.fact(w, idx) or self.step(w, idx):
                        changed = True
                    k += 1
                if self.mut("pump_no_rescan"):
                    break
            return

        def order():
            n = len(w.inst)
            return range(n - 1, -1, -1) if reverse else range(n)

        while not w.disposed:
            # (1) 事実の規則を、不動点まで
            changed = True
            while changed:
                changed = False
                for idx in order():
                    if self.fact(w, idx):
                        changed = True
            # (2) 進める規則を 1 歩だけ。進んだら (1) へ戻る（進んだ結果で、閉じる規則が働く事がある）
            for idx in order():
                if self.step(w, idx):
                    break
            else:
                break

    def pump(self, state_before_pump):
        w = W(state_before_pump)
        self.pump_order(w, False)
        out = w.freeze()
        if self.confluence:
            w2 = W(state_before_pump)
            try:
                self.pump_order(w2, True)
            except Prune:
                return out
            # 個体の数が違う結果も、違いとして数える。始めた効果は状態（進行中の段）に入っている
            if self.canon(w2) != self.canon(w):
                raise Violation("C1 pump の結果が個体を進める順で変わった（合流しない）")
        return out

    # ── 環境の事象 ────────────────────────────────────────────────────────
    def api_add(self, w, name):
        cfg = self.cfg
        if w.disposed:
            return
        chain = []
        k = cfg.parent[name]
        while k >= 0:
            chain.append(k)
            k = cfg.parent[k]
        chain.reverse()
        for k in chain + [name]:
            if w.slot[k] == S_POISON:
                return  # Rejected（解放に失敗した名前）

        def latest_under(nm, par):
            xs = [j for j, x in enumerate(w.inst) if x[NAME] == nm and x[PAR] == par and not x[END]]
            return xs[-1] if xs else None

        def leaving(j):
            return w.inst[j][CLOSED] or w.inst[j][WANT]

        def auto(nm):
            return 1 if cfg.kind[nm] in ("req", "inc") else 0

        # 祖先は上から、解決した親の個体の下で探す（名前だけで探すと、外れる親の子に結んでしまう）。
        # 1 巡目は何も作らずに、拒む条件だけを見る。
        parent, fresh = -1, False
        for k in chain:
            j = None if fresh else latest_under(k, parent)
            if j is None:
                fresh = True
            elif leaving(j):
                return  # Rejected（祖先が閉じ始めている）
            else:
                parent = j
        parent = -1
        for k in chain:
            j = latest_under(k, parent)
            if j is None:
                j = self.new_instance(w, k, parent, auto(k))
            parent = j
        j = latest_under(name, parent)
        if self.mut("join_by_name_only"):
            xs = [q for q, x in enumerate(w.inst) if x[NAME] == name and not x[END]]
            j = xs[-1] if xs else None
            if j is not None and not leaving(j) and w.inst[j][PAR] != parent:
                raise Violation("S20 要求が、解決した親と違う親の下の個体に合流した: " + self.label_of(w, j))
        if j is not None and not leaving(j):
            x = w.inst[j]
            if x[READY]:
                x[HOLDS] = 1  # Ready の後は、需要が在る事だけを持つ
            elif self.mut("holds_capped_at_two"):
                x[HOLDS] = min(x[HOLDS] + 1, 2)
                x[PEND] = min(x[PEND] + 1, 2)
            else:
                x[HOLDS] += 1  # 要求は、Add の予算の分まで正確に数える
                x[PEND] += 1
            return
        j = self.new_instance(w, name, parent, auto(name))
        w.inst[j][HOLDS] = 1
        w.inst[j][PEND] = 1

    def dispose(self, w):
        w.disposed = 1
        for m in w.inst:
            if not m[END]:
                m[END] = END_DISPOSED
                if self.mut("dispose_keeps_inflight"):
                    m[PEND] = 0
                    m[REMW] = 0
                else:
                    self.canon_ended(m)

    def completions(self, state):
        """今完了しうる段（始めた段はいつか完了する、という公平性の対象）。"""
        insts, slot, phys, orph, bud, disposed = state
        out = []
        for i, m in enumerate(insts):
            live = (m[END] == 0) or (self.mut("dispose_keeps_inflight") and disposed)
            if not live:
                continue
            if m[FL] and (m[AW] == 0 or insts[m[AW] - 1][END] != 0):
                out.append(("fl", i))
            if m[STAB] == 1 and (m[AWS] == 0 or insts[m[AWS] - 1][END] != 0):
                out.append(("stab", i))
        for n, s in enumerate(slot):
            if s in (S_HELD_RECLAIM, S_RECLAIM) and not disposed:
                out.append(("reclaim", n))
            if orph[n]:
                out.append(("orphan", n))
        return out

    def successors(self, state):
        """(label, 次の状態) の列。違反は Violation を投げる。"""
        cfg = self.cfg
        insts, slot, phys, orph, bud, disposed = state
        res = []

        def emit(label, w):
            try:
                res.append((label, self.pump(w.freeze())))
            except Prune:
                self.prunes += 1

        # ── API（任意の時点。hook の中からの同期の呼び出しも、この事象で表す） ──
        if not disposed:
            if bud[B_ADD] > 0:
                for name in cfg.addable:
                    w = W(state)
                    w.bud[B_ADD] -= 1
                    try:
                        self.api_add(w, name)
                    except Prune:
                        self.prunes += 1
                        continue
                    emit("Add(%s)" % cfg.names[name], w)
            if bud[B_REMOVE] > 0:
                for i, m in enumerate(insts):
                    if m[END] == 0 and m[NAME] in cfg.removable:
                        w = W(state)
                        w.bud[B_REMOVE] -= 1
                        lbl = self.label_of(w, i)
                        self.api_remove(w, i)
                        emit("Remove(%s)" % lbl, w)
            if bud[B_WITHDRAW] > 0:
                for i, m in enumerate(insts):
                    if m[END] == 0 and m[PEND] > 0 and not m[CLOSED]:
                        w = W(state)
                        w.bud[B_WITHDRAW] -= 1
                        w.inst[i][PEND] -= 1
                        w.inst[i][HOLDS] -= 1
                        lbl = self.label_of(w, i)
                        self.eval_demand(w, i)
                        emit("Withdraw(%s)" % lbl, w)
            if bud[B_DISPOSE] > 0:
                w = W(state)
                w.bud[B_DISPOSE] -= 1
                self.dispose(w)
                emit("Dispose", w)

        # ── 段の完了 ──
        for kind, i in self.completions(state):
            if kind == "reclaim":
                n = i
                w = W(state)
                w.phys[n] -= 1
                w.slot[n] = S_HELD if w.slot[n] == S_HELD_RECLAIM else S_FREE
                emit("ReclaimDone(%s)" % cfg.names[n], w)
                if bud[B_RELFAIL] > 0:
                    w = W(state)
                    w.bud[B_RELFAIL] -= 1
                    w.slot[n] = S_POISON
                    emit("ReclaimFailed(%s)" % cfg.names[n], w)
                continue
            if kind == "orphan":
                n = i
                w = W(state)
                w.orph[n] -= 1
                w.phys[n] += 1
                emit("OrphanLoadDone(%s)" % cfg.names[n], w)
                continue
            m = insts[i]
            n = m[NAME]
            if kind == "stab":
                w = W(state)
                x = w.inst[i]
                lbl = self.label_of(w, i)
                x[STAB] = 2
                x[AWS] = 0
                if (x[DIR] == 0 and not x[CLOSED] and not x[END]) or self.mut("late_stabled_ready"):
                    if x[CLOSED] or x[END]:
                        raise Violation("S5 閉じた個体が Ready に達した: " + lbl)
                    self.check_ready(w, i)
                    x[READY] = 1
                    x[PEND] = 0
                    x[HOLDS] = 1 if x[HOLDS] else 0
                emit("OnStabled.ok(%s)" % lbl, w)
                if bud[B_FAIL] > 0:
                    w = W(state)
                    w.bud[B_FAIL] -= 1
                    x = w.inst[i]
                    x[STAB] = 2
                    x[AWS] = 0
                    if x[DIR] == 0 and not x[CLOSED] and not x[END]:
                        self.close(w, i, C_FAILED)
                    emit("OnStabled.throw(%s)" % lbl, w)
                continue
            fl = m[FL]
            lbl = "%s:%s" % (self._lbl(insts, i), FL_NAMES[fl])
            if disposed:
                # 変異 dispose_keeps_inflight だけがここへ来る
                raise Violation("S10 Dispose の後に段の完了を処理した: " + lbl)

            def step(apply, suffix, cost=None):
                w = W(state)
                if cost is not None:
                    w.bud[cost] -= 1
                x = w.inst[i]
                x[FL] = 0
                x[AW] = 0
                x[CREQ] = 0
                apply(w, x)
                emit("%s.%s" % (lbl, suffix), w)

            if fl in (E_PRE, E_PHYS, E_LOGIC):
                stage = {E_PRE: PRE, E_PHYS: PHYS, E_LOGIC: LOGIC}[fl]

                def ok(w, x, stage=stage):
                    x[DEPTH] = stage + 1
                    x[ENT] |= 1 << stage
                    if stage == PHYS:
                        w.phys[n] += 1

                step(ok, "ok")
                if bud[B_FAIL] > 0:
                    def fail(w, x, stage=stage):
                        if stage == PRE:
                            if not self.mut("preload_cancel_skips_finalize"):
                                x[DEPTH] = PRE + 1  # 後始末（OnAfterUnLoaded と asset の解放）へ下りる
                        elif self.mut("exit_failed_stage"):
                            x[DEPTH] = stage + 1
                        if self.mut("slot_leak_on_fail"):
                            self.close(w, i, C_FAILED)
                            # 枠を返さずに終える（下りの手順を通さない）
                            for j in self.descendants(w, i):
                                if not w.inst[j][END]:
                                    w.inst[j][END] = END_PARENT
                                    self.canon_ended(w.inst[j])
                            x[END] = END_FAILED
                            self.canon_ended(x)
                            return
                        self.close(w, i, C_FAILED)

                    step(fail, "fail", B_FAIL)
                if fl == E_PRE and m[CREQ]:
                    def canceled(w, x):
                        if not self.mut("preload_cancel_skips_finalize"):
                            x[DEPTH] = PRE + 1

                    step(canceled, "canceled")
            elif fl == X_LOGIC:
                def done(w, x):
                    x[DEPTH] = 5
                    x[ENT] &= ~(1 << LOGIC)

                step(done, "done")
            elif fl == X_PRE:
                def done2(w, x):
                    x[DEPTH] = 2
                    x[ENT] &= ~(1 << PRE)

                step(done2, "done")
            elif fl in (X_PHYS, X_SCOPE):
                stage = PHYS if fl == X_PHYS else SCOPE

                def ok2(w, x, stage=stage):
                    x[DEPTH] = stage
                    x[ENT] &= ~(1 << stage)
                    if stage == PHYS:
                        w.phys[n] -= 1

                step(ok2, "ok")
                if bud[B_RELFAIL] > 0:
                    def relfail(w, x):
                        w.slot[n] = S_POISON  # 名前の隔離
                        x[RELF] = 1           # 事実を書くだけ。終わりは pump が、子の終わりの後に出す

                    step(relfail, "releaseFailed", B_RELFAIL)
        return res

    def check_ready(self, w, i):
        m = w.inst[i]
        if m[DEPTH] != DMAX:
            raise Violation("S8 Active でない個体が Ready に達した: " + self.label_of(w, i))
        for c in self.cfg.req_children[m[NAME]]:
            if not self.required_ok(w, i, c):
                raise Violation("S8 必須の子が Ready でないのに親が Ready に達した: " + self.label_of(w, i))
        if not m[AUTO] and not self.has_demand(w, i):
            raise Violation("S13 需要の無い個体が Ready に達した: " + self.label_of(w, i))

    # ── 状態の不変条件 ────────────────────────────────────────────────────
    def check_state(self, state):
        insts, slot, phys, orph, bud, disposed = state
        nn = len(self.cfg.names)
        holders = [0] * nn
        physheld = [0] * nn
        for i, m in enumerate(insts):
            if m[OUT] and (m[CLOSED] == C_FAILED) != (m[OUT] == C_FAILED):
                raise Violation("S15 要求の結果が、個体が閉じた原因と合わない: " + self._lbl(insts, i))
            if m[OUT] and m[END] == END_RELFAILED and not m[OUTC]:
                raise Violation("S15 解放の失敗で終わった個体の要求に、解放の例外が載っていない: " + self._lbl(insts, i))
            if m[OUT] and not m[END]:
                raise Violation("S17 Add の結果が、個体の終わりの前に確定した: " + self._lbl(insts, i))
            if m[CLOSED] == C_FAILED and m[PAR] >= 0 and self.cfg.kind[m[NAME]] == "req":
                pm = insts[m[PAR]]
                if not pm[END] and not pm[READY] and pm[CLOSED] != C_FAILED:
                    raise Violation("S18 必須の子が失敗したのに、Ready の前の親が失敗で閉じていない: %s（親 %s）"
                                    % (self._lbl(insts, i), self._lbl(insts, m[PAR])))
            if m[END] == 0:
                if m[DEPTH] >= 1:
                    holders[m[NAME]] += 1
                if (m[ENT] >> PHYS) & 1 or m[FL] == X_PHYS:
                    physheld[m[NAME]] += 1
                p = m[PAR]
                if p >= 0:
                    pm = insts[p]
                    if pm[END] and pm[END] != END_DISPOSED:
                        raise Violation("S2 親が終わった後に子が残っている: " + self._lbl(insts, i))
                    if pm[CLOSED] and not m[CLOSED]:
                        raise Violation("S5 閉じた親の下に、閉じていない子が居る: " + self._lbl(insts, i))
                if m[PEND] and m[READY]:
                    raise Violation("S7 決着したはずの個体に未決着の要求が残っている: " + self._lbl(insts, i))
            else:
                if m[PEND] or m[REMW]:
                    raise Violation("S7 終わった個体に未決着の要求・撤去が残っている: " + self._lbl(insts, i))
                if disposed and m[FL] and not self.mut("dispose_keeps_inflight"):
                    raise Violation("S10 Dispose の後に進行中の段が残っている")
        for n in range(nn):
            if holders[n] > 1:
                raise Violation("S3 同じ名前の枠を 2 つの個体が持っている: " + self.cfg.names[n])
            if slot[n] == S_POISON and holders[n] > 0 and not self._poison_holder_ok(insts, n):
                raise Violation("S9 隔離した名前の枠を個体が持っている: " + self.cfg.names[n])
            if slot[n] in (S_FREE, S_RECLAIM) and holders[n] > 0:
                raise Violation("S3 枠が空いている扱いなのに個体が持っている: " + self.cfg.names[n])
            if phys[n] > 1 or phys[n] < 0:
                raise Violation("S12 同じ名前の実体が二重にロードされた（または二重に外した）: " + self.cfg.names[n])
            if phys[n] == 1 and physheld[n] == 0 and slot[n] not in (S_POISON, S_HELD_RECLAIM, S_RECLAIM) \
                    and not disposed:
                raise Violation("S12 持ち主の居ない実体が残った（漏れ）: " + self.cfg.names[n])

    def _poison_holder_ok(self, insts, n):
        # 遅延解放の失敗は、個体がまだ下りの途中でも枠を隔離する（その個体は正常に終わる）。
        for m in insts:
            if m[NAME] == n and m[END] == 0 and m[DEPTH] >= 1:
                if m[RELF]:
                    continue  # 解放に失敗した本人が、子の終わりを待っている
                if not (m[DIR] == 1 and n in self.cfg.detach and m[DEPTH] <= 3):
                    return False
        return True

    def check_quiescent(self, state):
        """完了しうる段が 1 つも無い状態では、全部の個体が終わりか、閉じていない Ready でなければならない。"""
        insts, slot, phys, orph, bud, disposed = state
        if disposed:
            return
        for i, m in enumerate(insts):
            if m[END]:
                continue
            if not (m[READY] and not m[CLOSED] and m[FL] == 0):
                raise Violation("L1 進めない状態で個体が止まった: %s（depth=%d dir=%s 段=%s closed=%d stab=%d want=%d）"
                                % (self._lbl(insts, i), m[DEPTH], "Down" if m[DIR] else "Up",
                                   FL_NAMES[m[FL]], m[CLOSED], m[STAB], m[WANT]))
            if m[REMW]:
                raise Violation("L1 Remove の待ちが残った: " + self._lbl(insts, i))

    @staticmethod
    def progress(state):
        insts, slot, phys, orph, bud, disposed = state
        total = 0
        for m in insts:
            if m[END]:
                total += 1000
            elif m[DIR] == 0:
                total += 10 * m[DEPTH] + (5 if m[FL] else 0) + m[STAB] + 3 * m[READY] + (1 if m[CLOSED] else 0)
            else:
                total += 200 + 10 * (DMAX - m[DEPTH]) + (5 if m[FL] else 0) + m[STAB]
        total -= 3 * sum(1 for s in slot if s in (S_HELD_RECLAIM, S_RECLAIM))
        total -= 3 * sum(orph)
        return total + 2000 * len(insts), sum(bud)


def explore(model: Model, max_states=3_000_000, want_trace=True):
    _SHARED.clear()
    init = model.initial()
    parent = {init: None}
    queue = deque([init])
    transitions = 0
    quiescent = 0
    result = {"status": "PASS", "violation": None, "trace": None}

    def trace_of(state, last=None):
        steps = []
        cur = state
        while parent[cur] is not None:
            prev, label = parent[cur]
            steps.append(label)
            cur = prev
        steps.reverse()
        if last:
            steps.append(last)
        return steps

    try:
        model.check_state(init)
        while queue:
            s = queue.popleft()
            try:
                succ = model.successors(s)
            except Violation as v:
                result.update(status="FAIL", violation=str(v), trace=trace_of(s, "（この状態からの次の 1 歩で違反）"))
                break
            if not model.completions(s):
                quiescent += 1
                try:
                    model.check_quiescent(s)
                except Violation as v:
                    result.update(status="FAIL", violation=str(v), trace=trace_of(s))
                    break
            p0, b0 = model.progress(s)
            bad = None
            for label, t in succ:
                transitions += 1
                p1, b1 = model.progress(t)
                if not (b1 < b0 or p1 > p0):
                    bad = ("L2 進行の尺度が増えない遷移がある（循環しうる）: " + label, trace_of(s, label))
                    break
                if t in parent:
                    continue
                parent[t] = (s, label)
                try:
                    model.check_state(t)
                except Violation as v:
                    bad = (str(v), trace_of(t))
                    break
                queue.append(t)
                if len(parent) > max_states:
                    bad = ("INCOMPLETE", None)
                    break
            if bad:
                if bad[0] == "INCOMPLETE":
                    result.update(status="INCOMPLETE", violation="状態数の上限 %d を超えた" % max_states)
                else:
                    result.update(status="FAIL", violation=bad[0], trace=bad[1])
                break
    except Violation as v:
        result.update(status="FAIL", violation=str(v))
    result.update(states=len(parent), transitions=transitions, quiescent=quiescent, prunes=model.prunes)
    if not want_trace:
        result["trace"] = None
    return result


# ── シナリオ ──────────────────────────────────────────────────────────────
# budgets = (Add, Remove, 取り下げ, 前進の失敗, 解放の失敗, Dispose) の回数の上限。
def scenarios():
    S = {}

    def add(name, defs, budgets, max_gen, note, **kw):
        S[name] = Config(name, defs, budgets=budgets, max_gen=max_gen, note=note, **kw)

    one = {"A": (None, "root")}
    add("single", one, (4, 3, 2, 2, 1, 1), {"A": 4},
        "1 つの名前。ロード中の撤去と再要求、新旧の世代、取消と失敗、解放の失敗の後の再要求、終了")
    dem = {"P": (None, "root"), "D": ("P", "dem")}
    add("ondemand_exit", dem, (2, 1, 1, 1, 0, 1), {"P": 2, "D": 2},
        "親と要求の子。終了（Dispose）と未完了の処理")
    req = {"P": (None, "root"), "C": ("P", "req")}
    add("required_exit", req, (2, 1, 1, 1, 0, 1), {"P": 2, "C": 2},
        "親と必須の子。終了（Dispose）と未完了の処理")
    add("detach", dem, (3, 2, 0, 1, 1, 0), {"P": 1, "D": 3},
        "遅延解放（論理の撤去を先に終え、物理の解放を枠に渡す）。次の世代は枠を待つ", detach=["D"])
    add("two_roots", {"A": (None, "root"), "B": (None, "root")}, (3, 2, 0, 1, 1, 0), {"A": 2, "B": 2},
        "独立の 2 つの名前。片方の失敗・解放の失敗・隔離が、他方の進行を止めない")
    add("ondemand_fault", dem, (3, 2, 0, 1, 1, 0), {"P": 2, "D": 2},
        "親と要求の子。前進の失敗・解放の失敗と撤去の競合、失敗の後の再要求")
    add("ondemand_race", dem, (3, 3, 1, 0, 0, 0), {"P": 2, "D": 2},
        "親と要求の子（OnDemand）。部分木の閉鎖と個別の操作の競合、祖先の自動生成と取り下げ、再要求")
    add("required", req, (3, 2, 1, 1, 1, 0), {"P": 2, "C": 2},
        "親と必須の子（NecessaryAlways）。子の失敗・遅らせた Remove・解放の失敗と、親の生成・撤去の競合")
    chain = {"R": (None, "root"), "M": ("R", "req"), "L": ("M", "dem")}
    add("chain_fault", chain, (1, 2, 0, 1, 1, 0), {"R": 1, "M": 1, "L": 1},
        "3 段の木。失敗と解放の失敗が上へ伝わる", addable=["L"])
    add("poison", {"P": (None, "root"), "A": ("P", "req"), "B": ("P", "req")}, (2, 1, 0, 0, 1, 0),
        {"P": 2, "A": 2, "B": 2},
        "必須の子が 2 つ。片方の解放の失敗で名前が隔離された後の、親の再生成（PR #315 のレビューの反例）",
        addable=["P"], removable=["P"])
    add("rejoin", chain, (3, 1, 0, 1, 0, 0), {"R": 1, "M": 2, "L": 2},
        "遅らせた Remove の後の再要求。新しい親の世代の下に、子の次の世代を作る（PR #315 のレビューの反例）",
        addable=["L", "M"], removable=["M"])
    add("fork", {"P": (None, "root"), "M": ("P", "req"), "N": ("P", "req"), "L": ("N", "req")},
        (1, 2, 0, 1, 0, 0), {"P": 1, "M": 1, "N": 1, "L": 1},
        "Ready の枝と深い必須の枝（PR #309 の反例 3 の形）。別の枝の退場より先に解放しない", addable=["P"])
    sib = {"P": (None, "root"), "X": ("P", "dem"), "Y": ("P", "dem")}
    add("siblings", sib, (3, 2, 0, 1, 1, 0), {"P": 1, "X": 2, "Y": 1},
        "兄弟。2 巡の順（兄弟の退場の前に物理の解放をしない）、解放の失敗の後の他の Scene の進行",
        addable=["X", "Y"])
    add("chain", chain, (2, 2, 1, 1, 0, 0), {"R": 2, "M": 2, "L": 2},
        "3 段の木（根 → 必須の子 → 要求の孫）。名前だけの Add の祖先の自動生成、入れ子の撤去と取り下げ",
        addable=["L", "R"])
    add("incremental", {"P": (None, "root"), "N": ("P", "req"), "I": ("P", "inc")}, (2, 2, 0, 1, 0, 0),
        {"P": 2, "N": 2, "I": 2},
        "必須の子と逐次の子（IncrementalAlways）。逐次の子は親の Ready を止めず、親の閉じは同時に届く")
    return S


def hazards():
    """hook の中の await の地図。expect は 'PASS'（止まらない）か 'FAIL'（止まる = 契約で禁じる待ち）。"""
    dem = {"P": (None, "root"), "D": ("P", "dem")}
    req = {"P": (None, "root"), "C": ("P", "req")}
    nest = {"P": (None, "root"), "N": ("P", "req"), "M": ("N", "req")}
    bud = (2, 1, 0, 1, 0, 0)
    H = []

    def add(name, defs, hook, expect, note, addable):
        H.append((Config(name, defs, budgets=bud, max_gen={k: 2 for k in defs}, hook_await=hook,
                         addable=addable, note=note), expect))

    add("stabled_awaits_parent_removal", dem, {("D", "S"): "parent"}, "PASS",
        "要求の子の OnStabled が親の Remove を出して await する", ["D"])
    add("stabled_awaits_self_removal", dem, {("D", "S"): "self"}, "PASS",
        "OnStabled が自分の Remove を出して await する", ["D"])
    add("required_stabled_awaits_root_removal", req, {("C", "S"): "parent"}, "PASS",
        "必須の子の OnStabled が、Ready の前の親（根）の Remove を出して await する", ["P"])
    add("nested_required_awaits_root_removal", nest, {("M", "S"): "root"}, "PASS",
        "必須が 2 段。孫の OnStabled が根の Remove を出して await する", ["P"])
    add("incremental_stabled_awaits_parent_removal", {"P": (None, "root"), "N": ("P", "req"), "I": ("P", "inc")},
        {("I", "S"): "parent"}, "PASS",
        "逐次の子の OnStabled が親の Remove を出して await する（PR #309 の反例 1 の形）", ["P"])
    add("ondemand_under_required_awaits_parent_removal",
        {"P": (None, "root"), "N": ("P", "req"), "D": ("N", "dem")}, {("D", "S"): "parent"}, "PASS",
        "必須の子 N の下の要求の子が、N の Remove を出して await する（根の Ready の後に効いて戻る）", ["D"])
    add("required_stabled_awaits_own_removal", req, {("C", "S"): "self"}, "FAIL",
        "必須の子の OnStabled が自分の Remove（親の Ready まで遅れる）を await する", ["P"])
    add("nested_required_awaits_direct_parent_removal", nest, {("M", "S"): "parent"}, "FAIL",
        "必須が 2 段。孫の OnStabled が直親の Remove（根の Ready まで遅れる）を await する", ["P"])
    add("loaded_awaits_self_removal", dem, {("D", E_LOGIC): "self"}, "FAIL",
        "OnLoaded が自分の Remove を出して await する", ["D"])
    add("loaded_awaits_parent_removal", dem, {("D", E_LOGIC): "parent"}, "FAIL",
        "OnLoaded が親の Remove を出して await する", ["D"])
    add("preloaded_awaits_self_removal", dem, {("D", E_PRE): "self"}, "FAIL",
        "OnPreLoaded が自分の Remove を出して await する", ["D"])
    add("preunload_awaits_parent_removal", dem, {("D", X_LOGIC): "parent"}, "FAIL",
        "片付けの hook（OnPreUnLoaded）が親の Remove を出して await する", ["D"])
    add("afterunload_awaits_self_removal", dem, {("D", X_PRE): "self"}, "FAIL",
        "片付けの hook（OnAfterUnLoaded）が自分の撤去の完了を await する", ["D"])
    sib = {"P": (None, "root"), "X": ("P", "dem"), "Y": ("P", "dem")}
    add("stabled_awaits_sibling_removal", sib, {("X", "S"): ("named", "Y")}, "PASS",
        "要求の子の OnStabled が、兄弟の Remove を出して await する", ["X", "Y"])
    add("preunload_awaits_sibling_removal", sib, {("X", X_LOGIC): ("named", "Y")}, "FAIL",
        "片付けの hook（OnPreUnLoaded）が、同じ撤去に入っている兄弟の Remove を await する（PR #315 のレビュー）",
        ["X", "Y"])
    return H


# ── 契約の例 ──────────────────────────────────────────────────────────────
# 入力列 → 期待する観測。PR #315 のレビューの反例と、今の製品の test・仕様から起こした。
# 状態の検査（S・C・L）は「規則どうしが矛盾しないか」を見る。ここは「今の契約と同じ結果か」を見る。
DRAIN = "（始まっている段を、成功で全部流す）"


class View:
    """契約の例の期待を書くための、状態の読み口。"""

    def __init__(self, model, state):
        self.model, self.state, self.insts = model, state, state[0]
        self.by = {model._lbl(self.insts, i): m for i, m in enumerate(self.insts)}

    def has(self, lbl):
        return lbl in self.by

    def f(self, lbl, field):
        return self.by[lbl][field]

    def parent(self, lbl):
        k = self.by[lbl][PAR]
        return None if k < 0 else self.model._lbl(self.insts, k)

    def enabled(self):
        return [label for label, _ in self.model.successors(self.state)]

    def slot(self, name):
        return self.state[1][self.model.cfg.idx[name]]

    def phys_total(self):
        return sum(self.state[2])

    def all_ended(self):
        return all(m[END] for m in self.insts)


def contract_cases():
    S = scenarios()
    C = []

    def case(name, cfg, source, steps, note):
        C.append({"name": name, "cfg": S[cfg], "source": source, "steps": steps, "note": note})

    def ex(text, fn):
        return (text, fn)

    case("preload_cancel_runs_cleanup", "single",
         "SceneDirectorCancellationTests.CleanupCanceledScene_CallsAfterUnLoad",
         ["Add(A)", "Withdraw(A#0)", "A#0:E:PreLoad.canceled",
          ex("取消で戻った PreLoad の次は、後始末（OnAfterUnLoaded と asset の解放）である",
             lambda v: v.f("A#0", FL) == X_PRE),
          "A#0:X:Finalize.done", "A#0:X:ReleaseScope.ok",
          ex("個体は取り下げで終わり、枠は空く", lambda v: v.f("A#0", END) == END_WITHDRAWN and v.slot("A") == S_FREE)],
         "PreLoad の途中まで確保した物を返す先を、取消でも通る")
    case("preload_failure_runs_cleanup", "single", "SceneDirector.Unloading.cs の取消の掃除（AfterUnload → ReleaseScene → Dispose）",
         ["Add(A)", "A#0:E:PreLoad.fail",
          ex("失敗した PreLoad の次も、後始末である", lambda v: v.f("A#0", FL) == X_PRE),
          ex("要求の結果は、まだ渡っていない", lambda v: v.f("A#0", OUT) == 0 and v.f("A#0", PEND) == 1),
          DRAIN,
          ex("個体は失敗で終わり、要求は失敗（解放の例外なし）で決着する",
             lambda v: v.f("A#0", END) == END_FAILED and v.f("A#0", OUT) == C_FAILED and v.f("A#0", OUTC) == 0)],
         "PreLoad の途中の例外でも、後始末を 1 回通る")
    case("load_failure_then_release_failure", "single",
         "SceneFailureReclaimTests.ReclaimReleaseFailure_RequestsSettleWithCleanupFailure（AC7-d）",
         ["Add(A)", "A#0:E:PreLoad.ok", "A#0:E:PhysLoad.ok", "A#0:E:Logic.fail",
          ex("失敗で閉じた時点では、要求の結果は渡っていない（回収の解放の結果を待つ）",
             lambda v: v.f("A#0", CLOSED) == C_FAILED and v.f("A#0", OUT) == 0 and v.f("A#0", PEND) == 1),
          "A#0:X:PhysUnload.releaseFailed",
          ex("個体は ReleaseFailed で終わり、要求は「失敗」と解放の例外の両方で決着する",
             lambda v: v.f("A#0", END) == END_RELFAILED and v.f("A#0", OUT) == C_FAILED and v.f("A#0", OUTC) == 1),
          ex("名前は隔離される", lambda v: v.slot("A") == S_POISON),
          "Add(A)",
          ex("次の Add は拒まれ、世代は作られない", lambda v: len(v.insts) == 1)],
         "生成の失敗の回収で、解放も失敗した時の 2 つの例外")
    case("required_child_failure_fails_parent", "required", "05-scene.md §5.14「Ready の前の失敗」",
         ["Add(C)", "P#0:E:PreLoad.ok", "C#0:E:PreLoad.fail",
          ex("必須の子の失敗で、Ready の前の親は「失敗」で閉じる（取り下げではない）",
             lambda v: v.f("P#0", CLOSED) == C_FAILED and v.f("C#0", CLOSED) == C_FAILED),
          DRAIN,
          ex("親も子も失敗で終わり、子を求めた要求は失敗で決着する",
             lambda v: v.f("P#0", END) == END_FAILED and v.f("C#0", END) == END_FAILED
             and v.f("C#0", OUT) == C_FAILED)],
         "需要の見直しより先に、失敗を親へ伝える")
    case("rejoin_binds_under_new_parent", "rejoin", "05-scene.md §5.14「同じ名前の次の世代」",
         ["Add(L)", "Remove(M#0)", "Add(M)", "Add(L)",
          ex("最後の要求は、新しい親の世代 M#1 の下の、別の世代 L#1 を指す",
             lambda v: v.has("L#1") and v.parent("L#1") == "M#1" and v.parent("L#0") == "M#0"),
          ex("古い世代 L#0 の要求は 1 件のまま", lambda v: v.f("L#0", PEND) == 1 and v.f("L#1", PEND) == 1),
          DRAIN,
          ex("古い M#0 は外され、その下の L#0 の要求は「親が外された」で決着する",
             lambda v: v.f("M#0", END) == END_REMOVED and v.f("L#0", END) == END_PARENT
             and v.f("L#0", OUT) == C_PARENT),
          ex("新しい M#1 と L#1 は、古い世代が終わった後で枠を取り、Ready に達する",
             lambda v: v.f("R#0", READY) and v.f("M#1", READY) and v.f("L#1", READY))],
         "遅らせた Remove の後の再要求")
    case("tree_preload_before_physical_load", "fork", "SceneDirector.Loading.cs の LoadSceneBase の再帰",
         ["Add(P)", "P#0:E:PreLoad.ok", "M#0:E:PreLoad.ok", "N#0:E:PreLoad.ok",
          ex("必須の孫 L の PreLoad が済むまで、根 P は実体のロードを始めない",
             lambda v: v.f("P#0", FL) == F_NONE and v.f("L#0", FL) == E_PRE),
          "L#0:E:PreLoad.fail",
          ex("孫の失敗で根も失敗し、実体のロードは 1 つも始まっていない",
             lambda v: v.f("P#0", CLOSED) == C_FAILED and v.phys_total() == 0
             and all(m[FL] != E_PHYS for m in v.insts)),
          DRAIN,
          ex("全部の個体が終わり、実体は 1 つもロードされなかった", lambda v: v.all_ended() and v.phys_total() == 0)],
         "木の PreLoad が先、実体は後（孫以下を含む）")
    case("third_request_keeps_demand", "single", "PR #315 のレビュー（要求の数え方）",
         ["Add(A)", "Add(A)", "Add(A)", "Withdraw(A#0)", "Withdraw(A#0)",
          ex("3 件のうち 2 件を取り下げても、残る 1 件の需要で個体は閉じない",
             lambda v: v.f("A#0", CLOSED) == 0 and v.f("A#0", PEND) == 1),
          "A#0:E:PreLoad.ok", "A#0:E:PhysLoad.ok", "A#0:E:Logic.ok", "OnStabled.ok(A#0)",
          ex("残った要求は Ready を受け取る", lambda v: v.f("A#0", READY) == 1)],
         "要求は 1 件ずつ数える")
    case("child_end_restarts_parent", "ondemand_exit", "PR #315 のレビュー（pump の見直し）",
         ["Add(D)", "P#0:E:PreLoad.ok", "P#0:E:PhysLoad.ok", "P#0:E:Logic.ok", "OnStabled.ok(P#0)",
          "D#0:E:PreLoad.ok", "D#0:E:PhysLoad.ok", "D#0:E:Logic.ok", "OnStabled.ok(D#0)", "Remove(P#0)",
          DRAIN,
          ex("子の終わりの後で、親の片付けも最後まで進む（外からの入力なしで）", lambda v: v.all_ended())],
         "1 件でも進んだら、全部の個体を見直す")
    case("quarantined_required_child", "poison", "PR #315 のレビュー（隔離の後の再生成）",
         ["Add(P)", "P#0:E:PreLoad.ok", "Remove(P#0)", "Add(P)", "A#0:E:PreLoad.canceled", "B#0:E:PreLoad.canceled",
          "A#0:X:Finalize.done", "B#0:X:Finalize.done", "A#0:X:ReleaseScope.ok", "B#0:X:ReleaseScope.releaseFailed",
          "P#0:X:Finalize.done", "P#0:X:ReleaseScope.ok", "P#1:E:PreLoad.ok",
          ex("隔離された必須の子 B を持つ新しい親 P#1 は、失敗で閉じる", lambda v: v.f("P#1", CLOSED) == C_FAILED),
          ex("新しい子 A#1・B#1 は、どの段も始めていない",
             lambda v: all(m[FL] == F_NONE and m[ENT] == 0 for lbl, m in v.by.items() if lbl in ("A#1", "B#1"))),
          DRAIN,
          ex("全部の個体が終わる", lambda v: v.all_ended())],
         "閉じる規則を、効果を始める規則より先に適用する")
    case("ancestor_with_own_demand_survives", "ondemand_fault",
         "SceneFailureReclaimTests.AutoCreatedAncestorJoiner_ChildPreLoadFault_AncestorReachesReady（AC16）",
         ["Add(D)", "Add(P)", "P#0:E:PreLoad.ok", "P#0:E:PhysLoad.ok", "P#0:E:Logic.ok", "D#0:E:PreLoad.fail",
          "OnStabled.ok(P#0)",
          ex("直接の要求を持つ祖先は、子の失敗の後も Ready に達する",
             lambda v: v.f("P#0", READY) == 1 and v.f("P#0", CLOSED) == 0),
          DRAIN,
          ex("子は失敗で終わり、その要求は失敗で決着する",
             lambda v: v.f("D#0", END) == END_FAILED and v.f("D#0", OUT) == C_FAILED)],
         "要求の子の失敗は、親に作用しない")
    case("ondemand_child_starts_at_parent_active", "ondemand_race",
         "契約の変更 Δ6・Δ7 の印（今の実装と違うのは意図。K2 で測る）",
         ["Add(D)", "P#0:E:PreLoad.ok",
          ex("Δ7: 名前だけの Add で親を自動生成した時、子の PreLoad は親が Active になるまで始まらない"
             "（今の実装は、親が PreLoaded の間に子の PreLoad を走らせる）",
             lambda v: v.f("D#0", FL) == F_NONE and v.f("D#0", DEPTH) == 0),
          "P#0:E:PhysLoad.ok", "P#0:E:Logic.ok",
          ex("Δ6: 子は親の Active で始まる（親の OnStabled の戻りを待たない）",
             lambda v: v.f("P#0", STAB) == 1 and v.f("D#0", FL) == E_PRE)],
         "要求の子が始まる時点")
    return C


def run_case(case, order, mutation=None):
    """契約の例を 1 つ流す。合えば None、合わなければ (理由, 済んだ歩)。"""
    model = Model(case["cfg"], mutation, order, True)
    s = model.initial()
    done = []
    try:
        for st in case["steps"]:
            if st == DRAIN:
                for _ in range(500):
                    nxt = [t for label, t in model.successors(s)
                           if label.endswith((".ok", ".done")) or label.startswith("OnStabled.ok(")]
                    if not nxt:
                        break
                    s = nxt[0]
                    model.check_state(s)
                else:
                    return "始まっている段を流し切れない", done
            elif isinstance(st, str):
                hit = [t for label, t in model.successors(s) if label == st]
                if not hit:
                    return "歩「%s」を出せない" % st, done
                s = hit[0]
                model.check_state(s)
            else:
                text, fn = st
                if not fn(View(model, s)):
                    return "期待と違う: " + text, done
            done.append(st if isinstance(st, str) else "期待: " + st[0])
    except Violation as v:
        return "違反: %s" % v, done
    except Prune:
        return "世代の上限に当たった", done
    except KeyError as e:
        return "期待が指す個体が居ない: %s" % e, done
    return None


def fmt(r):
    return "%-10s states=%-8d transitions=%-9d quiescent=%-7d prunes=%d" % (
        r["status"], r["states"], r["transitions"], r["quiescent"], r["prunes"])


def print_trace(r, indent="    "):
    if r.get("violation"):
        print(indent + "違反: " + r["violation"])
    if r.get("trace"):
        for k, step in enumerate(r["trace"]):
            print(indent + "  %2d. %s" % (k + 1, step))


def _run_base(name, order, conf, max_states):
    t0 = time.time()
    r = explore(Model(scenarios()[name], None, order, conf), max_states, want_trace=True)
    return r, time.time() - t0


def _run_mutation(mutation, conf, max_states):
    """順 → シナリオ → 止まらないはずの hook の待ち、の順に流し、最初に FAIL になった所で止める。"""
    incomplete = []
    for order in ORDERS:
        for name, cfg in scenarios().items():
            r = explore(Model(cfg, mutation, order, conf), max_states)
            if r["status"] == "FAIL":
                return "%s / %s" % (order, name), r, incomplete
            if r["status"] == "INCOMPLETE":
                incomplete.append("%s/%s" % (order, name))
        for cfg, expect in hazards():
            if expect != "PASS":
                continue
            r = explore(Model(cfg, mutation, order, conf), max_states)
            if r["status"] == "FAIL":
                return "%s / hook の待ち %s" % (order, cfg.name), r, incomplete
        for case in contract_cases():
            err = run_case(case, order, mutation)
            if err:
                return "%s / 契約の例 %s" % (order, case["name"]), {"violation": err[0], "trace": err[1]}, incomplete
    return None, None, incomplete


def _run_hazard(name, order, conf, max_states):
    cfg = [c for c, _ in hazards() if c.name == name][0]
    return explore(Model(cfg, None, order, conf), max_states)


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--all", action="store_true", help="全シナリオ、hook の待ちの地図、変異の行列を流す")
    ap.add_argument("--base-only", action="store_true", help="--all のうち、設計のままの探索だけ")
    ap.add_argument("--scenario")
    ap.add_argument("--hazard")
    ap.add_argument("--case", help="契約の例を 1 つ流す")
    ap.add_argument("--mutation")
    ap.add_argument("--order", default="root_last", choices=ORDERS)
    ap.add_argument("--trace", action="store_true")
    ap.add_argument("--max-states", type=int, default=3_000_000)
    ap.add_argument("--no-confluence", action="store_true")
    ap.add_argument("--jobs", type=int, default=3, help="--all の並列の数")
    args = ap.parse_args(argv)
    try:
        sys.stdout.reconfigure(encoding="utf-8")
    except Exception:
        pass
    S = scenarios()
    H = hazards()
    conf = not args.no_confluence
    rc = 0

    if args.case:
        case = [c for c in contract_cases() if c["name"] == args.case][0]
        err = run_case(case, args.order, args.mutation)
        print("%s order=%s mutation=%s: %s" % (case["name"], args.order, args.mutation, "FAIL" if err else "PASS"))
        if err:
            print("    " + err[0])
            for k, step in enumerate(err[1]):
                print("      %2d. %s" % (k + 1, step))
        return 1 if err else 0

    if args.scenario or args.hazard:
        if args.scenario:
            cfg = S[args.scenario]
        else:
            cfg = [c for c, _ in H if c.name == args.hazard][0]
        t0 = time.time()
        r = explore(Model(cfg, args.mutation, args.order, conf), args.max_states)
        print("%s order=%s mutation=%s: %s (%.1fs)" % (cfg.name, args.order, args.mutation, fmt(r), time.time() - t0))
        print_trace(r)
        return 0 if r["status"] == "PASS" else 1

    if not args.all:
        ap.print_help()
        return 2

    import concurrent.futures as cf
    t_all = time.time()
    with cf.ProcessPoolExecutor(max_workers=args.jobs) as pool:
        base = {(name, o): pool.submit(_run_base, name, o, conf, args.max_states) for o in ORDERS for name in S}
        haz, muts = {}, {}
        if not args.base_only:
            haz = {(cfg.name, o): pool.submit(_run_hazard, cfg.name, o, conf, args.max_states)
                   for o in ORDERS for cfg, _ in H}
            muts = {m: pool.submit(_run_mutation, m, conf, args.max_states) for m in MUTATIONS}

        print("== 1. 設計のままの探索（全部 PASS でなければ設計の誤り） ==")
        print("   予算 = (Add, Remove, 取り下げ, 前進の失敗, 解放の失敗, Dispose) の回数の上限")
        for o in ORDERS:
            total = 0
            print("  -- 撤去の順 %s --" % o)
            for name, cfg in S.items():
                r, sec = base[(name, o)].result()
                total += r["states"]
                print("  %-15s %s (%.0fs) 予算 %s" % (name, fmt(r), sec, cfg.budgets))
                if r["status"] != "PASS":
                    rc = 1
                    print_trace(r)
            print("  状態の合計 %d" % total)
        print("  シナリオの中身:")
        for name, cfg in S.items():
            print("    %-15s %s" % (name, cfg.note))

        if not args.base_only:
            print("\n== 2. hook の中の await の地図（PASS = 止まらない / FAIL = 止まる。期待と違えば設計か契約の誤り） ==")
            for cfg, expect in H:
                line = []
                for o in ORDERS:
                    r = haz[(cfg.name, o)].result()
                    ok = r["status"] == expect
                    if not ok:
                        rc = 1
                    line.append("%s=%s%s" % (o, r["status"], "" if ok else "（不一致）"))
                print("  期待=%-4s %-34s %-48s %s" % (expect, " ".join(line), cfg.name, cfg.note))
                if args.trace:
                    r = haz[(cfg.name, ORDERS[0])].result()
                    if r["status"] == "FAIL":
                        print_trace(r, "         ")

            print("\n== 3. 契約の例（入力列 → 期待する観測。今の製品の test・仕様と、レビューの反例から起こした） ==")
            for case in contract_cases():
                line = []
                for o in ORDERS:
                    err = run_case(case, o)
                    if err:
                        rc = 1
                    line.append("%s=%s" % (o, "FAIL（%s。%d 歩目）" % (err[0], len(err[1]) + 1) if err else "PASS"))
                print("  %-34s %-40s %s" % (" ".join(line), case["name"], case["note"]))
                print("  %-34s   出どころ: %s" % ("", case["source"]))

            print("\n== 4. 変異（規則を 1 つ壊す。どこでも FAIL にならない変異は「未検出」） ==")
            for mutation, desc in MUTATIONS.items():
                hit, r, incomplete = muts[mutation].result()
                if hit:
                    print("  検出   %-30s %s\n         最初の検出: %s / %s（%d 歩）" % (
                        mutation, desc, hit, r["violation"], len(r["trace"] or [])))
                    if args.trace:
                        print_trace(r, "         ")
                else:
                    rc = 1
                    print("  未検出 %-30s %s%s" % (mutation, desc,
                                                  "（未完走: %s）" % ",".join(incomplete) if incomplete else ""))
    print("\n所要 %.0f 秒。終了コード %d（0 = 設計のままは全部 PASS、hook の地図は期待と一致、契約の例は全部 PASS、変異は全部検出）"
          % (time.time() - t_all, rc))
    return rc


if __name__ == "__main__":
    sys.exit(main())
