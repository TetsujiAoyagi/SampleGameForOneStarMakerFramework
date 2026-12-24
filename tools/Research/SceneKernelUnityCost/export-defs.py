"""製品の配置（SceneResource の asset）から定義の表を書き出す。

使い方: python export-defs.py <commit> <出力の csv>
指定した commit の Git の blob だけを読む（作業ツリーは読まない）。
列は 名前,親の名前,種類（_loadType。0=要求 1=必須 2=逐次）。並びは、木の深さ、名前の順。
"""
import re
import subprocess
import sys

SCRIPT_GUID = "a55e49cc16182ed438f81c6b1032b83c"  # SceneResource.cs


def git(*args, data=None):
    return subprocess.run(["git", *args], input=data, stdout=subprocess.PIPE, check=True).stdout


def blobs(commit, paths):
    out = git("cat-file", "--batch", data="".join(f"{commit}:{p}\n" for p in paths).encode())
    at = 0
    for path in paths:
        end = out.index(b"\n", at)
        size = int(out[at:end].split()[2])
        yield path, out[end + 1:end + 1 + size].decode("utf-8-sig", "replace")  # 焼いた binary の asset も通る
        at = end + 1 + size + 1


def main():
    commit, target = sys.argv[1], sys.argv[2]
    top = git("rev-parse", "--show-toplevel").decode().strip()
    listing = git("-C", top, "ls-tree", "-r", "-z", "--name-only", commit, "unity/Assets").decode().split("\0")
    names = set(listing)
    assets = [p for p in listing if p.endswith(".asset") and p + ".meta" in names]
    found = {}
    for path, text in blobs(commit, assets):
        if f"guid: {SCRIPT_GUID}" not in text:
            continue
        name = re.search(r"^  _identity: (\S+)\s*$", text, re.M).group(1)
        kind = int(re.search(r"^    _loadType: (\d+)", text, re.M).group(1))
        parent = re.search(r"^  _parent: \{fileID: \d+(?:, guid: ([0-9a-f]{32}))?", text, re.M).group(1)
        found[path] = (name, parent, kind)
    by_guid = {}
    for path, text in blobs(commit, [p + ".meta" for p in found]):
        by_guid[re.search(r"^guid: ([0-9a-f]{32})", text, re.M).group(1)] = found[path[:-5]]

    def depth(item):
        return 0 if item[1] is None else 1 + depth(by_guid[item[1]])

    rows = sorted(found.values(), key=lambda x: (depth(x), x[0]))
    with open(target, "w", encoding="utf-8", newline="\n") as f:
        for name, parent, kind in rows:
            f.write(f"{name},{by_guid[parent][0] if parent else ''},{kind}\n")
    print(len(rows), "件")


main()
