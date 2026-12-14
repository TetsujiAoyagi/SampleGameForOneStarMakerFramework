#!/usr/bin/env bash
# Bake Pipeline S2 の全 run を再実行する（research spike。製品の手順ではない）。
#
#   bash tools/Research/BakeS2/run_s2.sh <作業ディレクトリ>
#
# repo のルートで実行する。元の repo は読むだけで、合成の commit と partial clone は作業ディレクトリに作る。
# LFS の実体は取得しない（lfs の filter を無効にし、GIT_LFS_SKIP_SMUDGE=1 を付ける）。Unity は起動しない。
# 必要なもの: git 2.38 以上（sparse-checkout の cone と partial clone）、python 3.9 以上。
# python の実行ファイルは PYTHON で変えられる（既定は python3。Windows で python3 が無い時は PYTHON=python）。
set -euo pipefail

REPO=$(git rev-parse --show-toplevel)
WORK=${1:?作業ディレクトリを指定する}
PROBE="$REPO/tools/Research/BakeS2/bake_s2_git_probe.py"
BASE=6471f103c2e8180c57a6a371dc560a2ee85ef55f
ADOPTED=1241c8e7b4e475f934fc8931ba783c755508ee2d
# 時刻を省くと git は「その日の今の時刻」と解釈し、走る時刻で版の数が変わる。declarations.json の windowSince と同じ時点に固定する
SINCE=2026-09-12T00:00:00+09:00
S=unity/Assets/SampleGame/InGame/InGameSession/Seasons
G=$S/Spring
O=$G/Spring_Lighting/Spring_Lighting
export GIT_LFS_SKIP_SMUDGE=1
NOLFS=(-c filter.lfs.process= -c filter.lfs.smudge=cat -c filter.lfs.clean=cat -c filter.lfs.required=false)
PYBIN=${PYTHON:-python3}
py() { "$PYBIN" -I "$PROBE" "$@"; }

mkdir -p "$WORK"
rm -rf "$WORK/syn" "$WORK/bare.git" "$WORK/part" "$WORK/out"
mkdir -p "$WORK/out"

for c in $BASE $ADOPTED; do
  git -C "$REPO" cat-file -e "$c^{commit}" || { echo "commit $c が無い。git fetch --unshallow origin を先に流す" >&2; exit 2; }
done

echo "== 実行条件"
git --version; "$PYBIN" --version
echo "repo HEAD $(git -C "$REPO" rev-parse HEAD)  shallow=$(git -C "$REPO" rev-parse --is-shallow-repository)"

echo; echo "== 1. 宣言ごとの選択（A0 §3.3 の 94 / 182 の検算を含む）"
( cd "$REPO" && py select --commit $BASE )

echo; echo "== 2. 静的な参照閉包（REF）"
( cd "$REPO" && py refs --commit $ADOPTED && py refs --commit $BASE )

echo; echo "== 3. 2026-09-12 以降の non-merge commit ごとの判定"
( cd "$REPO" && py events --out "$WORK/out" )

echo; echo "== 4. 採用 commit からの判定（first-parent の各版）"
( cd "$REPO" && py adopted --out "$WORK/out" )

echo; echo "== 5. 実在の既知の変更: f8044a01 → 1241c8e7（代表 Bake を直した commit）"
( cd "$REPO" && py pair f8044a01 $ADOPTED --label 実在 )

echo; echo "== 6. 合成の変更（scratch の clone に作る。実際の履歴ではない）"
git clone -q --shared --no-checkout "$REPO" "$WORK/syn"
SG=(git "${NOLFS[@]}" -C "$WORK/syn" -c user.name=s2 -c user.email=s2@example.invalid)
"${SG[@]}" checkout -q --detach $BASE
syn_commit() { "${SG[@]}" add -A >/dev/null; "${SG[@]}" commit -q -m "$1"; "${SG[@]}" rev-parse HEAD; }
reset_base() { "${SG[@]}" checkout -q --detach $BASE; }
SYN="$WORK/syn"
DEMO_GUID=$(sed -n 's/^guid: //p' "$SYN/$S/Materials/DemoCellLit.mat.meta")
ENV42=$G/Cells/Spring_Cell_4_2/Spring_Environment_4_2/Spring_Environment_4_2.unity

