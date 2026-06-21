using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace BillingClient.IntegrationTests;

/// <summary>
/// 実 FastAPI サーバを一時ポート・一時 DB で起動し、テスト後に停止するフィクスチャ(#0021)。
/// クライアントの HttpBillingApi を実 HTTP で叩くための土台。uv が PATH にあることが前提。
/// </summary>
public sealed class ServerFixture : IAsyncLifetime
{
    private Process? _proc;
    private string? _dbPath;
    private readonly StringBuilder _log = new();

    public string BaseUrl { get; private set; } = "";
    public HttpClient Client { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"billing_int_{Guid.NewGuid():N}.db");
        var port = FreePort();
        BaseUrl = $"http://127.0.0.1:{port}";
        var serverDir = FindServerDir();

        var psi = new ProcessStartInfo("uv", $"run uvicorn app.main:app --host 127.0.0.1 --port {port}")
        {
            WorkingDirectory = serverDir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        psi.Environment["BILLING_DB"] = _dbPath;

        try
        {
            _proc = Process.Start(psi)
                ?? throw new InvalidOperationException("プロセスを開始できませんでした");
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"FastAPI を起動できません(uv は PATH にありますか?): {ex.Message}", ex);
        }

        // 出力を非同期に汲み出してバッファ詰まりを防ぐ + 失敗時の診断に使う。
        _proc.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (_log) _log.AppendLine(e.Data); };
        _proc.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (_log) _log.AppendLine(e.Data); };
        _proc.BeginOutputReadLine();
        _proc.BeginErrorReadLine();

        Client = new HttpClient { BaseAddress = new Uri(BaseUrl) };
        await WaitForHealthyAsync();
    }

    public Task DisposeAsync()
    {
        try { if (_proc is { HasExited: false }) _proc.Kill(entireProcessTree: true); } catch { }
        _proc?.Dispose();
        Client?.Dispose();
        try { if (_dbPath is not null && File.Exists(_dbPath)) File.Delete(_dbPath); } catch { }
        return Task.CompletedTask;
    }

    private async Task WaitForHealthyAsync()
    {
        var deadline = DateTime.UtcNow.AddSeconds(40);
        Exception? last = null;
        while (DateTime.UtcNow < deadline)
        {
            if (_proc!.HasExited)
                throw new InvalidOperationException(
                    $"サーバが起動直後に終了しました(exit {_proc.ExitCode})。ログ:\n{Snapshot()}");
            try
            {
                using var res = await Client.GetAsync("/health");
                if (res.IsSuccessStatusCode) return;
            }
            catch (Exception ex) { last = ex; }
            await Task.Delay(300);
        }
        throw new InvalidOperationException(
            $"サーバが時間内に応答しませんでした: {last?.Message}\nログ:\n{Snapshot()}");
    }

    private string Snapshot()
    {
        lock (_log) return _log.ToString();
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static string FindServerDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "server");
            if (File.Exists(Path.Combine(candidate, "app", "main.py")))
                return candidate;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("server ディレクトリが見つかりませんでした");
    }
}
