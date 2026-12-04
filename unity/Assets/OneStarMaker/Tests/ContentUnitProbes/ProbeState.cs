#nullable enable

using UnityEngine;

namespace OneStarMaker.Tests.ContentUnitProbes
{
    /// <summary>
    /// 単位の build の Play の検証（docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md「製品の経路で単位を作って載せる」）の、状態を持つ asset の型。fixture の ProbeState（common の root）と
    /// GroupData（group の root）がこの型を使う。_tag・_value は serialize し、fixture の固定値と照合する。<see cref="Runtime"/> は serialize せず、
    /// test が片方の参照から書き、別の経路（Scene の probe が key で引いた参照）から読んで、同じ実体か（状態が 1 つか）を見る。
    /// Content Directory は script を MonoScript で指すので、Player の target の content build に入る assembly に置く
    /// （test の制約を持つ assembly は Player の compile に入らない。制約も参照も無い probe 専用の asmdef）。
    /// </summary>
    public sealed class ProbeState : ScriptableObject
    {
        [SerializeField] private string _tag = "";
        [SerializeField] private int _value;
        [System.NonSerialized] private int _runtime;

        public string Tag => _tag;
        public int Value => _value;

        public int Runtime
        {
            get => _runtime;
            set => _runtime = value;
        }
    }
}
