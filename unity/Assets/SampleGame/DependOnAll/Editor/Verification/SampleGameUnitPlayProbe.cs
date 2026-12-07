#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OneStarMaker.Runtime.BuildContent.Distribution;
using OneStarMaker.Runtime.ContentResolution;
using SampleGame.DependOnAll.Editor.Build;
using SampleGame.OutGame.Title;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace SampleGame.DependOnAll.Editor.Verification
{
    /// <summary>
    /// 窓のある Editor の実機の case（単位に分けた revision を Play ボタンで起動し季節に入る）の、game に固有の操作と観測。
    /// driver は Editor の eval から method を型で 1 行で呼び（eval の code は動的な assembly として compile され、Editor の assembly の
    /// internal の型を参照できないので public）、返る JSON を証拠に退避するだけにする。製品の動きは変えない。
    /// <para>
    /// どの method も例外を外へ投げず、JSON の <c>error</c> 欄に例外の型と message を入れて返す（eval の失敗と probe の内部の失敗を区別する）。
    /// 型の依存は compile-time に置き、名前の文字列で型や member を引かない。
    /// </para>
    /// </summary>
    public static class SampleGameUnitPlayProbe
    {
        private const string TitleScene = "Title";
        private const string StartButtonName = "start-button";

        // ─── log の記録器 ───
        // Editor.log の行は種類を持たず、正常な行にも "errors=0" が出るので、種類（LogType）つきで集める。Domain Reload 無効なので
        // Play をまたいで残る。script の reload で消えた時は Read が active=false を返す（判定は「分からない」と読む）。

        private static readonly object Gate = new();
        private static readonly List<LogEntry> Entries = new();
        private static bool s_recording;

        /// <summary>記録器を空にして登録する（既に登録していれば空にするだけ）。</summary>
        public static string StartLogRecorder() => Guard(() =>
        {
            lock (Gate)
            {
                Entries.Clear();
                if (!s_recording)
                {
                    Application.logMessageReceived += OnLog;
                    s_recording = true;
                }
            }
            return Json(new RecorderState { active = true, count = 0, time = Now() });
        });

        /// <summary>記録器の今の件数と、<paramref name="fromIndex"/> 以降の記録と種類ごとの件数（区間の境は driver が件数で持つ）。</summary>
        public static string ReadLogRecorder(int fromIndex) => Guard(() => Json(Snapshot(fromIndex)));

        /// <summary>記録器を外し、全ての記録を返す。</summary>
        public static string StopLogRecorder() => Guard(() =>
        {
            RecorderState state;
            lock (Gate)
            {
                state = Snapshot(0);
                if (s_recording) Application.logMessageReceived -= OnLog;
                s_recording = false;
            }
            return Json(state);
        });

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            var first = condition ?? string.Empty;
            var newline = first.IndexOf('\n');
            if (newline >= 0) first = first.Substring(0, newline);
            lock (Gate) Entries.Add(new LogEntry { index = Entries.Count, time = Now(), type = type.ToString(), firstLine = first });
        }

        private static RecorderState Snapshot(int fromIndex)
        {
            lock (Gate)
            {
                var slice = Entries.Skip(Math.Max(0, fromIndex)).ToArray();
                return new RecorderState
                {
                    active = s_recording, count = Entries.Count, fromIndex = fromIndex, time = Now(),
                    errors = slice.Count(x => x.type == nameof(LogType.Error)),
                    exceptions = slice.Count(x => x.type == nameof(LogType.Exception)),
                    asserts = slice.Count(x => x.type == nameof(LogType.Assert)),
                    entries = slice,
                };
            }
        }

        // ─── 観測 ───

        /// <summary>疎通の確かめ（eval から型を参照できるか）と Editor の Play の状態。</summary>
        public static string ReadPlayState() => Guard(() => Json(new PlayState
        {
            time = Now(), isPlaying = EditorApplication.isPlaying, isPaused = EditorApplication.isPaused,
            isPlayingOrWillChangePlaymode = EditorApplication.isPlayingOrWillChangePlaymode,
            hasSceneDirector = AppInitializer.CurrentSceneDirector != null,
        }));

        /// <summary>Play の入口の record（SessionState の Document をそのまま）。無ければ空の object。</summary>
        public static string ReadEntryRecord() => Guard(() =>
        {
            var document = PlayEntryRecord.Load();
            return document == null ? Json(new Empty { time = Now() }) : JsonUtility.ToJson(document);
        });

        /// <summary>Scene 1 つの Stable と、要求時解決の load の記録の候補（無ければ hasRecord=false）。</summary>
        public static string ReadScene(string identity) => Guard(() =>
        {
            var director = AppInitializer.CurrentSceneDirector;
            var scene = new SceneObservation { identity = identity, time = Now(), hasSceneDirector = director != null };
            if (director == null) return Json(scene);
            scene.stable = director.IsSceneStable(identity);
            var record = director.GetContentLoadRecord(identity);
            if (record == null) return Json(scene);
            var candidate = record.Candidate;
            scene.hasRecord = true;
            scene.providerId = candidate.ProviderId;
            scene.sourceKind = candidate.SourceKind.ToString();
            scene.logicalKey = candidate.LogicalKey;
            scene.representation = candidate.Representation;
            scene.contentSet = candidate.Identity.ContentSet;
            scene.revision = candidate.Identity.Revision;
            scene.digest = candidate.Identity.Digest;
            scene.unitRevisionIndexSha256 = candidate.Facts.TryGetValue(ContentCompatibilityFactKeys.UnitRevisionIndexSha256, out var index) ? index : "";
            return Json(scene);
        });

        /// <summary>
        /// 単位ごとの installed の真偽。取得が cache に置いた索引の写しを、入口の record の取得の digest で照合して読み（写しは digest の根拠に
        /// しない）、公開の <see cref="ContentUnitAcquisition.Inspect"/> で receipt を索引と照合する。取得の前（写しが無い）は error を返し、
        /// cache に何も書かない。
        /// </summary>
        public static string ReadInstalledUnits() => Guard(() =>
        {
            var record = PlayEntryRecord.Load() ?? throw new InvalidOperationException("The Play entry record is missing.");
            var acquisition = record.record.acquisition;
            if (acquisition.revision.Length == 0 || acquisition.manifestSha256.Length == 0)
                throw new InvalidOperationException("The Play entry record has no acquired revision.");
            var settings = ContentAcquireLauncher.LoadSettings();
            var contentSet = settings.RunPurpose;
            // 索引の写しの置き場は入口の候補の判定（PlayEntryCandidates）と同じ規則。
            var indexPath = Path.Combine(settings.CacheRoot, "indexes", contentSet, acquisition.revision + ".json");
            if (!File.Exists(indexPath)) throw new FileNotFoundException("The revision index copy is not in the cache.", indexPath);
            var index = ContentRevisionIndex.Read(File.ReadAllBytes(indexPath), acquisition.manifestSha256);
            if (!index.IsValid) throw new InvalidOperationException("The revision index copy does not match the acquired digest: " + indexPath);
            var state = ContentUnitAcquisition.Inspect(new ContentCacheStore(settings.CacheRoot), index);
            return Json(new InstalledUnits
            {
                time = Now(), cacheRoot = settings.CacheRoot, contentSet = contentSet, revision = acquisition.revision,
                indexSha256 = acquisition.manifestSha256, presence = state.Presence.ToString(),
                units = state.Units.Select(x => new UnitState { name = x.Key, installed = x.Value }).ToArray(),
            });
        });

        /// <summary>Title の開始の操作を送れる状態か（Title が Stable で、start-button が在るか）。送らない。</summary>
        public static string ReadTitleStart() => Guard(() =>
        {
            var director = AppInitializer.CurrentSceneDirector;
            return Json(new TitleStart
            {
                time = Now(), titleStable = director != null && director.IsSceneStable(TitleScene), startButtonFound = FindStartButton() != null,
            });
        });

        /// <summary>
        /// Title の開始の操作を 1 回だけ送る（start-button へ NavigationSubmitEvent）。Title が Stable で button が在る時だけ送り、送った事実と
        /// 時刻を返す。送り直しはしない（呼ぶのは driver の 1 回だけ）。Home から先は game の流れに任せる。
        /// </summary>
        public static string SendTitleStart() => Guard(() =>
        {
            var director = AppInitializer.CurrentSceneDirector;
            var start = new TitleStart { time = Now(), titleStable = director != null && director.IsSceneStable(TitleScene) };
            var button = FindStartButton();
            start.startButtonFound = button != null;
            if (!start.titleStable || button == null) return Json(start);
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
            start.sent = true;
            start.sentTime = Now();
            return Json(start);
        });

        private static Button? FindStartButton()
        {
            foreach (var view in UnityEngine.Object.FindObjectsByType<TitleView>(FindObjectsInactive.Exclude))
            {
                if (view == null) continue;
                var button = view.Root.Q<Button>(StartButtonName);
                if (button != null) return button;
            }
            return null;
        }

        private static string Guard(Func<string> body)
        {
            try { return body(); }
            catch (Exception ex) { return Json(new Failure { time = Now(), error = ex.GetType().FullName + ": " + ex.Message }); }
        }

        private static string Json(object value) => JsonUtility.ToJson(value);
        private static string Now() => DateTime.UtcNow.ToString("o");

        [Serializable] private sealed class Empty { public string time = ""; }
        [Serializable] private sealed class Failure { public string time = ""; public string error = ""; }

        [Serializable]
        private sealed class LogEntry
        {
            public int index;
            public string time = "";
            public string type = "";
            public string firstLine = "";
        }

        [Serializable]
        private sealed class RecorderState
        {
            public bool active;
            public int count;
            public int fromIndex;
            public string time = "";
            public int errors;
            public int exceptions;
            public int asserts;
            public LogEntry[] entries = Array.Empty<LogEntry>();
        }

        [Serializable]
        private sealed class PlayState
        {
            public string time = "";
            public bool isPlaying;
            public bool isPaused;
            public bool isPlayingOrWillChangePlaymode;
            public bool hasSceneDirector;
        }

        [Serializable]
        private sealed class SceneObservation
        {
            public string identity = "";
            public string time = "";
            public bool hasSceneDirector;
            public bool stable;
            public bool hasRecord;
            public string providerId = "";
            public string sourceKind = "";
            public string logicalKey = "";
            public string representation = "";
            public string contentSet = "";
            public string revision = "";
            public string digest = "";
            public string unitRevisionIndexSha256 = "";
        }

        [Serializable]
        private sealed class InstalledUnits
        {
            public string time = "";
            public string cacheRoot = "";
            public string contentSet = "";
            public string revision = "";
            public string indexSha256 = "";
            public string presence = "";
            public UnitState[] units = Array.Empty<UnitState>();
        }

        [Serializable]
        private sealed class UnitState
        {
            public string name = "";
            public bool installed;
        }

        [Serializable]
        private sealed class TitleStart
        {
            public string time = "";
            public bool titleStable;
            public bool startButtonFound;
            public bool sent;
            public string sentTime = "";
        }
    }
}
