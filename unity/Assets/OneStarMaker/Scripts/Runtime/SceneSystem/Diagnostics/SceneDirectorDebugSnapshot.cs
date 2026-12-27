#nullable enable

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

// namespace は folder（Diagnostics）で分けない。SceneDirector がこの型を返し、診断のコマンドが SceneDirector を読むので、
// 別の namespace にすると namespace の間に循環ができる（前例: DebugSocketServices/Hierarchy/ も親と同じ namespace）。
namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// SceneDirector の Scene の状態を、ある一つの時点で写した不変の値（観測用）。
    /// </summary>
    /// <remarks>
    /// <para>
    /// 正本は SceneDirector の private な状態（履歴は遷移の層 <see cref="Transitions.ISceneTransitions"/> の状態）で、この値は写しにすぎない。保持しても正本に追従しないので、
    /// 読むたびに <see cref="SceneDirector.CaptureDebugSnapshot"/> で取り直す（要求された時だけ作り、継続して作らない）。
    /// </para>
    /// <para>
    /// コマンドと JSON から独立させてある。将来、Scene の変化を push で送る時や Unity の Inspector 向けのデバッグ表示を作る時も、
    /// 状態の取得をこの型に揃え、取得の経路を重複させない。語彙は <see cref="SceneEvent"/> と同じ
    /// （Scene の id は SceneIdentify と同じ文字列、状態は <see cref="SceneState"/>）にして、event を写しに当てて更新できるようにする。
    /// 項目は足すだけにし、名前と意味を変えない。
    /// </para>
    /// </remarks>
    internal sealed class SceneDirectorDebugSnapshot
    {
        private readonly ReadOnlyCollection<SceneEntry> _scenes;
        private readonly ReadOnlyCollection<string> _pendingUnloads;
        private readonly ReadOnlyCollection<HistoryEntry> _history;

        /// <param name="scenes">管理集合の Scene。順は問わない（出力側が並べる）。</param>
        /// <param name="pendingUnloads">unload の待ちの id の全集合。管理集合に無い id も含めてそのまま渡す。</param>
        /// <param name="history">遷移の層の履歴。新しい順。</param>
        /// <param name="canGoBack">遷移の層の CanGoBack の値。</param>
        public SceneDirectorDebugSnapshot(
            IReadOnlyList<SceneEntry> scenes,
            IReadOnlyCollection<string> pendingUnloads,
            IReadOnlyList<HistoryEntry> history,
            bool canGoBack)
        {
            if (scenes == null) throw new ArgumentNullException(nameof(scenes));
            if (pendingUnloads == null) throw new ArgumentNullException(nameof(pendingUnloads));
            if (history == null) throw new ArgumentNullException(nameof(history));

            // 呼出し側が後で配列を書き換えても写しが変わらないよう、ここで複写する。
            // 複写した配列はそのまま公開しない。IReadOnlyList として返しても配列へ cast すれば要素を書き換えられるので、
            // 読み取り専用の view に包んで持ち、配列への参照は view の外に残さない。
            var sceneCopy = new SceneEntry[scenes.Count];
            for (var i = 0; i < scenes.Count; i++)
            {
                sceneCopy[i] = scenes[i];
            }

            var pendingCopy = new string[pendingUnloads.Count];
            var p = 0;
            foreach (var id in pendingUnloads)
            {
                pendingCopy[p++] = id;
            }

            var historyCopy = new HistoryEntry[history.Count];
            for (var i = 0; i < history.Count; i++)
            {
                historyCopy[i] = history[i];
            }

            _scenes = Array.AsReadOnly(sceneCopy);
            _pendingUnloads = Array.AsReadOnly(pendingCopy);
            _history = Array.AsReadOnly(historyCopy);
            CanGoBack = canGoBack;
        }

        /// <summary>
        /// SceneDirector の管理集合にある Scene。PreLoad の前に管理集合へ入った時から unload の完了で外れるまでが載り、
        /// <see cref="SceneEventType.Added"/>（Stable に達した時）より前の Scene も含む。Unity のロード済みの全 Scene ではない。
        /// </summary>
        public IReadOnlyList<SceneEntry> Scenes => _scenes;

        /// <summary>
        /// unload の待ちの id の全集合。管理集合の部分集合とは限らない（取消の後始末は先に管理集合から外し、後でまとめて待ちを外す）。
        /// </summary>
        public IReadOnlyList<string> PendingUnloads => _pendingUnloads;

        /// <summary>
        /// 遷移の層の履歴（新しい順）。旧い個体の終わりと新しい個体の Ready が両方成立した遷移だけが積むので、遷移の途中には増えない。
        /// 表示を隠す段だけが失敗した遷移の entry は残る。
        /// </summary>
        public IReadOnlyList<HistoryEntry> History => _history;

        /// <summary>遷移の層の CanGoBack（履歴があるか）。GoBack が成功することの保証ではない。</summary>
        public bool CanGoBack { get; }

        /// <summary>管理集合の 1 つの Scene。</summary>
        public readonly struct SceneEntry
        {
            public SceneEntry(string id, SceneState state)
                : this(id, state, 0, 0, false)
            {
            }

            /// <param name="instanceSequence">個体（世代）の連番（観測用。run ごとに変わる）。</param>
            /// <param name="admittedRequests">この個体を対象か祖先の列に持つ、受理済みで決着していない要求の数（停止の診断用）。</param>
            /// <param name="parentReclaim">親の撤去による回収の予約があるか。</param>
            public SceneEntry(string id, SceneState state, long instanceSequence, int admittedRequests, bool parentReclaim)
                : this(id, state, instanceSequence, admittedRequests, parentReclaim, false, 0, false, false)
            {
            }

            /// <param name="closing">個体が閉じ始めている（合流を閉じた。IsClosing）。</param>
            /// <param name="subtreeRemaining">個体が閉じ始めた時の部分木で、まだ終端していない世代の数（drain の残り）。</param>
            /// <param name="reserved">締切の後に需要が 0 になった世代の回収の予約（需要 0 の Reserved）。</param>
            /// <param name="releaseFailed">実体の解放の失敗で終わり、名前が隔離されている。</param>
            public SceneEntry(
                string id,
                SceneState state,
                long instanceSequence,
                int admittedRequests,
                bool parentReclaim,
                bool closing,
                int subtreeRemaining,
                bool reserved,
                bool releaseFailed)
            {
                Id = id;
                State = state;
                InstanceSequence = instanceSequence;
                AdmittedRequests = admittedRequests;
                ParentReclaim = parentReclaim;
                Closing = closing;
                SubtreeRemaining = subtreeRemaining;
                Reserved = reserved;
                ReleaseFailed = releaseFailed;
            }

            public string Id { get; }

            public SceneState State { get; }

            /// <summary>個体（世代）の連番。0 は個体の無い写し。</summary>
            public long InstanceSequence { get; }

            /// <summary>この個体を対象か祖先の列に持つ、受理済みで決着していない要求の数。</summary>
            public int AdmittedRequests { get; }

            /// <summary>親の撤去による回収の予約があるか。</summary>
            public bool ParentReclaim { get; }

            /// <summary>個体が閉じ始めている（IsClosing）。</summary>
            public bool Closing { get; }

            /// <summary>閉じ始めた時の部分木で、まだ終端していない世代の数（drain の残り。閉じていなければ 0）。</summary>
            public int SubtreeRemaining { get; }

            /// <summary>締切の後に需要が 0 になった世代の回収の予約。</summary>
            public bool Reserved { get; }

            /// <summary>実体の解放の失敗で終わり、名前が隔離されている。</summary>
            public bool ReleaseFailed { get; }
        }

        /// <summary>履歴の 1 つの entry。</summary>
        public readonly struct HistoryEntry
        {
            public HistoryEntry(string fromSceneId, string toSceneId)
            {
                FromSceneId = fromSceneId;
                ToSceneId = toSceneId;
            }

            public string FromSceneId { get; }

            public string ToSceneId { get; }
        }
    }
}
