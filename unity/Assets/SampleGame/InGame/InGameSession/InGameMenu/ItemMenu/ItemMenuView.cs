#nullable enable

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using ObservableCollections;
using OneStarMaker.Runtime.UISystem.Behaviors;
using OneStarMaker.Runtime.UISystem.Mvvm;
using R3;
using UnityEngine;
using UnityEngine.UIElements;

namespace SampleGame.InGame.Menu
{
    /// <summary>
    /// アイテムの画面の View。Item の一覧を持つ。出入りと画面の移動は共通の View が持つ。
    /// </summary>
    /// <remarks>
    /// focus は一覧の全体で 1 つだけ持ち、行には持たせない。行に持たせると、行の削除と作り直しで focus が消え、
    /// 選択と 2 つの状態を合わせる事になる。上下は一覧が受けて選択を動かし、左右と Tab は画面の中の移動に任せる。
    /// </remarks>
    public sealed class ItemMenuView : InGameMenuChildView
    {
        internal const string ListName = "item-list";
        internal const string ScrollName = "item-scroll";
        internal const string ButtonsName = "item-buttons";
        internal const string AddName = "item-add-button";
        internal const string RemoveName = "item-remove-button";
        internal const string RebuildName = "item-rebuild-button";

        [SerializeField] private VisualTreeAsset? _rowTemplate;
        [SerializeField] private VisualTreeAsset? _keyItemRowTemplate;
        [SerializeField] private BehaviorAsset? _selectEffect;
        [SerializeField] private BehaviorAsset? _deselectEffect;
        [SerializeField] private BehaviorAsset? _decideEffect;
        [SerializeField] private BehaviorAsset? _emphasizeEffect;
        [SerializeField] private BehaviorAsset? _retreatEffect;
        [SerializeField] private BehaviorAsset? _returnEffect;

        private readonly Dictionary<int, ItemRow> _rows = new();
        private ItemListViewModel _items = null!;
        private ItemRowEffects _effects = null!;
        private VisualElement _list = null!;
        private ScrollView _scroll = null!;
        private VisualElement _backdrop = null!;
        private RetreatingElement _buttons = null!;
        private StagedTransition _detailTransition = null!;

        // 決定してから、詳細の Scene を頼むまでの間。まだこの画面に居るので、取り消しと「戻る」を受ける。
        private bool _isOpeningDetail;

        /// <summary>詳細を開く要求。受けた側は、詳細が終わったら必ず <see cref="NotifyDetailEnded"/> を呼ぶ。</summary>
        internal event Action<ItemData>? DetailRequested;

        /// <inheritdoc />
        protected override InGameMenuItem? Next => InGameMenuItem.Status;

        /// <inheritdoc />
        protected override bool CanSwitch => !_isOpeningDetail;

        /// <summary>前に開いた時の位置。離れる時に、ここへ書き戻す。Root を作る前に渡す。</summary>
        internal ItemListPosition Position { get; set; } = new();

        internal RetreatingElement Buttons => _buttons;

        internal IReadOnlyDictionary<int, ItemRow> Rows => _rows;

        internal ItemListViewModel Items => _items;

