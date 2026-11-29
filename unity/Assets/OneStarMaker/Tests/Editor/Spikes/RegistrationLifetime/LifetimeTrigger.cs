#nullable enable

namespace OneStarMaker.Tests.Editor.Spikes.RegistrationLifetime
{
    /// <summary>
    /// Play の中の script の compile を起こすためだけの型（HANDOFF §2.9 の例外、§3）。
    /// <see cref="LifetimeProbe"/> が <see cref="Stamp"/> の値だけを書き換えて AssetDatabase.Refresh() を呼び、round の終わりに
    /// round の開始時に読んだ元の bytes へ戻す。compile が起きるのはこの test の asmdef だけで、製品の assembly は compile されない。
    /// 書き換えは probe が文字列 <c>Stamp = "base";</c> を 1 箇所だけ置き換えて行うので、この行の形を変えない。
    /// </summary>
    internal static class LifetimeTrigger
    {
        internal const string Stamp = "base";
    }
}
