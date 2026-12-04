#nullable enable

using System;
using System.Collections.Generic;

namespace OneStarMaker.Tests.Editor.ContentUnits
{
    // 単位の build の Play の検証の record（docs/unity-content/CONTENT_DIRECTORY_BUILD_FACTS.md「製品の経路で単位を作って載せる」 の build・取得・R1・R2）。観測の値だけを書き、合否を書かない。
    // 判定の担当は record を読み、期待を fixture の source（ContentUnitFixture の定数と asset）から導いて照合する。JsonUtility で書く。

    [Serializable]
    internal sealed class ContentUnitBuildRecord
    {
        public string runId = "";
        public string process = "";
        public string contentSet = "";
        public string target = "";
        public string unityVersion = "";
        public bool succeeded;
        public List<string> problems = new();
        public List<string> materializationIssues = new();
        public List<string> selectionIssues = new();
        public List<string> layoutIssues = new();
        public List<string> buildIssues = new();
        public string outcomePath = "";
        public string unitReportPath = "";
        public long buildElapsedMs;
        public string revision = "";
        public string indexRelativePath = "";
        public string indexSha256 = "";
        public string bootstrapUnit = "";
        public string planDigest = "";
        public long bootstrapClosureBytes;
        public int identicalFiles;
        public long identicalBytes;
        public string texCommonGuid = "";
        public List<ContentUnitBuildUnit> units = new();
        public List<ContentUnitDuplication> duplications = new();
    }

    [Serializable]
    internal sealed class ContentUnitBuildUnit
    {
        public string name = "";
        public string parent = "";
        public string identity = "";
        public string manifestSha256 = "";
        public long indexContentBytes;
        public long measuredContentBytes;
        public int measuredContentFiles;
        public long buildMilliseconds;
        public List<string> roots = new();
    }

    [Serializable]
    internal sealed class ContentUnitDuplication
    {
        public string guid = "";
        public string path = "";
        public List<string> units = new();
    }

    [Serializable]
    internal sealed class ContentUnitAcquireRecord
    {
        public string runId = "";
        public string process = "";
        public string revision = "";
        public string indexSha256 = "";
        public List<string> problems = new();
        public ContentUnitAcquireSide a = new();
        public ContentUnitAcquireSide b = new();
    }

    [Serializable]
    internal sealed class ContentUnitAcquireSide
    {
        public string cacheRoot = "";
        public List<string> requested = new();
        public string presenceBefore = "";
        public string state = "";
        public string reason = "";
        public List<string> selected = new();
        public List<string> unitResults = new();
        public string presenceAfter = "";
        public List<string> cacheUnits = new();
        public List<string> installedDirectories = new();
        public List<string> queries = new();
        public List<string> opened = new();
    }

    [Serializable]
    internal sealed class ContentUnitRoundRecord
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
        public List<string> installedUnits = new();
        public List<ContentUnitReceipt> receipts = new();
        public string indexCopySha256 = "";
        public List<string> registeredUnits = new();
        public int nativeBeforeRegister = -1;
        public List<ContentUnitScene> scenes = new();
        public List<ContentUnitAsset> assets = new();
        public List<ContentUnitTexture> textures = new();
        public List<ContentUnitSameState> sameState = new();
        public List<ContentUnitRequest> requests = new();
        public int logErrors = -1;
        public int logExceptions = -1;
        public List<string> logMessages = new();
        public int nativeAfterClose = -1;
    }

    [Serializable]
    internal sealed class ContentUnitCutoff
    {
        public string path = "";
        public string guid = "";
        public string assetPathFromGuid = "";
        public string existingAssetGuid = "";
        public bool loadable;
        public bool fileExists;
        public bool metaExists;
    }

    [Serializable]
    internal sealed class ContentUnitReceipt
    {
        public string identity = "";
        public string manifestSha256 = "";
    }

    [Serializable]
    internal sealed class ContentUnitScene
    {
        public string key = "";
        public bool loaded;
        public string probeType = "";
        public string tag = "";
        public int value;
        public int missingScripts = -1;
        public string failure = "";
    }

    [Serializable]
    internal sealed class ContentUnitAsset
    {
        public string key = "";
        public string type = "";
        public string tag = "";
        public int value;
        public string failure = "";
    }

    [Serializable]
    internal sealed class ContentUnitTexture
    {
        public string source = "";
        public string name = "";
        public int width;
        public int height;
        public bool readable;
        public string pixelSha256 = "";
        public string failure = "";
    }

    [Serializable]
    internal sealed class ContentUnitSameState
    {
        public string key = "";
        public bool driverLoaded;
        public bool probeLoaded;
        public bool sameInstance;
        public int written;
        public int readThroughProbe;
        public string failure = "";
    }

    [Serializable]
    internal sealed class ContentUnitRequest
    {
        public string key = "";
        public string kind = "";
        public bool succeeded;
        public string exceptionType = "";
        public string failureCode = "";
        public string message = "";
    }
}
