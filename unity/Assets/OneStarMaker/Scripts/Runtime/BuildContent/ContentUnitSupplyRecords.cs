#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using OneStarMaker.Runtime.BuildContent.Distribution;

namespace OneStarMaker.Runtime.BuildContent
{
    internal enum ContentUnitSupplyBatchState { Running, Succeeded, Failed, Stopped, Abandoned }

    /// <summary>
    /// 供給の仕事の種別。<see cref="Request"/> は要求の組（取得 → 検証 → main thread の区間で session に足す）、
    /// <see cref="Prefetch"/> は先読みの仕事（1 単位を取得して lease の中で検証し、session に足さずに終わる）。
    /// </summary>
    internal enum ContentUnitSupplyBatchKind { Request, Prefetch }

    /// <summary>
    /// 組・仕事の段。段は連続する時刻の差で測り、届いた段の和が全体の所要に等しい。<see cref="Queue"/>・<see cref="Handoff"/>・
    /// <see cref="AppendWait"/>・<see cref="Section"/> は要求の組だけが通る。
    /// </summary>
    internal enum ContentUnitSupplyStage { Queue, Acquire, Verify, Handoff, AppendWait, Section }

    /// <summary>
    /// 供給の組・先読みの仕事 1 つの記録（観測用）。番号（組と先読みの仕事で共有し、始めた順）、種別、単位の名前（登録の順）、受け渡しの物の
    /// 最後の状態、区間に入った回数、区間の中の native の登録の呼び出しの回数、失敗の文、新しく install した単位の content の bytes の和と
    /// 既に installed だった単位の数、段ごとの所要（ms。入らなかった段は null）。
    /// </summary>
    /// <remarks>
    /// 欄の読み書きは供給の lock の中で行う（<see cref="Snapshot"/> の写しは lock の外で読める）。段の時刻は供給の単調時計の値で、
    /// <see cref="Enter"/> が前の段を閉じて次の段を始め、<see cref="Close"/> が今の段を閉じて全体を確定する。失敗・停止で終わった時は、
    /// 終わった時に入っていた段が終わりの時刻までを持ち、その後の段は値を持たない。
    /// </remarks>
    internal sealed class ContentUnitSupplyBatchRecord
    {
        private const int StageCount = 6;
        private readonly long?[] _stageMs = new long?[StageCount];
        private ContentUnitSupplyStage? _current;
        private long _stageStartedAt;
        private long _origin;

        internal ContentUnitSupplyBatchRecord(int number, IReadOnlyList<string> units, ContentUnitSupplyBatchKind kind = ContentUnitSupplyBatchKind.Request)
        { Number = number; Units = units; Kind = kind; }

        internal int Number { get; }
        internal IReadOnlyList<string> Units { get; }
        internal ContentUnitSupplyBatchKind Kind { get; }
        internal ContentUnitSupplyBatchState State { get; set; }
        internal int SectionEntries { get; set; }
        internal int RegisterCalls { get; set; }
        internal string? Failure { get; set; }
        /// <summary>取得の状態が Acquired（この仕事が新しく install した）だった単位の、索引の content の bytes の和。取得元との転送量ではない。</summary>
        internal long DeliveredBytes { get; set; }
        /// <summary>取得の状態が AlreadyInstalled だった単位の数。</summary>
        internal int AlreadyInstalled { get; set; }
        /// <summary>取得が壊れた entry を隔離してから取り直した（<see cref="Distribution.ContentAcquisitionResult.Repaired"/>）単位の数。</summary>
        internal int Repaired { get; set; }
        /// <summary>
        /// 取得が着いた単位の利用の記録の成否（1 つでも失敗なら <see cref="ContentUsageRecordOutcome.Failed"/>）。失敗の時、その単位は古い分類のまま
        /// （先読みが入れた単位なら投機のまま、根が在っても守られない）。次に要求の取得が着いた時にもう一度書く。
        /// </summary>
        internal ContentUsageRecordOutcome UsageRecord { get; set; }
        /// <summary>
        /// 失敗の報告（人が読む失敗の行の、組の番号と単位の後ろ。<see cref="ContentUnitSupplyReport"/> の書式）。<see cref="State"/> が
        /// <see cref="ContentUnitSupplyBatchState.Failed"/> の時だけ在る。
        /// </summary>
        internal string? FailureReport { get; set; }
        /// <summary>今入っている段（終わった記録は null）。取得の後の失敗の報告が、どこで失敗したかを名前で示すために読む。</summary>
        internal ContentUnitSupplyStage? CurrentStage => _current;

