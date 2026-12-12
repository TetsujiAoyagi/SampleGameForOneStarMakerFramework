#nullable enable

using System.Collections.Generic;
using System.Globalization;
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
    }
}
