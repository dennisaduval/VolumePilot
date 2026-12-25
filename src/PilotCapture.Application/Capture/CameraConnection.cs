namespace PilotCapture.Application.Capture;

public sealed record CameraConnectionDevice(string ConnectionId, string Model);

/// <summary>All methods are invoked on one SDK-owning thread. IDs identify this connection, not subjects.</summary>
public interface ICameraConnectionSdk : IDisposable
{
    void Initialize();
    IReadOnlyList<CameraConnectionDevice> Discover();
    void Connect(string connectionId);
    void Disconnect();
    void PumpEvents();
    void Terminate();
}