# 6a. 宣言の外に新しい材質を足し、Scene から参照させ（c1）、次にその材質だけを変える（c2）
mk_mat() { # $1 = 置き場所の dir（repo 相対）
  mkdir -p "$SYN/$1"
  cp "$SYN/$S/Materials/DemoCellLit.mat" "$SYN/$1/S2NewLit.mat"
  sed "s/^guid: .*/guid: 5a5a5a5a5a5a5a5a5a5a5a5a5a5a5a5a/" "$SYN/$S/Materials/DemoCellLit.mat.meta" > "$SYN/$1/S2NewLit.mat.meta"
  grep -q "$DEMO_GUID" "$SYN/$ENV42"
  "$PYBIN" -I - "$SYN/$ENV42" "$DEMO_GUID" <<'PY'
import sys
p, g = sys.argv[1], sys.argv[2]
s = open(p, encoding="utf-8").read()
open(p, "w", encoding="utf-8").write(s.replace(g, "5a5a5a5a5a5a5a5a5a5a5a5a5a5a5a5a", 1))
PY
}
edit_mat() { sed -i 's/m_Name: DemoCellLit/m_Name: S2NewLitEdited/' "$SYN/$1/S2NewLit.mat"; }
for loc in "unity/Assets/SampleGame/S2SyntheticShared" "$S/Materials"; do
  reset_base
  mk_mat "$loc"; C1=$(syn_commit "syn: add material in $loc and reference it")
  edit_mat "$loc"; C2=$(syn_commit "syn: edit only the added material in $loc")
  ( cd "$SYN" && py pair $BASE $C1 --label "合成 追加（参照を足す）@$loc" && py pair $C1 $C2 --label "合成 追加した材質だけの変更@$loc" )
done

# 6b. 共有材質の削除
reset_base; "${SG[@]}" rm -q "$S/Materials/DemoCellLit.mat" "$S/Materials/DemoCellLit.mat.meta"; C=$(syn_commit "syn: delete shared material")
( cd "$SYN" && py pair $BASE $C --label "合成 共有材質の削除" )

# 6c. 共有材質の移動（GUID と中身は同じ）
reset_base; mkdir -p "$SYN/$S/Materials/Moved"
"${SG[@]}" mv "$S/Materials/DemoCellLit.mat" "$S/Materials/Moved/DemoCellLit.mat"
"${SG[@]}" mv "$S/Materials/DemoCellLit.mat.meta" "$S/Materials/Moved/DemoCellLit.mat.meta"
C=$(syn_commit "syn: move shared material")
( cd "$SYN" && py pair $BASE $C --label "合成 共有材質の移動" )

# 6d. 共有材質の変更
reset_base; sed -i 's/m_Name: DemoCellLit/m_Name: DemoCellLitEdited/' "$SYN/$S/Materials/DemoCellLit.mat"; C=$(syn_commit "syn: edit shared material")
( cd "$SYN" && py pair $BASE $C --label "合成 共有材質の変更" )

# 6e. 同じ Cell の無関係な Scene（VFX）の変更
reset_base; VFX=$G/Cells/Spring_Cell_4_2/Spring_VFX_4_2/Spring_VFX_4_2.unity
printf '\n' >> "$SYN/$VFX"; C=$(syn_commit "syn: touch unrelated VFX scene")
( cd "$SYN" && py pair $BASE $C --label "合成 同じ Cell の VFX Scene" )

# 6f. Unity の版の変更
reset_base; sed -i 's/6000.6.9f1/6000.6.10f1/g' "$SYN/unity/ProjectSettings/ProjectVersion.txt"; C=$(syn_commit "syn: bump unity version")
( cd "$SYN" && py pair $BASE $C --label "合成 Unity の版" )

# 6g. 出力の欠落と差替え、Scene の出力参照だけの変更
reset_base; "${SG[@]}" rm -q "$O/Lightmap-2_comp_dir.png" "$O/Lightmap-2_comp_dir.png.meta"; C=$(syn_commit "syn: drop one output")
( cd "$SYN" && py pair $BASE $C --label "合成 出力の欠落" )
reset_base; printf 'x' >> "$SYN/$O/LightingData.asset"; C=$(syn_commit "syn: replace LightingData bytes")
( cd "$SYN" && py pair $BASE $C --label "合成 出力の差替え" )
reset_base; CELL42=$G/Cells/Spring_Cell_4_2/Spring_Cell_4_2.unity
sed -i 's/\(m_LightingDataAsset: {fileID: \)112000004/\1112000099/' "$SYN/$CELL42"; C=$(syn_commit "syn: change only the LightingData reference of a scene")
( cd "$SYN" && py pair $BASE $C --label "合成 Scene の出力参照だけ" )
reset_base; sed -i '0,/m_StaticEditorFlags: [0-9]*/s//m_StaticEditorFlags: 0/' "$SYN/$CELL42"; C=$(syn_commit "syn: change a GI flag in a scene")
( cd "$SYN" && py pair $BASE $C --label "合成 Scene の入力側（GI フラグ）" )