        /// <inheritdoc />
        protected override void OnRootCreated(VisualElement root)
        {
            base.OnRootCreated(root);
            _backdrop = root.Require<VisualElement>(BackdropName);
            _list = root.Require<VisualElement>(ListName);
            _scroll = root.Require<ScrollView>(ScrollName);

            // UI-SP 回避 N-6: scroll bar の slider は既定で focus を持ち、Tab がそこで止まる。
            // 横は隠してあるが、行が拡大して幅を超えると、見えないまま focus を受け取れるようになる。
            _scroll.verticalScroller.slider.focusable = false;
            _scroll.horizontalScroller.slider.focusable = false;
            _effects = new ItemRowEffects(
                _selectEffect, _deselectEffect, _decideEffect, _emphasizeEffect, _retreatEffect, _returnEffect);
            _items = new ItemListViewModel(ItemTable.CreateDefault());
            RestorePosition();

            // 片付けは Track した順に走る。組を先に止めて、行の Runner の停止で次の段へ進まないようにする。
            // 次に行の購読を外し、ViewModel は最後に止める。
            _detailTransition = Track(new StagedTransition(
                (() => SetRetreatedAsync(true), () => SetRetreatedAsync(false)),
                (() => SetEmphasizedAsync(true), () => SetEmphasizedAsync(false))));
            _buttons = Track(new RetreatingElement(root.Require<VisualElement>(ButtonsName), _effects));
            Track(Disposable.Create(ClearRows));
            _items.Items.CollectionChanged += HandleItemsChanged;
            Track(Disposable.Create(() => _items.Items.CollectionChanged -= HandleItemsChanged));

            // ここで入れるので、入場の演出が始まる前に中身が在る。
            InsertRows(0, _items.Items);
            Track(_items.SelectedId.Subscribe(_ => ScrollToSelected()));
            Track(_items.Decided.Subscribe(HandleDecided));
            Track(root.Require<Button>(AddName).BindClick(_items.AddAfterSelected));
            Track(root.Require<Button>(RemoveName).BindClick(_items.RemoveSelected));
            Track(root.Require<Button>(RebuildName).BindClick(_items.Rebuild));

            EventCallback<NavigationMoveEvent> onMove = HandleMove;
            _list.RegisterCallback(onMove);
            Track(Disposable.Create(() => _list.UnregisterCallback(onMove)));

            EventCallback<NavigationSubmitEvent> onSubmit = HandleSubmit;
            _list.RegisterCallback(onSubmit);
            Track(Disposable.Create(() => _list.UnregisterCallback(onSubmit)));

            // 行や scroll bar を押すと、focus はそこか、どこにも無い状態へ移る。取り消しと上下が届かなくなるので、一覧が受け取る。
            EventCallback<PointerDownEvent> onPointerDown = HandlePointerDown;
            _list.RegisterCallback(onPointerDown, TrickleDown.TrickleDown);
            Track(Disposable.Create(() => _list.UnregisterCallback(onPointerDown, TrickleDown.TrickleDown)));
            Track(_items);
        }

        /// <summary>詳細が終わった（失敗で終わった時も呼ぶ）。一覧を操作できる状態へ戻す。</summary>
        internal void NotifyDetailEnded()
        {
            _backdrop.SetEnabled(true);

            // UI-SP 回避 N-4: 画面が消えても focus は戻らない。
            _list.Focus();
            ReturnToList();
        }

        /// <inheritdoc />
        protected override void HandleCancel()
        {
            if (_isOpeningDetail)
            {
                ReturnToList();
                return;
            }

            base.HandleCancel();
        }

        /// <inheritdoc />
        protected override void OnLeaving()
        {
            _isOpeningDetail = false;
            _detailTransition.Stop();

            // 控えた後に一覧が動くと、次に開いた時、最後に見えた位置と食い違う。
            _items.Suspend();
            Position.SelectedId = _items.SelectedId.CurrentValue;
            Position.ScrollY = _scroll.scrollOffset.y;
        }

        private void HandleDecided(int id)
        {
            _rows[id].PlayDecided();
            if (HasLeft)
            {
                return;
            }

            _items.Suspend();
            OpenDetailAsync(_items.SelectedItem!).Forget();
        }

        // 一覧が退く → 選んだ行が目立つ → 詳細の Scene が出る。3 つ目の段の終わりは、Scene の終わりとして NotifyDetailEnded に届く。
        private async UniTaskVoid OpenDetailAsync(ItemData item)
        {
            _isOpeningDetail = true;
            if (!await _detailTransition.ForwardAsync())
            {
                return;
            }

            _isOpeningDetail = false;

            // UI-SP 回避 N-2: 背面の遮断は pointer にしか効かない。根のメニューと同じく、画面ごと無効にする。
            _backdrop.SetEnabled(false);
            DetailRequested?.Invoke(item);
        }

        // 見た目が戻る途中でも、もう操作を受ける。ここで決定すると、途中の値からまた進む。
        private void ReturnToList()
        {
            _isOpeningDetail = false;
            _items.Resume();
            _detailTransition.BackwardAsync().Forget();
        }

        // 段が始まるたびに今の行を見る。戻る途中に行が作り直されていても、無い行には触らない。
        private UniTask SetRetreatedAsync(bool retreated)
        {
            var moves = new List<UniTask>(_rows.Count + 1) { _buttons.SetAsync(retreated) };
            foreach (var row in _rows.Values)
            {
                moves.Add(row.Retreating.SetAsync(retreated && !row.IsSelected));
            }

            return UniTask.WhenAll(moves);
        }

