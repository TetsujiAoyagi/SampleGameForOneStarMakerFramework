"""Bake Pipeline S1 の観測用スクリプト（research spike。製品の道具ではない）。

docs/handoff/BAKE_PIPELINE_S1_LIGHTING_SPIKE.md の §3〜§4 で使う。Unity は起動しない。
Unity の外から file を読むだけで、repo を書き換えない（collect の出力先だけに書く）。

  snapshot <repo> <out.json>          unity/ の Assets・ProjectSettings・Packages・UserSettings の全 file の
                                      size と SHA-256、git status（ignored を含む）を記録する
  diff <a.json> <b.json>              2 つの snapshot の追加・削除・変更を出す
  collect <repo> <out-dir> <snap.json> [--also <a.json> ...]
                                      対象 38 path と、snap と比べて変わった file を out-dir へ写す
  scene-diff <old.unity> <new.unity>  Unity の YAML を object（fileID）単位で読み、変わった欄を出す
  deps <deps.json> <ref-commit>       Unity の GetDependencies の結果を S2 の REF と比べる
"""
from __future__ import annotations

import argparse
import difflib
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

SCOPES = ["unity/Assets", "unity/ProjectSettings", "unity/Packages", "unity/UserSettings"]
HERE = Path(__file__).resolve().parent
S2_DECL = HERE.parent / "BakeS2" / "declarations.json"
S2_PROBE = HERE.parent / "BakeS2" / "bake_s2_git_probe.py"


def _expand(s: str, v: dict) -> str:
    for k, val in v.items():
        s = s.replace("${" + k + "}", val)
    return s


def s2_roles() -> dict:
    d = json.loads(S2_DECL.read_text(encoding="utf-8"))
    v = d["vars"]
    roles = {r: [_expand(x, v) for x in d["roles"][r]] for r in ("io", "input", "output")}
    roles["outputDir"] = _expand(d["roles"]["outputDirs"][0], v)
    roles["sceneOutputKeys"] = d["sceneOutputKeys"]
    return roles


def target38() -> list[str]:
    r = s2_roles()
    ps = r["io"] + r["input"] + r["output"]
    return ps + [p + ".meta" for p in ps]


def sha256(p: Path) -> str:
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def cmd_snapshot(a):
    repo = Path(a.repo).resolve()
    files = {}
    for scope in SCOPES:
        root = repo / scope
        if not root.exists():
            continue
        for dp, dns, fns in os.walk(root):
            dns.sort()
            for fn in sorted(fns):
                p = Path(dp) / fn
                rel = p.relative_to(repo).as_posix()
                st = p.stat()
                files[rel] = {"size": st.st_size, "sha256": sha256(p), "mtimeNs": st.st_mtime_ns}
    st = subprocess.run(
        ["git", "-C", str(repo), "status", "--porcelain=v1", "--ignored", "--untracked-files=all", "--", "unity"],
        capture_output=True, text=True, encoding="utf-8", check=True).stdout.splitlines()
    noise = ("unity/Library/", "unity/Logs/", "unity/Temp/", "unity/obj/")
    st = [x for x in st if not x[3:].startswith(noise) and not x.endswith(".csproj")]
    head = subprocess.run(["git", "-C", str(repo), "rev-parse", "HEAD"], capture_output=True, text=True, check=True).stdout.strip()
    out = {"schema": 1, "head": head, "label": a.label, "scopes": SCOPES, "gitStatus": st, "files": files}
    Path(a.out).write_text(json.dumps(out, ensure_ascii=False, indent=0), encoding="utf-8")
    print(f"snapshot {a.label}: {len(files)} files, git status {len(st)} 行 -> {a.out}")


def load(p):
    return json.loads(Path(p).read_text(encoding="utf-8"))


