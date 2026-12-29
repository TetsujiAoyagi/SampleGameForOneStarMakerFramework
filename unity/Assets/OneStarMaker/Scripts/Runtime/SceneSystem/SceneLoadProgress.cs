#nullable enable

namespace OneStarMaker.Runtime.SceneSystem
{
    /// <summary>
    /// Scene のロード進捗フェーズ（<see cref="SceneAddOptions.Progress"/>）。
    /// </summary>
    public enum SceneLoadPhase
    {
        /// <summary>最初の PreLoad の開始。祖先から作る時は、その祖先の PreLoad で 1 回届く。</summary>
        PreLoadStarted,

        /// <summary>
        /// 求めた Scene と、一緒に作る子孫（NecessaryAlways / IncrementalAlways）の PreLoad が全部終わった。
        /// この通知の中で個体を閉じれば、Unity の Scene のロードは始まらない。
        /// </summary>
        PreLoadCompleted,

        /// <summary>
        /// 求めた Scene の Unity の Scene のロードの開始（直前に届く）。この後も Remove と取り下げで閉じられるが、始めたロードは
        /// 取り消さず、戻りを待ってから外す。
        /// </summary>
        UnitySceneLoading,

        /// <summary>個体を作った要求が Ready で決着した。以後の取り下げは効かず、外すのは Remove である。</summary>
        Completed,
    }

    /// <summary>
    /// Scene のロードの進捗通知データ。IProgress&lt;SceneLoadProgress&gt; で受信する。
    /// </summary>
    public readonly struct SceneLoadProgress
    {
        /// <summary>現在のフェーズ。</summary>
        public SceneLoadPhase Phase { get; }

        /// <summary>
        /// Unity の Scene のロードへ進む前か。偽でも個体は閉じられる（Remove はいつでも、取り下げは Ready の前まで）。
        /// ロードの途中で閉じた個体は、その戻りを待ってから外れる。
        /// </summary>
        public bool IsCancelable { get; }

        /// <summary>対象シーンの識別子。</summary>
        public string SceneIdentify { get; }

        public SceneLoadProgress(SceneLoadPhase phase, bool isCancelable, string sceneIdentify)
        {
            Phase = phase;
            IsCancelable = isCancelable;
            SceneIdentify = sceneIdentify;
        }
    }
}
