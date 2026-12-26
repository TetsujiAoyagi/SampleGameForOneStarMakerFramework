#nullable enable

using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

namespace OneStarMaker.Runtime.UISystem
{
    /// <summary>
    /// DontDestroyOnLoad な共通 UI ルート（PanelRenderer + レガシー Canvas）。
    /// UIToolkitView はレイヤーコンテナ構造で、uGUI UIView（レガシー）は SiblingIndex で描画順を管理する。
    /// SceneBase を知らず、string の ownerId で管理する（一方向依存の実現）。
    /// </summary>
    public class UICommon : MonoBehaviour
    {
        /// <summary>
        /// Modal 以上のレイヤーで Blocker を自動生成する閾値。
        /// </summary>
        private const UIView.UILayer BlockerThreshold = UIView.UILayer.Modal;

        /// <summary>UIView の管理エントリ。Blocker を紐付けて管理する。</summary>
        internal sealed class UIViewEntry
        {
            public string OwnerId { get; }
            public UIView View { get; }
            // コンポーネントだけが破棄されても、登録時に接続した表示を特定できるようにする。
            // Transform は RectTransform の追加で別の実体に置き換わるので保持せず、使う時に引く。
            public GameObject Display { get; }
            // View の消失後は GetUILayer を呼べない。残る表示と Blocker の前後関係は登録時の層で決める。
            public UIView.UILayer RegisteredLayer { get; }
            public VisualElement? ToolkitRoot { get; set; }
            /// <summary>Modal 以上のレイヤーで自動生成される uGUI 背面 Blocker。null なら不要。</summary>
            public GameObject? Blocker { get; set; }
            /// <summary>Modal 以上のレイヤーで自動生成される UI Toolkit 背面 Blocker。null なら不要。</summary>
            public VisualElement? VisualBlocker { get; set; }

            public UIViewEntry(string ownerId, UIView view) : this(ownerId, view, view.GetUILayer()) { }

            public UIViewEntry(string ownerId, UIView view, UIView.UILayer registeredLayer)
            {
                OwnerId = ownerId;
                View = view;
                Display = view.gameObject;
                RegisteredLayer = registeredLayer;
            }
        }

        private readonly LinkedList<UIViewEntry> _entries = new();

        [SerializeField]
        private UIView? _loadBackground;

        [SerializeField]
        private UIView? _loadIcon;

        [SerializeField]
        private PanelRenderer? _panelRenderer;

        private VisualElement[]? _layerContainers;
        private VisualElement? _panelRoot;
        private int _panelVersion = -1;
        private readonly UniTaskCompletionSource _panelReady = new();

        private void OnEnable()
        {
            // PanelRenderer は root を直接公開しないため、UIReloadCallback 経由で受け取る。
            // root が初期化済みなら登録直後に同期的に呼ばれる。
            if (_panelRenderer != null)
            {
                _panelRenderer.RegisterUIReloadCallback(OnPanelReload);
            }
        }

        private void OnDisable()
        {
            if (_panelRenderer != null)
            {
                _panelRenderer.UnregisterUIReloadCallback(OnPanelReload);
            }
            if (_panelRenderer != null && _layerContainers == null)
                _panelReady.TrySetException(new InvalidOperationException("UICommon was disabled before its panel became ready."));
        }

        private void OnDestroy()
        {
            _panelReady.TrySetException(new ObjectDisposedException(nameof(UICommon)));
        }

        private void OnPanelReload(PanelRenderer renderer, VisualElement root, int version)
        {
            // disable → enable では UI が再生成されないため version は変わらない（再構築不要）。
            if (version == _panelVersion)
            {
                return;
            }

            _panelVersion = version;
            _panelRoot = root;

            try
            {
                var previousLayers = _layerContainers;
                BuildLayerContainers(root);
                ReattachToolkitEntries(previousLayers);
                // 外部 Scene の UI を追加できるのは、layer 構築と既存 View の再接続が完了した後だけ。
                _panelReady.TrySetResult();
            }
            catch (Exception exception)
            {
                // callback内の例外をログだけにせず、bootstrap waiterも同じ原因で終端させる。
                _panelReady.TrySetException(exception);
                throw;
            }
        }

        internal UniTask WaitForPanelReadyAsync(bool required, CancellationToken ct)
        {
            if (_panelRenderer == null)
            {
                if (required)
                    throw new InvalidOperationException("Directory Player bootstrap requires UICommon PanelRenderer.");
                return UniTask.CompletedTask;
            }
            if (_layerContainers != null) return UniTask.CompletedTask;
            // caller の取消で共有 completion を cancel せず、後続の waiter と callback を生かす。
            return _panelReady.Task.AttachExternalCancellation(ct);
        }

