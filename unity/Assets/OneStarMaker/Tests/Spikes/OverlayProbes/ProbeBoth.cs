#nullable enable

using UnityEngine;

namespace OneStarMaker.Tests.Spikes.OverlayProbes
{
    // 単位を足すスパイク（docs/handoff/CONTENT_UNIT_APPEND_SPIKE.md §2.1.1）の probe。全ての Scene が持つ script。
    // _state は状態を持つ共通の物（ProbeState の StateSo）への直接参照で、U1・U2 の Scene だけが持つ（U1d・U3 は空）。
    // Scene の copy から読んだ StateSo の実行時の値が、Loadable で引いた StateSo と同じ実体の物かを見る経路になる（§2.1 の「状態の共有」）。
    // Content Directory の component は script を「MonoScript の object」で指すので、player 向けの build に入る assembly に置く
    // （test 制約（UNITY_INCLUDE_TESTS）を持つ assembly は、build に define を渡しても player の compile に入らないので、
    // 制約も参照も無い probe 専用の asmdef に置く）。test 側はこの型を参照せず、完全名と JsonUtility の値・reflection で照合する。
    // 値は fixture が SerializedObject で書く。spike の間だけあり、Phase D で削除する。
    public sealed class ProbeBoth : MonoBehaviour
    {
        [SerializeField] private string _tag = "";
        [SerializeField] private int _value;
        [SerializeField] private ProbeState? _state;

        public string Tag => _tag;
        public int Value => _value;
        public ProbeState? State => _state;
    }
}
