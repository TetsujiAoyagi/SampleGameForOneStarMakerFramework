<#
.SYNOPSIS
    S4-3b の実 Editor の検証（E 系列）の模擬の LAN の server（test の道具。製品の server ではない）。
.DESCRIPTION
    既定は loopback（127.0.0.1）の空いた port の TCP で、Root の下の file を HTTP/1.1 の GET でそのまま返す（無い file は 404、
    redirect しない）。LAN の address と固定の port の bind は BindAddress と Port の明示の時だけ行う（S4-3b-2 の 2 台の検証）。
    200 の応答は、止まる・切る・遅く送る program でも全体の大きさの Content-Length を持つ。1 つの接続で 1 つの request に答えて閉じる。
    bind した後に StateDirectory/ready.json（{"port":<整数>,"pid":<整数>,"address":<文字列>}）を temp から rename で置く。

    fault は StateDirectory/program.json を request ごとに読んで決める（SitesFile の無い時）:
      {"rules":[{"path":<相対 path の完全一致か接頭辞>,"stallBeforeHeaders":<bool>,"closeBeforeHeaders":<bool>,"stallAfterBytes":<整数か null>,
                 "closeAfterBytes":<整数か null>,"status":<整数か null>,"flipByteAt":<整数か null>,"bytesPerSecond":<整数か null>,
                 "times":<整数か null>}]}
    最初に当たった規則を使う。closeBeforeHeaders は request を読んだ後に応答を 1 byte も送らずに接続を閉じる（取得元に届かない故障。
    requests.jsonl の event は closed、status は 0）。bytesPerSecond は body の送りの速さの上限（遅い転送）。times は、その規則を server の寿命の中で
    最初の times 回の当たりにだけ使う数で、使い切った規則は当たらない物として次の規則へ進む（数は site と規則の番号ごと。
    program.json は request ごとに読み直すが、数は規則の番号で持ち続ける）。取得の 1 回目だけを失敗させ、取り直しを通す故障に使う。止まりは StateDirectory/release が現れるか、
    client が接続を切る（読みが 0 を返す・reset）と終わる。止まっている間 server からは閉じない。StateDirectory/stop が現れると
    新しい接続を受けずに止まっている応答を閉じて終わる（終了コード 0）。時間では待たず、control の file の変化と socket を待つ
    （MaxLifetimeSeconds は安全のための上限）。

    SitesFile を渡すと、URL の最初の段 /<prefix>/ ごとに配る root と規則を持つ（起動の時に読み、後で変えない）:
      {"sites":[{"prefix":<段の名前>,"root":<directory>,"rules":[<上と同じ規則>]}]}
    規則の path は prefix を除いた相対 path に当てる。知らない prefix は 404。

    RunId を渡すと、/.scenario/<RunId>/ の口を開く（RunId が一致しなければ 404。RunId を渡さなければ全て 404）:
      GET  /.scenario/<RunId>/ready            StateDirectory/scenario-ready.json をそのまま返す（無ければ 404）
      GET|POST /.scenario/<RunId>/stop         StateDirectory/stop を置き、上の stop と同じに終わる
      PUT  /.scenario/<RunId>/evidence/<name>  body を StateDirectory/evidence/<name> にそのまま書く。<name> は RunId を含み、
                                               既に在れば 409。Content-Length が要り（無ければ 411）、MaxEvidenceBytes を超えれば 413。
                                               Content-Length に満たずに切れた受信は残さない。受けた bytes の SHA-256 と、header
                                               X-Evidence-Sha256 が申告した値を <name>.receipt.json に書き、応答の body で返す。

    StateDirectory/requests.jsonl の各行: utc、path（prefix を含む）、site（prefix。無ければ空）、remote（client の address:port）、
    status、bytesSent、rule（当たった規則の番号。無ければ -1）、event（stall-start・released・client-closed・closed・completed・
    ready・stop・evidence-received・evidence-rejected・evidence-incomplete）。client-closed は止まっている間に client が切った時だけ、
    closed は server の側が閉じた（stop・closeAfterBytes）か送りの途中で失敗した時。読み手は読み・書きの共有を許して開くこと
    （書きを拒んで開くとその間の行は書けず、標準誤差にだけ出る）。