        /// <summary>
        /// パネル再ロード（LiveReload 等）で visual tree が作り直された場合に、
        /// 管理中の UIToolkitView の Root と Blocker を新しいレイヤーコンテナへ付け直す。
        /// </summary>
        private void ReattachToolkitEntries(VisualElement[]? previousLayers)
        {
            if (_layerContainers == null)
            {
                return;
            }

            // GetUILayer や再接続の通知で現在のノードが外れると Next を失う。
            // 新規登録は Add 側で既に新パネルへ接続するため、開始時の列だけを扱う。
            var pending = new List<LinkedListNode<UIViewEntry>>(_entries.Count);
            for (var node = _entries.First; node != null; node = node.Next)
                if (node.Value.View is UIToolkitView) pending.Add(node);

            foreach (var node in pending)
            {
                var entry = node.Value;
                if (node.List != _entries || entry.ToolkitRoot == null) continue;
                var layer = 0;
                if (entry.View != null) layer = (int)entry.View.GetUILayer();
                if (node.List != _entries) continue;
                // GetUILayer が自分の部品を破棄してから返した値は、残る遮断の層を表さない。
                if (entry.View == null)
                {
                    // OnDestroy は Root を外すが、退場の完了までは旧層の入力遮断が必要。
                    var parent = entry.VisualBlocker?.parent;
                    if (previousLayers == null || parent == null) continue;
                    layer = Array.IndexOf(previousLayers, parent);
                    if (layer < 0) continue;
                }
                var container = _layerContainers[layer];
                if (entry.VisualBlocker != null && !Reattach(node, container, entry.VisualBlocker)) continue;
                if (entry.View != null) Reattach(node, container, entry.ToolkitRoot);
            }
        }

        private bool Reattach(LinkedListNode<UIViewEntry> node, VisualElement container, VisualElement child)
        {
            // 再構築中に開いた画面は既に新パネルにいる。既存の画面をその背面へ戻す。
            // Blocker の接続通知でも登録が変わるので、Root の挿入先は改めて探す。
            for (var next = node.Next; next != null; next = next.Next)
            {
                var entry = next.Value;
                if (entry.VisualBlocker?.parent == container)
                    return Attach(node, container, child, entry.VisualBlocker);
                if (entry.ToolkitRoot?.parent == container)
                    return Attach(node, container, child, entry.ToolkitRoot);
            }
            return Attach(node, container, child);
        }