        private UniTask SetEmphasizedAsync(bool emphasized)
            => _items.SelectedId.CurrentValue is { } id ? _rows[id].SetEmphasizedAsync(emphasized) : UniTask.CompletedTask;

        private void RestorePosition()
        {
            // 控えた番号が今の並びに無ければ、先頭から始める。
            if (Position.SelectedId is not { } id || !_items.Select(id) || Position.ScrollY <= 0f)
            {
                return;
            }

            // UI-SP 回避 N-21: scroll できる長さは、行が配置されるまで決まらない。最初の配置の直後に戻す（入場の演出は、その後に見え始める）。
            var y = Position.ScrollY;
            _scroll.contentContainer.RegisterCallbackOnce<GeometryChangedEvent>(_ => _scroll.scrollOffset = new Vector2(0f, y));
        }

        private void HandleMove(NavigationMoveEvent evt)
        {
            if (evt.direction is not (NavigationMoveEvent.Direction.Up or NavigationMoveEvent.Direction.Down))
            {
                return;
            }

            _items.MoveSelection(evt.direction == NavigationMoveEvent.Direction.Up ? -1 : 1);
            evt.StopPropagation();
            _list.focusController?.IgnoreEvent(evt);
        }

        private void HandleSubmit(NavigationSubmitEvent evt)
        {
            // 行の Button に届いた分は、行が click として扱う。
            if (evt.target == _list)
            {
                _items.Decide();
                evt.StopPropagation();
            }
        }

        private void HandlePointerDown(PointerDownEvent evt)
        {
            _list.Focus();
            _list.focusController?.IgnoreEvent(evt);
        }

        private void HandleItemsChanged(in NotifyCollectionChangedEventArgs<ItemData> change)
        {
            switch (change.Action)
            {
                case System.Collections.Specialized.NotifyCollectionChangedAction.Add when change.IsSingleItem:
                    InsertRow(change.NewStartingIndex, change.NewItem);
                    break;
                case System.Collections.Specialized.NotifyCollectionChangedAction.Add:
                    InsertRows(change.NewStartingIndex, change.NewItems.ToArray());

                    // 作り直した後も選択の番号が同じなら、選択の変化は通知されない。ここで見える所へ戻す。
                    ScrollToSelected();
                    break;
                case System.Collections.Specialized.NotifyCollectionChangedAction.Remove when change.IsSingleItem:
                    _rows.Remove(change.OldItem.Id, out var row);
                    row?.Dispose();
                    break;
                case System.Collections.Specialized.NotifyCollectionChangedAction.Reset:
                    ClearRows();
                    break;
                default:
                    throw new NotSupportedException($"一覧が扱わない変更です: {change.Action}");
            }
        }

        private void InsertRows(int index, IReadOnlyList<ItemData> items)
        {
            for (var i = 0; i < items.Count; i++)
            {
                InsertRow(index + i, items[i]);
            }
        }

        private void InsertRow(int index, ItemData item)
        {
            var template = item.Kind == ItemKind.KeyItem ? _keyItemRowTemplate : _rowTemplate;
            if (template == null)
            {
                throw new InvalidOperationException($"{nameof(ItemMenuView)} に {item.Kind} の行の template が割り当てられていません。");
            }

            var row = new ItemRow(template, item, _items, _effects);
            _rows.Add(item.Id, row);
            _scroll.Insert(index, row.Element);
        }

        // 片付けた行の演出の待ちは、その場で続きへ進む。次の段が片付け済みの行に触らないよう、先に全部を外す。
        private void ClearRows()
        {
            var rows = new List<ItemRow>(_rows.Values);
            _rows.Clear();
            foreach (var row in rows)
            {
                row.Dispose();
            }
        }

        // UI-SP 回避 N-6: ScrollView は選択を知らないので、動くたびに見える所へ送る。panel に付く前は送れない（先頭から始まる）。
        private void ScrollToSelected()
        {
            if (_scroll.panel != null && _items.SelectedId.CurrentValue is { } id && _rows.TryGetValue(id, out var row))
            {
                _scroll.ScrollTo(row.Element);
            }
        }
    }
}
