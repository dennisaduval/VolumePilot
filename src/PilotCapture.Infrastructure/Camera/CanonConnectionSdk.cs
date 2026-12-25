using System.Runtime.InteropServices;
using PilotCapture.Application.Capture;

namespace PilotCapture.Infrastructure.Camera;

/// <summary>Original minimal bindings for EDSDK 13.21.10 connection APIs; no vendor binaries are bundled.</summary>
public sealed class CanonConnectionSdk(string sdkDllPath) : ICameraConnectionSdk
{
    private IntPtr _library, _camera;
    private readonly Dictionary<string, IntPtr> _devices = [];
    private int _thread;
    private bool _initialized;
    private bool _comInitialized;
    [DllImport("ole32.dll")] private static extern int CoInitializeEx(IntPtr reserved, uint mode);
    [DllImport("ole32.dll")] private static extern void CoUninitialize();
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint NoArgs();
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint GetList(out IntPtr list);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint GetCount(IntPtr list, out int count);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint GetChild(IntPtr list, int index, out IntPtr child);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint GetInfo(IntPtr camera, out DeviceInfo info);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint ReferenceCall(IntPtr reference);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    private struct DeviceInfo
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Port;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Model;
        public uint Subtype, Reserved;
    }
    private T Api<T>(string name) where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(_library, name));
    private static void Check(uint code) { if (code != 0) throw new IOException($"Canon SDK error 0x{code:X8}."); }
    private void VerifyThread()
    {
        if (_thread != Environment.CurrentManagedThreadId) throw new InvalidOperationException("Canon SDK called from a different thread.");
    }
    public void Initialize()
    {
        if (!OperatingSystem.IsWindows() || !Environment.Is64BitProcess)
            throw new PlatformNotSupportedException("This Canon SDK adapter requires Windows x64.");
        if (_library != IntPtr.Zero) throw new InvalidOperationException("Canon SDK is already loaded.");
        _thread = Environment.CurrentManagedThreadId;
        Marshal.ThrowExceptionForHR(CoInitializeEx(IntPtr.Zero, 2));
        _comInitialized = true;
        var path = Path.GetFullPath(sdkDllPath);
        if (!Path.IsPathFullyQualified(sdkDllPath) || !File.Exists(path))
            throw new FileNotFoundException("Select the installed Canon EDSDK.dll using its full path.", path);
        _library = NativeLibrary.Load(path);
        Check(Api<NoArgs>("EdsInitializeSDK")());
        _initialized = true;
    }
    public IReadOnlyList<CameraConnectionDevice> Discover()
    {
        VerifyThread();
        if (_camera != IntPtr.Zero) throw new InvalidOperationException("Disconnect before refreshing the camera list.");
        ReleaseDevices();
        Check(Api<GetList>("EdsGetCameraList")(out var list));
        try
        {
            Check(Api<GetCount>("EdsGetChildCount")(list, out var count));
            var result = new List<CameraConnectionDevice>();
            for (var index = 0; index < count; index++)
            {
                Check(Api<GetChild>("EdsGetChildAtIndex")(list, index, out var camera));
                try
                {
                    Check(Api<GetInfo>("EdsGetDeviceInfo")(camera, out var info));
                    var id = Guid.NewGuid().ToString("N");
                    _devices.Add(id, camera);
                    result.Add(new CameraConnectionDevice(id, info.Model));
                }
                catch { Api<ReferenceCall>("EdsRelease")(camera); throw; }
            }
            return result;
        }
        finally { Api<ReferenceCall>("EdsRelease")(list); }
    }
    public void Connect(string connectionId)
    {
        VerifyThread();
        if (_camera != IntPtr.Zero) throw new InvalidOperationException("A Canon session is already open.");
        if (!_devices.TryGetValue(connectionId, out var camera)) throw new ArgumentException("Refresh and select an attached camera.", nameof(connectionId));
        Check(Api<ReferenceCall>("EdsOpenSession")(camera)); _camera = camera;
    }
    public void Disconnect()
    {
        VerifyThread();
        if (_camera == IntPtr.Zero) return;
        Check(Api<ReferenceCall>("EdsCloseSession")(_camera)); _camera = IntPtr.Zero;
    }
    public void PumpEvents() { VerifyThread(); Check(Api<NoArgs>("EdsGetEvent")()); }
    private void ReleaseDevices()
    {
        foreach (var device in _devices.Values) Api<ReferenceCall>("EdsRelease")(device);
        _devices.Clear();
    }
    public void Terminate()
    {
        VerifyThread();
        if (!_initialized) return;
        try { Disconnect(); }
        finally { ReleaseDevices(); Check(Api<NoArgs>("EdsTerminateSDK")()); _initialized = false; }
    }
    public void Dispose()
    {
        VerifyThread();
        try { if (_initialized) Terminate(); }
        finally
        {
            if (_library != IntPtr.Zero) NativeLibrary.Free(_library);
            _library = IntPtr.Zero;
            if (_comInitialized) { CoUninitialize(); _comInitialized = false; }
        }
    }
}
