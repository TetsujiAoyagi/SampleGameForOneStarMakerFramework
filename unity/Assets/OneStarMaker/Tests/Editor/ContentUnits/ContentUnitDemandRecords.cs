#nullable enable

using System;
using System.Collections.Generic;

namespace OneStarMaker.Tests.Editor.ContentUnits
{
    // 要求の時点の追加の Play の検証の record（docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md「要求の時点で単位を取得して足す」 の Build・Acquire・R1・R2・R3）。観測の値だけを書き、合否を書かない。
    // 各欄は製品の状態を観測した値か、test の取得元の包みが見た事実で、test の意図を書き写した値を持たない。JsonUtility で書く。

    [Serializable]
    internal sealed class ContentUnitDemandBuildRecord
    {
        public ContentUnitBuildRecord build = new();
        /// <summary>遮断の前の source から観測した fixture の固定値（Scene の probe の値、texture の幅・高さ・pixel の hash）。</summary>
        public List<ContentUnitScene> fixedScenes = new();
        public List<ContentUnitTexture> fixedTextures = new();
        /// <summary>取得元の単位の file の一覧（`&lt;unit&gt;|&lt;identity&gt;/&lt;相対 path&gt;`）。</summary>
        public List<string> unitFiles = new();
        public List<string> problems = new();
    }

    [Serializable]
    internal sealed class ContentUnitDemandAcquireRecord
    {
        public string runId = "";
        public string process = "";
        public string revision = "";
        public string indexSha256 = "";
        public List<string> problems = new();
        public ContentUnitAcquireSide a = new();
        public ContentUnitAcquireSide b = new();
        public ContentUnitAcquireSide c = new();
    }

    [Serializable]
    internal sealed class ContentUnitDemandRoundRecord
    {
        public string runId = "";
        public string process = "";
        public string round = "";
        public string revision = "";
        public string indexSha256 = "";
        public string cacheRoot = "";
        public bool completed;
        public List<string> problems = new();
        public List<ContentUnitCutoff> cutoff = new();
        /// <summary>登録の直前と round の終わりの cache の installed の単位（名前の順）。</summary>
        public List<string> installedBefore = new();
        public List<string> installedAfter = new();
        public List<string> registeredAtStart = new();
        /// <summary>round の中の共通の通し番号を持つ事象（照会・open・要求の始めと終わり・観測・native の登録と解除）。`&lt;seq&gt;|&lt;種類&gt;|&lt;詳細&gt;`。</summary>
        public List<string> events = new();
        public List<ContentUnitDemandRequest> requests = new();
        public List<ContentUnitDemandBatch> batches = new();
        public List<ContentUnitDemandCount> nativeCounts = new();
        public List<ContentUnitDemandDelete> deletes = new();
        public List<ContentUnitDemandIdentity> identities = new();
        public List<ContentUnitSameState> sameState = new();
        public List<ContentUnitDemandProbe> bootProbe = new();
        public ContentUnitDemandHeldState heldState = new();
        public ContentUnitDemandMid mid = new();
        public ContentUnitDemandStop stop = new();
        public List<ContentUnitDemandWindow> windows = new();
    }

    [Serializable]
    internal sealed class ContentUnitDemandRequest
    {
        public int seqStart;
        public int seqEnd;
        public string label = "";
        public string key = "";
        public string kind = "";
        public bool succeeded;
        public string exceptionType = "";
        public string rejection = "";
        public string innerType = "";
        public string innerMessage = "";
        public string message = "";
        public string providerId = "";
        public string candidateContentSet = "";
        public string candidateRevision = "";
        public string candidateTarget = "";
        public string candidateDigest = "";
        public string candidateRepresentation = "";
        public string unitRevisionIndexSha256 = "";
        public string owner = "";
        public bool sourceBindingVerified;
        /// <summary>Scene の要求: probe の tag と値、material の texture。asset の要求: 型・tag・値か texture。</summary>
        public string probeTag = "";
        public int probeValue;
        public string assetType = "";
        public ContentUnitTexture texture = new();
    }

    [Serializable]
    internal sealed class ContentUnitDemandBatch
    {
        public int number;
        public List<string> units = new();
        public string state = "";
        public int sectionEntries;
        public int registerCalls;
        public string failure = "";
    }

    [Serializable]
    internal sealed class ContentUnitDemandCount
    {
        public int seq;
        public string point = "";
        public int count = -1;
    }

    [Serializable]
    internal sealed class ContentUnitDemandDelete
    {
        public int seq;
        public string point = "";
        public string unit = "";
        public bool allowed;
        public string rejection = "";
    }

    /// <summary>先に載せた Boot の Scene の probe（追加の前と後）。</summary>
    [Serializable]
    internal sealed class ContentUnitDemandProbe
    {
        public int seq;
        public string point = "";
        public bool alive;
        public string tag = "";
        public int value;
        public ulong stateEntityId;
        public int stateRuntime;
    }

    [Serializable]
    internal sealed class ContentUnitDemandIdentity
    {
        public int seq;
        public string point = "";
        public string label = "";
        public ulong entityId;
    }

    /// <summary>
    /// 最初の追加の前に driver が key で読んで保持した ProbeState（決定記録 DR-1。Boot の Scene の probe は ProbeState を引かないので、
    /// 「足す前に載せて保持した物が追加の後も同じ 1 つの実体のまま」はこの保持した物で観測する）。
    /// before は Boot の Scene の後・(a) の前、after は (c) の後・close の前。driver・probe の欄は (b) の driver が key で読んだ物と
    /// SceneU1 の probe が引いた物で、same* はそれらと保持した物の参照の同一性。
    /// </summary>
    [Serializable]
    internal sealed class ContentUnitDemandHeldState
    {
        public int seqBefore = -1;
        public bool loaded;
        public ulong entityIdBefore;
        public string tagBefore = "";
        public int valueBefore;
        public int runtimeBefore;
        public int seqAfter = -1;
        public bool aliveAfter;
        public ulong entityIdAfter;
        public string tagAfter = "";
        public int valueAfter;
        public int runtimeAfter;
        public ulong driverEntityId;
        public ulong probeEntityId;
        public bool sameAsDriver;
        public bool sameAsProbe;
        public string failure = "";
    }

    /// <summary>R1 の (c) の途中の観測: TexU2 の要求の後・signal を放す前。</summary>
    [Serializable]
    internal sealed class ContentUnitDemandMid
    {
        public int seq = -1;
        public bool originBlocked;
        public int framesWaited;
        public bool anyRequestCompleted = true;
        public bool u2Registered = true;
        public bool u2InCacheBefore = true;
        public bool u2RegisteredBefore = true;
    }

    /// <summary>R3 の実 Play の停止の観測。</summary>
    [Serializable]
    internal sealed class ContentUnitDemandStop
    {
        public bool holdReached;
        public int holdFrames;
        public bool workerEnded;
        public bool workerLimitReached;
        public int workerFrames;
        public bool registrationLeft;
        public bool pendingRollback;
        public ContentUnitDemandRequest secondPlay = new();
        public int secondPlayNativeAfterClose = -1;
    }

    [Serializable]
    internal sealed class ContentUnitDemandWindow
    {
        public int index;
        public int errors = -1;
        public int exceptions = -1;
        public int startMarkers = -1;
        public int endMarkers = -1;
        public List<string> messages = new();
    }
}