        internal long? QueueMs => _stageMs[(int)ContentUnitSupplyStage.Queue];
        internal long? AcquireMs => _stageMs[(int)ContentUnitSupplyStage.Acquire];
        internal long? VerifyMs => _stageMs[(int)ContentUnitSupplyStage.Verify];
        internal long? HandoffMs => _stageMs[(int)ContentUnitSupplyStage.Handoff];
        internal long? AppendWaitMs => _stageMs[(int)ContentUnitSupplyStage.AppendWait];
        internal long? SectionMs => _stageMs[(int)ContentUnitSupplyStage.Section];
        /// <summary>要求の組は最も早い要求を受けた時から、先読みの仕事は始めた時から、終わりまで。終わる前は null。</summary>
        internal long? TotalMs { get; private set; }

        /// <summary>記録の時刻の起点を置く（要求の組は最も早い要求を受けた時、先読みの仕事は始めた時）。</summary>
        internal void Begin(long origin)
        {
            _origin = origin;
            _stageStartedAt = origin;
            _current = null;
        }

        /// <summary>今の段を <paramref name="now"/> で閉じて <paramref name="stage"/> を始める。終わった記録には作用しない。</summary>
        internal void Enter(ContentUnitSupplyStage stage, long now)
        {
            if (TotalMs != null) return;
            CloseCurrent(now);
            _current = stage;
            _stageStartedAt = now;
        }

        /// <summary>今の段を閉じて全体の所要を確定する（1 回だけ）。</summary>
        internal void Close(long now)
        {
            if (TotalMs != null) return;
            CloseCurrent(now);
            _current = null;
            TotalMs = now - _origin;
        }

        private void CloseCurrent(long now)
        {
            if (_current is { } stage) _stageMs[(int)stage] = (_stageMs[(int)stage] ?? 0) + (now - _stageStartedAt);
        }

        internal ContentUnitSupplyBatchRecord Snapshot()
        {
            var copy = new ContentUnitSupplyBatchRecord(Number, Units, Kind)
            {
                State = State, SectionEntries = SectionEntries, RegisterCalls = RegisterCalls, Failure = Failure,
                DeliveredBytes = DeliveredBytes, AlreadyInstalled = AlreadyInstalled, Repaired = Repaired, UsageRecord = UsageRecord, TotalMs = TotalMs,
                FailureReport = FailureReport,
            };
            _stageMs.CopyTo(copy._stageMs, 0);
            return copy;
        }

        /// <summary>
        /// 終わりの log の 1 行（<c>[ContentUnits] supply batch=… kind=… units=… state=… deliveredBytes=… alreadyInstalled=… repaired=… queueMs=… acquireMs=…
        /// verifyMs=… handoffMs=… appendWaitMs=… sectionMs=… totalMs=… registerCalls=… usageRecord=…</c>。入らなかった段は <c>-</c>、
        /// <c>usageRecord</c> は利用の記録の成否（<c>ok</c>・<c>failed</c>、書いていなければ <c>-</c>）、失敗は末尾に <c>failure=&lt;文&gt;</c>）。
        /// 失敗の文は例外の message で改行を含みうるので、行を 1 行に保つために CR・LF を 2 文字の <c>\r</c>・<c>\n</c> で書く（他の文字は変えない。
        /// 記録の <see cref="Failure"/> は元の文のまま）。
        /// 書式は待ちの内訳を log から読む利用者と照合の script の入力なので、欄の名前と順を変える時は両方を直す。
        /// </summary>
        internal string FormatLog()
        {
            var line = new StringBuilder("[ContentUnits] supply batch=").Append(Number.ToString(CultureInfo.InvariantCulture))
                .Append(" kind=").Append(Kind)
                .Append(" units=").Append(string.Join(",", Units))
                .Append(" state=").Append(State)
                .Append(" deliveredBytes=").Append(DeliveredBytes.ToString(CultureInfo.InvariantCulture))
                .Append(" alreadyInstalled=").Append(AlreadyInstalled.ToString(CultureInfo.InvariantCulture))
                .Append(" repaired=").Append(Repaired.ToString(CultureInfo.InvariantCulture));
            Field(line, "queueMs", QueueMs);
            Field(line, "acquireMs", AcquireMs);
            Field(line, "verifyMs", VerifyMs);
            Field(line, "handoffMs", HandoffMs);
            Field(line, "appendWaitMs", AppendWaitMs);
            Field(line, "sectionMs", SectionMs);
            Field(line, "totalMs", TotalMs);
            line.Append(" registerCalls=").Append(RegisterCalls.ToString(CultureInfo.InvariantCulture));
            line.Append(" usageRecord=").Append(UsageRecord switch
            {
                ContentUsageRecordOutcome.Recorded => "ok",
                ContentUsageRecordOutcome.Failed => "failed",
                _ => "-",
            });
            if (State == ContentUnitSupplyBatchState.Failed) line.Append(" failure=").Append(Failure?.Replace("\r", "\\r").Replace("\n", "\\n"));
            return line.ToString();
        }

