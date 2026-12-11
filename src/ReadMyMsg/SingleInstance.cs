using System.Buffers.Binary;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ReadMyMsg;

internal static class SingleInstance
{
    private const int MaxMessageBytes = 1 << 20;
    private const int MaxPaths = 10_000;
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ExchangeTimeout = TimeSpan.FromSeconds(5);
    private static readonly string PipeName = "ReadMyMSG-" + UserId();
    private static FileStream? _lock;

    public static bool TryBecomePrimary(out bool otherIsRunning)
    {
        otherIsRunning = false;
        try
        {
            Directory.CreateDirectory(Settings.Folder);
            _lock = new FileStream(Path.Combine(Settings.Folder, "instance.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            return true;
        }
        catch (IOException)
        {
            otherIsRunning = true;
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static async Task<bool> ForwardAsync(string[] paths)
    {
        try
        {
            await using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            using (var connect = new CancellationTokenSource(ConnectTimeout))
                await client.ConnectAsync(connect.Token);
            using var exchange = new CancellationTokenSource(ExchangeTimeout);
            var pid = await ReadInt32Async(client, exchange.Token);
            if (OperatingSystem.IsWindows()) AllowSetForegroundWindow(pid);
            var data = JsonSerializer.SerializeToUtf8Bytes(paths);
            await WriteInt32Async(client, data.Length, exchange.Token);
            await client.WriteAsync(data, exchange.Token);
            await client.FlushAsync(exchange.Token);
            var answer = new byte[1];
            await client.ReadExactlyAsync(answer, exchange.Token);
            return answer[0] == 1;
        }
        catch (Exception e) when (e is IOException or OperationCanceledException or UnauthorizedAccessException or TimeoutException)
        {
            return false;
        }
    }

    public static void Listen(Func<string[], Task<bool>> received)
    {
        if (_lock == null) return;
        _ = Task.Run(async () =>
        {
            while (true)
            {
                NamedPipeServerStream server;
                try
                {
                    server = new NamedPipeServerStream(PipeName, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances,
                        PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                    await server.WaitForConnectionAsync();
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    Release();
                    return;
                }
                _ = HandleAsync(server, received);
            }
        });
    }

    private static async Task HandleAsync(NamedPipeServerStream server, Func<string[], Task<bool>> received)
    {
        await using (server)
        {
            try
            {
                using var exchange = new CancellationTokenSource(ExchangeTimeout);
                await WriteInt32Async(server, Environment.ProcessId, exchange.Token);
                var length = await ReadInt32Async(server, exchange.Token);
                if (length is < 0 or > MaxMessageBytes) return;
                var data = new byte[length];
                await server.ReadExactlyAsync(data, exchange.Token);
                var paths = JsonSerializer.Deserialize<string[]>(data) ?? [];
                if (paths.Length > MaxPaths) return;
                var accepted = await received(paths.Where(p => !string.IsNullOrWhiteSpace(p) && Path.IsPathFullyQualified(p)).ToArray())
                    .WaitAsync(exchange.Token);
                await server.WriteAsync(new[] { accepted ? (byte)1 : (byte)0 }, exchange.Token);
                await server.FlushAsync(exchange.Token);
            }
            catch (Exception e) when (e is IOException or OperationCanceledException or TimeoutException or JsonException)
            {
            }
        }
    }

    private static void Release()
    {
        _lock?.Dispose();
        _lock = null;
    }

    private static async Task<int> ReadInt32Async(Stream stream, CancellationToken token)
    {
        var buffer = new byte[4];
        await stream.ReadExactlyAsync(buffer, token);
        return BinaryPrimitives.ReadInt32LittleEndian(buffer);
    }

    private static async Task WriteInt32Async(Stream stream, int value, CancellationToken token)
    {
        var buffer = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(buffer, value);
        await stream.WriteAsync(buffer, token);
    }

    private static string UserId()
    {
        var name = Environment.UserDomainName + "\\" + Environment.UserName;
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name)))[..16].ToLowerInvariant();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int processId);
}