        /// <summary>
        /// UIView を追加し、ViewIn を実行する。
        /// §6.7 AddUIView フローに準拠。
        /// 登録の後に失敗・取消になった時は、この呼び出しの登録・Blocker・接続を外してから元の例外を返す。
        /// </summary>
        /// <param name="ownerId">所有者のシーン識別子。</param>
        /// <param name="view">追加する UIView。</param>
        /// <param name="ct">キャンセルトークン。</param>
        public async UniTask AddUIView(string ownerId, UIView view, CancellationToken ct)
        {
            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            if (view is UIToolkitView toolkitView)
            {
                await AddUIToolkitView(ownerId, toolkitView, ct);
                return;
            }

            // [1] SetParent
            view.transform.SetParent(transform, false);

            // [2] LinkedList にレイヤー順で挿入（同レイヤー内は末尾 = Stack 方式）
            var node = Register(ownerId, view);

            // 登録した後は、入場より前の失敗でも背面の入力を遮ったままにしない。
            try
            {
                // [3] Modal〜Loading レイヤーなら背面 Blocker を自動生成（Debug は除外）
                var layer = view.GetUILayer();
                if (node.List != _entries) return;
                if (layer >= BlockerThreshold && layer <= UIView.UILayer.Loading)
                {
                    var blocker = new GameObject($"Blocker_{ownerId}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    // 設定の失敗や、親子関係の通知からの同期撤去より前に、回収対象を登録に結び付ける。
                    node.Value.Blocker = blocker;
                    ConfigureBlocker(blocker);
                    if (node.List != _entries)
                    {
                        blocker.SetActive(false);
                        DestroyBlocker(blocker);
                        return;
                    }
                    blocker.transform.SetParent(transform, false);
                    if (node.List != _entries) return;
                }

                // [4] RefreshSiblingOrder（LinkedList の順序を SetSiblingIndex に反映）
                RefreshSiblingOrder();
                if (node.List != _entries) return;

                // [5] ViewIn 実行
                await view.ViewIn(ct);
            }
            catch (Exception)
            {
                ReleaseEntry(node, failed: true);
                throw;
            }
        }

        /// <summary>
        /// 指定 ownerId の UIView を ViewOut して除去する。キャンセル不可。
        /// §6.7 RemoveUIView フローに準拠。
        /// </summary>
        /// <param name="ownerId">所有者のシーン識別子。</param>
        public async UniTask RemoveUIView(string ownerId)
        {
            var node = FindEntryNode(ownerId);
            if (node == null)
            {
                return;
            }

            var completed = false;
            try
            {
                var view = node.Value.View;
                if (view != null) await view.ViewOut();
                completed = true;
            }
            finally
            {
                ReleaseEntry(node, failed: !completed);
            }
        }

        /// <summary>
        /// 指定 ownerId の UIView を取得する。
        /// </summary>
        public UIView? GetUIView(string ownerId)
        {
            var node = FindEntryNode(ownerId);
            return node?.Value.View;
        }

        /// <summary>
        /// ローディング背景の表示/非表示。
        /// </summary>
        public void ShowLoadBackground(bool show)
        {
            if (_loadBackground != null)
            {
                _loadBackground.gameObject.SetActive(show);
            }
        }

        /// <summary>
        /// ローディングアイコンの表示/非表示。
        /// </summary>
        public void ShowLoadIcon(bool show)
        {
            if (_loadIcon != null)
            {
                _loadIcon.gameObject.SetActive(show);
            }
        }

        // ─── UI Toolkit 経路 ───

        /// <summary>
        /// パネルの root 直下に UILayer 6 層分のレイヤーコンテナを構築する。
        /// T-16 テストから直接呼び出し可能。
        /// </summary>
        /// <param name="root">PanelRenderer から受け取った root VisualElement。</param>
        internal void BuildLayerContainers(VisualElement root)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            var layerCount = (int)UIView.UILayer.Debug + 1;
            var containers = new VisualElement[layerCount];

            for (var i = 0; i < layerCount; i++)
            {
                var layer = (UIView.UILayer)i;
                var container = CreateLayerContainer(GetLayerContainerName(layer));
                containers[i] = container;
                root.Add(container);
            }

            _layerContainers = containers;
        }

        /// <summary>
        /// UI Toolkit 経路: レイヤーコンテナへ Root を Add し、必要なら Blocker を Root 直前に Insert する。
        /// T-16 テストから直接呼び出し可能。
        /// </summary>
        /// <param name="view">追加する UIToolkitView。</param>
        /// <param name="ownerId">所有者のシーン識別子。</param>
        /// <param name="entry">紐付ける管理エントリ。</param>
        internal void InsertUIToolkitViewCore(UIToolkitView view, string ownerId, UIViewEntry entry)
            => InsertUIToolkitViewCore(view, ownerId, entry, null);

        private void InsertUIToolkitViewCore(UIToolkitView view, string ownerId, UIViewEntry entry,
            LinkedListNode<UIViewEntry>? node)
        {
            if (_layerContainers == null)
            {
                throw new InvalidOperationException(
                    "レイヤーコンテナが構築されていません。BuildLayerContainers を先に呼び出してください。");
            }

            var layer = view.GetUILayer();
            if (node != null && node.List != _entries) return;
            var root = view.Root;
            // 初回 Root 生成の OnRootCreated でも同期撤去できる。
            if (node != null && node.List != _entries) return;
            var container = _layerContainers[(int)layer];
            entry.ToolkitRoot = root;
            if (!Attach(node, container, root)) return;

            if (layer >= BlockerThreshold && layer <= UIView.UILayer.Loading)
            {
                var blocker = CreateToolkitBlocker(ownerId);
                if (node != null && node.List != _entries) return;
                entry.VisualBlocker = blocker;
                Attach(node, container, blocker, root);
            }
        }

        private bool Attach(LinkedListNode<UIViewEntry>? node, VisualElement container,
            VisualElement child, VisualElement? before = null)
        {
            if (before == null) container.Add(child);
            else container.Insert(container.IndexOf(before), child);
            if (node == null || node.List == _entries) return true;

            // パネル移動中の Detach 通知で回収されても、続く Add で旧要素を復活させない。
            // 接続の通知の中で同じ View が開き直されていれば、Root は新しい登録の物なので外さない。
            if (child.parent == container && !IsRootInUse(child)) child.RemoveFromHierarchy();
            return false;
        }

