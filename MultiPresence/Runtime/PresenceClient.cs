using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DiscordRPC;
using MultiPresence.Infrastructure;

namespace MultiPresence.Runtime;

// Minimal Discord IPC client for the shared MultiPresence application. It replaces DiscordRpcClient so every
// game can publish through one application while Discord still shows the game's own name ("Playing <name>")
// and its images, which are sent as external image links.
public sealed class PresenceClient : IDisposable
{
    public const string ApplicationId = "1575143905660379268";
    private const int HandshakeOpcode = 0, FrameOpcode = 1, CloseOpcode = 2, PingOpcode = 3, PongOpcode = 4;
    private const long UpdateInterval = 5000, ReconnectDelay = 15000;
    private static readonly TimeSpan HandshakeTimeout = TimeSpan.FromSeconds(5);
    private readonly PresenceIdentities.Identity identity;
    private readonly object sync = new();
    private readonly System.Threading.Timer flushTimer;
    private NamedPipeClientStream? pipe;
    private string? desired, sent;
    private string lastError = "";
    private long nextUpdate, nextConnect;

    public PresenceClient(string identity)
    {
        this.identity = PresenceIdentities.Get(identity);
        flushTimer = new System.Threading.Timer(_ => Flush(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public string Name => identity.Name;

    public bool IsInitialized { get; private set; }

    public bool IsDisposed { get; private set; }

    public void Initialize()
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            IsInitialized = true;
        }
    }

    public void SetPresence(RichPresence? presence)
    {
        Queue(presence == null ? null : CreateActivity(presence));
    }

    public void ClearPresence()
    {
        Queue(null);
    }

    public void Deinitialize()
    {
        lock (sync)
        {
            if (!IsInitialized)
            {
                return;
            }

            IsInitialized = false;
            desired = null;
            flushTimer.Change(Timeout.Infinite, Timeout.Infinite);
            Disconnect();
        }
    }

    public void Dispose()
    {
        lock (sync)
        {
            if (IsDisposed)
            {
                return;
            }

            Deinitialize();
            IsDisposed = true;
        }

        flushTimer.Dispose();
    }

    private void Queue(string? activity)
    {
        lock (sync)
        {
            if (!IsInitialized || IsDisposed)
            {
                return;
            }

            desired = activity;
            FlushLocked();
        }
    }

    private void Flush()
    {
        lock (sync)
        {
            if (IsInitialized && !IsDisposed)
            {
                FlushLocked();
            }
        }
    }

    private void FlushLocked()
    {
        if (pipe == null && desired == null)
        {
            return;
        }

        if (pipe != null && desired == sent)
        {
            return;
        }

        var now = Environment.TickCount64;
        if (now < nextUpdate)
        {
            Schedule(nextUpdate - now);
            return;
        }

        if (pipe == null && !Connect(now))
        {
            Schedule(nextConnect - now);
            return;
        }

        var activity = desired;
        var command = new JsonObject
        {
            ["cmd"] = "SET_ACTIVITY",
            ["nonce"] = Guid.NewGuid().ToString(),
            ["args"] = new JsonObject
            {
                ["pid"] = Environment.ProcessId,
                ["activity"] = activity == null ? null : JsonNode.Parse(activity)
            }
        };
        if (!Write(FrameOpcode, command.ToJsonString()))
        {
            Disconnect();
            nextConnect = now + ReconnectDelay;
            Schedule(ReconnectDelay);
            return;
        }

        sent = activity;
        nextUpdate = now + UpdateInterval;
    }

    private void Schedule(long delay)
    {
        flushTimer.Change(Math.Max(delay, 50), Timeout.Infinite);
    }

    private bool Connect(long now)
    {
        if (now < nextConnect)
        {
            return false;
        }

        nextConnect = now + ReconnectDelay;
        for (var index = 0; index < 10; index++)
        {
            var candidate = new NamedPipeClientStream(".", $"discord-ipc-{index}", PipeDirection.InOut, PipeOptions.Asynchronous);
            try
            {
                candidate.Connect(100);
                pipe = candidate;
                var handshake = JsonSerializer.Serialize(new { v = 1, client_id = ApplicationId });
                if (Write(HandshakeOpcode, handshake) && ReadFrame(candidate, HandshakeTimeout) is (FrameOpcode, var ready) && ready.Contains("\"READY\"", StringComparison.Ordinal))
                {
                    sent = null;
                    var reader = new Thread(() => ReadLoop(candidate)) { IsBackground = true, Name = "Discord presence reader" };
                    reader.Start();
                    return true;
                }

                pipe = null;
                candidate.Dispose();
            }
            catch (Exception exception) when (exception is IOException or TimeoutException or UnauthorizedAccessException or InvalidOperationException)
            {
                if (ReferenceEquals(pipe, candidate))
                {
                    pipe = null;
                }

                candidate.Dispose();
            }
        }

        return false;
    }

    private void Disconnect()
    {
        var current = pipe;
        pipe = null;
        sent = null;
        if (current == null)
        {
            return;
        }

        try
        {
            current.Dispose();
        }
        catch (IOException)
        {
        }
    }

    private bool Write(int opcode, string json)
    {
        var current = pipe;
        if (current == null)
        {
            return false;
        }

        var body = Encoding.UTF8.GetBytes(json);
        var frame = new byte[body.Length + 8];
        BitConverter.TryWriteBytes(frame.AsSpan(0, 4), opcode);
        BitConverter.TryWriteBytes(frame.AsSpan(4, 4), body.Length);
        body.CopyTo(frame, 8);
        try
        {
            current.Write(frame);
            current.Flush();
            return true;
        }
        catch (Exception exception) when (exception is IOException or ObjectDisposedException or InvalidOperationException)
        {
            return false;
        }
    }

    private static (int Opcode, string Body)? ReadFrame(NamedPipeClientStream stream, TimeSpan timeout)
    {
        using var cancellation = new CancellationTokenSource(timeout);
        try
        {
            var header = new byte[8];
            stream.ReadExactlyAsync(header, cancellation.Token).AsTask().GetAwaiter().GetResult();
            var length = BitConverter.ToInt32(header, 4);
            if (length is < 0 or > 1024 * 1024)
            {
                return null;
            }

            var body = new byte[length];
            stream.ReadExactlyAsync(body, cancellation.Token).AsTask().GetAwaiter().GetResult();
            return (BitConverter.ToInt32(header, 0), Encoding.UTF8.GetString(body));
        }
        catch (Exception exception) when (exception is IOException or OperationCanceledException or ObjectDisposedException or EndOfStreamException)
        {
            return null;
        }
    }

    private void ReadLoop(NamedPipeClientStream stream)
    {
        while (true)
        {
            var frame = ReadFrame(stream, Timeout.InfiniteTimeSpan);
            if (frame is not (var opcode, var body) || opcode == CloseOpcode)
            {
                break;
            }

            if (opcode == PingOpcode)
            {
                lock (sync)
                {
                    if (ReferenceEquals(pipe, stream))
                    {
                        Write(PongOpcode, body);
                    }
                }

                continue;
            }

            if (body.Contains("\"evt\":\"ERROR\"", StringComparison.Ordinal))
            {
                ReportError(body);
            }
        }

        lock (sync)
        {
            if (!ReferenceEquals(pipe, stream))
            {
                return;
            }

            Disconnect();
            nextConnect = Environment.TickCount64 + ReconnectDelay;
            if (IsInitialized && !IsDisposed && desired != null)
            {
                Schedule(ReconnectDelay);
            }
        }
    }

    private void ReportError(string body)
    {
        string message;
        try
        {
            message = JsonNode.Parse(body)?["data"]?["message"]?.GetValue<string>() ?? body;
        }
        catch (JsonException)
        {
            message = body;
        }

        lock (sync)
        {
            if (message == lastError)
            {
                return;
            }

            lastError = message;
        }

        AppLog.Warning($"Discord rejected the presence for '{identity.Name}': {message}");
    }

    private string CreateActivity(RichPresence presence)
    {
        var activity = new JsonObject
        {
            ["name"] = identity.Name,
            ["type"] = 0
        };
        Add(activity, "details", presence.Details);
        Add(activity, "state", presence.State);
        if (presence.Timestamps is { } timestamps && (timestamps.StartUnixMilliseconds != null || timestamps.EndUnixMilliseconds != null))
        {
            var time = new JsonObject();
            if (timestamps.StartUnixMilliseconds is { } start)
            {
                time["start"] = start;
            }

            if (timestamps.EndUnixMilliseconds is { } end)
            {
                time["end"] = end;
            }

            activity["timestamps"] = time;
        }

        var assets = presence.Assets;
        var images = new JsonObject();
        Add(images, "large_image", Image(assets?.LargeImageKey, true));
        Add(images, "large_text", assets?.LargeImageText);
        Add(images, "small_image", Image(assets?.SmallImageKey, false));
        Add(images, "small_text", assets?.SmallImageText);
        if (images.Count > 0)
        {
            activity["assets"] = images;
        }

        if (presence.Party is { } party && (!string.IsNullOrEmpty(party.ID) || party.Max > 0))
        {
            var group = new JsonObject();
            Add(group, "id", party.ID);
            if (party.Max > 0)
            {
                group["size"] = new JsonArray(party.Size, party.Max);
            }

            activity["party"] = group;
        }

        if (presence.Buttons is { Length: > 0 } buttons)
        {
            activity["buttons"] = new JsonArray(buttons.Select(button => (JsonNode)new JsonObject
            {
                ["label"] = button.Label,
                ["url"] = button.Url
            }).ToArray());
        }

        return activity.ToJsonString();
    }

    private string? Image(string? key, bool large)
    {
        if (!string.IsNullOrEmpty(key) && identity.Assets.TryGetValue(key, out var url))
        {
            return url;
        }

        if (!string.IsNullOrEmpty(key) && (key.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || key.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || key.StartsWith("mp:", StringComparison.OrdinalIgnoreCase)))
        {
            return key;
        }

        if (identity.Fallback == null)
        {
            return string.IsNullOrEmpty(key) ? null : key;
        }

        return large ? identity.Fallback : null;
    }

    private static void Add(JsonObject target, string name, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            target[name] = value;
        }
    }
}