def diff_sets(A, B):
    fa, fb = A["files"], B["files"]
    added = sorted(set(fb) - set(fa))
    removed = sorted(set(fa) - set(fb))
    changed = sorted(p for p in set(fa) & set(fb) if fa[p]["sha256"] != fb[p]["sha256"])
    touched = sorted(p for p in set(fa) & set(fb) if fa[p]["sha256"] == fb[p]["sha256"] and fa[p]["mtimeNs"] != fb[p]["mtimeNs"])
    return added, removed, changed, touched


def classify(p: str, roles: dict) -> str:
    base = p[:-5] if p.endswith(".meta") else p
    if base.startswith(roles["outputDir"] + "/") or base == roles["outputDir"]:
        return "output"
    if base in roles["io"]:
        return "io-scene"
    if base in roles["input"]:
        return "input"
    return "outside"


def cmd_diff(a):
    A, B = load(a.a), load(a.b)
    roles = s2_roles()
    added, removed, changed, touched = diff_sets(A, B)
    print(f"== {A['label']} -> {B['label']}  追加 {len(added)}・削除 {len(removed)}・変更 {len(changed)}・bytes 同じで mtime だけ変化 {len(touched)}")
    for kind, ps in (("A", added), ("D", removed), ("M", changed)):
        for p in ps:
            sa = A["files"].get(p, {}).get("size", "-")
            sb = B["files"].get(p, {}).get("size", "-")
            ha = A["files"].get(p, {}).get("sha256", "-")[:12]
            hb = B["files"].get(p, {}).get("sha256", "-")[:12]
            print(f"{kind}\t{classify(p, roles)}\t{p}\t{sa}->{sb}\t{ha}->{hb}")
    if a.touched:
        for p in touched:
            print(f"T\t{classify(p, roles)}\t{p}")
    ga, gb = set(A["gitStatus"]), set(B["gitStatus"])
    for x in sorted(gb - ga):
        print(f"git+\t{x}")
    for x in sorted(ga - gb):
        print(f"git-\t{x}")


def cmd_collect(a):
    repo = Path(a.repo).resolve()
    out = Path(a.out_dir)
    out.mkdir(parents=True, exist_ok=True)
    S = load(a.snap)
    paths = set(target38())
    for other in a.also or []:
        added, removed, changed, _ = diff_sets(load(other), S)
        paths |= set(added) | set(changed)
    n = 0
    for p in sorted(paths):
        src = repo / p
        if not src.exists():
            continue
        if p in S["files"] and sha256(src) != S["files"][p]["sha256"]:
            print(f"warn: {p} の bytes が snapshot {S['label']} と違う（snapshot の後に書かれた）", file=sys.stderr)
        dst = out / p
        dst.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(src, dst)
        n += 1
    print(f"collect {S['label']}: {n} files -> {out}")


HDR = re.compile(r"^--- !u!(\d+) &(-?\d+)(.*)$")


def parse_unity_yaml(text: str) -> dict:
    docs = {}
    cur = None
    for line in text.splitlines():
        m = HDR.match(line)
        if m:
            cur = m.group(2)
            docs[cur] = {"classId": m.group(1), "extra": m.group(3).strip(), "lines": []}
            continue
        if cur is not None:
            docs[cur]["lines"].append(line)
    for d in docs.values():
        d["type"] = d["lines"][0].rstrip(":") if d["lines"] else "?"
    return docs


def key_of(line: str, stack: list) -> str:
    s = line.lstrip(" ")
    ind = len(line) - len(s)
    s = s[2:] if s.startswith("- ") else s
    k = s.split(":", 1)[0].strip() if ":" in s else "(value)"
    while stack and stack[-1][0] >= ind:
        stack.pop()
    path = ".".join([x[1] for x in stack] + [k])
    if s.endswith(":") or s.rstrip().endswith(":"):
        stack.append((ind, k))
    return path


def keyed_lines(lines):
    stack, out = [], []
    for ln in lines:
        out.append((key_of(ln, stack), ln))
    return out