        /// <summary>
        /// UI Toolkit 用フルスクリーン透明 Blocker を生成する。
        /// </summary>
        /// <param name="ownerId">所有者のシーン識別子。</param>
        internal VisualElement CreateToolkitBlocker(string ownerId)
        {
            var blocker = new VisualElement
            {
                name = $"Blocker_{ownerId}",
                pickingMode = PickingMode.Position,
                // 背面のクリックは受けるが、タブ順には入れない。
                focusable = false,
                tabIndex = -1,
            };

            blocker.style.position = Position.Absolute;
            blocker.style.top = 0;
            blocker.style.left = 0;
            blocker.style.right = 0;
            blocker.style.bottom = 0;
            blocker.style.backgroundColor = Color.clear;

            return blocker;
        }

        private async UniTask AddUIToolkitView(string ownerId, UIToolkitView view, CancellationToken ct)
        {
            EnsureToolkitInfrastructure();

            var node = Register(ownerId, view);

            // Root の生成（OnRootCreated）と階層への接続の失敗も、入場の失敗と同じに巻き戻す。
            try
            {
                InsertUIToolkitViewCore(view, ownerId, node.Value, node);
                if (node.List != _entries) return;
                await view.ViewIn(ct);
                if (node.List != _entries) return;
                // 入場演出が終わってからキーボードの初期位置を置く。
                // 演出中に Focus すると、まだ見えていないボタンが決定対象になる。
                view.ApplyInitialFocus();
            }
            catch (Exception)
            {
                ReleaseEntry(node, failed: true);
                throw;
            }
        }

        private void EnsureToolkitInfrastructure()
        {
            if (_panelRenderer == null)
            {
                throw new InvalidOperationException(
                    "UIToolkitView を追加するには UICommon に PanelRenderer が割り当てられている必要があります。");
            }

            if (_layerContainers != null)
            {
                return;
            }

            // PanelRenderer は root を直接取得できない。UIReloadCallback が未到達なら
            // パネル初期化前に AddUIView が呼ばれている（呼び出し順の異常）。
            if (_panelRoot == null)
            {
                throw new InvalidOperationException(
                    "UIToolkitView を追加するにはパネルの root VisualElement が初期化されている必要があります" +
                    "（PanelRenderer の UIReloadCallback がまだ呼ばれていません）。");
            }

            BuildLayerContainers(_panelRoot);
        }

        private static VisualElement CreateLayerContainer(string name)
        {
            var container = new VisualElement
            {
                name = name,
                pickingMode = PickingMode.Ignore,
            };

            container.style.position = Position.Absolute;
            container.style.top = 0;
            container.style.left = 0;
            container.style.right = 0;
            container.style.bottom = 0;

            return container;
        }

        private static string GetLayerContainerName(UIView.UILayer layer)
        {
            return layer switch
            {
                UIView.UILayer.Background => "Layer-Background",
                UIView.UILayer.Normal => "Layer-Normal",
                UIView.UILayer.Modal => "Layer-Modal",
                UIView.UILayer.Dialog => "Layer-Dialog",
                UIView.UILayer.Loading => "Layer-Loading",
                UIView.UILayer.Debug => "Layer-Debug",
                _ => throw new ArgumentOutOfRangeException(nameof(layer), layer, null),
            };
        }

        // ─── Private helpers ───

        private LinkedListNode<UIViewEntry> Register(string ownerId, UIView view)
        {
            var layer = view.GetUILayer();
            var before = FindInsertPosition(layer);
            var entry = new UIViewEntry(ownerId, view, layer);
            return before != null ? _entries.AddBefore(before, entry) : _entries.AddLast(entry);
        }

