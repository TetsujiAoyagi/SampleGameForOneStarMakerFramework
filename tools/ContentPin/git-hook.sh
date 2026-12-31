#!/bin/sh
# Git の post-checkout と post-merge から同じ 1 行で呼ぶ例（入れ方は README.md）。
# 切り替えた commit に合う Content の pin を書き、開いている Editor に取得を依頼する。
# 常に 0 で終わる: post-checkout の失敗は git switch の終了コードを失敗にするため。理由は標準エラーに出す。

# post-checkout の第 3 引数が 0 なら、file だけの checkout なので版は変わっていない。
if [ "$#" -eq 3 ] && [ "$3" = 0 ]; then exit 0; fi

root=$(git rev-parse --show-toplevel) || exit 0
# hook は GIT_DIR などを持って動く。残すと、道具の git -C <root> が別の repository を指しうる。
unset $(git rev-parse --local-env-vars)
pwsh -NoProfile -File "$(dirname -- "$0")/sync-git-content-pins.ps1" -CheckoutRoot "$root" >&2 ||
    echo "[content-pin] The sync failed, but the Git operation itself succeeded. Fix the reason above, then run sync-git-content-pins.ps1." >&2
exit 0