FILE38=$(cd "$REPO" && "$PYBIN" -I - <<'PY'
import json
d = json.load(open("tools/Research/BakeS2/declarations.json", encoding="utf-8"))
v = d["vars"]
def e(s):
    for k, val in v.items():
        s = s.replace("${" + k + "}", val)
    return s
ps = [e(x) for r in ("io", "input", "output") for x in d["roles"][r]]
print(" ".join(ps + [p + ".meta" for p in ps]))
PY
)
echo; echo "== 7. partial clone（blob:none）+ sparse-checkout で、未取得の版差を判定する"
git clone -q --bare --no-local "$REPO" "$WORK/bare.git"
git -C "$WORK/bare.git" config uploadpack.allowFilter true
git -C "$WORK/bare.git" config uploadpack.allowAnySHA1InWant true
git "${NOLFS[@]}" clone -q --filter=blob:none --no-checkout --sparse "file://$WORK/bare.git" "$WORK/part"
P=(git "${NOLFS[@]}" -C "$WORK/part")
"${P[@]}" sparse-checkout set --cone "$G/Cells/Spring_Cell_4_2/Spring_Environment_4_2"
"${P[@]}" checkout -q --detach $BASE
missing() { "${P[@]}" rev-list --objects --all --missing=print | grep -c '^?' || true; }
echo "取得済みの blob の実体を持たない object 数（checkout 後）: $(missing)"
# remote を到達不能にして、遅延取得が起きたら失敗させる
"${P[@]}" remote set-url origin "file://$WORK/does-not-exist.git"
probe() { # $1 = 説明, 残り = git の引数
  local label=$1; shift
  local before after rc verdict
  before=$(missing)
  set +e; "${P[@]}" "$@" >/dev/null 2>"$WORK/out/probe.err"; rc=$?; set -e
  after=$(missing)
  # diff --quiet の終了 1 は「差あり」で、正常な判定。他の操作は 0 だけが正常。それ以外は失敗（遅延取得など）
  if [ "$rc" -eq 0 ] && [[ " $* " == *" --quiet "* ]]; then verdict="判定: 差なし"
  elif [ "$rc" -eq 1 ] && [[ " $* " == *" --quiet "* ]]; then verdict="判定: 差あり"
  elif [ "$rc" -eq 0 ]; then verdict="成功"
  else verdict="失敗: $(head -c 80 "$WORK/out/probe.err" | tr '\n' ' ')"; fi
  printf '| %s | `git %s` | %s | %s | %s → %s |\n' "$label" "$(echo "$*" | cut -c1-70)" "$rc" "$verdict" "$before" "$after"
}
echo "| 操作 | コマンド | 終了 | 意味 | 実体の無い object 数 |"
echo "|---|---|---:|---|---|"
probe "tree の一覧" ls-tree -r $BASE
probe "宣言 FILE（38 path 全部）の版差（採用→基準）" diff --quiet --no-renames $ADOPTED $BASE -- $FILE38
probe "宣言 DIR_SEASON の版差（採用→基準）" diff --quiet --no-renames $ADOPTED $BASE -- "$G/" "$S/Materials/"
# porcelain の diff は外部 diff を許すので、--quiet で差がある時に blob を読む（--no-textconv では止まらない）。
# 外部 diff を切った形と plumbing を並べる
probe "宣言 DIR_SEASON の版差（--no-textconv）" diff --quiet --no-renames --no-textconv $ADOPTED $BASE -- "$G/" "$S/Materials/"
probe "宣言 FILE の版差（--no-ext-diff）" diff --quiet --no-renames --no-ext-diff $ADOPTED $BASE -- $FILE38
probe "宣言 DIR_SEASON の版差（--no-ext-diff）" diff --quiet --no-renames --no-ext-diff $ADOPTED $BASE -- "$G/" "$S/Materials/"
probe "宣言 DIR_SEASON の版差（plumbing の diff-tree）" diff-tree --quiet -r --no-renames $ADOPTED $BASE -- "$G/" "$S/Materials/"
probe "名前と状態の一覧（rename なし）" diff --name-status --no-renames $ADOPTED $BASE
probe "exact rename の検出（-M100%）" diff --name-status -M100% $ADOPTED $BASE -- "$G/"
probe "rename の検出（既定の -M、範囲内に追加と削除がある全体）" diff --name-status -M $ADOPTED $BASE
probe "Scene の中身の差（変更の無い Scene。oid が同じ）" diff $ADOPTED $BASE -- "$G/Spring_Lighting/Spring_Lighting.unity"
probe "Scene の中身の差（変更のある Scene。出力参照か入力か）" diff f8044a01 $ADOPTED -- "$G/Cells/Spring_Cell_4_2/Spring_Cell_4_2.unity"
probe "LFS pointer の中身（oid）" cat-file -p "$BASE:$O/Lightmap-0_comp_light.exr"
probe "Scene の中身（REF の参照閉包）" cat-file -p "$BASE:$G/Spring_Lighting/Spring_Lighting.unity"
echo "（diff --quiet は終了 0 = 差なし、1 = 差あり が正常な判定。他の操作は終了 0 が成功。object 数が変わらずに正常に終わった操作は、未取得の blob を読まずに答えた。それ以外の終了は遅延取得などで失敗した）"
"${P[@]}" remote set-url origin "file://$WORK/bare.git"
before=$(missing)
"${P[@]}" cat-file -p "$BASE:$O/Lightmap-0_comp_light.exr" > "$WORK/out/pointer.txt"
echo "remote を戻して LFS pointer 1 件を読んだ: 実体の無い object $before → $(missing)。pointer:"; cat "$WORK/out/pointer.txt"
# 遅延取得は 1 blob ごとに 1 回の fetch になり、.meta 全部（数千件）には向かない（試行で確認した）。
# 要る blob を先に数え、1 回の fetch でまとめて取り、remote を切った状態で操作が完了するかを見る。
need_fetch() { # $1 = 説明, stdin = 要る blob の oid
  local label=$1 miss need n t0 t1
  miss=$(mktemp); need=$(mktemp)
  "${P[@]}" rev-list --objects --all --missing=print | sed -n 's/^?//p' | sort > "$miss"
  sort -u | comm -12 "$miss" - > "$need"
  n=$(wc -l < "$need")
  "${P[@]}" remote set-url origin "file://$WORK/bare.git"
  t0=$(date +%s.%N)
  if [ "$n" -gt 0 ]; then xargs -a "$need" "${P[@]}" -c fetch.negotiationAlgorithm=noop fetch -q --no-tags --no-write-fetch-head --filter=blob:none origin; fi
  t1=$(date +%s.%N)
  "${P[@]}" remote set-url origin "file://$WORK/does-not-exist.git"
  printf '| %s | %s | %.2f s |\n' "$label" "$n" "$("$PYBIN" -c "print($t1 - $t0)")"
  rm -f "$miss" "$need"
}
"${P[@]}" remote set-url origin "file://$WORK/does-not-exist.git"
echo "| 先に取得した物 | 未取得だった blob の数 | 1 回の fetch の所要 |"
echo "|---|---:|---:|"
for c in $("${P[@]}" rev-list --first-parent --since=$SINCE $BASE); do "${P[@]}" ls-tree -r $c -- $FILE38 | awk -F'\t' '{split($1, a, " "); print a[3]}'; done \
  | need_fetch "sourceFiles の照合: first-parent 211 版の 38 path の blob（LFS は pointer）"
