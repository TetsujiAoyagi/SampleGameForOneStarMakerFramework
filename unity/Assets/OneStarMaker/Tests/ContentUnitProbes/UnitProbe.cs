#nullable enable

using System;
using System.Threading.Tasks;
using UnityEngine;

namespace OneStarMaker.Tests.ContentUnitProbes
{
    /// <summary>
    /// 単位の build の Play の検証の、fixture の Scene が持つ probe。_tag・_value は Scene の固定値。_stateKey・_groupKey を持つ probe
    /// （SceneU1）は、Start で <see cref="Lookup"/>（test が content の読み口 AssetManagement の key の要求を渡す）から、
    /// common の ProbeState と group の GroupData を key で引く。Scene はどちらも直接参照しない（単位の間の参照は key で引く）。
    /// この assembly は製品の asmdef を参照しないので、読み口は test が委譲で渡す。<see cref="Lookup"/> が無ければ何もしない。
    /// </summary>
    public sealed class UnitProbe : MonoBehaviour
    {
        /// <summary>key から物を引く口。test が Play の中で置き、終わりに外す。</summary>
        public static Func<string, Task<UnityEngine.Object?>>? Lookup;

        [SerializeField] private string _tag = "";
        [SerializeField] private int _value;
        [SerializeField] private string _stateKey = "";
        [SerializeField] private string _groupKey = "";

        public string Tag => _tag;
        public int Value => _value;
        public string StateKey => _stateKey;
        public string GroupKey => _groupKey;

        /// <summary>key で引いた ProbeState。</summary>
        public ProbeState? State { get; private set; }

        /// <summary>key で引いた GroupData。</summary>
        public ProbeState? Group { get; private set; }

        /// <summary>引き終えたか（失敗も含む）。key を持たない probe は Start の時点で真。</summary>
        public bool Resolved { get; private set; }

        /// <summary>引けなかった時の理由。</summary>
        public string? Failure { get; private set; }

        private async void Start()
        {
            var lookup = Lookup;
            if (_stateKey.Length == 0 && _groupKey.Length == 0) { Resolved = true; return; }
            if (lookup == null) { Failure = "no lookup"; Resolved = true; return; }
            try
            {
                if (_stateKey.Length != 0) State = await lookup(_stateKey) as ProbeState;
                if (_groupKey.Length != 0) Group = await lookup(_groupKey) as ProbeState;
            }
            catch (Exception ex) { Failure = ex.GetType().Name + ": " + ex.Message; }
            finally { Resolved = true; }
        }
    }
}
