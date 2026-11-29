<#
.SYNOPSIS
    S4-3b の実 Editor の検証（E 系列）の模擬の LAN の server（test の道具。製品の server ではない）。
.DESCRIPTION
    loopback（127.0.0.1）の TCP で、Root の下の file を HTTP/1.1 の GET でそのまま返す（無い file は 404、redirect しない）。
    200 の応答は、止まる・切る program でも全体の大きさの Content-Length を持つ。1 つの接続で 1 つの request に答えて閉じる。
    bind した後に StateDirectory/ready.json（{"port":<整数>,"pid":<整数>}）を temp から rename で置く。

    fault は StateDirectory/program.json を request ごとに読んで決める:
      {"rules":[{"path":<相対 path の完全一致か接頭辞>,"stallBeforeHeaders":<bool>,"stallAfterBytes":<整数か null>,
                 "closeAfterBytes":<整数か null>,"status":<整数か null>,"flipByteAt":<整数か null>}]}
    最初に当たった規則を使う。止まりは StateDirectory/release が現れると解く。StateDirectory/stop が現れると新しい接続を受けずに
    止まっている応答を閉じて終わる（終了コード 0）。時間では待たず、control の file の変化を待つ（MaxLifetimeSeconds は安全のための上限）。

    StateDirectory/requests.jsonl の各行: utc、path、status、bytesSent、rule（当たった規則の番号。無ければ -1）、
    event（stall-start・released・closed・completed）。読み手は読み・書きの共有を許して開くこと（書きを拒んで開くと
    その間の行は書けず、標準誤差にだけ出る）。
.PARAMETER Root
    配る directory（publish の取得元の root と同じ配置）。
.PARAMETER StateDirectory
    ready・program・release・stop・requests の置き場（試行ごとに新しい directory）。