        private static void Field(StringBuilder line, string name, long? value)
            => line.Append(' ').Append(name).Append('=').Append(value?.ToString(CultureInfo.InvariantCulture) ?? "-");

        /// <summary>
        /// 人が読む失敗の行（<c>[ContentUnits] Unit request failed (batch &lt;n&gt;: &lt;units&gt;): &lt;報告&gt;</c>。先読みは
        /// <c>[ContentUnits] Unit prefetch failed (batch &lt;n&gt;: &lt;unit&gt;): …</c>）。機械の 1 行（<see cref="FormatLog"/>）とは別に書き、
        /// Console の一覧に見える行の頭から「何が・分類・次の操作」の順に並べる。失敗で終わっていない記録は null。
        /// 書式は照合の script の入力なので、変える時は両方を直す。
        /// </summary>
        internal string? FormatFailureReport()
        {
            if (State != ContentUnitSupplyBatchState.Failed || FailureReport == null) return null;
            return "[ContentUnits] Unit " + (Kind == ContentUnitSupplyBatchKind.Request ? "request" : "prefetch") + " failed (batch "
                   + Number.ToString(CultureInfo.InvariantCulture) + ": " + string.Join(",", Units) + "): " + FailureReport;
        }

        /// <summary>
        /// 要求の組が取得に入る時の始まりの 1 行（<c>[ContentUnits] supply start batch=&lt;n&gt; kind=Request units=&lt;…&gt; origins=&lt;id,…&gt;</c> と、
        /// 待つか止めるかの読み方の文）。
        /// </summary>
        internal string FormatStart(IEnumerable<string> originIds)
            => "[ContentUnits] supply start batch=" + Number.ToString(CultureInfo.InvariantCulture) + " kind=" + Kind + " units=" + string.Join(",", Units)
               + " origins=" + string.Join(",", originIds)
               + " — 取得元が応答しない時は、要求ごとに応答 30 秒・無通信 30 秒の期限で失敗の行が出る。待てない時は Play を止めてよい。";

        /// <summary>
        /// 取得の進みの 1 行（<c>[ContentUnits] supply progress batch=&lt;n&gt; kind=&lt;…&gt; elapsedMs=&lt;組の取得の始まりからの ms&gt;
        /// deliveredBytes=&lt;d&gt; totalBytes=&lt;t&gt; unit=&lt;i&gt;/&lt;n&gt;</c>）。
        /// </summary>
        internal string FormatProgress(long elapsedMs, ContentUnitAcquisitionProgress progress)
            => "[ContentUnits] supply progress batch=" + Number.ToString(CultureInfo.InvariantCulture) + " kind=" + Kind
               + " elapsedMs=" + elapsedMs.ToString(CultureInfo.InvariantCulture)
               + " deliveredBytes=" + progress.SetDeliveredBytes.ToString(CultureInfo.InvariantCulture)
               + " totalBytes=" + progress.SetTotalBytes.ToString(CultureInfo.InvariantCulture)
               + " unit=" + progress.UnitPosition.ToString(CultureInfo.InvariantCulture) + "/" + progress.UnitCount.ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// 走っている先読みの仕事の後ろに要求が並んだ時の待ちの 1 行（<c>[ContentUnits] supply wait units=&lt;要求の単位&gt; behindPrefetch=&lt;unit&gt;</c>）。
        /// 並んだ時点では組の番号が無いので持たない。
        /// </summary>
        internal static string FormatWait(string requestedUnit, IReadOnlyList<string> prefetchUnits)
            => "[ContentUnits] supply wait units=" + requestedUnit + " behindPrefetch=" + string.Join(",", prefetchUnits)
               + " — 要求は走っている先読みの取得の終わりを待ってから始まる。";
    }