        private void ReleaseEntry(LinkedListNode<UIViewEntry> node, bool failed)
        {
            // ViewIn の巻き戻しと複数の ViewOut が競合する。最初の回収だけが、
            // 同名の再登録とは独立に、階層通知へ再入する前にこの登録を外す。
            if (node.List != _entries) return;
            _entries.Remove(node);
            var entry = node.Value;

            // 後続の解放は続ける。演出の失敗があればそれを、なければ最初の解放失敗を返す。
            Exception? first = null;
            void Record(Exception error)
            {
                if (failed || first != null) Debug.LogException(error);
                else first = error;
            }

            if (entry.View is UIToolkitView)
            {
                try { entry.VisualBlocker?.RemoveFromHierarchy(); }
                catch (Exception error) { Record(error); }
                // Blocker の Detach 通知の中で、同じ View が開き直されていることがある。
                try { if (entry.ToolkitRoot != null && !IsRootInUse(entry.ToolkitRoot)) entry.ToolkitRoot.RemoveFromHierarchy(); }
                catch (Exception error) { Record(error); }
            }
            else
            {
                var blocker = entry.Blocker;
                try { if (blocker != null) blocker.SetActive(false); }
                catch (Exception error) { Record(error); }
                try { if (blocker != null) blocker.transform.SetParent(null, false); }
                catch (Exception error) { Record(error); }
                try { if (blocker != null) DestroyBlocker(blocker); }
                catch (Exception error) { Record(error); }

                try
                {
                    if ((failed || entry.View == null) && CanReleaseDisplay(entry))
                        entry.Display.SetActive(false);
                }
                catch (Exception error) { Record(error); }
                // OnDisable で別の表示に同じ GameObject を渡すこともあるため再確認する。
                try { if (CanReleaseDisplay(entry)) entry.Display.transform.SetParent(null, false); }
                catch (Exception error) { Record(error); }
                try { if (this != null) RefreshSiblingOrder(); }
                catch (Exception error) { Record(error); }
            }

            if (first != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(first).Throw();
        }

        private bool CanReleaseDisplay(UIViewEntry entry) =>
            this != null && entry.Display != null && entry.Display.transform.parent == transform && IsSoleOwner(entry);

        private bool IsSoleOwner(UIViewEntry entry)
        {
            foreach (var other in _entries)
                if (other != entry && other.Display == entry.Display) return false;
            return true;
        }

        // 回収済みの登録は既に列から外れている。残る登録が使っていれば、Root は別の登録に渡っている。
        private bool IsRootInUse(VisualElement root)
        {
            foreach (var entry in _entries)
                if (entry.ToolkitRoot == root) return true;
            return false;
        }

        private static void DestroyBlocker(GameObject blocker)
        {
            if (Application.isPlaying) Destroy(blocker);
            else DestroyImmediate(blocker);
        }

        /// <summary>
        /// 指定レイヤーより大きいレイヤーを持つ最初のノードを返す。
        /// 同レイヤーの末尾に入る = Stack 方式。
        /// </summary>
        private LinkedListNode<UIViewEntry>? FindInsertPosition(UIView.UILayer layer)
        {
            var node = _entries.First;
            while (node != null)
            {
                var view = node.Value.View;
                var current = node.Value.RegisteredLayer;
                if (view != null)
                {
                    // GetUILayer の中で登録が増減しうる。比べたノードか直前が変われば、
                    // 古い位置へ挿入しないよう先頭から比べ直す。
                    var previous = node.Previous;
                    var reported = view.GetUILayer();
                    if (node.List != _entries || node.Previous != previous)
                    {
                        node = _entries.First;
                        continue;
                    }
                    // 自分の部品を破棄してから返した値は、残る表示の層を表さない。
                    if (view != null) current = reported;
                }
                if (current > layer) return node;
                node = node.Next;
            }
            return null;
        }

        private LinkedListNode<UIViewEntry>? FindEntryNode(string ownerId)
        {
            var node = _entries.First;
            while (node != null)
            {
                if (node.Value.OwnerId == ownerId)
                {
                    return node;
                }
                node = node.Next;
            }
            return null;
        }

        /// <summary>
        /// LinkedList の順序に従い、Blocker → UIView の順で SetSiblingIndex を設定する。
        /// UI Toolkit 経路のエントリはスキップする（描画順はレイヤーコンテナが権威）。
        /// </summary>
        private void RefreshSiblingOrder()
        {
            int index = 0;
            var node = _entries.First;
            while (node != null)
            {
                var entry = node.Value;

                if (entry.View is UIToolkitView)
                {
                    node = node.Next;
                    continue;
                }

                // Blocker があれば UIView の直前に配置
                if (entry.Blocker != null && entry.Blocker.transform.parent == transform)
                {
                    entry.Blocker.transform.SetSiblingIndex(index++);
                    if (node.List != _entries) return;
                }

                // コンポーネント消失後も、他の登録に譲っていない表示は退場まで元の順に保つ。
                if (entry.Display != null && entry.Display.transform.parent == transform &&
                    (entry.View != null || IsSoleOwner(entry)))
                {
                    entry.Display.transform.SetSiblingIndex(index++);
                }

                node = node.Next;
            }
        }

        /// <summary>
        /// Blocker をフルスクリーンの透明な表示にする。
        /// raycastTarget = true で背面の入力を遮断する。
        /// </summary>
        private static void ConfigureBlocker(GameObject blockerGo)
        {
            // フルスクリーンに引き伸ばす
            var rt = blockerGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // 透明だが raycast を受け取る
            var image = blockerGo.GetComponent<UnityEngine.UI.Image>();
            image.color = Color.clear;
            image.raycastTarget = true;
        }
    }
}
