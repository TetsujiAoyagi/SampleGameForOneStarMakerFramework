#!/bin/sh
# (b) の所要。今の版の写しと直した版（どちらも記録の口なしの build）を、交互に 3 回ずつ起動する。
# 使い方: measure.sh   （先に build-cost.sh Baseline <dir> 0 と build-cost.sh Fixed <dir> 0）
set -e
here=$(cd "$(dirname "$0")" && pwd -W)
out=$here/../../../../artifacts/krc
defs=$here/../../SceneKernelUnityCost/defs.csv
for i in 1 2 3; do
  for v in Baseline Fixed; do
    "$out/cost-$v/RecheckCost.exe" timing "$defs" "$out/timing-$v-$i.csv" 0 > "$out/timing-$v-$i.txt"
    tail -n 1 "$out/timing-$v-$i.txt"
  done
done
python "$here/summarize.py" "$out"