.PARAMETER Root
    配る directory（publish の取得元の root と同じ配置）。SitesFile を渡す時は要らない。
.PARAMETER StateDirectory
    ready・program・release・stop・requests・evidence の置き場（試行ごとに新しい directory）。
.PARAMETER MaxLifetimeSeconds
    stop が来なくても終わる上限（秒）。
.PARAMETER BindAddress
    待ち受ける IP address（既定は 127.0.0.1）。
.PARAMETER Port
    待ち受ける port（既定 0 は空いた port）。
.PARAMETER RunId
    /.scenario/ の口を開く run の id（英数字と - だけ）。
.PARAMETER SitesFile
    prefix ごとの root と規則の JSON。
.PARAMETER MaxEvidenceBytes
    証拠の PUT の大きさの上限。
#>
[CmdletBinding()]
param(
    [string]$Root = '',
    [Parameter(Mandatory)][string]$StateDirectory,
    [int]$MaxLifetimeSeconds = 1800,
    [string]$BindAddress = '127.0.0.1',
    [int]$Port = 0,
    [string]$RunId = '',
    [string]$SitesFile = '',
    [long]$MaxEvidenceBytes = 536870912
)
if (-not $Root -and -not $SitesFile) { throw 'Root か SitesFile のどちらかが要る。' }
if ($RunId -and $RunId -notmatch '^[A-Za-z0-9-]+$') { throw "RunId は英数字と - だけ: $RunId" }

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not ('S43bLanServer' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

public sealed class S43bLanServer
{
    private const string ScenarioPrefix = "/.scenario/";
    private readonly string _root;
    private readonly string _state;
    private readonly IPAddress _bind;
    private readonly int _port;
    private readonly string _runId;
    private readonly long _maxEvidenceBytes;
    private readonly List<Site> _sites;
    private readonly object _logGate = new object();
    // times を持つ規則の当たった数（key は site の prefix と規則の番号）。
    private readonly Dictionary<string, long> _ruleHits = new Dictionary<string, long>(StringComparer.Ordinal);
    private readonly CancellationTokenSource _stopping = new CancellationTokenSource();
    private readonly List<Task> _connections = new List<Task>();
    private TcpListener _listener;

    private sealed class Site
    {
        public string Prefix;
        public string Root;
        public JsonElement Rules;
    }

    // 1 つの接続の記録の文脈（どの site に、どの client から来たか）。
    private sealed class Conn
    {
        public string Site = "";
        public string Remote = "";
    }

    public S43bLanServer(string root, string state)
        : this(root, state, "127.0.0.1", 0, "", "", 536870912)
    {
    }

    public S43bLanServer(string root, string state, string bindAddress, int port, string runId, string sitesFile, long maxEvidenceBytes)
    {
        _root = string.IsNullOrEmpty(root) ? "" : Path.GetFullPath(root);
        _state = Path.GetFullPath(state);
        _bind = IPAddress.Parse(bindAddress);
        _port = port;
        _runId = runId ?? "";
        _maxEvidenceBytes = maxEvidenceBytes;
        if (!string.IsNullOrEmpty(sitesFile))
        {
            _sites = new List<Site>();
            using var document = JsonDocument.Parse(File.ReadAllText(sitesFile));
            foreach (var site in document.RootElement.GetProperty("sites").EnumerateArray())
            {
                var prefix = site.GetProperty("prefix").GetString() ?? "";
                if (!Regex.IsMatch(prefix, "^[A-Za-z0-9_-]+$")) throw new ArgumentException("site prefix is invalid: " + prefix);
                var siteRoot = Path.GetFullPath(site.GetProperty("root").GetString() ?? "");
                if (!Directory.Exists(siteRoot)) throw new ArgumentException("site root does not exist: " + siteRoot);
                _sites.Add(new Site
                {
                    Prefix = prefix,
                    Root = siteRoot,
                    Rules = site.TryGetProperty("rules", out var rules) ? rules.Clone() : default,
                });
            }
        }
    }

    public int Run(int maxLifetimeSeconds)
    {
        Directory.CreateDirectory(_state);
        _listener = new TcpListener(_bind, _port);
        _listener.Start();
        var port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        var ready = Path.Combine(_state, "ready.json");
        var temporary = ready + ".tmp";
        File.WriteAllText(temporary, "{\"port\":" + port + ",\"pid\":" + Environment.ProcessId + ",\"address\":"
            + JsonSerializer.Serialize(_bind.ToString()) + "}", new UTF8Encoding(false));
        File.Move(temporary, ready, true);

        var accept = AcceptLoop();
        var stop = WaitForFile("stop", CancellationToken.None);
        Task.WaitAny(new Task[] { stop, accept }, TimeSpan.FromSeconds(maxLifetimeSeconds));
        _stopping.Cancel();
        _listener.Stop();
        Task[] active;
        lock (_connections) active = _connections.ToArray();
        Task.WaitAll(active, TimeSpan.FromSeconds(30));
        return 0;
    }

    private async Task AcceptLoop()
    {
        while (!_stopping.IsCancellationRequested)
        {
            TcpClient client;
            try { client = await _listener.AcceptTcpClientAsync(); }
            catch (Exception) { return; }
            var task = Serve(client);
            lock (_connections) _connections.Add(task);
        }
    }

    private sealed class Rule
    {
        public int Index = -1;
        public bool StallBeforeHeaders;
        public bool CloseBeforeHeaders;
        public long? StallAfterBytes;
        public long? CloseAfterBytes;
        public int? Status;
        public long? FlipByteAt;
        public long? BytesPerSecond;
    }

    // SitesFile の無い時の規則。program.json を request ごとに読む。
    private Rule Match(string relative)
    {
        var path = Path.Combine(_state, "program.json");
        if (!File.Exists(path)) return new Rule();
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        if (!document.RootElement.TryGetProperty("rules", out var rules)) return new Rule();
        return Match("", rules, relative);
    }

    private Rule Match(string site, JsonElement rules, string relative)
    {
        if (rules.ValueKind != JsonValueKind.Array) return new Rule();
        var index = 0;
        foreach (var rule in rules.EnumerateArray())
        {
            var prefix = rule.TryGetProperty("path", out var p) ? p.GetString() ?? "" : "";
            if ((relative == prefix || (prefix.Length > 0 && relative.StartsWith(prefix, StringComparison.Ordinal))) && Take(site, index, Long(rule, "times")))
            {
                return new Rule
                {
                    Index = index,
                    StallBeforeHeaders = rule.TryGetProperty("stallBeforeHeaders", out var s) && s.ValueKind == JsonValueKind.True,
                    CloseBeforeHeaders = rule.TryGetProperty("closeBeforeHeaders", out var c) && c.ValueKind == JsonValueKind.True,
                    StallAfterBytes = Long(rule, "stallAfterBytes"),
                    CloseAfterBytes = Long(rule, "closeAfterBytes"),
                    Status = (int?)Long(rule, "status"),
                    FlipByteAt = Long(rule, "flipByteAt"),
                    BytesPerSecond = Long(rule, "bytesPerSecond"),
                };
            }
            index++;
        }
        return new Rule();
    }

    // times の無い規則は常に当たる。在れば、数えて times 回までだけ当たる（数えるのは当たった時だけ）。
    private bool Take(string site, int index, long? times)
    {
        if (!times.HasValue) return true;
        var key = site + "/" + index;
        lock (_ruleHits)
        {
            _ruleHits.TryGetValue(key, out var hits);
            if (hits >= times.Value) return false;
            _ruleHits[key] = hits + 1;
            return true;
        }
    }

    private static long? Long(JsonElement rule, string name) =>
        rule.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt64() : (long?)null;

    private async Task Serve(TcpClient client)
    {
        var conn = new Conn();
        var relative = "";
        var status = 0;
        long sent = 0;
        var rule = new Rule();
        try
        {
            conn.Remote = client.Client.RemoteEndPoint?.ToString() ?? "";
            using (client)
            using (var stream = client.GetStream())
            {
                var request = await ReadHeaders(stream);
                if (request == null) return;
                var line = request.Substring(0, request.IndexOf("\r\n", StringComparison.Ordinal)).Split(' ');
                var method = line[0];
                var target = line[1];
                if (target.StartsWith(ScenarioPrefix, StringComparison.Ordinal))
                {
                    await Scenario(conn, method, target, Headers(request), stream);
                    return;
                }
                relative = Uri.UnescapeDataString(target.TrimStart('/'));
                var root = _root;
                var inner = relative;
                if (_sites != null)
                {
                    var slash = relative.IndexOf('/');
                    var prefix = slash < 0 ? relative : relative.Substring(0, slash);
                    var site = _sites.Find(s => s.Prefix == prefix);
                    if (site == null || slash < 0)
                    {
                        status = 404;
                        await Write(stream, "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
                        Log(conn, relative, status, 0, -1, "completed");
                        return;
                    }
                    conn.Site = site.Prefix;
                    root = site.Root;
                    inner = relative.Substring(slash + 1);
                    rule = Match(site.Prefix, site.Rules, inner);
                }
                else
                {
                    rule = Match(relative);
                }
                if (method != "GET")
                {
                    status = 405;
                    await Write(stream, "HTTP/1.1 405 Method Not Allowed\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
                    Log(conn, relative, status, 0, rule.Index, "completed");
                    return;
                }
                if (rule.StallBeforeHeaders)
                {
                    Log(conn, relative, 0, 0, rule.Index, "stall-start");
                    var end = await Stall(stream);
                    Log(conn, relative, 0, 0, rule.Index, end);
                    if (end != "released") return;
                }
                if (rule.CloseBeforeHeaders)
                {
                    // 応答を送らずに閉じる（using が socket を閉じる）。
                    Log(conn, relative, 0, 0, rule.Index, "closed");
                    return;
                }
                if (rule.Status.HasValue && rule.Status.Value != 200)
                {
                    status = rule.Status.Value;
                    await Write(stream, "HTTP/1.1 " + status + " Fault\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
                    Log(conn, relative, status, 0, rule.Index, "completed");
                    return;
                }
                var path = Resolve(root, inner);
                if (path == null || !File.Exists(path))
                {
                    status = 404;
                    await Write(stream, "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
                    Log(conn, relative, status, 0, rule.Index, "completed");
                    return;
                }
                var body = File.ReadAllBytes(path);
                if (rule.FlipByteAt.HasValue && rule.FlipByteAt.Value < body.Length) body[rule.FlipByteAt.Value] ^= 0xFF;
                status = 200;
                await Write(stream, "HTTP/1.1 200 OK\r\nContent-Length: " + body.Length + "\r\nConnection: close\r\n\r\n");
                var limit = Math.Min(body.Length, rule.CloseAfterBytes ?? rule.StallAfterBytes ?? body.Length);
                await WriteBody(stream, body, 0, (int)limit, rule.BytesPerSecond);
                sent = limit;
                if (rule.CloseAfterBytes.HasValue)
                {
                    Log(conn, relative, status, sent, rule.Index, "closed");
                    return;
                }
                if (rule.StallAfterBytes.HasValue)
                {
                    Log(conn, relative, status, sent, rule.Index, "stall-start");
                    var end = await Stall(stream);
                    Log(conn, relative, status, sent, rule.Index, end);
                    if (end != "released") return;
                    await WriteBody(stream, body, (int)sent, body.Length - (int)sent, rule.BytesPerSecond);
                    sent = body.Length;
                }
                Log(conn, relative, status, sent, rule.Index, "completed");
            }
        }
        catch (Exception)
        {
            // 送りの途中で client が切った（取消・期限）か、stop で遅い転送を打ち切った。記録だけ残す。
            Log(conn, relative, status, sent, rule.Index, "closed");
        }
    }

    // 遅い転送の規則（bytesPerSecond）が在れば、1/10 秒ぶんずつ送って間を空ける（test の道具の速さの上限で、時計の精度は問わない）。
    private async Task WriteBody(Stream stream, byte[] body, int offset, int count, long? bytesPerSecond)
    {
        if (!bytesPerSecond.HasValue || bytesPerSecond.Value <= 0)
        {
            await stream.WriteAsync(body, offset, count);
            await stream.FlushAsync();
            return;
        }
        var chunk = (int)Math.Max(1, bytesPerSecond.Value / 10);
        var pause = TimeSpan.FromMilliseconds(chunk * 1000.0 / bytesPerSecond.Value);
        var end = offset + count;
        for (var at = offset; at < end; at += chunk)
        {
            var size = Math.Min(chunk, end - at);
            await stream.WriteAsync(body, at, size);
            await stream.FlushAsync();
            if (at + size < end) await Task.Delay(pause, _stopping.Token);
        }
    }

    // 止まる。release が現れたら "released"、stop なら "closed"（server の側が閉じる）、client が切ったら "client-closed"。
    // 止まっている間 server からは閉じない。client の切断は読みが 0 を返すか例外（reset）で知る。
    private async Task<string> Stall(Stream stream)
    {
        using var watch = CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token);
        var release = WaitForFile("release", watch.Token);
        var stop = WaitForFile("stop", watch.Token);
        var gone = ClientGone(stream, watch.Token);
        var first = await Task.WhenAny(release, stop, gone);
        watch.Cancel();
        if (first == gone && gone.Status == TaskStatus.RanToCompletion && gone.Result) return "client-closed";
        if (first == release && release.Status == TaskStatus.RanToCompletion) return "released";
        return "closed";
    }

    // client が切るまで読み捨てる。切ったら true、token で止めたら false。
    private static async Task<bool> ClientGone(Stream stream, CancellationToken token)
    {
        var buffer = new byte[256];
        try
        {
            while (true)
            {
                var read = await stream.ReadAsync(buffer, 0, buffer.Length, token);
                if (read == 0) return true;
            }
        }
        catch (Exception) when (token.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception)
        {
            return true;
        }
    }

    private static Dictionary<string, string> Headers(string request)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in request.Split("\r\n"))
        {
            var colon = line.IndexOf(':');
            if (colon > 0) headers[line.Substring(0, colon).Trim()] = line.Substring(colon + 1).Trim();
        }
        return headers;
    }

    // /.scenario/<RunId>/... の口。RunId が一致しなければ（RunId を渡されていなければ）404 で、何も読まない・書かない。
    private async Task Scenario(Conn conn, string method, string target, Dictionary<string, string> headers, Stream stream)
    {
        var parts = target.Substring(ScenarioPrefix.Length).Split('/');
        var logPath = target.TrimStart('/');
        if (_runId.Length == 0 || parts.Length < 2 || parts[0] != _runId)
        {
            await Write(stream, "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
            Log(conn, logPath, 404, 0, -1, "completed");
            return;
        }
        if (parts.Length == 2 && parts[1] == "ready" && method == "GET")
        {
            var path = Path.Combine(_state, "scenario-ready.json");
            if (!File.Exists(path))
            {
                await Write(stream, "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
                Log(conn, logPath, 404, 0, -1, "ready");
                return;
            }
            var body = File.ReadAllBytes(path);
            await Write(stream, "HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: " + body.Length + "\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(body, 0, body.Length);
            await stream.FlushAsync();
            Log(conn, logPath, 200, body.Length, -1, "ready");
            return;
        }
        if (parts.Length == 2 && parts[1] == "stop" && (method == "GET" || method == "POST"))
        {
            await Write(stream, "HTTP/1.1 200 OK\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
            Log(conn, logPath, 200, 0, -1, "stop");
            var stopPath = Path.Combine(_state, "stop");
            File.WriteAllText(stopPath + ".tmp", "");
            File.Move(stopPath + ".tmp", stopPath, true);
            return;
        }
        if (parts.Length == 3 && parts[1] == "evidence" && method == "PUT")
        {
            await Evidence(conn, logPath, Uri.UnescapeDataString(parts[2]), headers, stream);
            return;
        }
        await Write(stream, "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
        Log(conn, logPath, 404, 0, -1, "completed");
    }

    private async Task Evidence(Conn conn, string logPath, string name, Dictionary<string, string> headers, Stream stream)
    {
        var directory = Path.Combine(_state, "evidence");
        Directory.CreateDirectory(directory);
        var final = Path.Combine(directory, name);
        int reject = 0;
        long length = -1;
        if (!Regex.IsMatch(name, "^[A-Za-z0-9._-]+$") || !name.Contains(_runId) || name.EndsWith(".partial", StringComparison.Ordinal)
            || name.EndsWith(".receipt.json", StringComparison.Ordinal)) reject = 400;
        else if (File.Exists(final)) reject = 409;
        else if (!headers.TryGetValue("Content-Length", out var text) || !long.TryParse(text, out length) || length < 0) reject = 411;
        else if (length > _maxEvidenceBytes) reject = 413;
        if (reject != 0)
        {
            // body は読まずに断って閉じる。
            await Write(stream, "HTTP/1.1 " + reject + " Rejected\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
            Log(conn, logPath, reject, 0, -1, "evidence-rejected");
            return;
        }
        if (headers.TryGetValue("Expect", out var expect) && expect.Equals("100-continue", StringComparison.OrdinalIgnoreCase))
            await Write(stream, "HTTP/1.1 100 Continue\r\n\r\n");
        var partial = final + ".partial";
        long received = 0;
        using (var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
        {
            using (var file = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[81920];
                while (received < length)
                {
                    int read;
                    try { read = await stream.ReadAsync(buffer, 0, (int)Math.Min(buffer.Length, length - received), _stopping.Token); }
                    catch (Exception) { read = 0; }
                    if (read == 0) break;
                    file.Write(buffer, 0, read);
                    hash.AppendData(buffer, 0, read);
                    received += read;
                }
            }
            if (received < length)
            {
                // Content-Length に満たない受信は残さない（証拠に採らない）。
                File.Delete(partial);
                Log(conn, logPath, 0, received, -1, "evidence-incomplete");
                return;
            }
            var sha = Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
            File.Move(partial, final);
            headers.TryGetValue("X-Evidence-Sha256", out var declared);
            var receipt = "{\"name\":" + JsonSerializer.Serialize(name) + ",\"bytes\":" + received + ",\"receivedSha256\":\"" + sha
                          + "\",\"declaredSha256\":" + JsonSerializer.Serialize(declared) + ",\"remote\":" + JsonSerializer.Serialize(conn.Remote)
                          + ",\"utc\":\"" + DateTime.UtcNow.ToString("o") + "\"}";
            File.WriteAllText(final + ".receipt.json", receipt, new UTF8Encoding(false));
            var body = Encoding.UTF8.GetBytes("{\"bytes\":" + received + ",\"sha256\":\"" + sha + "\"}");
            await Write(stream, "HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: " + body.Length + "\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(body, 0, body.Length);
            await stream.FlushAsync();
            Log(conn, logPath, 200, received, -1, "evidence-received");
        }
    }

    private Task WaitForFile(string name, CancellationToken token)
    {
        var path = Path.Combine(_state, name);
        var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var watcher = new FileSystemWatcher(_state, name) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite };
        FileSystemEventHandler handler = (_, __) => { if (File.Exists(path)) done.TrySetResult(true); };
        RenamedEventHandler renamed = (_, __) => { if (File.Exists(path)) done.TrySetResult(true); };
        watcher.Created += handler;
        watcher.Changed += handler;
        watcher.Renamed += renamed;
        watcher.EnableRaisingEvents = true;
        var registration = token.Register(() => done.TrySetCanceled());
        // 監視を始めた後に一度見る（監視の前に置かれた file を取りこぼさない）。
        if (File.Exists(path)) done.TrySetResult(true);
        done.Task.ContinueWith(_ => { watcher.Dispose(); registration.Dispose(); }, TaskScheduler.Default);
        return done.Task;
    }

    private static string Resolve(string root, string relative)
    {
        if (relative.Length == 0 || relative.Contains("..")) return null;
        var full = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
        return full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? full : null;
    }

    // 記録は読み手（Editor の eval、driver の証拠の写し）と同時に開かれうる。書く側は読み・書きの共有を許して開き、
    // それでも開けない時（書きを拒む読み手がいる時）は標準誤差へ出して続ける。ここから例外を出すと Serve の task が
    // 失敗し、Run の WaitAll が例外を投げて、stop で終わったのに終了コードが 1 になる（S4-3b の動作確認の D3 の原因）。
    private void Log(Conn conn, string path, int status, long bytesSent, int rule, string evt)
    {
        var line = "{\"utc\":\"" + DateTime.UtcNow.ToString("o") + "\",\"path\":" + JsonSerializer.Serialize(path)
                   + ",\"site\":" + JsonSerializer.Serialize(conn.Site) + ",\"remote\":" + JsonSerializer.Serialize(conn.Remote)
                   + ",\"status\":" + status + ",\"bytesSent\":" + bytesSent + ",\"rule\":" + rule + ",\"event\":\"" + evt + "\"}";
        var bytes = new UTF8Encoding(false).GetBytes(line + "\n");
        lock (_logGate)
        {
            try
            {
                using var file = new FileStream(Path.Combine(_state, "requests.jsonl"), FileMode.Append, FileAccess.Write,
                    FileShare.ReadWrite | FileShare.Delete);
                file.Write(bytes, 0, bytes.Length);
            }
            catch (IOException ex)
            {
                Console.Error.WriteLine("requests.jsonl write failed: " + ex.Message + " line=" + line);
            }
        }
    }

    private static async Task<string> ReadHeaders(Stream stream)
    {
        var buffer = new MemoryStream();
        var one = new byte[1];
        while (buffer.Length < 16 * 1024)
        {
            var read = await stream.ReadAsync(one, 0, 1);
            if (read == 0) return null;
            buffer.WriteByte(one[0]);
            var bytes = buffer.GetBuffer();
            var end = (int)buffer.Length;
            if (end >= 4 && bytes[end - 4] == '\r' && bytes[end - 3] == '\n' && bytes[end - 2] == '\r' && bytes[end - 1] == '\n')
                return Encoding.ASCII.GetString(bytes, 0, end);
        }
        return null;
    }

    private static async Task Write(Stream stream, string text)
    {
        var bytes = Encoding.ASCII.GetBytes(text);
        await stream.WriteAsync(bytes, 0, bytes.Length);
        await stream.FlushAsync();
    }
}
'@
}

$sites = if ($SitesFile) { [IO.Path]::GetFullPath($SitesFile) } else { '' }
$server = [S43bLanServer]::new($Root, $StateDirectory, $BindAddress, $Port, $RunId, $sites, $MaxEvidenceBytes)
exit $server.Run($MaxLifetimeSeconds)