( cd "$REPO" && py make-manifest --commit $ADOPTED --decl FILE > "$WORK/out/syn-manifest-part.json" )
set +e; ( cd "$WORK/part" && "$PYBIN" -I "$PROBE" match-manifest "$WORK/out/syn-manifest-part.json" --first-parent-of $BASE --since $SINCE > "$WORK/out/part-match.txt" 2>&1 ); rc=$?; set -e
echo "remote を切ったまま照合した: 終了 $rc（$(grep '全件一致' "$WORK/out/part-match.txt")）"
for c in f8044a01 $ADOPTED; do "${P[@]}" ls-tree -r $c -- unity/ | awk -F'\t' '$2 ~ /\.meta$/ {split($1, a, " "); print a[3]}'; "${P[@]}" ls-tree -r $c -- $FILE38 | awk -F'\t' '{split($1, a, " "); print a[3]}'; done \
  | need_fetch "pair（f8044a01 → 1241c8e7）: 両 tree の .meta 全部（REF の guid 表）と 38 path"
set +e; ( cd "$WORK/part" && "$PYBIN" -I "$PROBE" pair f8044a01 $ADOPTED > "$WORK/out/part-pair.txt" 2>&1 ); rc=$?; set -e
echo "remote を切ったまま pair を流した: 終了 $rc（判定行: $(grep '判定' "$WORK/out/part-pair.txt" | sed 's/^ *//')）"
echo "partial clone の .git/objects: $(du -sh "$WORK/part/.git/objects" | cut -f1)、元の repo: $(du -sh "$(git -C "$REPO" rev-parse --path-format=absolute --git-common-dir)/objects" | cut -f1)"
echo "38 path の blob の大きさ（LFS は pointer の大きさ）: $(cd "$REPO" && git ls-tree -r -l $BASE -- $FILE38 | awk '{s+=$4} END {print s " bytes, " NR " files"}')"

