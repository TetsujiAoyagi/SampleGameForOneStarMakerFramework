#nullable enable

using System;
using System.Collections.Generic;
using ObservableCollections;
using OneStarMaker.Runtime.UISystem.Mvvm;
using R3;

namespace SampleGame.InGame.Menu
{
    /// <summary>
    /// アイテムの一覧の ViewModel。Item の並びと、選択中の番号を持つ。
    /// </summary>
    /// <remarks>
    /// 選択は番号 1 つだけで表し、行は番号から自分の選択の状態を導く。並びが空でなければ、必ず 1 件が選択中になる。
    /// 並びの変更は先に通知し、選択はその後に直す。行を作り直しても、番号が残っていれば選択はそのまま戻る。
    /// </remarks>
    public sealed class ItemListViewModel : ViewModelBase
    {
        private readonly IReadOnlyList<ItemData> _initial;
        private readonly ObservableList<ItemData> _items;
        private readonly ReactiveProperty<int?> _selectedId;
        private readonly Subject<int> _decided = new();
        private int _nextId;
        private bool _closed;
        private bool _suspended;

        public ItemListViewModel(IReadOnlyList<ItemData> initial)
        {
            _initial = initial ?? throw new ArgumentNullException(nameof(initial));
            _items = new ObservableList<ItemData>(initial);
            _selectedId = new ReactiveProperty<int?>(initial.Count > 0 ? initial[0].Id : null);
            foreach (var item in initial)
            {
                _nextId = Math.Max(_nextId, item.Id + 1);
            }
        }

        /// <summary>Item の並び。</summary>
        public IReadOnlyObservableList<ItemData> Items => _items;

        /// <summary>選択中の番号。並びが空なら null。</summary>
        public ReadOnlyReactiveProperty<int?> SelectedId => _selectedId;

        /// <summary>Item が決定された事の通知。値は番号。状態には残らない。</summary>
        public Observable<int> Decided => _decided;

        /// <summary>選択中の Item。並びが空なら null。</summary>
        public ItemData? SelectedItem => SelectedIndex is >= 0 and var index ? _items[index] : null;

        /// <summary>詳細が出ている間など、一覧への操作を全部捨てる。</summary>
        public void Suspend() => _suspended = true;

        /// <summary><see cref="Suspend"/> の前の状態へ戻す。</summary>
        public void Resume() => _suspended = false;

        /// <summary>番号で選ぶ。</summary>
        /// <returns>その番号が並びに在れば true。</returns>
        public bool Select(int id)
        {
            if (Ignores || IndexOf(id) < 0)
            {
                return false;
            }

            _selectedId.Value = id;
            return true;
        }

        /// <summary>選択中の Item を決定する。並びが空なら何もしない。</summary>
        public void Decide()
        {
            if (!Ignores && _selectedId.CurrentValue is { } id)
            {
                _decided.OnNext(id);
            }
        }

        /// <summary>Item を指された時の動き。選択中でなければ選ぶだけにし、選択中なら決定する。</summary>
        public void Activate(int id)
        {
            if (_selectedId.CurrentValue == id)
            {
                Decide();
            }
            else
            {
                Select(id);
            }
        }

        /// <summary>選択を前後へ動かす。両端で止まり、反対の端へは回らない。</summary>
        public void MoveSelection(int offset)
        {
            var index = SelectedIndex;
            if (!Ignores && index >= 0)
            {
                SelectNear(index + offset);
            }
        }

        /// <summary>確認用。選択中の Item の次に 1 件を足す。選択は変えない（空だった時は、足した 1 件を選ぶ）。</summary>
        public void AddAfterSelected()
        {
            if (Ignores)
            {
                return;
            }

            var id = _nextId++;
            _items.Insert(SelectedIndex + 1, new ItemData(id, $"追加した物 {id}", ItemKind.Material, "確認用に足した"));
            _selectedId.Value ??= id;
        }

        /// <summary>確認用。選択中の Item を消し、同じ位置に来た Item（無ければ最後）を選ぶ。</summary>
        public void RemoveSelected()
        {
            var index = SelectedIndex;
            if (Ignores || index < 0)
            {
                return;
            }

            _items.RemoveAt(index);
            SelectNear(index);
        }

        /// <summary>確認用。並びを捨てて、最初の内容で作り直す。選択は番号で残し、消えていれば同じ位置で選び直す。</summary>
        public void Rebuild()
        {
            if (Ignores)
            {
                return;
            }

            var index = SelectedIndex;
            _items.Clear();
            _items.AddRange(_initial);
            if (SelectedIndex < 0)
            {
                SelectNear(index);
            }
        }

        /// <inheritdoc />
        protected override void DisposeCore()
        {
            _closed = true;
            _selectedId.Dispose();
            _decided.Dispose();
        }

        private bool Ignores => _closed || _suspended;

        private int SelectedIndex => _selectedId.CurrentValue is { } id ? IndexOf(id) : -1;

        private void SelectNear(int index)
            => _selectedId.Value = _items.Count == 0 ? null : _items[Math.Clamp(index, 0, _items.Count - 1)].Id;

        private int IndexOf(int id)
        {
            for (var i = 0; i < _items.Count; i++)
            {
                if (_items[i].Id == id)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
