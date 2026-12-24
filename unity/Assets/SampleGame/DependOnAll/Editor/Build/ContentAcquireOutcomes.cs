#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// 取得の操作の結果を操作の id ごとに直近 <see cref="Capacity"/> 件まで持つ。書くのは <see cref="ContentAcquireLauncher"/> の
    /// 操作の終わりだけで、待ち手（Play の入口、取得の依頼の処理）は id で読むだけ。
    /// <para>
    /// 寿命: 既定の保存先は <see cref="SessionState"/> で、domain reload をまたいで残り Editor の process と共に消える。走っている操作
    /// （launcher の static）は reload で消えるので、待ち手は「走っている操作の id」ではなく「その id の結果が残っているか」で終わりを読む。
    /// 待ち手は毎 tick に読み、操作は 1 つずつ走るので、tick の間に 8 件を超えて押し出されることは無い。押し出された・process を
    /// またいだ id は「結果が見えない」として待ち手が fail-closed で扱う。
    /// </para>
    /// </summary>
    internal sealed class ContentAcquireOutcomes
    {
        internal const string SessionKey = "OSM.ContentAcquire.Outcomes.v1";
        internal const int Capacity = 8;

        private readonly Func<string> _read;
        private readonly Action<string> _write;

        internal ContentAcquireOutcomes(Func<string> read, Action<string> write)
        {
            _read = read;
            _write = write;
        }

        /// <summary>製品の保存先（<see cref="SessionState"/>）。</summary>
        internal static ContentAcquireOutcomes Session { get; } =
            new(() => SessionState.GetString(SessionKey, string.Empty), json => SessionState.SetString(SessionKey, json));

        /// <summary>結果を id で置く（同じ id は置き換え）。最も古い結果から押し出して <see cref="Capacity"/> 件に保つ。</summary>
        internal void Save(ContentAcquireOutcome outcome)
        {
            if (string.IsNullOrEmpty(outcome.operationId)) throw new ArgumentException("An outcome needs its operation id.", nameof(outcome));
            var items = Load().Where(x => x.operationId != outcome.operationId).ToList();
            items.Add(outcome);
            if (items.Count > Capacity) items.RemoveRange(0, items.Count - Capacity);
            _write(JsonUtility.ToJson(new Document { items = items.ToArray() }));
        }

        /// <summary>id の結果を読む。無い・保存先の値が読めない時は偽。</summary>
        internal bool TryGet(string operationId, out ContentAcquireOutcome outcome)
        {
            outcome = null!;
            if (string.IsNullOrEmpty(operationId)) return false;
            var found = Load().LastOrDefault(x => x.operationId == operationId);
            if (found == null) return false;
            outcome = found;
            return true;
        }

        internal ContentAcquireOutcome? LastIndependentResult()
        {
            var json = _read();
            if (string.IsNullOrEmpty(json)) return null;
            var document = JsonUtility.FromJson<Document>(json);
            if (document?.items == null) throw new FormatException("Content acquisition outcomes are unreadable.");
            return document.items.LastOrDefault(item => item != null && item.trigger != ContentAcquireTriggers.PlayEntry);
        }

        private IReadOnlyList<ContentAcquireOutcome> Load()
        {
            string json;
            try { json = _read(); }
            catch (Exception) { return Array.Empty<ContentAcquireOutcome>(); }
            if (string.IsNullOrEmpty(json)) return Array.Empty<ContentAcquireOutcome>();
            try
            {
                // 読めない値は「結果が無い」として読む（待ち手は結果が見えない時に fail-closed で止まる）。
                var document = JsonUtility.FromJson<Document>(json);
                return document?.items?.Where(x => x != null && !string.IsNullOrEmpty(x.operationId)).ToArray()
                       ?? Array.Empty<ContentAcquireOutcome>();
            }
            catch (Exception) { return Array.Empty<ContentAcquireOutcome>(); }
        }

        [Serializable]
        private sealed class Document
        {
            public ContentAcquireOutcome[] items = Array.Empty<ContentAcquireOutcome>();
        }
    }
}