echo; echo "== 8. 部分 checkout の手元の状態（未取得・削除・未 commit・未追跡）"
PART="$WORK/part"
printf '\n' >> "$PART/$ENV42"                                   # 取得済みの file を未 commit で変更
rm "$PART/$ENV42.meta"                                           # 取得済みの file を作業ツリーで削除
echo "untracked" > "$PART/$G/Cells/Spring_Cell_4_2/Spring_Environment_4_2/S2Untracked.txt"  # 宣言の中に未追跡
mkdir -p "$PART/$S/Materials" && echo "copied-in" > "$PART/$S/Materials/DemoCellLit.mat"     # 未取得の path に手で置いた file
( cd "$PART" && py check --base $ADOPTED --target HEAD --decl DIR_CELL -v ) || true
echo "git ls-files -t（S = skip-worktree）:"
"${P[@]}" ls-files -t -- "$S/Materials/" "$G/Cells/Spring_Cell_4_2/Spring_Environment_4_2/" | sed 's/^/  /'
echo "git status --porcelain:"
"${P[@]}" status --porcelain=v1 --untracked-files=all -- "$S/" | sed 's/^/  /'

echo; echo "== 9. Content manifest の sourceFiles と Git の tree の照合（合成の manifest）"
( cd "$REPO" && py make-manifest --commit $ADOPTED --decl FILE > "$WORK/out/syn-manifest-1241c8e7.json" )
( cd "$REPO" && py match-manifest "$WORK/out/syn-manifest-1241c8e7.json" --first-parent-of $BASE --since $SINCE )
"$PYBIN" -I - "$WORK/out/syn-manifest-1241c8e7.json" "$WORK/out/syn-manifest-mutated.json" <<'PY'
import json, sys
m = json.load(open(sys.argv[1], encoding="utf-8"))
m["note"] += "。1 件の sha256 を書き換えた（手元の未 commit の編集を模す）"
for f in m["sourceFiles"]:
    if f["path"].endswith("Spring_Representative.lighting"):
        f["sha256"] = "0" * 64
json.dump(m, open(sys.argv[2], "w", encoding="utf-8"), indent=1, ensure_ascii=False)
PY
( cd "$REPO" && py match-manifest "$WORK/out/syn-manifest-mutated.json" --first-parent-of $BASE --since $SINCE )
echo "空の集合は全 commit に一致するので、照合を拒否する（終了 2 が正しい）:"
echo '{"sourceFiles": []}' > "$WORK/out/syn-manifest-empty.json"
set +e; ( cd "$REPO" && py match-manifest "$WORK/out/syn-manifest-empty.json" --first-parent-of $BASE --since $SINCE ); rc=$?; set -e
echo "  空の sourceFiles: 終了 $rc"
set +e; ( cd "$REPO" && py match-manifest "$WORK/out/syn-manifest-1241c8e7.json" --first-parent-of $BASE --since $SINCE --only-prefix Assets/NoSuchPrefix/ ); rc=$?; set -e
echo "  prefix に当たる sourceFiles が無い: 終了 $rc"
echo "作業ツリーの bytes と blob の一致（38 path の eol 属性。eol=lf なら Windows でも blob と同じ bytes）:"
( cd "$REPO" && git check-attr eol filter -- $("$PYBIN" -I - <<'PY'
import json
d = json.load(open("tools/Research/BakeS2/declarations.json", encoding="utf-8"))
v = d["vars"]
def e(s):
    for k, val in v.items():
        s = s.replace("${" + k + "}", val)
    return s
ps = [e(x) for r in ("io", "input", "output") for x in d["roles"][r]]
print(" ".join(ps + [p + ".meta" for p in ps]))
PY
) | awk -F': ' '{print $2": "$3}' | sort | uniq -c )

echo; echo "== 完了"
