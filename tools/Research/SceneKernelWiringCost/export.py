"""指定した commit の blob の bytes を、そのまま最小の Unity project へ書き出す（改行の変換を通さず、hash を確かめる）。

使い方: export.py <repo> <commit> <commit of the scenes> <project> <hash の一覧の file>
"""
import hashlib, json, os, subprocess, sys

repo, commit, scenes, project, listing = sys.argv[1:]
ASSETS = "unity/Assets/"
TREES = [ASSETS + "OneStarMaker/Scripts/Foundation", ASSETS + "OneStarMaker/Scripts/Runtime", ASSETS + "Packages"]
FILES = [ASSETS + "OneStarMaker/Scripts/Foundation.meta", ASSETS + "OneStarMaker/Scripts/Runtime.meta"]
SCENES = "tools/Research/SceneKernelUnityCost/"
DIRECT = ["com.annulusgames.lit-motion", "com.cysharp.unitask", "com.unity.addressables", "com.unity.cinemachine",
          "com.unity.inputsystem", "com.unity.ugui"]


def git(*args):
    return subprocess.run(["git", "-C", repo, *args], check=True, capture_output=True).stdout


LFS = os.path.join(repo, git("rev-parse", "--git-common-dir").decode().strip(), "lfs", "objects")


def content(data, path):
    """Git LFS の pointer なら、手元の LFS の実体に替える（実体の sha256 が pointer の oid と同じ事を確かめる）。"""
    if not data.startswith(b"version https://git-lfs.github.com/spec/v1"):
        return data, ""
    oid = data.decode().split("oid sha256:")[1].split()[0]
    with open(os.path.join(LFS, oid[:2], oid[2:4], oid), "rb") as f:
        real = f.read()
    if hashlib.sha256(real).hexdigest() != oid:
        raise SystemExit("LFS の実体が違う: " + path)
    return real, " lfs:" + oid


def rows(at, paths):
    out = git("ls-tree", "-r", "-z", at, "--", *paths).decode("utf-8")
    for entry in filter(None, out.split("\0")):
        meta, path = entry.split("\t", 1)
        yield meta.split()[2], path


wanted = [(sha, path, os.path.join(project, path[len("unity/"):])) for sha, path in rows(commit, TREES + FILES)]
wanted += [(sha, path, os.path.join(project, "ProjectSettings", os.path.basename(path)))
           for sha, path in rows(commit, ["unity/ProjectSettings/ProjectSettings.asset", "unity/ProjectSettings/ProjectVersion.txt"])]
wanted += [(sha, path, os.path.join(project, "Packages", "packages-lock.json"))
           for sha, path in rows(commit, ["unity/Packages/packages-lock.json"])]
wanted += [(sha, path, os.path.join(project, "Assets", "Cost", os.path.basename(path)))
           for sha, path in rows(scenes, [SCENES + "Shared/" + n + ".cs" for n in ("CostPorts", "CostSample", "CostScenes")])]
wanted += [(sha, path, os.path.join(os.path.dirname(project), "defs.csv")) for sha, path in rows(scenes, [SCENES + "defs.csv"])]

batch = subprocess.Popen(["git", "-C", repo, "cat-file", "--batch"], stdin=subprocess.PIPE, stdout=subprocess.PIPE)
lines = ["source " + commit, "scenes " + scenes]
for sha, path, target in wanted:
    batch.stdin.write((sha + "\n").encode())
    batch.stdin.flush()
    size = int(batch.stdout.readline().split()[2])
    data = batch.stdout.read(size)
    batch.stdout.read(1)
    if hashlib.sha1(b"blob %d\0" % size + data).hexdigest() != sha:
        raise SystemExit("blob を書き出せない: " + path)
    data, lfs = content(data, path)
    os.makedirs(os.path.dirname(target), exist_ok=True)
    with open(target, "wb") as f:
        f.write(data)
    lines.append(sha + " " + path + lfs)
batch.stdin.close()
batch.wait()

manifest = json.loads(git("show", commit + ":unity/Packages/manifest.json"))
keep = {k: v for k, v in manifest["dependencies"].items() if k in DIRECT or k.startswith("com.unity.modules.")}
missing = [k for k in DIRECT if k not in keep]
if missing:
    raise SystemExit("manifest に無い: " + " ".join(missing))
manifest["dependencies"] = keep
with open(os.path.join(project, "Packages", "manifest.json"), "w", encoding="utf-8", newline="\n") as f:
    json.dump(manifest, f, indent=2)
with open(listing, "w", encoding="utf-8", newline="\n") as f:
    f.write("\n".join(lines) + "\n")
print(len(wanted), "files")
