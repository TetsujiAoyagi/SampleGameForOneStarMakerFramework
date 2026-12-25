#nullable enable

namespace OneStarMaker.Runtime.SceneSystem.Kernel
{
    /// <summary>変種が表の行の規則を使った時に、その行の記号（Δ1.i 等）を受ける。記録だけで、規則の判定には使わない。</summary>
    internal interface IKernelRowRecorder
    {
        void Used(string row);
    }

    /// <summary>
    /// 中核から外す契約の変更（Δ）の組。製品の挙動を選ぶ設定ではなく、今の SceneDirector と同じ台本で観測を突き合わせる
    /// 検査（K1b）のための生成引数で、scanBackward と同じ扱い。既定値（default）は何も外さない = K1a と同じ規則。
    /// 外した時の規則は HANDOFF（K1b）§2.3 の変種の表の行だけで、表の外の規則を変えない。
    /// 撤去の所有者: K2（採る Δ が決まったら、外した側の分岐と、この型を消す）。
    /// </summary>
    internal readonly struct KernelContractVariant
    {
        /// <summary>Δ1（保留）を外す: 締切を越えた・群の根でない個体への Ready の前の Remove を遅らせ、需要 0 で閉じない。</summary>
        internal readonly bool WithoutDelta1;
        /// <summary>Δ4（求め直しの救済）を外す: 締切の後・Ready の前で需要が 0 の個体への合流を認める。</summary>
        internal readonly bool WithoutDelta4;
        /// <summary>Δ5（drain）を外す: 閉じた部分木の、締切を越えた Active の前の個体を前進させ、部分木の全部の待ちの後に閉じる。</summary>
        internal readonly bool WithoutDelta5;
        /// <summary>Δ6（親を指した要求の子の開始）を外す: 受理の時に親が Active でなければ、子は親の Ready の後に枠を取る。</summary>
        internal readonly bool WithoutDelta6;
        /// <summary>Δ7（自動生成の祖先と、ロード中の祖先の子）を外す。</summary>
        internal readonly bool WithoutDelta7;
        /// <summary>行の記号の記録の受け手。null なら何もしない。</summary>
        internal readonly IKernelRowRecorder? RowRecorder;

        internal KernelContractVariant(bool withoutDelta1, bool withoutDelta4, bool withoutDelta5, bool withoutDelta6, bool withoutDelta7,
            IKernelRowRecorder? rowRecorder = null)
        {
            WithoutDelta1 = withoutDelta1;
            WithoutDelta4 = withoutDelta4;
            WithoutDelta5 = withoutDelta5;
            WithoutDelta6 = withoutDelta6;
            WithoutDelta7 = withoutDelta7;
            RowRecorder = rowRecorder;
        }

        /// <summary>何も外さない（K1a と同じ）。</summary>
        internal static KernelContractVariant Default => default;

        internal bool IsDefault => !WithoutDelta1 && !WithoutDelta4 && !WithoutDelta5 && !WithoutDelta6 && !WithoutDelta7;

        internal KernelContractVariant WithRecorder(IKernelRowRecorder? recorder)
            => new KernelContractVariant(WithoutDelta1, WithoutDelta4, WithoutDelta5, WithoutDelta6, WithoutDelta7, recorder);

        /// <summary>行の規則を使った事を記録する（受け手が無ければ何もしない）。</summary>
        internal void Row(string row) => RowRecorder?.Used(row);
    }
}
