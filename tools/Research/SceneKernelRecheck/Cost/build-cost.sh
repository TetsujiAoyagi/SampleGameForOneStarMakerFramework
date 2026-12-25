#!/bin/sh
# 使い方: build-cost.sh <名前> <写しの directory> <Probe 0|1>   → <repo>/artifacts/krc/cost-<名前>
set -e
here=$(cd "$(dirname "$0")" && pwd -W)
out=$here/../../../../artifacts/krc
dotnet build -c Release "$here/RecheckCost.csproj" -p:KernelDir="$2" -p:Probe=$3 -o "$out/cost-$1" -p:IntermediateOutputPath="$out/cobj-$1/" 2>&1 | grep -E 'error|warning CS|エラー$' | sort -u | cut -c1-300 | head -8