    /// <summary>
    /// 失敗の報告の書式: <c>&lt;分類&gt; — &lt;次の操作&gt; | origins: &lt;id&gt;:&lt;stage&gt;:&lt;outcome&gt;:&lt;reason&gt;; …</c>。人が読む失敗の行と、
    /// <see cref="ContentUnitSupplyException"/> の文の後ろに同じ物を置く。分類は <c>unreachable</c>・<c>not-found</c>・<c>integrity</c>・
    /// <c>failed(&lt;状態の名前&gt;)</c> のどれかで、取得元が尽きた単位の取得の印（<see cref="ContentAcquisitionResult.Exhausted"/>）だけから決める
    /// （状態の <c>NotFound</c> は 404 と届かないの両方を含むので、状態からは決めない）。取得元ごとの最後の試行は、失敗した単位の attempts の
    /// 取得元ごとの最後の 1 件（現れた順）。段の値は <c>Target</c>（照会）と <c>Fetch</c>（pre-read と install）で、pre-read と install は理由の文で分かれる。
    /// 次の操作の文は実在する操作だけを示し、呼び手の成り行き（画面が進むか）は断定しない。文の CR・LF は 2 文字の <c>\r</c>・<c>\n</c> にして 1 行に保つ。
    /// </summary>
    internal static class ContentUnitSupplyReport
    {
        internal const string UnreachableAction =
            "取得元の設定（OSMContentOrigin.json）の取得元（HTTP の server、または folder）が使えるか、この PC から届くかを確かめる。"
            + "画面が進まない時は Play を止めてやり直す。cache が保たれていれば、既に入った単位は次の Play で取り直さない。";
        internal const string AbsentAction = "取得元が配る content の revision と、取得する revision が合っているかを確かめる。";
        internal const string IntegrityAction = "取得元の content を配り直す。";
        internal const string PrefetchImpact = "この Play の間は先読みを止める。残りの単位は要求の時に取る。";

        internal static ContentUnitAcquisitionUnitResult? FailedUnit(ContentUnitAcquisitionResult result)
            => result.Units.LastOrDefault(x => x.Result.State != ContentAcquisitionState.Acquired
                && x.Result.State != ContentAcquisitionState.AlreadyInstalled);

        /// <summary>単位の組の取得が成功せずに終わった時の報告。</summary>
        internal static string ForAcquisition(ContentUnitSupplyBatchKind kind, ContentUnitAcquisitionResult result)
        {
            var failed = FailedUnit(result);
            string label;
            string action;
            switch (failed?.Result.Exhausted ?? ContentExhaustedClass.None)
            {
                case ContentExhaustedClass.Unreachable:
                    label = "unreachable";
                    action = UnreachableAction;
                    break;
                case ContentExhaustedClass.Absent:
                    label = "not-found";
                    action = AbsentAction;
                    break;
                case ContentExhaustedClass.Integrity:
                    label = "integrity";
                    action = IntegrityAction;
                    break;
                default:
                    // 確定（他）: 今の状態の名前と理由だけ（次の操作を推測で書かない）。
                    label = "failed(" + (failed != null ? failed.Result.State.ToString() : result.State.ToString()) + ")";
                    action = failed != null ? failed.Result.Reason : result.Reason;
                    break;
            }
            return Compose(kind, label, action, failed?.Result.Attempts);
        }

        /// <summary>取得の後（検証・受け渡し・追加の区間）の失敗の報告。分類は失敗した段の名前、理由は例外の文。</summary>
        internal static string ForOther(ContentUnitSupplyBatchKind kind, ContentUnitSupplyStage? stage, Exception failure)
            => Compose(kind, "failed(" + (stage?.ToString() ?? "Failed") + ")", failure.Message, null);

        private static string Compose(ContentUnitSupplyBatchKind kind, string label, string action, IReadOnlyList<ContentAcquisitionAttempt>? attempts)
        {
            var line = new StringBuilder(label).Append(" — ");
            // 先読みは Play が続くので、次の操作の代わりに影響を書く（確定の理由は残す）。
            if (kind == ContentUnitSupplyBatchKind.Prefetch)
            {
                line.Append(PrefetchImpact);
                if (label.StartsWith("failed(", StringComparison.Ordinal)) line.Append(' ').Append(action);
            }
            else line.Append(action);
            line.Append(" | origins: ").Append(Origins(attempts));
            return Escape(line.ToString());
        }

        private static string Origins(IReadOnlyList<ContentAcquisitionAttempt>? attempts)
        {
            if (attempts == null || attempts.Count == 0) return "-";
            var order = new List<string>();
            var last = new Dictionary<string, ContentAcquisitionAttempt>(StringComparer.Ordinal);
            foreach (var attempt in attempts)
            {
                if (!last.ContainsKey(attempt.OriginId)) order.Add(attempt.OriginId);
                last[attempt.OriginId] = attempt;
            }
            return string.Join("; ", order.Select(id => id + ":" + last[id].Stage + ":" + last[id].Outcome + ":" + last[id].Reason));
        }

        private static string Escape(string text) => text.Replace("\r", "\\r").Replace("\n", "\\n");
    }
}
