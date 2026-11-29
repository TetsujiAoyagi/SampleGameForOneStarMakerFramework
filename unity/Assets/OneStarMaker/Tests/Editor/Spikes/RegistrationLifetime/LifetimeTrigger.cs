#nullable enable

namespace OneStarMaker.Tests.Editor.Spikes.RegistrationLifetime
{
    /// <summary>
    /// Play の中の script の compile を起こすためだけの型（HANDOFF §2.9 の例外、§3）。
    /// <see cref="LifetimeProbe"/> が <see cref="Stamp"/> の値だけを書き換えて AssetDatabase.Refresh() を呼び、round の終わりに
    /// round の開始時に読んだ元の bytes へ戻す。compile が起きるのはこの test の asmdef だけで、製品の assembly は compile されない。
    /// 書き換えは probe が下の Stamp の宣言の行（値が base の 1 行）を 1 箇所だけ置き換えて行う。宣言の行の形を変えず、
    /// この comment にその行の文字列をそのまま書かない（2 箇所になると probe が書き換えを拒む）。
    /// </summary>
    internal static class LifetimeTrigger
    {
        internal const string Stamp = "base";
    }
}
