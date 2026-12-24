#nullable enable

using System;

namespace SampleGame.DependOnAll.Editor.Build
{
    /// <summary>
    /// 登録の状態。<see cref="Unadopted"/> はゲームが明示に「Play 入口を使わない」と登録した時だけで、入口は何もしない（介入も書込もしない）。
    /// <see cref="NotReady"/> は登録の構築の途中の読取（再入）、<see cref="Invalid"/> は登録の欠落・例外・値の不正で、新しい操作を始めずに理由を返す。
    /// </summary>
    internal enum PlayHostState { Unadopted, NotReady, Invalid, Ready }

    /// <summary>ゲームの登録の答え。未採用は <see cref="NotAdopted"/> の明示の値だけで表し、欠落や失敗を未採用に読み替えない。</summary>
    internal sealed class PlayHostRegistration
    {
        private PlayHostRegistration(PlayEntryHostDefinition? definition) => Definition = definition;

        internal PlayEntryHostDefinition? Definition { get; }

        internal static PlayHostRegistration NotAdopted { get; } = new(null);

        internal static PlayHostRegistration Adopt(PlayEntryHostDefinition definition) =>
            new(definition ?? throw new ArgumentNullException(nameof(definition)));
    }

    /// <summary>1 回の読取の結果。</summary>
    internal sealed class PlayHostRead
    {
        private PlayHostRead(PlayHostState state, PlayEntryHost? host, PlayRefusal? refusal)
        { State = state; Host = host; Refusal = refusal; }

        internal PlayHostState State { get; }
        internal PlayEntryHost? Host { get; }
        /// <summary>Ready 以外の理由（利用者向けの文）。</summary>
        internal string Reason => Refusal?.Reason ?? string.Empty;
        internal PlayRefusal? Refusal { get; }
        internal bool IsReady => State == PlayHostState.Ready;
        internal bool IsUnadopted => State == PlayHostState.Unadopted;

        /// <summary>Ready の登録。他の状態は理由つきの <see cref="InvalidOperationException"/>（既定の値へ落とさない）。</summary>
        internal PlayEntryHost Require() => Host ?? throw Refusal!.ToException();

        internal static PlayHostRead Ready(PlayEntryHost host) => new(PlayHostState.Ready, host, null);
        internal static PlayHostRead Unadopted() => new(PlayHostState.Unadopted, null,
            PlayRefusal.HostUnused());
        internal static PlayHostRead NotReady(string reason) => new(PlayHostState.NotReady, null,
            PlayRefusal.Create(PlayRefusalCode.HostNotReady, reason));
        internal static PlayHostRead Invalid(string reason) => new(PlayHostState.Invalid, null,
            PlayRefusal.Create(PlayRefusalCode.HostInvalid, reason));
    }

    /// <summary>
    /// Play 入口の登録の読取器。機構はゲームの型を参照せず、ゲームは同じ partial の型に 1 つの供給関数を実装して登録する
    /// （<see cref="SupplyDefaultFactory"/>）。登録は domain ごとに最初の読取で同期に 1 回だけ作り、結果を domain の間保つ。
    /// <para>
    /// 製品の static の入口は <see cref="Default"/> を内部の関数に渡すだけで、test は別の読取器に factory を渡して同じ分岐を通す。
    /// 読取器を差し替える大域の口は置かない（test が製品の登録を変えない）。main thread だけで読む。
    /// </para>
    /// </summary>
    internal sealed partial class PlayHostAccess
    {
        private readonly Func<PlayHostRegistration>? _factory;
        private PlayHostRead? _built;
        private bool _building;

        internal PlayHostAccess(Func<PlayHostRegistration>? factory) => _factory = factory;

        /// <summary>製品の読取器（ゲームの供給関数の登録）。</summary>
        internal static PlayHostAccess Default { get; } = CreateDefault();

        private static PlayHostAccess CreateDefault()
        {
            Func<PlayHostRegistration>? factory = null;
            SupplyDefaultFactory(ref factory);
            return new PlayHostAccess(factory);
        }

        /// <summary>ゲームが実装する供給関数（実装が無ければ登録の欠落で、状態は <see cref="PlayHostState.Invalid"/>）。</summary>
        static partial void SupplyDefaultFactory(ref Func<PlayHostRegistration>? factory);

        /// <summary>今の状態。最初の読取で登録を作る。作る途中の再入の読取は <see cref="PlayHostState.NotReady"/> で、結果を保たない。</summary>
        internal PlayHostRead Read()
        {
            if (_built != null) return _built;
            if (_building) return PlayHostRead.NotReady("The Play entry host is still being registered; try again after it finishes.");
            _building = true;
            try { _built = Build(); }
            finally { _building = false; }
            return _built;
        }

        /// <summary>
        /// 新しい操作の入口の判定（全ての入口が同じ読取を使う）。Ready なら登録、未採用なら null（呼び手は何もしない）、未準備・不正なら
        /// 理由つきの <see cref="InvalidOperationException"/>（呼び手は開始せずに理由を返す。既定の動きへ落とさない）。
        /// </summary>
        internal PlayEntryHost? ForNewOperation()
        {
            var read = Read();
            return read.IsUnadopted ? null : read.Require();
        }

        /// <summary>製品の登録（Ready でなければ理由つきの例外）。test は自分の読取器の <see cref="Read"/> を使う。</summary>
        internal static PlayEntryHost RequireDefault() => Default.Read().Require();

        private PlayHostRead Build()
        {
            if (_factory == null) return PlayHostRead.Invalid("No Play entry host is registered for this project.");
            PlayHostRegistration? registration;
            try { registration = _factory(); }
            catch (Exception ex) { return PlayHostRead.Invalid("Registering the Play entry host failed: " + ex.Message); }
            if (registration == null) return PlayHostRead.Invalid("The Play entry host registration returned nothing.");
            if (registration.Definition == null) return PlayHostRead.Unadopted();
            try { return PlayHostRead.Ready(new PlayEntryHost(registration.Definition)); }
            catch (Exception ex) { return PlayHostRead.Invalid("The Play entry host registration is invalid: " + ex.Message); }
        }
    }
}
