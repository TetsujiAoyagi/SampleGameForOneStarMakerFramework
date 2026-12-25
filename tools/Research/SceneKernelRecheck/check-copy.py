"""今の版の写し (Baseline) から記録の行を除くと、指定の commit の Kernel/*.cs と同じである事を確かめる（改行は LF に揃えて比べる。checkout が CRLF にするため）。
使い方: python check-copy.py <commit> [写しの dir]"""
import subprocess, sys, os
K = 'unity/Assets/OneStarMaker/Scripts/Runtime/SceneSystem/Kernel'
commit = sys.argv[1]
d = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(os.path.abspath(__file__)), 'Baseline')
root = subprocess.check_output(['git', 'rev-parse', '--show-toplevel'], text=True).strip()
names = subprocess.check_output(['git', 'ls-tree', '--name-only', commit, K + '/'], text=True, cwd=root).split()
src = sorted(os.path.basename(n) for n in names if n.endswith('.cs'))
mine = sorted(n for n in os.listdir(d) if n.endswith('.cs') and n != 'KernelDecisionProbe.cs')
bad = 0
if src != mine:
    print('file の並びが違う:', sorted(set(src) ^ set(mine))); bad += 1
added = 0
for n in src:
    if n not in mine: continue
    a = subprocess.check_output(['git', 'cat-file', 'blob', f'{commit}:{K}/{n}'], cwd=root)
    lines = open(os.path.join(d, n), 'rb').read().splitlines(keepends=True)
    kept = [l for l in lines if b'KernelDecisionProbe' not in l]
    added += len(lines) - len(kept)
    if b''.join(kept).replace(b'\r\n', b'\n') != a.replace(b'\r\n', b'\n'):
        print('違う:', n); bad += 1
print(f'COPYCHECK commit={commit} files={len(src)} probe_lines={added} mismatches={bad}')
sys.exit(1 if bad else 0)
