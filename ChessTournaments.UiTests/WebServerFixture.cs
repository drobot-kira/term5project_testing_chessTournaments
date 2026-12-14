using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Xunit;

namespace ChessTournaments.UiTests;

[CollectionDefinition("UiTests")]
public class UiTestsCollection : ICollectionFixture<WebServerFixture>
{
}

public class WebServerFixture : IAsyncLifetime
{
    private Process? _serverProcess;
    private string _tempDbPath = string.Empty;
    private readonly List<string> _errorLog = new();

    public string BaseUrl { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        var port = GetFreePort();
        BaseUrl = $"http://127.0.0.1:{port}";
        _tempDbPath = Path.Combine(Path.GetTempPath(), $"chess_ui_tests_{Guid.NewGuid():N}.db");

        var webProjectPath = FindWebProjectPath();

        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"run --project \"{webProjectPath}\" --no-launch-profile --urls \"{BaseUrl}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        startInfo.Environment["ConnectionStrings__DefaultConnection"] = $"Data Source={_tempDbPath}";

        _serverProcess = new Process { StartInfo = startInfo };
        _serverProcess.OutputDataReceived += (_, _) => { };
        _serverProcess.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
                _errorLog.Add(e.Data);
        };

        _serverProcess.Start();
        _serverProcess.BeginOutputReadLine();
        _serverProcess.BeginErrorReadLine();

        await WaitUntilServerReadyAsync();
    }

    public Task DisposeAsync()
    {
        try
        {
            if (_serverProcess is { HasExited: false })
            {
                _serverProcess.Kill(entireProcessTree: true);
                _serverProcess.WaitForExit(5000);
            }
        }
        catch
        {
        }
        finally
        {
            _serverProcess?.Dispose();
        }

        TryDeleteFile(_tempDbPath);
        TryDeleteFile(_tempDbPath + "-wal");
        TryDeleteFile(_tempDbPath + "-shm");

        return Task.CompletedTask;
    }

    private async Task WaitUntilServerReadyAsync()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var deadline = DateTime.UtcNow.AddSeconds(35);

        while (DateTime.UtcNow < deadline)
        {
            if (_serverProcess is { HasExited: true })
            {
                var details = string.Join(Environment.NewLine, _errorLog);
                throw new InvalidOperationException(
                    $"Сервер ChessTournaments.Web передчасно завершився (код {_serverProcess.ExitCode}).\n{details}");
            }

            try
            {
                using var response = await http.GetAsync(BaseUrl);
                if (response.IsSuccessStatusCode)
                    return;
            }
            catch
            {
            }

            await Task.Delay(250);
        }

        throw new TimeoutException($"Не вдалося дочекатися запуску сервера за адресою {BaseUrl}.");
    }

    private static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static string FindWebProjectPath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "ChessTournaments.Web", "ChessTournaments.Web.csproj");
            if (File.Exists(candidate))
                return candidate;

            dir = dir.Parent;
        }

        throw new FileNotFoundException("Не знайдено проєкт ChessTournaments.Web.csproj.");
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
        }
    }
}