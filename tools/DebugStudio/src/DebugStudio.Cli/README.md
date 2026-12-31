# DebugStudio CLI

The .NET 8 CLI sends live control-plane commands and compares explicitly selected telemetry captures locally.

## Reading saved telemetry

```sh
debugstudio-cli telemetry --input capture.ndjson --target Spring_Cell_0_4 --name ScenePhase --session SESSION_ID
```

Repeat `--input`, `--name`, `--target`, `--stage`, or `--session` to select multiple values; each filter uses exact matching. With no session filter, rows without a session are included. Output is the original NDJSON telemetry rows in input order, with duplicates removed using the same identity checks as `compare`. A file being written can be read; an unterminated final line is skipped with a stderr notice. Exit 0 includes no matches, 2 means invalid input or arguments, and 1 means a file could not be opened.

`ScenePhase` stage names are Scene states; `SceneLoad` stages are `Completed`, `AlreadyActive`, `Joined`, `Canceled`, `Failed`; `SceneUnload` stages are `Completed`, `Joined`, `NotManaged`, `AlreadyUnloading`, `AlreadyDeferred`, `CancelRequested`, `Deferred`, `Failed`. The current Framework no longer writes `AlreadyActive` or `Joined` for `SceneLoad`, nor `NotManaged` or `Joined` for `SceneUnload`; these stages appear only in older recordings. A request completion is not a precise match to a Scene lifetime. `compare` excludes only joined `SceneLoad` rows from duration metrics.

Scene load probes are saved at Summary level and can be read together with a frame summary:

```sh
debugstudio-cli telemetry --input rolling-001.ndjson --input rolling-002.ndjson --session SESSION_ID --name FrameIntervalSummary --name ContentSceneLoad --name UpdateActivationGate --name SceneLoadPeriod
```

`ContentSceneLoad` stages are `Completed`, `AlreadyLoaded`, `Canceled`, and `Failed`. `UpdateActivationGate` stages identify the first request source (`ElementRegistered` or `SceneAdded`). `SceneLoadPeriod` stages are `Stable`, `RemovedStable`, `RemovedStopped`, and `Failed`. Optional duration fields stay absent when their interval was not observed; zero is a measured value. The shared `probeSequence` identifies gaps among the three span types in the session.

### Reading distance streaming observations

```sh
debugstudio-cli telemetry --input rolling-001.ndjson --input rolling-002.ndjson --session SESSION_ID --name StreamingStats --name ScenePhase
```

Read the full session across its rolling files to check detail sequences, full snapshots and `TickEnd`. Add `--target Spring_Cell_0_3` to inspect one candidate. Match that candidate’s `AddIssued.spanId` to the bind and end rows’ `parentSpanId`. Match the bind to the `Initializing` ScenePhase row with the same session, `directorObservationId` and `instanceSequence` and an observation timestamp. That marker records the transition to Stable. Use `observationMicroseconds` for durations from the same session and process. An omitted field means the value was unavailable.

See the [StreamingStats contract](../../../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md) for coverage, demand wait, stale arrivals and cancellation counts.

To read Add request timing in a Verbose capture, add `--name SceneRequest`. The `Ready` row records the time from request construction to publication, and `observationMicroseconds` marks the end on the same monotonic clock. Match it to the Stable marker by session, target, `directorObservationId`, and `instanceSequence`. Joins and requests to an already-Ready instance can share those keys. Use the scenario and the number of matching rows to identify the creation request. `SceneRequest.parentSpanId` does not link to `AddIssued.spanId`. If more than one row remains possible, treat the creation request timing as unknown. Both instance IDs are optional.

### Asset retention after a Scene unload

```sh
debugstudio-cli telemetry --input rolling-001.ndjson --input rolling-002.ndjson --session SESSION_ID --scene-retention Title
```

Capture the interval in Verbose, stop the capture, and pass all rolling files as normalized v3 NDJSON. Supply one exact, case-sensitive Scene identity and one session. The report covers the supplied files (`inputScope=providedFiles`). It lists successful `ScenePhase/AfterUnloading` boundaries and checks each later sample against its Scene owner totals. A sample on any boundary frame appears only in the diagnostics, even if the sample follows an earlier boundary.

For example, the `samples` array can contain these readings after frame 120 (source locations omitted here).