def cmd_scene_diff(a):
    roles = s2_roles()
    out_keys = set(roles["sceneOutputKeys"])
    old = parse_unity_yaml(Path(a.old).read_text(encoding="utf-8"))
    new = parse_unity_yaml(Path(a.new).read_text(encoding="utf-8"))
    rows = []
    for fid in sorted(set(old) | set(new), key=lambda x: int(x)):
        o, n = old.get(fid), new.get(fid)
        if o is None:
            rows.append((fid, n["type"], "(object 追加)", "", "", "input?"))
            continue
        if n is None:
            rows.append((fid, o["type"], "(object 削除)", "", "", "input?"))
            continue
        if o["lines"] == n["lines"] and o["classId"] == n["classId"]:
            continue
        # 1 行目は型名（例: MeshRenderer:）なので、欄の path から外す
        ko, kn = keyed_lines(o["lines"][1:]), keyed_lines(n["lines"][1:])
        sm = difflib.SequenceMatcher(a=[x[1] for x in ko], b=[x[1] for x in kn], autojunk=False)
        for tag, i1, i2, j1, j2 in sm.get_opcodes():
            if tag == "equal":
                continue
            keys = [x[0] for x in ko[i1:i2]] + [x[0] for x in kn[j1:j2]]
            olds = " | ".join(x[1].strip() for x in ko[i1:i2])
            news = " | ".join(x[1].strip() for x in kn[j1:j2])
            leafs = {k.split(".")[0] if k.split(".")[0] in out_keys else k for k in keys}
            top = {k.split(".")[0] for k in keys}
            cls = "output" if top and all(t in out_keys or any(t.startswith(ok) for ok in out_keys) for t in top) else "input"
            rows.append((fid, n["type"], ",".join(sorted(leafs)), olds, news, cls))
    print(f"== {a.old} -> {a.new}: 変わった塊 {len(rows)}")
    for r in rows:
        print("\t".join(r))
    kinds = {r[5] for r in rows}
    print(f"分類: {'変化なし' if not rows else ('出力参照だけ' if kinds == {'output'} else '入力側を含む')}")


def cmd_deps(a):
    deps = load(a.deps)
    ref = subprocess.run([sys.executable, "-I", str(S2_PROBE), "refs", "--commit", a.commit],
                         capture_output=True, text=True, encoding="utf-8", check=True).stdout
    ref_paths = {ln.strip().split("  [")[0].replace("unity/", "", 1)
                 for ln in ref.splitlines() if ln.startswith("  unity/")}
    ext = [ln.strip() for ln in ref.split("repo 外の guid（")[1].splitlines()[1:] if ln.strip()]
    rec = {d["path"]: d for d in deps["recursive"]}
    print(f"REF（S2 の静的閉包）: {len(ref_paths)} 資産、repo 外 guid {len(ext)}")
    print(f"GetDependencies(7 Scene, recursive): {len(rec)} 資産")
    print("== GetDependencies にだけある")
    for p in sorted(set(rec) - ref_paths):
        d = rec[p]
        print(f"  {p}\t{d.get('guid','')}\t{d.get('type','')}")
    print("== REF にだけある")
    for p in sorted(ref_paths - set(rec)):
        print(f"  {p}")
    print("== 両方")
    for p in sorted(ref_paths & set(rec)):
        print(f"  {p}")
    print("== REF の repo 外 guid が GetDependencies に path で出たか")
    by_guid = {d.get("guid"): d["path"] for d in deps["recursive"]}
    for g in ext:
        print(f"  {g}\t{by_guid.get(g, '（出ない）')}")


