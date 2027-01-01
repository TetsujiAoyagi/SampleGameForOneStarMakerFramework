#nullable enable

using System;
using OneStarMaker.Runtime.UISystem.Mvvm;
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
    /// </remarks>
    internal sealed class ItemRow : IDisposable
    {
        internal const string ButtonName = "item-row";
        internal const string NameLabelName = "item-name-label";
        internal const string DescriptionLabelName = "item-description-label";
        internal const string SelectedClass = "item-row--selected";

        private readonly CompositeDisposable _bindings = new();

        internal ItemRow(VisualTreeAsset template, ItemData item, ItemListViewModel viewModel)
        {
            Element = template.Instantiate();
            var button = Element.Require<Button>(ButtonName);
            Element.Require<Label>(NameLabelName).text = item.Name;
            Element.Require<Label>(DescriptionLabelName).text = item.Description;

            _bindings.Add(button.BindClick(() => viewModel.Select(item.Id)));
            _bindings.Add(viewModel.SelectedId.Subscribe(id => button.EnableInClassList(SelectedClass, id == item.Id)));
        }

        internal VisualElement Element { get; }

        public void Dispose()
        {
            _bindings.Dispose();
            Element.RemoveFromHierarchy();
        }
    }
}