.PARAMETER MaxLifetimeSeconds
    stop が来なくても終わる上限（秒）。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Root,
    [Parameter(Mandatory)][string]$StateDirectory,
    [int]$MaxLifetimeSeconds = 1800
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not ('S43bLanServer' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

public sealed class S43bLanServer
{
    private readonly string _root;
    private readonly string _state;
    private readonly object _logGate = new object();
    private readonly CancellationTokenSource _stopping = new CancellationTokenSource();
    private readonly List<Task> _connections = new List<Task>();
    private TcpListener _listener;

    public S43bLanServer(string root, string state)
    {
        _root = Path.GetFullPath(root);
        _state = Path.GetFullPath(state);
    }

    public int Run(int maxLifetimeSeconds)
    {
        Directory.CreateDirectory(_state);
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        var port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        var ready = Path.Combine(_state, "ready.json");
        var temporary = ready + ".tmp";
        File.WriteAllText(temporary, "{\"port\":" + port + ",\"pid\":" + Environment.ProcessId + "}", new UTF8Encoding(false));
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
        public long? StallAfterBytes;
        public long? CloseAfterBytes;
        public int? Status;
        public long? FlipByteAt;
    }

    private Rule Match(string relative)
    {
        var path = Path.Combine(_state, "program.json");
        if (!File.Exists(path)) return new Rule();
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        if (!document.RootElement.TryGetProperty("rules", out var rules)) return new Rule();
        var index = 0;
        foreach (var rule in rules.EnumerateArray())
        {
            var prefix = rule.TryGetProperty("path", out var p) ? p.GetString() ?? "" : "";
            if (relative == prefix || (prefix.Length > 0 && relative.StartsWith(prefix, StringComparison.Ordinal)))
            {
                return new Rule
                {
                    Index = index,
                    StallBeforeHeaders = rule.TryGetProperty("stallBeforeHeaders", out var s) && s.ValueKind == JsonValueKind.True,
                    StallAfterBytes = Long(rule, "stallAfterBytes"),
                    CloseAfterBytes = Long(rule, "closeAfterBytes"),
                    Status = (int?)Long(rule, "status"),
                    FlipByteAt = Long(rule, "flipByteAt"),
                };
            }
            index++;
        }
        return new Rule();
    }

    private static long? Long(JsonElement rule, string name) =>
        rule.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt64() : (long?)null;

    private async Task Serve(TcpClient client)
    {
        var relative = "";
        var status = 0;
        long sent = 0;
        var rule = new Rule();
        try
        {
            using (client)
            using (var stream = client.GetStream())
            {
                var request = await ReadHeaders(stream);
                if (request == null) return;
                var target = request.Substring(0, request.IndexOf("\r\n", StringComparison.Ordinal)).Split(' ')[1];
                relative = Uri.UnescapeDataString(target.TrimStart('/'));
                rule = Match(relative);
                if (rule.StallBeforeHeaders)
                {
                    Log(relative, 0, 0, rule.Index, "stall-start");
                    if (!await Stall()) { Log(relative, 0, 0, rule.Index, "closed"); return; }
                    Log(relative, 0, 0, rule.Index, "released");
                }
                if (rule.Status.HasValue && rule.Status.Value != 200)
                {
                    status = rule.Status.Value;
                    await Write(stream, "HTTP/1.1 " + status + " Fault\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
                    Log(relative, status, 0, rule.Index, "completed");
                    return;
                }
                var path = Resolve(relative);
                if (path == null || !File.Exists(path))
                {
                    status = 404;
                    await Write(stream, "HTTP/1.1 404 Not Found\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
                    Log(relative, status, 0, rule.Index, "completed");
                    return;
                }
                var body = File.ReadAllBytes(path);
                if (rule.FlipByteAt.HasValue && rule.FlipByteAt.Value < body.Length) body[rule.FlipByteAt.Value] ^= 0xFF;
                status = 200;
                await Write(stream, "HTTP/1.1 200 OK\r\nContent-Length: " + body.Length + "\r\nConnection: close\r\n\r\n");
                var limit = Math.Min(body.Length, rule.CloseAfterBytes ?? rule.StallAfterBytes ?? body.Length);
                await stream.WriteAsync(body, 0, (int)limit);
                await stream.FlushAsync();
                sent = limit;
                if (rule.CloseAfterBytes.HasValue)
                {
                    Log(relative, status, sent, rule.Index, "closed");
                    return;
                }
                if (rule.StallAfterBytes.HasValue)
                {
                    Log(relative, status, sent, rule.Index, "stall-start");
                    if (!await Stall()) { Log(relative, status, sent, rule.Index, "closed"); return; }
                    Log(relative, status, sent, rule.Index, "released");
                    await stream.WriteAsync(body, (int)sent, body.Length - (int)sent);
                    await stream.FlushAsync();
                    sent = body.Length;
                }
                Log(relative, status, sent, rule.Index, "completed");
            }
        }
        catch (Exception)
        {
            // client が先に切った（取消・期限）。記録だけ残す。
            Log(relative, status, sent, rule.Index, "closed");
        }
    }

    // release か stop が現れるまで待つ。release なら true、stop なら false。
    private async Task<bool> Stall()
    {
        var release = WaitForFile("release", _stopping.Token);
        var stop = WaitForFile("stop", _stopping.Token);
        var first = await Task.WhenAny(release, stop);
        return first == release && release.Status == TaskStatus.RanToCompletion;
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

    private string Resolve(string relative)
    {
        if (relative.Length == 0 || relative.Contains("..")) return null;
        var full = Path.GetFullPath(Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar)));
        return full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? full : null;
    }

    // 記録は読み手（Editor の eval、driver の証拠の写し）と同時に開かれうる。書く側は読み・書きの共有を許して開き、
    // それでも開けない時（書きを拒む読み手がいる時）は標準誤差へ出して続ける。ここから例外を出すと Serve の task が
    // 失敗し、Run の WaitAll が例外を投げて、stop で終わったのに終了コードが 1 になる（S4-3b の動作確認の D3 の原因）。
    private void Log(string path, int status, long bytesSent, int rule, string evt)
    {
        var line = "{\"utc\":\"" + DateTime.UtcNow.ToString("o") + "\",\"path\":" + JsonSerializer.Serialize(path) + ",\"status\":" + status
                   + ",\"bytesSent\":" + bytesSent + ",\"rule\":" + rule + ",\"event\":\"" + evt + "\"}";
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

$server = [S43bLanServer]::new($Root, $StateDirectory)
exit $server.Run($MaxLifetimeSeconds)