| Frame | `status` | `ownerRefs` | Meaning |
|---|---|---|---|
| 121 | `zero` | 0 | Complete Scene detail confirms no acquisitions for Title at this frame |
| 150 | `unknown` | null | Missing detail prevents a count |
| 180 | `positive` | 2 | Two acquisitions for Title at this frame |

Each sample points to its Summary and available Scene detail rows. Locations use the one-based `inputIndex` in command-line order and the physical `line`. `traceId`, `producerSequence`, `instanceSequence` and `snapshotSequence` use decimal strings. The report's `scope=identityAtSample` and `attribution=unknown` apply even when a Scene reenters. Zero covers a single sampled frame. The diagnostics also show observation restarts and `snapshotGap`, a jump in snapshot numbers between Summary rows with known producer order. A gap can come from missing data or a snapshot whose Summary cannot be placed in that order.

When `status=unknown`, use `reason` to locate the missing evidence.

- `noBoundary` means there is no usable unload boundary. If `counts.selectedUniqueRows` is zero, first check the session ID and that you supplied all rolling files. Otherwise, check `counts.scenePhaseRows` and `counts.targetScenePhaseRows`. With no phase rows, check whether the interval was recorded in Verbose. With phase rows but no target match, check the exact Scene name and recorded interval. Even with matching phase rows, the recording level can change during a session and an unload can be missing from the record.
- `noLaterSample` means the report found a boundary but could place no sample strictly after it outside all boundary frames. Check the diagnostics for samples on boundary frames or samples with an unknown capture frame.
- `noUsableSample` means the report found later samples and their Scene counts are all unknown. Check the sample diagnostics and source rows for incomplete or inconsistent detail.

The report is one JSON object. Exit 0 covers both observations and insufficient evidence. Exit 1 indicates a file read failure. Exit 2 indicates invalid arguments or input. A complete last line is read even without a final newline. A malformed line fails the report and leaves stdout empty.

For manual inspection of the original rows, use the extraction command.

```sh
debugstudio-cli telemetry --input rolling-001.ndjson --input rolling-002.ndjson --session SESSION_ID --name AssetRetention --name SceneUnload --name ScenePhase
```

Read all rolling files for that Play session. Group `AssetRetention` samples by `traceId`. A usable snapshot has one Summary at the sample frame with `refCountMismatches=0`. To infer zero for an absent Scene or Bind owner, first confirm that the group has a detail row count, then match that count to the number of rows and unique stage/target pairs. The sum of `ownerRefs` must match the group's Summary total. A filtered extract, a missing Summary, and an owner limit omission leave individual counts unknown.

Use Verbose and confirm the capture has one Director before matching `ScenePhase/AfterUnloading` by session, Scene identity, and `instanceSequence`. Read all complete snapshots after its end frame through the capture end. Attribute a count to the old instance only when separate evidence confirms that the snapshot precedes reentry. For a direct unload, `SceneUnload/Completed` also records the request's return. The next `PreLoading` row records the end of that phase. Its frame and an estimate based on UTC minus elapsed time cannot establish when reentry started.

Report a positive count for the Scene identity at its sample frame if the next `PreLoading` row is missing at the capture end, if independent evidence cannot place the snapshot before reentry, or if any other lifetime boundary is uncertain. For a controlled verification run, use its operation record to establish the interval in which the run issued no reentry.

