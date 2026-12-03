#nullable enable

using UnityEngine;

namespace OneStarMaker.Tests.Spikes.OverlayProbes
{
    // 単位を足すスパイク（docs/handoff/CONTENT_UNIT_APPEND_SPIKE.md §2.1.1）の probe。U1 と U1d の Scene だけが持つ script
    // （単位ごとに script をまとめた file の中身を変え、後から足した単位の file が先の単位の型を隠すかを見る）。
    // Content Directory の component は script を「MonoScript の object」で指すので、player 向けの build に入る assembly に置く
    // （test 制約（UNITY_INCLUDE_TESTS）を持つ assembly は、build に define を渡しても player の compile に入らないので、
    // 制約も参照も無い probe 専用の asmdef に置く）。test 側はこの型を参照せず、完全名と JsonUtility の値・reflection で照合する。
    // 値は fixture が SerializedObject で書く。spike の間だけあり、Phase D で削除する。
    public sealed class ProbeBaseOnly : MonoBehaviour
    {
        [SerializeField] private string _tag = "";
        [SerializeField] private int _value;

        public string Tag => _tag;
        public int Value => _value;
    }
}
