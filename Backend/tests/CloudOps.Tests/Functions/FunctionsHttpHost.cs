using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace CloudOps.Tests.Functions;

/// <summary>
/// Starts the real Azure Functions host so tests exercise HTTP routing.
/// </summary>
public sealed class FunctionsHttpHost : IAsyncDisposable
{
    private readonly Process _process;
    private readonly StringBuilder _output;
    private readonly string? _temporaryScriptRoot;

    private FunctionsHttpHost(
        Process process,
        HttpClient client,
        string baseAddress,
        StringBuilder output,
        string? temporaryScriptRoot)
    {
        _process = process;
        Client = client;
        BaseAddress = baseAddress;
        _output = output;
        _temporaryScriptRoot = temporaryScriptRoot;
    }

    public string Output => _output.ToString();

    public HttpClient Client { get; }

    public string BaseAddress { get; }

    public static async Task<FunctionsHttpHost> StartAsync(
        bool useInMemory,
        CancellationToken cancellationToken = default,
        bool forceUnhandledException = false)
    {
        var functionsOutput = ResolveFunctionsOutputDirectory();
        string? temporaryScriptRoot = null;
        var scriptRoot = functionsOutput;
        if (useInMemory)
        {
            temporaryScriptRoot = PrepareInMemoryScriptRoot(functionsOutput);
            scriptRoot = temporaryScriptRoot;
        }

        var port = GetFreePort();
        var baseAddress = $"http://127.0.0.1:{port}";
        var databaseName = $"CloudOpsFunctionsTest_{Guid.NewGuid():N}";

        var startInfo = new ProcessStartInfo
        {
            FileName = "func",
            Arguments = $"start --port {port} --script-root \"{scriptRoot}\"",
            WorkingDirectory = scriptRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        startInfo.Environment["AzureWebJobsStorage"] = "UseDevelopmentStorage=true";
        startInfo.Environment["FUNCTIONS_WORKER_RUNTIME"] = "dotnet-isolated";
        startInfo.Environment["AZURE_FUNCTIONS_ENVIRONMENT"] = "Development";
        startInfo.Environment["Database__ConnectionString"] = string.Empty;
        startInfo.Environment["ConnectionStrings__CloudOpsDb"] = string.Empty;
        startInfo.Environment["Database__InMemoryDatabaseName"] = databaseName;
        startInfo.Environment["CLOUDOPS_TEST_UNHANDLED"] = forceUnhandledException ? "true" : "false";
        if (useInMemory)
        {
            startInfo.Environment["CLOUDOPS_FUNCTIONS_TEST_STARTUP"] =
                Path.Combine(scriptRoot, "CloudOps.Tests.dll");
        }

        var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        var output = new StringBuilder();

        process.OutputDataReceived += (_, args) =>
        {
            if (args.Data is not null)
            {
                lock (output)
                {
                    output.AppendLine(args.Data);
                }
            }
        };
        process.ErrorDataReceived += (_, args) =>
        {
            if (args.Data is not null)
            {
                lock (output)
                {
                    output.AppendLine(args.Data);
                }
            }
        };

        if (!process.Start())
        {
            throw new InvalidOperationException("Failed to start the Azure Functions host.");
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));

        try
        {
            await WaitForHealthAsync(baseAddress, process, output, timeout.Token);
        }
        catch (Exception ex)
        {
            TryKill(process);
            TryDeleteDirectory(temporaryScriptRoot);
            throw new InvalidOperationException(
                $"Functions host failed to start.{Environment.NewLine}{output}",
                ex);
        }

        var client = new HttpClient { BaseAddress = new Uri(baseAddress) };
        return new FunctionsHttpHost(process, client, baseAddress, output, temporaryScriptRoot);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        TryKill(_process);
        TryDeleteDirectory(_temporaryScriptRoot);
        await Task.CompletedTask;
    }

    private static async Task WaitForHealthAsync(
        string baseAddress,
        Process process,
        StringBuilder output,
        CancellationToken cancellationToken)
    {
        using var client = new HttpClient { BaseAddress = new Uri(baseAddress) };

        while (!cancellationToken.IsCancellationRequested)
        {
            if (process.HasExited)
            {
                throw new InvalidOperationException(
                    $"Functions host exited before becoming ready. Exit code: {process.ExitCode}.{Environment.NewLine}{output}");
            }

            try
            {
                using var response = await client.GetAsync("/health/live", cancellationToken);
                if (response.StatusCode == HttpStatusCode.OK)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // Host is still starting.
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Probe timed out; retry until the host is ready.
            }

            await Task.Delay(250, cancellationToken);
        }

        throw new TimeoutException("Timed out waiting for the Functions host to start.");
    }

    private static string PrepareInMemoryScriptRoot(string functionsOutput)
    {
        var scriptRoot = Path.Combine(
            Path.GetTempPath(),
            "cloudops-functions-inmemory",
            Guid.NewGuid().ToString("N"));
        CopyDirectory(functionsOutput, scriptRoot);

        foreach (var source in Directory.GetFiles(AppContext.BaseDirectory, "*.dll"))
        {
            var destinationFile = Path.Combine(scriptRoot, Path.GetFileName(source));
            if (!File.Exists(destinationFile))
            {
                File.Copy(source, destinationFile);
            }
        }

        var testAssembly = Path.Combine(scriptRoot, "CloudOps.Tests.dll");
        if (!File.Exists(testAssembly) ||
            !File.Exists(Path.Combine(scriptRoot, "Microsoft.EntityFrameworkCore.InMemory.dll")))
        {
            throw new FileNotFoundException(
                "Could not prepare the Functions InMemory test assemblies.");
        }

        return scriptRoot;
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(directory.Replace(source, destination));
        }

        foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            var target = file.Replace(source, destination);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
    }

    private static void TryDeleteDirectory(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            return;
        }

        try
        {
            Directory.Delete(path, recursive: true);
        }
        catch (IOException)
        {
            // Best-effort cleanup of the temporary Functions script root.
        }
        catch (UnauthorizedAccessException)
        {
            // Best-effort cleanup of the temporary Functions script root.
        }
    }

    private static string ResolveFunctionsOutputDirectory()
    {
        var candidates = new[]
        {
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "CloudOps.Functions", "debug")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "CloudOps.Functions", "debug")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "src", "CloudOps.Functions", "bin", "Debug", "net10.0")),
            Path.Combine("/tmp/cloudops-artifacts", "bin", "CloudOps.Functions", "debug")
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(Path.Combine(candidate, "CloudOps.Functions.dll")) &&
                File.Exists(Path.Combine(candidate, "host.json")))
            {
                return candidate;
            }
        }

        throw new DirectoryNotFoundException(
            "Could not find the CloudOps.Functions build output for HTTP integration tests.");
    }

    private static int GetFreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(5000);
            }
        }
        catch (InvalidOperationException)
        {
            // Process already exited.
        }
    }
}