A zero applies at its sample frame. Report a later positive count when it appears. Gaps in `snapshotSequence`, `observationRestarted`, or missing rows leave coverage gaps. Registry entries, owner acquisitions, cache entries, and Directory counts measure separate ledgers. Read `directoryState` and the optional counters together. See [the Asset retention contract](../../../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md#asset-の保持数).

### Frame intervals around a Scene load

Read `FrameIntervalSummary` by session to get the saved 120-slot windows. Each row includes the first and last frame, bucket counts, missing and valid counts, and the maximum if at least one interval was measured. Gaps between saved windows may be visible in the frame ranges.

To diagnose a load, start with Profiler telemetry enabled, level Verbose, and `telemetry:profiler:captureScene` set to the exact, case-sensitive Scene identity. The Scene needs its own successful `SceneLoad/Completed` span with both Unity frames. Children created solely inside a parent's request may have no span of their own. The startup log names the waiting target or gives the reason capture is disabled.

```sh
debugstudio-cli telemetry --input rolling-001.ndjson --input rolling-002.ndjson --session SESSION_ID --name FrameIntervalCapture --stage Start
debugstudio-cli telemetry --input rolling-001.ndjson --input rolling-002.ndjson --session SESSION_ID --frame-capture TRACE_ID
```

Pass the start row's `traceId` and every rolling file for the session. The diagnostic query accepts one session. It validates strict NDJSON input, including the final line, and rejects additional name, target and stage filters. Exact duplicates share a producer identity and count once. The report includes the existing reader's count of duplicate input rows for the selected session.

The JSON `status` is `complete` when both `acquisitionMissingSlots` and `savedMissingSlots` are zero, `incomplete` when either count is positive, or `unknown` when a boundary is absent. An inconsistent capture returns `invalid` with exit code 2. Malformed input or conflicting producer identities produce an input error without a report. The saved `samples` are sorted by their payload frame. The report cannot identify the cause of a missing slot.

The separate `comparison` reports which saved samples precede, overlap or follow the load. It requires the start row's exact trigger sequence to resolve to the matching Scene span. A missing or inconsistent trigger leaves the comparison unknown. Start and end frames may be equal for a load completed in one frame. The overlap includes the start through one frame after the end, and both the before and after groups need a sample for comparison. A valid comparison identifies any side with zero samples, including when a long load starts before the capture range. See the [frame interval contract](../../../../unity/Assets/Docs/Architecture/28-telemetry-contract-v3.md#フレーム間隔の度数とロード診断).

## Live commands

```sh
debugstudio-cli send --command debugsocket.ping --control-uri ws://127.0.0.1:5012/cli-control/ --payload "{}" --timeout-seconds 15
```

The control URI, `{}` payload and 15-second timeout are optional defaults. For `send`, `--uri` remains an alias for `--control-uri`; the read commands accept only `--control-uri`. Existing send output and exit behavior are unchanged.

### Reading an Editor session

Start the WPF host with automatic listening, then start Play in the Editor:

```sh
dotnet run --project tools/DebugStudio/src/DebugStudio.App/DebugStudio.App.csproj -c Release -- --listen
debugstudio-cli hierarchy
debugstudio-cli inspect 123
```

`--listen` listens on the existing localhost:5011/debugsocket/ endpoint and listens again after a natural disconnect. Connect and Disconnect control the same loop; Disconnect stops it until Connect is pressed. Bind failures retry after 1, 2, then 5 seconds. Waiting without a Runtime connection is normal. Closing the window cancels the loop and active control requests before releasing the session. Without `--listen`, startup still waits for the existing Connect operation.

Both read commands accept `--control-uri URI` and `--timeout-seconds N` (default 15, greater than 0 and at most 60). They print one JSON object with `status`, `reason`, and `data`. Long identifiers such as NodeId and ParentId are JSON strings. Read exits are `0` for a successful read, `1` for a read failure, `2` for usage, and `3` for timeout. Existing `send` keeps its text output and timeout exit `2`.

`hierarchy` reads the host's retained snapshot, with revision, capture time, connection state and negotiation state. `hasSnapshot` distinguishes no snapshot from a received empty tree. A retained snapshot can be read while disconnected; it does not claim to describe the Runtime at this instant. Capture and connection state are separate observations.

Use a NodeId from the current Play's `hierarchy` output for `inspect`. After stopping and restarting Play, rerun `hierarchy`; reusing an old NodeId can read a different object. `inspect` accepts the first response matching TargetId, including a response from a same-target GUI query or a preceding query. It does not guarantee its own response or the newest value. It leaves GUI selection unchanged; the displayed details for the same target may update. Typed raw values are returned as supplied by the Runtime. Disconnection, unsupported capabilities, unknown targets, Runtime faults and timeout are reported as read failures; reads are not automatically resent across connections.

The local control listener processes connections sequentially. A read can occupy it for its request timeout. Whole-frame reception is limited to 15 seconds, response sending to 3 seconds, and socket close to 3 seconds. A CLI process disappearing need not be detected immediately; request subscriptions end on observed disconnection or their deadline.

### Setting an existing GameObject's activeSelf (SampleGame, Editor Play)

In Editor Play only, SampleGame registers the command `debug.set-active`. It sets the `activeSelf` of one existing GameObject that appears in the current `hierarchy`, chosen by NodeId. Any such GameObject can be targeted; there is no filtering by name, tag, marker or allow list, and SampleGame creates no GameObject for this. Players do not register the command. GameObjects not shown in `hierarchy` (such as DontDestroyOnLoad) cannot be targeted.

Pick the row in `hierarchy`, then send its NodeId as a JSON number with an explicit value. The payload has exactly two fields, both required: `nodeId` (positive integer) and `active` (JSON `true` or `false`). The command sets the value; it does not toggle.

```powershell
debugstudio-cli hierarchy
debugstudio-cli send --command debug.set-active --payload '{"nodeId":2,"active":false}'
debugstudio-cli inspect 2
debugstudio-cli send --command debug.set-active --payload '{"nodeId":2,"active":true}'
debugstudio-cli inspect 2
```

Reading the result (send output and exits are unchanged):

- `success=true message=applied` with payload `{"nodeId":2,"name":"Directional Light","activeSelf":false}` (exit `0`, stdout): applied to the GameObject named `name` that had that NodeId when the command ran; `activeSelf` is the value read after `SetActive`. The result is returned on the main thread after `SetActive`, so the change is already applied when it arrives and a following `inspect` reads the applied value.
- The command itself calls `SetActive` only on that one GameObject. Game code run by `SetActive` (`OnEnable`, `OnDisable` and similar) may change other GameObjects or the target itself; that is not guaranteed against.
- `activeSelf` is the GameObject's own flag. If a parent is inactive, the GameObject stays hidden even with `activeSelf` true, and its `hierarchy` flags do not include `ActiveInHierarchy`.
- `success=false` with a message starting `rejected: ` (exit `1`; this line goes to stderr): nothing was changed. Reasons are `invalid-payload` (unparseable, `nodeId` missing or below 1, `active` missing) and `node-not-found` (the NodeId does not point to a live GameObject in the current hierarchy, or no DebugSocket).
- Any other `success=false` (handler exception, unregistered command) and any ending without a `CommandResult` line (timeout exit `2`, other failures exit `1`) is unknown: the change may or may not have been applied. A timeout does not mean the command did not run. The CLI never resends automatically.
- After an unknown result, `inspect` shows the value at the time of reading, not evidence that the request ran. To reach the value you want, rerun `hierarchy` and send the explicit value again; because the value is explicit, resending does not flip it back.
- Write `active` as JSON `true` or `false`. Other values are not guaranteed to be rejected: in measurement, `"false"` and `null` were applied as `false`, and `"true"` as `true`. Read the applied value from the result's `activeSelf`.
- NodeIds across Plays: after restarting Play, rerun `hierarchy` before sending. A NodeId from a previous Play can be applied to a different GameObject that has the same number in the next Play. Check which GameObject was changed with the result's `name`.

### Reading SceneDirector's scenes (`osm.scenes`, Editor Play)

In Editor Play only, the framework registers `osm.scenes`. It reads, at the moment the command runs, the scenes that SceneDirector manages, each scene's `SceneState`, and the transition history. It only reads: it does not change any scene, state or history, and it creates no GameObject. Players do not register it. A game that overrides `CreateDebugSocketService` does not get it.

```sh
debugstudio-cli send --command osm.scenes --payload "{}"
```

The payload is ignored; send `{}`. A successful read prints `success=true message=captured` (exit `0`, stdout) and a JSON payload such as:

```json
{"capturedFrame":1234,"scenes":[{"id":"OutGameSession","state":"Stable","pendingUnload":false,"instanceSeq":1,"admittedRequests":0,"parentReclaim":false}],"history":[{"from":"Title","to":"OutGameSession"}],"canGoBack":true}
```

- `capturedFrame`: the frame the values were read in. The values are those of that frame; a later read may differ. Do not use it to tell Plays apart (it is not guaranteed to restart smaller in a new Play).
- `scenes`: SceneDirector's managed set, ordered by `id` (ordinal). This is not the set of Unity scenes that are loaded, and `state` is SceneDirector's lifecycle state, not Unity's load state. A scene is listed from the moment its scene object is created (before PreLoad) until its cleanup completes, so scenes that have not reached `Stable` yet are included. An admitted instance that is still waiting for its parent or for the previous instance of the same id is not listed. An instance whose release failed stays listed until the director closes. A destroyed scene is not listed. States are written by name. Intermediate states (such as `PreLoading` or `LoadCanceled`) appear as they are. Empty is `[]`.
- `pendingUnload`: whether a removal of this scene was accepted but has not taken effect yet. This happens only for a `NecessaryAlways` child whose parent is not Ready; any other removal takes effect at once (see `closing` in the lifetime contract).
- `instanceSeq`: the sequence number of this scene instance (generation). It increases in admission order within one SceneDirector and changes for the next instance with the same id. It is for observation only and differs between runs.
- `admittedRequests`: how many admitted, unsettled requests have this instance as their target or in their ancestor chain. Use it to diagnose a wait that stopped inside a scene hook.
- `parentReclaim`: always `false`. A parent's removal now closes its subtree at once, so no reservation exists. The field is kept for existing readers.
- `closing`: whether this instance or an ancestor was closed, or a removal of it was accepted and is waiting (`pendingUnload`). New requests do not join a closing instance.
- `subtreeRemaining`: for a closed instance, how many instances of its subtree (itself included) have not ended. Use it with each row's `state` to find the scene that holds up a removal.
- `reserved`: always `false`. Losing the last request closes an instance at once. The field is kept for existing readers.
- `releaseFailed`: whether releasing this scene failed. Its name accepts no new request until the director closes.
- `history`: the stack of return destinations held by the transition layer (`ISceneTransitions`), newest first. An entry is pushed only when a `Switch` with a source has both ended the old Scene and brought the new one to Ready, so none is added during a transition or by one that fails, is canceled or is rejected. A transition that fails only while hiding the loading display keeps its entry. A successful `GoBack` removes one; `ClearHistory` and closing the director empty it. At most 8 entries are kept; beyond that the oldest is dropped silently. Empty is `[]`.
- `canGoBack`: `CanGoBack` of the transition layer (`ISceneTransitions`; the history is not empty). It does not guarantee that `GoBack` succeeds.
- Fields are only ever added; existing names and meanings are not changed or removed.

Telling the outcomes apart:

- Read: `success=true message=captured` (exit `0`). `scenes: []` is a successful read of an empty managed set.
- Cannot read: `success=false message=unavailable: scene-director-not-created` (exit `1`; the line goes to stderr). SceneDirector has not been created yet or has already been released. Retry after startup.
- No confirmed result: no `CommandResult` line (Play not running, WPF host not running, timeout exit `2`, other failures exit `1`). Whether the command ran is unknown, as for the other commands above; a timeout does not mean it did not run. The command reads only, so it is safe to send again. The new read is a fresh capture of that moment, not a recovery of the earlier response.

After stopping and restarting Play, the output shows only the new Play's scenes; the history starts empty.

Command names: built-in names (`ping`, `debugsocket.ping`, `runtime-diagnostics`, `debugsocket.runtime-diagnostics`) are handled first, case-insensitively. In Editor Play, names the framework registered (ordinal exact match; currently only `osm.scenes`) are handled by the framework next, even if the game registers the same name. Everything else, including unregistered `osm.*` names and names that differ only in case (such as `OSM.SCENES`), goes to the game's dispatcher unchanged. The `osm.` prefix is a naming convention for framework commands and is not enforced.

## Offline comparison

```sh
debugstudio-cli compare --input capture.ndjson --baseline-session baseline-id --candidate-session candidate-id

debugstudio-cli compare --input rolling-001.ndjson --input rolling-002.ndjson --baseline-session baseline-id --candidate-session candidate-id --format json
```

Use `--help` for the global synopsis, or `compare --help` for the comparison synopsis. Subcommand dispatch is case-insensitive. Options, formats, session IDs, stream/kind/name values and grouping keys use exact, case-sensitive matching. IDs are preserved without trimming and must be nonempty and distinct.

`--input` is the only repeatable option. Every input must name an explicit local file. Directories, URLs, stdin, explicit UNC paths, Windows device namespaces, implicit discovery, repeated singleton options and positional extras are rejected. UNC/device syntax is rejected during argument parsing before file-system access; directories are checked when opening. The default format is `text`; `json` is also supported. Comparison uses local file I/O and never changes source files. It rejects explicit remote path syntax; mapped drives and reparse targets remain subject to the host file system.

### Capture admission

Inputs are normalized v3 telemetry NDJSON from the existing DebugStudio Export writer, one JSON object per nonblank UTF-8 line. LF, CRLF and an initial UTF-8 BOM are accepted; blank lines are counted separately. Invalid UTF-8 is rejected without replacement decoding. Elastic bulk action lines and Kibana exports are not telemetry captures.

Every nonblank row needs a string `@timestamp`, integer `timestampUnixTimeMilliseconds` and recognized `stream` (`telemetry` or `serviceStatus`). Telemetry also needs `schemaVersion: 3`, a nonempty `name` and `kind` equal to `span`, `sample` or `event`. Unknown extension fields are allowed, but malformed JSON, duplicate object properties and wrong typed fields are errors, including in rows that would otherwise be skipped.

Valid service-status rows are skipped and counted. Telemetry without a session ID is unassigned, skipped and warned about; telemetry for other sessions is skipped and counted. Each selected session must have at least one valid telemetry row.

### Observed duration metrics

- Only selected `kind: "span"`, `name: "AppStartup"` rows with a nonempty `payload.stage` and finite, nonnegative `elapsedMs` enter startup metrics.
- AppStartup values are whole-span durations grouped by their stage label, not individual step durations. BeforeSceneLoad/AfterSceneLoad label the whole span; a failure stage identifies the last attempted step.
- Only selected `kind: "span"`, `name: "SceneLoad"` rows with a nonempty `payload.targetIdentity` and finite, nonnegative `elapsedMs` enter scene metrics. No flat-field fallback is used.
- SceneLoad describes observed spans/calls, including already-active short-circuit calls. It does not establish completed cold-load durations.
- All valid observed durations are included regardless of `isSuccess`. Missing keys/durations are excluded from their metric, counted and warned about. A present negative or nonfinite selected duration is an error.

Each union key shows both runs' count, median and maximum milliseconds, followed by candidate-minus-baseline deltas. Keys sort ascending with ordinal comparison, independently for startup and scene groups. Median is the middle observation or the overflow-safe arithmetic midpoint of the two middle observations. Count is essential context for sparse captures.

An unobserved side has count 0 and unavailable median/max/duration deltas, represented as `n/a` in text or `null` in JSON. It is never represented as zero milliseconds. If neither run has observations, the metric has no groups.

### Bottleneck and coverage

Bottleneck is the observed telemetry-row count, including samples/events. A row counts once if its tags contain exact `Bottleneck` or its tag bits contain the existing Bottleneck bit. When both sources exist and disagree, their union is counted and a warning is emitted. If both are absent, tag coverage is unknown; a count of 0 does not prove that no bottlenecks occurred. The report shows a count delta, not a frame rate or unobserved-frame estimate.

A positive selected `(sessionId, producerSequence)` identifies a row across overlapping or repeated files. Exact typed duplicates are retained once and counted with both locations. JSON property order/whitespace and unknown extensions do not matter. Present tag arrays compare as ordinal sets; null tags differ from an empty array. Same sequence numbers in different sessions are independent.

Conflicting typed fields for the same identity are fatal; no capture wins automatically. Typed equality includes session attributes: a rolling capture and later manual export can conflict if attributes were enriched later. Select nonconflicting inputs rather than expecting enrichment to be merged.

Missing/null sequence on selected telemetry is allowed, counted and warned about. Such rows are retained and cannot be proven unique; no identity is invented from timestamps, names or span IDs. Present nonpositive sequences on any telemetry row are errors before session selection; serviceStatus rows are exempt. Sequence gaps are not checked because producer order crosses logs and telemetry, and gaps do not prove telemetry loss.

Successful nonblank-row accounting is disjoint:

`nonblank = selected retained after deduplication + exact duplicates + skipped serviceStatus + unassigned telemetry + other-session telemetry`

Blank rows are separate. Missing sequence/tag coverage and metric exclusions are subsets of selected retained rows, not additional skipped-input categories.

### Output and exits

Summary goes to stdout and diagnostics to stderr. JSON has `reportVersion: 1`, selected IDs, input accounting, per-run coverage, startup/scene groups, Bottleneck counts, descriptions and diagnostics with input locations. Text presents the same information with warnings on stderr. Numeric formatting is invariant-culture; text escapes control characters in IDs, keys and paths.

- `0`: observed comparison completed; warnings can remain
- `2`: usage, invalid input, ambiguous duplicate identity or missing selected run
- `1`: input file-open/read failure

Every input is admitted before any report is published. Fatal failures publish only one fatal diagnostic, with no partial summary or accumulated warnings. JSON failures identify file/1-based line; encoding failures identify the accurate physical line. Duplicate conflicts identify both locations. File-open/usage/missing-session errors do not invent line numbers. Malformed full input lines are never echoed.

The result describes supplied observations. It makes no automatic regression verdict, statistical significance, capture-completeness or environment-equivalence claim.
