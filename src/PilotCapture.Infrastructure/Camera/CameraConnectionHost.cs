using System.Collections.Concurrent;
using PilotCapture.Application.Capture;

namespace PilotCapture.Infrastructure.Camera;

/// <summary>Serializes SDK ownership and event pumping independently of the UI.</summary>
public sealed class CameraConnectionHost : IAsyncDisposable
{
    private readonly BlockingCollection<Action> _commands = new();
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Exception? _failure;
    private int _disposing;
    public Exception? Failure => Volatile.Read(ref _failure);

    public CameraConnectionHost(ICameraConnectionSdk sdk)
    {
        var thread = new Thread(() => Run(sdk)) { IsBackground = true, Name = "Pilot Capture camera SDK" };
        if (OperatingSystem.IsWindows()) thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    public Task<IReadOnlyList<CameraConnectionDevice>> DiscoverAsync() => ExecuteAsync(s => s.Discover());
    public Task ConnectAsync(string connectionId) => ExecuteAsync(s => { s.Connect(connectionId); return true; });
    public Task DisconnectAsync() => ExecuteAsync(s => { s.Disconnect(); return true; });
    public Task TakeCanonTestPhotoAsync() => ExecuteAsync(s =>
    {
        if (s is not CanonConnectionSdk canon) throw new NotSupportedException("This provider cannot take Canon test photos.");
        canon.TakeTestPhoto(); return true;
    });
    private ICameraConnectionSdk? _sdk;

    private async Task<T> ExecuteAsync<T>(Func<ICameraConnectionSdk, T> command)
    {
        await _ready.Task.ConfigureAwait(false);
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposing) != 0, this);
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            _commands.Add(() =>
            {
                if (_failure is { } failure) { result.TrySetException(failure); return; }
                try { result.TrySetResult(command(_sdk!)); }
                catch (Exception exception) { result.TrySetException(exception); }
            });
        }
        catch (InvalidOperationException) { throw new ObjectDisposedException(nameof(CameraConnectionHost)); }
        return await result.Task.ConfigureAwait(false);
    }

    private void Run(ICameraConnectionSdk sdk)
    {
        var initialized = false;
        try
        {
            _sdk = sdk;
            sdk.Initialize(); initialized = true; _ready.TrySetResult();
            while (!_commands.IsCompleted)
            {
                if (_commands.TryTake(out var command, 20)) command();
                sdk.PumpEvents();
            }
        }
        catch (Exception exception) { _failure = exception; _ready.TrySetException(exception); }
        finally
        {
            _commands.CompleteAdding();
            while (_commands.TryTake(out var command)) command();
            try { if (initialized) sdk.Terminate(); }
            catch (Exception exception) { _failure ??= exception; }
            try { sdk.Dispose(); }
            catch (Exception exception) { _failure ??= exception; }
            if (_failure is { } failure) _stopped.TrySetException(failure);
            else _stopped.TrySetResult();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposing, 1) == 0) _commands.CompleteAdding();
        await _stopped.Task.ConfigureAwait(false);
    }
}
