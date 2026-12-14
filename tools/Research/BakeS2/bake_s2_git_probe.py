#!/usr/bin/env python3
"""Bake Pipeline S2 の調査スクリプト（research spike。製品コードではない）。

Git の tree と diff だけで、Bake の入力宣言に対する版差を数える。Unity を起動しない。
LFS の実体を読まない（LFS の file は pointer の blob だけを見る）。標準ライブラリと git だけを使う。

使い方（repo のルートで。python 3.9 以上）:

  python3 -I tools/Research/BakeS2/bake_s2_git_probe.py select   [--commit C]
  python3 -I tools/Research/BakeS2/bake_s2_git_probe.py refs     [--commit C]
  python3 -I tools/Research/BakeS2/bake_s2_git_probe.py events   [--out DIR]
  python3 -I tools/Research/BakeS2/bake_s2_git_probe.py adopted  [--out DIR]
  python3 -I tools/Research/BakeS2/bake_s2_git_probe.py pair     A B [--label L]
  python3 -I tools/Research/BakeS2/bake_s2_git_probe.py check    --base A [--target T] [--decl FILE]
  python3 -I tools/Research/BakeS2/bake_s2_git_probe.py make-manifest --commit C [--decl FILE] > m.json
  python3 -I tools/Research/BakeS2/bake_s2_git_probe.py match-manifest m.json [--first-parent-of C] [--since D]

--repo で対象の repo を、--decl-file で宣言の JSON を変えられる（既定は同じディレクトリの declarations.json）。
判定の規則は docs/handoff/BAKE_PIPELINE_S2_GIT_SPIKE.md §2〜§3 が正。
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
import posixpath
import re
import subprocess
import sys
import time
from collections import Counter, defaultdict
from pathlib import Path

HERE = Path(__file__).resolve().parent
GUID_RE = re.compile(rb"guid: ([0-9a-f]{32})")
META_GUID_RE = re.compile(rb"^guid: ([0-9a-f]{32})", re.M)
KEY_RE = re.compile(r"^\s*(?:-\s+)?([A-Za-z_][A-Za-z0-9_]*):")
EMPTY_TREE = "4b825dc642cb6eb9a060e54bf8d69288fbee4904"
LFS_HEAD = b"version https://git-lfs.github.com/spec/v1"
YAML_EXT = {
    ".unity", ".mat", ".asset", ".prefab", ".lighting", ".controller", ".anim", ".physicmaterial",
    ".mask", ".overridecontroller", ".playable", ".signal", ".terrainlayer", ".spriteatlas",
    ".rendertexture", ".cubemap", ".flare", ".giparams", ".mixer", ".brush",
}
CODE_EXT = {".cs", ".dll", ".asmdef", ".asmref"}


# --------------------------------------------------------------------------- git

class Git:
    def __init__(self, repo: str):
        self.repo = repo
        self._batch = None
        self._blob_cache: dict[str, bytes] = {}
        self._tree_cache: dict[str, dict[str, str]] = {}

    def run(self, *args: str, check: bool = True, env: dict | None = None) -> str:
        p = subprocess.run(["git", "-C", self.repo, *args], capture_output=True, env=env)
        if check and p.returncode != 0:
            raise RuntimeError(f"git {' '.join(args)} failed ({p.returncode}): {p.stderr.decode(errors='replace')}")
        return p.stdout.decode("utf-8", errors="surrogateescape")

    def rc(self, *args: str) -> int:
        return subprocess.run(["git", "-C", self.repo, *args], capture_output=True).returncode

    def rev(self, r: str) -> str:
        return self.run("rev-parse", "--verify", r + "^{commit}").strip()

    def tree(self, commit: str) -> dict[str, str]:
        """path -> blob oid（file だけ。submodule と symlink は oid のまま）。"""
        if commit not in self._tree_cache:
            out = self.run("ls-tree", "-r", "-z", "--full-tree", commit)
            m: dict[str, str] = {}
            for rec in out.split("\0"):
                if not rec:
                    continue
                meta, path = rec.split("\t", 1)
                _mode, typ, oid = meta.split(" ")
                if typ == "blob":
                    m[path] = oid
            if len(self._tree_cache) > 64:
                self._tree_cache.clear()
            self._tree_cache[commit] = m
        return self._tree_cache[commit]

    def blob(self, oid: str) -> bytes:
        if oid in self._blob_cache:
            return self._blob_cache[oid]
        if self._batch is None:
            self._batch = subprocess.Popen(["git", "-C", self.repo, "cat-file", "--batch"],
                                           stdin=subprocess.PIPE, stdout=subprocess.PIPE)
        self._batch.stdin.write((oid + "\n").encode())
        self._batch.stdin.flush()
        header = self._batch.stdout.readline().decode()
        parts = header.split()
        if len(parts) < 3 or parts[1] == "missing":
            raise RuntimeError(f"blob {oid} missing")
        size = int(parts[2])
        data = self._batch.stdout.read(size)
        self._batch.stdout.read(1)
        self._blob_cache[oid] = data
        return data

    def diff_paths(self, a: str, b: str) -> list[tuple[str, str]]:
        """(status, path) の一覧。rename 検出なし（blob を読まない）。"""
        out = self.run("diff-tree", "-r", "-z", "--no-renames", "--name-status", a, b)
        items = out.split("\0")
        res = []
        i = 0
        while i < len(items) - 1:
            st = items[i]
            if not st:
                i += 1
                continue
            res.append((st[0], items[i + 1]))
            i += 2
        return res

    def subject(self, c: str) -> str:
        return self.run("log", "-1", "--format=%h %ad %s", "--date=short", c).strip()


# --------------------------------------------------------------------------- declarations

def expand(s: str, v: dict[str, str]) -> str:
    for k, val in v.items():
        s = s.replace("${" + k + "}", val)
    return s


class Decl:
    def __init__(self, name: str, spec: dict, roles: dict[str, list[str]], v: dict[str, str]):
        self.name = name
        self.kind = spec["kind"]
        self.description = spec.get("description", "")
        self.dirs = [expand(d, v).rstrip("/") for d in spec.get("dirs", [])]
        self.files = set(expand(f, v) for f in spec.get("files", []))
        if self.kind == "files":
            for r in spec["from"]:
                self.files.update(roles[r])
        self.ancestors: set[str] = set()
        if self.kind == "cone":
            for d in self.dirs:
                parts = d.split("/")
                for i in range(len(parts)):
                    self.ancestors.add("/".join(parts[:i]))

    def match(self, path: str) -> bool:
        if path in self.files:
            return True
        if self.kind == "direct-children":
            return posixpath.dirname(path) in self.dirs
        if self.kind in ("recursive", "cone"):
            if any(path.startswith(d + "/") for d in self.dirs):
                return True
            if self.kind == "cone":
                return posixpath.dirname(path) in self.ancestors
        return False

    def pathspec(self) -> list[str]:
        """同じ選択を git の pathspec で書いたもの（git diff --quiet A B -- <これ> で使える）。"""
        specs = [":(literal)" + f for f in sorted(self.files)]
        if self.kind == "direct-children":
            specs += [":(glob)" + d + "/*" for d in self.dirs]
        elif self.kind == "recursive":
            specs += [":(literal)" + d + "/" for d in self.dirs]
        elif self.kind == "cone":
            specs += [":(literal)" + d + "/" for d in self.dirs]
            specs += [":(glob)" + (a + "/*" if a else "*") for a in sorted(self.ancestors)]
        return specs


class Config:
    def __init__(self, path: Path):
        raw = json.loads(path.read_text(encoding="utf-8"))
        self.raw = raw
        v = raw["vars"]
        self.vars = v
        r = raw["roles"]
        with_meta = r.get("withMeta", True)
        self.roles: dict[str, list[str]] = {}
        for role in ("io", "input", "output"):
            items = [expand(x, v) for x in r[role]]
            if with_meta:
                items = items + [x + ".meta" for x in items]
            self.roles[role] = items
        self.role_assets = {role: [expand(x, v) for x in r[role]] for role in ("io", "input", "output")}
        self.output_dirs = [expand(x, v) for x in r.get("outputDirs", [])]
        self.decls = {n: Decl(n, s, self.roles, v) for n, s in raw["declarations"].items()}
        self.env = {k: [expand(x, v) for x in vals] for k, vals in raw["environment"].items()}
        self.scene_output_keys = set(raw["sceneOutputKeys"])
        self.ref_roots = [a for role in raw["refRoots"] for a in self.role_assets[role]]
        self.adopted = raw["adoptedCommit"]
        self.base = raw["baseCommit"]
        self.since = raw["windowSince"]

    def env_category(self, path: str) -> str | None:
        for cat, items in self.env.items():
            for it in items:
                if path == it or path.startswith(it.rstrip("/") + "/"):
                    return cat
        return None

    def is_output(self, path: str) -> bool:
        if path in self.roles["output"]:
            return True
        return any(path.startswith(d + "/") or path == d + ".meta" for d in self.output_dirs)

    def is_io(self, path: str) -> bool:
        return path in self.roles["io"]


# --------------------------------------------------------------------------- REF: static guid closure

class RefIndex:
    """tree ごとの guid -> path と、Scene 等の YAML からの guid 参照の閉包。"""

    def __init__(self, git: Git):
        self.git = git
        self._meta_guid: dict[str, str | None] = {}   # meta blob oid -> guid
        self._refs: dict[str, list[str]] = {}          # blob oid -> guids

    def guid_map(self, tree: dict[str, str]) -> dict[str, str]:
        m = {}
        for path, oid in tree.items():
            if not path.endswith(".meta") or not path.startswith("unity/"):
                continue
            if oid not in self._meta_guid:
                g = META_GUID_RE.search(self.git.blob(oid)[:512])
                self._meta_guid[oid] = g.group(1).decode() if g else None
            g = self._meta_guid[oid]
            if g:
                m[g] = path[: -len(".meta")]
        return m

    def refs_of(self, oid: str) -> list[str]:
        if oid not in self._refs:
            data = self.git.blob(oid)
            if data.startswith(LFS_HEAD) or b"\0" in data[:8000]:
                self._refs[oid] = []
            else:
                self._refs[oid] = sorted(set(g.decode() for g in GUID_RE.findall(data)))
        return self._refs[oid]

    def closure(self, commit: str, roots: list[str]) -> dict:
        tree = self.git.tree(commit)
        gmap = self.guid_map(tree)
        seen: set[str] = set()
        external: set[str] = set()
        stack = [r for r in roots if r in tree]
        missing_roots = [r for r in roots if r not in tree]
        while stack:
            p = stack.pop()
            if p in seen:
                continue
            seen.add(p)
            ext = posixpath.splitext(p)[1].lower()
            if ext not in YAML_EXT or p not in tree:
                continue
            for g in self.refs_of(tree[p]):
                tp = gmap.get(g)
                if tp is None:
                    external.add(g)
                elif tp not in seen:
                    stack.append(tp)
        return {"paths": seen, "external": external, "missingRoots": missing_roots}


def closure_paths_with_meta(cl: dict) -> set[str]:
    s = set(cl["paths"])
    s.update(p + ".meta" for p in cl["paths"])
    return s


# --------------------------------------------------------------------------- classification

def scene_change_side(git: Git, cfg: Config, a: str, b: str, path: str, status: str) -> str:
    """io Scene の差分を 'io-in'（入力側）か 'io-out'（出力参照だけ）に分ける。.meta は入力側。"""
    if path.endswith(".meta") or status in ("A", "D"):
        return "io-in"
    out = git.run("diff", "--no-ext-diff", "--no-textconv", "-U0", a, b, "--", path)
    has_out = False
    for line in out.splitlines():
        if not line or line[0] not in "+-" or line.startswith(("+++", "---")):
            continue
        m = KEY_RE.match(line[1:])
        if m and m.group(1) in cfg.scene_output_keys:
            has_out = True
            continue
        return "io-in"
    return "io-out" if has_out else "io-in"


def classify(git: Git, cfg: Config, refidx: RefIndex, a: str, b: str, changes: list[tuple[str, str]],
             closure_cache: dict) -> dict[str, str]:
    """各 path を 1 つの分類に写す（§3 の順）。"""
    res: dict[str, str] = {}
    need_ref = any(p.startswith("unity/Assets/") or p.startswith("unity/Packages/") for _, p in changes)
    refset: set[str] = set()
    if need_ref:
        for c in (a, b):
            if c not in closure_cache:
                closure_cache[c] = closure_paths_with_meta(refidx.closure(c, cfg.ref_roots))
            refset |= closure_cache[c]
    for st, p in changes:
        if cfg.is_output(p):
            res[p] = "output"
        elif cfg.is_io(p):
            res[p] = scene_change_side(git, cfg, a, b, p, st)
        elif p in refset:
            ext = posixpath.splitext(p[:-5] if p.endswith(".meta") else p)[1].lower()
            res[p] = "ref-code" if ext in CODE_EXT else "ref-in"
        else:
            cat = cfg.env_category(p)
            res[p] = ("env-" + cat) if cat else "unrelated"
    return res


INPUT_CATS = {"io-in", "ref-in"}
OUTPUT_CATS = {"output", "io-out"}


def judge(decl: Decl, cats: dict[str, str]) -> str:
    """§3 の判定。candidate-lucky は、入力の変更を宣言が覆わず、別の path で偶然に候補になったもの。"""
    hit = [p for p in cats if decl.match(p)]
    has_input = any(c in INPUT_CATS for c in cats.values())
    if not hit:
        return "miss" if has_input else "negative"
    hit_cats = {cats[p] for p in hit}
    if hit_cats & INPUT_CATS:
        return "candidate-ok"
    if has_input:
        return "candidate-lucky"
    if hit_cats & OUTPUT_CATS:
        return "output-only"
    return "over"


# --------------------------------------------------------------------------- commands

def cmd_select(git: Git, cfg: Config, args) -> int:
    c = git.rev(args.commit or cfg.base)
    tree = git.tree(c)
    fileset = set(cfg.decls["FILE"].files)
    t0 = time.perf_counter()
    print(f"commit {c}  tree paths {len(tree)}")
    print("| 宣言 | 種類 | 選択 path | 38 件のうち在る | 7 Scene | pathspec で数えた数 |")
    print("|---|---|---:|---:|---:|---:|")
    for name, d in cfg.decls.items():
        sel = [p for p in tree if d.match(p)]
        n38 = len([p for p in sel if p in fileset])
        nsc = len([p for p in sel if p in cfg.role_assets["io"]])
        # 同じ選択を git の pathspec だけで数える（空 tree との diff。glob magic も効く）
        out = git.run("diff", "--name-only", "--no-renames", EMPTY_TREE, c, "--", *d.pathspec())
        print(f"| {name} | {d.kind} | {len(sel)} | {n38} | {nsc} | {len([l for l in out.splitlines() if l])} |")
    print(f"\n所要 {time.perf_counter() - t0:.3f} s")
    return 0


def cmd_refs(git: Git, cfg: Config, args) -> int:
    c = git.rev(args.commit or cfg.base)
    refidx = RefIndex(git)
    t0 = time.perf_counter()
    cl = refidx.closure(c, cfg.ref_roots)
    dt = time.perf_counter() - t0
    fileset = set(cfg.decls["FILE"].files)
    print(f"commit {c}  REF closure {len(cl['paths'])} assets, repo 外の guid {len(cl['external'])}, 所要 {dt:.2f} s")
    for p in sorted(cl["paths"]):
        flags = []
        if p in fileset:
            flags.append("FILE")
        for n, d in cfg.decls.items():
            if n != "FILE" and d.match(p):
                flags.append(n)
        print(f"  {p}  [{','.join(flags) or '宣言外'}]")
    print("repo 外の guid（package / built-in）:")
    for g in sorted(cl["external"]):
        print("  " + g)
    if cl["missingRoots"]:
        print("tree に無い root:", cl["missingRoots"])
    return 0


def window_commits(git: Git, cfg: Config, first_parent: bool) -> list[str]:
    args = ["rev-list", "--reverse", "--since=" + cfg.since]
    args += ["--first-parent"] if first_parent else ["--no-merges"]
    args.append(cfg.base)
    return [l for l in git.run(*args).splitlines() if l]


def cmd_events(git: Git, cfg: Config, args) -> int:
    t0 = time.perf_counter()
    refidx = RefIndex(git)
    commits = window_commits(git, cfg, first_parent=False)
    closure_cache: dict = {}
    counts = {n: Counter() for n in cfg.decls}
    notable = []
    cat_totals = Counter()
    env_events = defaultdict(list)
    status_events = []
    for c in commits:
        parents = git.run("rev-list", "--parents", "-n", "1", c).split()
        p = parents[1] if len(parents) > 1 else None
        if p is None:
            continue
        changes = git.diff_paths(p, c)
        if not changes:
            continue
        cats = classify(git, cfg, refidx, p, c, changes, closure_cache)
        for cat in set(cats.values()):
            cat_totals[cat] += 1
        for cat in set(cats.values()):
            if cat.startswith("env-"):
                env_events[cat].append(c)
        per = {}
        for n, d in cfg.decls.items():
            j = judge(d, cats)
            counts[n][j] += 1
            per[n] = j
        rel = {pth: cat for pth, cat in cats.items() if cat != "unrelated"}
        interesting = any(j in ("miss", "over", "output-only", "candidate-lucky") for j in per.values()) or rel
        if interesting:
            # 追加・削除の事象（入力の追加・削除・移動の手掛かり）
            st_rel = [(st, pth) for st, pth in changes if pth in rel or any(d.match(pth) for d in cfg.decls.values())]
            adds_dels = [(st, pth) for st, pth in st_rel if st in ("A", "D")]
            notable.append({
                "commit": c, "subject": git.subject(c), "judge": per,
                "categories": dict(Counter(cats.values())),
                "relevant": rel, "addsDeletes": adds_dels,
                "declHits": {n: sorted(pth for pth in cats if d.match(pth)) for n, d in cfg.decls.items()},
            })
    dt = time.perf_counter() - t0
    result = {
        "base": git.rev(cfg.base), "since": cfg.since, "nonMergeCommits": len(commits),
        "elapsedSeconds": round(dt, 2), "counts": {n: dict(c) for n, c in counts.items()},
        "commitsByCategory": dict(cat_totals),
        "envEvents": {k: [git.subject(c) for c in v] for k, v in env_events.items()},
        "notable": notable,
    }
    write_out(args, "events.json", result)
    print(f"non-merge commits {len(commits)}  所要 {dt:.1f} s")
    print("\n| 宣言 | 正しい候補 | 偶然の候補 | 過剰な候補 | 出力だけの候補 | 見逃し | 当たらず（正しい） |")
    print("|---|---:|---:|---:|---:|---:|---:|")
    for n, c in counts.items():
        print(f"| {n} | {c['candidate-ok']} | {c['candidate-lucky']} | {c['over']} | {c['output-only']} | {c['miss']} | {c['negative']} |")
    print("\n分類ごとの commit 数:", dict(cat_totals))
    print("\n環境の変更:")
    for k, v in result["envEvents"].items():
        print(f"  {k}: {len(v)} commits")
        for s in v[:40]:
            print("    " + s)
    print("\n注目する commit（候補・見逃し・過剰・出力・関係する path のいずれか）:", len(notable))
    for e in notable:
        if args.all or any(j in ("miss", "candidate-lucky") for j in e["judge"].values()) or e["relevant"] or e["addsDeletes"]:
            print(f"- {e['subject']}")
            print(f"    判定 {e['judge']}")
            print(f"    分類 {e['categories']}")
            for pth, cat in sorted(e["relevant"].items())[:12]:
                print(f"      {cat:10s} {pth}")
            if len(e["relevant"]) > 12:
                print(f"      ... 他 {len(e['relevant']) - 12}")
            for st, pth in e["addsDeletes"][:8]:
                print(f"      {st} {pth}")
    return 0


def cmd_adopted(git: Git, cfg: Config, args) -> int:
    refidx = RefIndex(git)
    a = git.rev(args.adopted or cfg.adopted)
    targets = [c for c in window_commits(git, cfg, first_parent=True) if git.rc("merge-base", "--is-ancestor", a, c) == 0]
    closure_cache: dict = {}
    rows = []
    t_quiet = []
    for t in targets:
        changes = git.diff_paths(a, t)
        cats = classify(git, cfg, refidx, a, t, changes, closure_cache)
        row = {"target": t, "subject": git.subject(t)}
        for n, d in cfg.decls.items():
            row[n] = any(d.match(p) for p in cats)
        row["refInput"] = sorted(p for p, c in cats.items() if c in INPUT_CATS)
        row["output"] = sorted(p for p, c in cats.items() if c in OUTPUT_CATS)
        row["env"] = sorted({c for c in cats.values() if c.startswith("env-")})
        row["code"] = sorted(p for p, c in cats.items() if c == "ref-code")
        # pathspec による git だけの判定と python の規則が一致するかを FILE / DIR_SEASON で検算し、時間を測る
        for n in ("FILE", "DIR_SEASON", "DIR_FINE", "CONE6"):
            s = time.perf_counter()
            rc = git.rc("diff", "--quiet", "--no-renames", a, t, "--", *cfg.decls[n].pathspec())
            t_quiet.append(time.perf_counter() - s)
            if rc not in (0, 1):  # 0 = 差なし、1 = 差あり。他は git の失敗で、「変更なし」に数えない
                raise RuntimeError(f"git diff --quiet {a[:8]} {t[:8]} ({n}) failed ({rc})")
            row[n + "_gitQuietChanged"] = (rc == 1)
            if (rc == 1) != row[n]:
                row.setdefault("mismatch", []).append(n)
        rows.append(row)
    result = {"adopted": a, "targets": len(targets), "rows": rows,
              "gitDiffQuietSeconds": {"max": round(max(t_quiet), 3) if t_quiet else None,
                                      "median": round(sorted(t_quiet)[len(t_quiet) // 2], 3) if t_quiet else None}}
    write_out(args, "adopted.json", result)
    names = list(cfg.decls)
    print(f"採用 commit {a[:8]} から first-parent の {len(targets)} 版。git diff --quiet の所要 中央値 {result['gitDiffQuietSeconds']['median']} s、最大 {result['gitDiffQuietSeconds']['max']} s")
    agg = {n: Counter() for n in names}
    for r in rows:
        truth = bool(r["refInput"])
        for n in names:
            key = ("候補" if r[n] else "変更なし") + "/" + ("REF入力差あり" if truth else "REF入力差なし")
            agg[n][key] += 1
    print("\n| 宣言 | 候補/REF入力差あり | 候補/REF入力差なし（過剰） | 変更なし/REF入力差あり（見逃し） | 変更なし/REF入力差なし |")
    print("|---|---:|---:|---:|---:|")
    for n in names:
        c = agg[n]
        print(f"| {n} | {c['候補/REF入力差あり']} | {c['候補/REF入力差なし']} | {c['変更なし/REF入力差あり']} | {c['変更なし/REF入力差なし']} |")
    mism = [r for r in rows if r.get("mismatch")]
    print(f"\npathspec と python の規則の不一致: {len(mism)} 件")
    envs = Counter(e for r in rows for e in r["env"])
    print("採用 commit からの環境の差（版の数）:", dict(envs))
    first_env = {}
    for r in rows:
        for e in r["env"]:
            first_env.setdefault(e, r["subject"])
    for e, s in first_env.items():
        print(f"  {e} が最初に差になった版: {s}")
    outs = [r for r in rows if r["output"]]
    print(f"出力の差がある版: {len(outs)}")
    return 0


def cmd_pair(git: Git, cfg: Config, args) -> int:
    """任意の 2 版（合成の commit を含む）を §3 の規則で判定する。exact rename も別に示す。"""
    a, b = git.rev(args.a), git.rev(args.b)
    refidx = RefIndex(git)
    changes = git.diff_paths(a, b)
    cats = classify(git, cfg, refidx, a, b, changes, {})
    rel = {p: c for p, c in cats.items() if c != "unrelated" or any(d.match(p) for d in cfg.decls.values())}
    print(f"{args.label or ''} {a[:8]} → {b[:8]}  変更 path {len(changes)}")
    for p, c in sorted(rel.items()):
        print(f"    {c:12s} {p}")
    renames = git.run("diff", "--name-status", "-M100%", "--diff-filter=R", a, b).strip()
    if renames:
        print("    exact rename（blob が同じ。-M100%）:")
        for l in renames.splitlines():
            print("      " + l)
    print("    判定 " + ", ".join(f"{n}={judge(d, cats)}" for n, d in cfg.decls.items()))
    return 0


def cmd_check(git: Git, cfg: Config, args) -> int:
    """作業ツリーを含めた判定。未取得（skip-worktree）・削除・未 commit・未追跡を分ける。"""
    a = git.rev(args.base)
    t = git.rev(args.target or "HEAD")
    d = cfg.decls[args.decl]
    ta, tt = git.tree(a), git.tree(t)
    paths = sorted({p for p in ta if d.match(p)} | {p for p in tt if d.match(p)})
    skip = set()
    for line in git.run("ls-files", "-t", "-z", "--", *d.pathspec()).split("\0"):
        if line.startswith("S "):
            skip.add(line[2:])
    wt = {}
    st_out = git.run("status", "--porcelain=v1", "-z", "--untracked-files=all", "--no-renames", "--", *d.pathspec())
    for rec in st_out.split("\0"):
        if len(rec) > 3:
            wt[rec[3:]] = rec[:2]
    for p in wt:
        if p not in paths and d.match(p):
            paths.append(p)
    counts = Counter()
    rows = []
    for p in sorted(paths):
        va, vt = ta.get(p), tt.get(p)
        version = "同じ" if va == vt else ("追加" if va is None else "削除" if vt is None else "変更")
        code = wt.get(p)
        if p in skip:
            local = "未取得（skip-worktree）"
        elif code is None:
            local = "作業ツリー一致" if vt is not None else "無し"
        elif code == "??":
            local = "未追跡"
        elif "D" in code:
            local = "作業ツリーで削除（未 commit）"
        else:
            local = "未 commit の変更"
        counts[(version, local)] += 1
        rows.append((p, version, local))
    print(f"宣言 {d.name}: base {a[:8]} → target {t[:8]}。path {len(rows)}")
    print("| 版の差 | 手元 | 件数 |\n|---|---|---:|")
    for (v, l), n in sorted(counts.items()):
        print(f"| {v} | {l} | {n} |")
    if args.verbose:
        for r in rows:
            if r[1] != "同じ" or r[2] not in ("作業ツリー一致",):
                print("  ", r)
    return 0


def expected_sha256(git: Git, oid: str) -> tuple[str, str]:
    """Unity の作業ツリーで sourceFiles が取る SHA-256 を git の blob から出す。(sha256, 由来)。"""
    data = git.blob(oid)
    if data.startswith(LFS_HEAD):
        m = re.search(rb"oid sha256:([0-9a-f]{64})", data)
        if m:
            return m.group(1).decode(), "lfs-pointer"
    return hashlib.sha256(data).hexdigest(), "blob"


def cmd_make_manifest(git: Git, cfg: Config, args) -> int:
    c = git.rev(args.commit)
    tree = git.tree(c)
    d = cfg.decls[args.decl]
    files = []
    for p in sorted(x for x in tree if d.match(x)):
        if not p.startswith("unity/"):
            continue
        sha, _src = expected_sha256(git, tree[p])
        files.append({"path": p[len("unity/"):], "sha256": sha})
    json.dump({"note": f"合成: {c} の tree から作った sourceFiles。実 Build の記録ではない", "sourceFiles": files},
              sys.stdout, indent=1, ensure_ascii=False)
    print()
    return 0


def cmd_match_manifest(git: Git, cfg: Config, args) -> int:
    m = json.loads(Path(args.manifest).read_text(encoding="utf-8-sig"))
    src = m.get("sourceFiles") or []
    if not src:
        print("sourceFiles が空。空の集合は全 commit に一致するので照合しない", file=sys.stderr)
        return 2
    if args.only_prefix:
        src = [f for f in src if f["path"].startswith(args.only_prefix)]
        if not src:
            print(f"prefix {args.only_prefix} に当たる sourceFiles が無い。空の集合は全 commit に一致するので照合しない", file=sys.stderr)
            return 2
    rev_args = ["rev-list"]
    if args.since:
        rev_args.append("--since=" + args.since)
    rev_args += ["--first-parent", args.first_parent_of] if args.first_parent_of else ["--all"]
    commits = [l for l in git.run(*rev_args).splitlines() if l]
    t0 = time.perf_counter()
    lfs_entries = 0
    full = []
    best = None
    for c in commits:
        tree = git.tree(c)
        mism = 0
        absent = 0
        for f in src:
            p = "unity/" + f["path"]
            oid = tree.get(p)
            if oid is None:
                absent += 1
                continue
            sha, origin = expected_sha256(git, oid)
            if origin == "lfs-pointer" and c == commits[0]:
                lfs_entries += 1
            if sha != f["sha256"].lower():
                mism += 1
        if mism == 0 and absent == 0:
            full.append(c)
        score = mism + absent
        if best is None or score < best[0]:
            best = (score, c, mism, absent)
    dt = time.perf_counter() - t0
    print(f"sourceFiles {len(src)} 件、走査した commit {len(commits)}、所要 {dt:.2f} s")
    # 一致は「記録した path の内容が同じ」候補であり、Build した commit の特定でも採用の証明でもない。
    # sourceFiles の外の source、環境、未 commit の差分、生成の根拠は区別しない。部分一致は候補にもしない
    print(f"記録対象の内容と全件一致する候補の commit: {len(full)}")
    for c in full[:20]:
        print("  " + git.subject(c))
    if len(full) > 20:
        print(f"  ... 他 {len(full) - 20}")
    if best:
        print(f"最も近い commit: {git.subject(best[1])}（不一致 {best[2]}、tree に無い {best[3]}）")
    return 0


def write_out(args, name: str, obj) -> None:
    if getattr(args, "out", None):
        os.makedirs(args.out, exist_ok=True)
        with open(os.path.join(args.out, name), "w", encoding="utf-8") as f:
            json.dump(obj, f, ensure_ascii=False, indent=1, default=sorted)


def main() -> int:
    # 出力は UTF-8 に固定する（Windows の既定の cp932 だと、make-manifest の JSON と表が化ける。-I は PYTHONUTF8 を読まない）
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--repo", default=".")
    ap.add_argument("--decl-file", default=str(HERE / "declarations.json"))
    sub = ap.add_subparsers(dest="cmd", required=True)
    s = sub.add_parser("select"); s.add_argument("--commit")
    s = sub.add_parser("refs"); s.add_argument("--commit")
    s = sub.add_parser("events"); s.add_argument("--out"); s.add_argument("--all", action="store_true")
    s = sub.add_parser("adopted"); s.add_argument("--out"); s.add_argument("--adopted")
    s = sub.add_parser("pair"); s.add_argument("a"); s.add_argument("b"); s.add_argument("--label")
    s = sub.add_parser("check"); s.add_argument("--base", required=True); s.add_argument("--target"); s.add_argument("--decl", default="FILE"); s.add_argument("-v", "--verbose", action="store_true")
    s = sub.add_parser("make-manifest"); s.add_argument("--commit", required=True); s.add_argument("--decl", default="FILE")
    s = sub.add_parser("match-manifest"); s.add_argument("manifest"); s.add_argument("--first-parent-of"); s.add_argument("--since"); s.add_argument("--only-prefix")
    args = ap.parse_args()
    git = Git(args.repo)
    cfg = Config(Path(args.decl_file))
    return {
        "select": cmd_select, "refs": cmd_refs, "events": cmd_events, "adopted": cmd_adopted,
        "pair": cmd_pair, "check": cmd_check, "make-manifest": cmd_make_manifest, "match-manifest": cmd_match_manifest,
    }[args.cmd](git, cfg, args)


if __name__ == "__main__":
    sys.exit(main())
