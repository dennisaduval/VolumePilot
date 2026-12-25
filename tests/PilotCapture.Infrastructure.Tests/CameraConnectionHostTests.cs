using PilotCapture.Application.Capture;
using PilotCapture.Infrastructure.Camera;
using Xunit;

namespace PilotCapture.Infrastructure.Tests;

public sealed class CameraConnectionHostTests
{
    [Fact]
    public async Task Discovery_connection_and_cleanup_use_one_sdk_thread()
    {
        var sdk = new FakeSdk();
        var host = new CameraConnectionHost(sdk);
        var devices = await host.DiscoverAsync();
        await host.ConnectAsync(Assert.Single(devices).ConnectionId);
        Assert.True(sdk.Connected);
        await host.DisconnectAsync();
        Assert.False(sdk.Connected);
        await host.DisposeAsync();
        Assert.True(sdk.Terminated); Assert.True(sdk.Disposed);
        Assert.Single(sdk.Threads.Distinct());
        await Assert.ThrowsAsync<ObjectDisposedException>(() => host.DiscoverAsync());
    }

    [Fact]
    public async Task Command_failure_does_not_break_cleanup_or_subsequent_discovery()
    {
        var sdk = new FakeSdk();
        await using var host = new CameraConnectionHost(sdk);
        await Assert.ThrowsAsync<ArgumentException>(() => host.ConnectAsync("missing"));
        Assert.Single(await host.DiscoverAsync());
    }

    private sealed class FakeSdk : ICameraConnectionSdk
    {
        public List<int> Threads { get; } = [];
        public bool Connected, Terminated, Disposed;
        private void Observe() => Threads.Add(Environment.CurrentManagedThreadId);
        public void Initialize() => Observe();
        public IReadOnlyList<CameraConnectionDevice> Discover() { Observe(); return [new("camera-1", "Simulated camera")]; }
        public void Connect(string connectionId)
        {
            Observe();
            if (connectionId != "camera-1") throw new ArgumentException("Unknown connection");
            Connected = true;
        }
        public void Disconnect() { Observe(); Connected = false; }
        public void PumpEvents() => Observe();
        public void Terminate() { Observe(); Terminated = true; }
        public void Dispose() { Observe(); Disposed = true; }
    }
}