def _inspect(path):
    rows = [json.loads(x) for x in Path(path).read_text(encoding="utf-8").splitlines() if x.strip()]
    out = {}
    for r in rows:
        k = r["kind"]
        if k == "renderer":
            out[("renderer", r["gid"])] = (r["lightmapIndex"], tuple(r["scaleOffset"]), r["contributeGI"], r["receiveGI"])
        elif k == "scene":
            ld = r["lightingData"]
            out[("scene", r["path"])] = (ld.get("guid") if isinstance(ld, dict) else ld, ld.get("localId") if isinstance(ld, dict) else None)
        elif k == "lightmap":
            out[("lightmap", r["index"])] = tuple((r[c] or {}).get("name") if isinstance(r[c], dict) else None for c in ("color", "dir", "shadowMask"))
        elif k == "ldObject":
            out[("ldObject", r["obj"]["localId"])] = (r["obj"]["type"], r["obj"]["name"])
        elif k == "ldRef":
            ref = r["ref"]
            out[("ldRef", r["owner"], r["prop"])] = (Path(ref["path"]).name, ref["localId"], ref["type"])
        elif k in ("ldArray", "ldValue"):
            out[(k, r["owner"], r["prop"])] = r.get("size", r.get("value"))
        elif k == "light":
            out[("light", r["scene"], r["path"])] = r["bakingOutput"]
        elif k == "reflectionProbe":
            out[("reflectionProbe", r["scene"], r["path"])] = Path((r["bakedTexture"] or {}).get("path", "") if isinstance(r["bakedTexture"], dict) else "").name
    return out


def cmd_inspect_diff(a):
    A, B = _inspect(a.a), _inspect(a.b)
    kinds = sorted({k[0] for k in set(A) | set(B)})
    for kind in kinds:
        ka = {k for k in A if k[0] == kind}
        kb = {k for k in B if k[0] == kind}
        diff = sorted((k for k in ka & kb if A[k] != B[k]), key=str)
        print(f"{kind}: A {len(ka)}・B {len(kb)}・A だけ {len(ka - kb)}・B だけ {len(kb - ka)}・値が違う {len(diff)}")
        for k in sorted(ka ^ kb, key=str)[: a.limit]:
            print(f"  {'A' if k in ka else 'B'} だけ\t{k}\t{A.get(k, B.get(k))}")
        for k in diff[: a.limit]:
            print(f"  違う\t{k}\t{A[k]} -> {B[k]}")
    # Renderer の lightmapIndex が lightmap の数の範囲か、参照が null でないか
    for name, X in (("A", A), ("B", B)):
        n = len([k for k in X if k[0] == "lightmap"])
        bad = [k for k in X if k[0] == "renderer" and X[k][2] and not (0 <= X[k][0] < n)]
        nulls = [k for k in X if k[0] == "lightmap" and X[k][0] is None]
        print(f"{name}: lightmap {n} 枚、ContributeGI の Renderer で範囲外の lightmapIndex {len(bad)}、color が null の lightmap {len(nulls)}")


def main():
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    ap = argparse.ArgumentParser()
    sp = ap.add_subparsers(dest="cmd", required=True)
    p = sp.add_parser("snapshot"); p.add_argument("repo"); p.add_argument("out"); p.add_argument("--label", required=True); p.set_defaults(f=cmd_snapshot)
    p = sp.add_parser("diff"); p.add_argument("a"); p.add_argument("b"); p.add_argument("--touched", action="store_true"); p.set_defaults(f=cmd_diff)
    p = sp.add_parser("collect"); p.add_argument("repo"); p.add_argument("out_dir"); p.add_argument("snap"); p.add_argument("--also", nargs="*"); p.set_defaults(f=cmd_collect)
    p = sp.add_parser("scene-diff"); p.add_argument("old"); p.add_argument("new"); p.set_defaults(f=cmd_scene_diff)
    p = sp.add_parser("deps"); p.add_argument("deps"); p.add_argument("commit"); p.set_defaults(f=cmd_deps)
    p = sp.add_parser("inspect-diff"); p.add_argument("a"); p.add_argument("b"); p.add_argument("--limit", type=int, default=40); p.set_defaults(f=cmd_inspect_diff)
    a = ap.parse_args()
    a.f(a)


if __name__ == "__main__":
    main()
