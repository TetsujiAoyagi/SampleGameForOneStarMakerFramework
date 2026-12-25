"""わざと見落とす版（HANDOFF §2.3 の M1〜M6）を、直した版の写しから作る。
使い方: python mutate.py <版> <直した版の directory> <出力の directory>
どの置き換えも、元の文がちょうど 1 回在る事を確かめる（写しが変わって当たらなくなったら止まる）。"""
import os, shutil, sys

EDITS = {
    # 個体が終わっても、親と待ち手を候補へ戻さない
    "M1": [("KernelRecheck.cs", "            Unlink(m);\n            WakeWaiters(m);\n        }\n\n        private void WakeWaiters", "            Unlink(m);\n        }\n\n        private void WakeWaiters"),
           ("SceneKernel.cs", "            KernelDecisionProbe.Row(KernelDecisionProbe.RowEndedParent);\n            Changed(p);\n", "")],
    # 段の完了で、自分だけを戻し、待ち手を戻さない
    "M2": [("SceneKernel.cs", "                        Changed(c.Instance);\n", "                        _recheck.Touch(c.Instance);\n                        _mates.Changed(c.Instance);\n")],
    # 妨げていた仲間が満たしても、それを待つ仲間を戻さない
    "M3": [("KernelGuards.cs", "            waitFor = m.PhysicalGatePassed ? null : mates.RetireBlocker(m);\n            return waitFor == null;", "            waitFor = null;\n            return m.PhysicalGatePassed || mates.RetireBlocker(m) == null;"),
           ("KernelGuards.cs", "            waitFor = IsClosureRoot(m) ? null : mates.ReleaseBlocker(m);\n            return waitFor == null;", "            waitFor = null;\n            return IsClosureRoot(m) || mates.ReleaseBlocker(m) == null;")],
    # 隔離で、同じ名前の列を戻さない
    "M4a": [("SceneKernel.cs", "                KernelDecisionProbe.Row(KernelDecisionProbe.RowQuarantinedLine);\n                ChangedLine(m.Name);\n", "")],
    # 見限りで、同じ名前の列を戻さない
    "M4b": [("SceneKernel.cs", "            KernelDecisionProbe.Row(KernelDecisionProbe.RowAbandonedLine);\n            ChangedLine(m.Name);\n", "")],
    # 遅らせた Remove を持つ個体を、毎周は見直さない
    "M5": [("SceneKernel.cs", "                    _recheck.RecheckClosingAgain(m);\n", "")],
    # 番号の順でなく、候補になった順に取る
    "M6": [("KernelRecheck.cs", "            _advance.Add(m);\n            SiftUp(_advance.Count - 1);\n        }\n\n        private void Pop()\n        {\n            int last = _advance.Count - 1;\n            _advance[0] = _advance[last];\n            _advance.RemoveAt(last);\n            SiftDown(0);\n        }",
            "            _advance.Add(m);\n        }\n\n        private void Pop()\n        {\n            _advance.RemoveAt(0);\n        }"),
           ("KernelRecheck.cs", "                    _advance.Add(m);\n                    SiftUp(_advance.Count - 1);\n", "                    _advance.Add(m);\n")],
}

def main():
    name, src, dst = sys.argv[1:4]
    if os.path.isdir(dst):
        shutil.rmtree(dst)
    shutil.copytree(src, dst)
    for file, old, new in EDITS[name]:
        path = os.path.join(dst, file)
        text = open(path, encoding="utf-8", newline="").read().replace("\r\n", "\n")
        if text.count(old) != 1:
            raise SystemExit("%s: 置き換える文が %d 回在る: %s" % (name, text.count(old), old[:60]))
        open(path, "w", encoding="utf-8", newline="").write(text.replace(old, new).replace("\n", "\r\n"))

main()
