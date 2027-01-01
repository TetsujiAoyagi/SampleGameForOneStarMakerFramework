#nullable enable

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using OneStarMaker.Runtime.UISystem.Mvvm;
using OneStarMaker.Runtime.UISystem.Behaviors;
using R3;
using UnityEngine.UIElements;

namespace SampleGame.InGame.Menu
{
    /// <summary>
    /// 一覧の行 1 つ分の入れ物。要素と、その行だけの購読を持ち、行を消す時に一緒に片付ける。
    /// </summary>
    /// <remarks>
    /// UI-SP 回避 N-5: View の Track は画面の終わりまで外せない。行は画面より先に消えるので、行ごとの入れ物を Game が持つ。
    /// 行の要素の取得と配線は、ここの 1 か所に閉じる。
    /// 選択と決定は並列に動くので、別の要素と別の Runner に分ける（Runner は 1 つの要素に 1 つの演出だけを走らせる）。
    /// </remarks>
    internal sealed class ItemRow : IDisposable
    {
        internal const string ButtonName = "item-row";
        internal const string NameLabelName = "item-name-label";
        internal const string DescriptionLabelName = "item-description-label";
        internal const string SelectedClass = "item-row--selected";

        private readonly CompositeDisposable _bindings = new();
        private readonly ItemRowEffects _effects;
        private readonly Button _button;
        private bool? _selected;
        private bool _emphasized;

        internal ItemRow(VisualTreeAsset template, ItemData item, ItemListViewModel viewModel, ItemRowEffects effects)
        {
            _effects = effects;
            Element = template.Instantiate();
            _button = Element.Require<Button>(ButtonName);
            var nameLabel = Element.Require<Label>(NameLabelName);
            nameLabel.text = item.Name;
            Element.Require<Label>(DescriptionLabelName).text = item.Description;
            SelectionRunner = new BehaviorRunner(_button, InterruptPolicy.FromCurrent);
            DecisionRunner = new BehaviorRunner(nameLabel, InterruptPolicy.Restart);
            Retreating = new RetreatingElement(Element, effects);

            _bindings.Add(_button.BindClick(() => viewModel.Activate(item.Id)));
            _bindings.Add(viewModel.SelectedId.Subscribe(id => ShowSelected(id == item.Id)));
        }

        internal VisualElement Element { get; }

        internal BehaviorRunner SelectionRunner { get; }

        internal BehaviorRunner DecisionRunner { get; }

        internal RetreatingElement Retreating { get; }

        internal bool IsSelected => _selected == true;

        /// <summary>選択中の行を、もう一段目立つ状態か、ふつうの選択の状態へ動かす。選択と同じ拡大率を動かすので、同じ Runner を使う。</summary>
        internal UniTask SetEmphasizedAsync(bool emphasized)
        {
            if (!IsSelected || (_emphasized == emphasized && !SelectionRunner.IsTransitioning.CurrentValue))
            {
                return UniTask.CompletedTask;
            }

            _emphasized = emphasized;
            return SelectionRunner.Run(
                emphasized ? _effects.Emphasize : _effects.Select, new TransitionPayload(!emphasized, emphasized), CancellationToken.None);
        }

        internal void PlayDecided()
        {
            // UI-SP 回避 N-17: FlashBehavior は最初の実行で今の文字の色を控え、終わりにその色へ戻す。
            // 作ってから 1 度も配置されていない行では色が決まっておらず、違う色が残るので、光らせない。
            if (!float.IsNaN(DecisionRunner.Target.layout.width))
            {
                DecisionRunner.Run(_effects.Decide, new TransitionPayload(null, null), CancellationToken.None).Forget();
            }
        }

        public void Dispose()
        {
            _bindings.Dispose();
            SelectionRunner.Dispose();
            DecisionRunner.Dispose();
            Retreating.Dispose();
            Element.RemoveFromHierarchy();
        }

        // 選択の番号が動くたびに全部の行へ届く。自分の状態が変わった行だけが動き、行を作った時の最初の状態は演出なしで見せる。
        private void ShowSelected(bool selected)
        {
            if (_selected == selected)
            {
                return;
            }

            var behavior = (_selected == null, selected) switch
            {
                (true, true) => _effects.Selected,
                (true, false) => _effects.Deselected,
                (false, true) => _effects.Select,
                (false, false) => _effects.Deselect,
            };
            _selected = selected;
            _emphasized = false;
            _button.EnableInClassList(SelectedClass, selected);
            SelectionRunner.Run(behavior, new TransitionPayload(!selected, selected), CancellationToken.None).Forget();
        }
    }
}
