#!/bin/sh
# 使い方: build.sh <名前> <写しの directory> <Fixed 0|1>   → <repo>/artifacts/krc/bin-<名前>（検査が repo の root を上へ探すので、repo の中へ出す）
set -e
here=$(cd "$(dirname "$0")" && pwd -W)
out=$here/../../../artifacts/krc
dotnet build -c Release "$here/Recheck.csproj" -p:KernelDir="$2" -p:Fixed=$3 -o "$out/bin-$1" -p:IntermediateOutputPath="$out/obj-$1/" 2>&1 | grep -E 'error|warning CS|エラー$' | sort -u
