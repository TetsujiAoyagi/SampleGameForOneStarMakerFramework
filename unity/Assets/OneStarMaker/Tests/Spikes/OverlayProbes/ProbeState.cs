#nullable enable

using UnityEngine;

namespace OneStarMaker.Tests.Spikes.OverlayProbes
{
    // 単位を足すスパイク（docs/handoff/CONTENT_UNIT_APPEND_SPIKE.md §2.1.1）の、状態を持つ共通の物の型（asset は StateSo 1 つ）。
    // _tag・_value は serialize し、「壊れた」と「正しい class」の比較に使う。_runtime は serialize せず、round の code が実行時に
    // reflection（field 名 _runtime、int）で書いて読み、同じ実体を別の経路から取った時に値が見えるか（状態が 1 つか）を測る。
    // serialize しないので、load し直した別の実体では既定の 0 になる。field 名を変えると round の読みが「観測できなかった」になる。
    // Content Directory の component は script を「MonoScript の object」で指すので、player 向けの build に入る assembly に置く
    // （test 制約（UNITY_INCLUDE_TESTS）を持つ assembly は、build に define を渡しても player の compile に入らないので、
    // 制約も参照も無い probe 専用の asmdef に置く）。test 側はこの型を参照せず、完全名と JsonUtility の値・reflection で照合する。
    // 値は fixture が SerializedObject で書く。spike の間だけあり、Phase D で削除する。
    public sealed class ProbeState : ScriptableObject
    {
        [SerializeField] private string _tag = "";
        [SerializeField] private int _value;
        [System.NonSerialized] private int _runtime;

        public string Tag => _tag;
        public int Value => _value;
        public int Runtime => _runtime;
    }
}
