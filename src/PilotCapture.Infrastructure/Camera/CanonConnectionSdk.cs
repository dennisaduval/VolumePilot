using System.Runtime.InteropServices;
using PilotCapture.Application.Capture;

namespace PilotCapture.Infrastructure.Camera;

/// <summary>Original minimal bindings for EDSDK 13.21.10 connection APIs; no vendor binaries are bundled.</summary>
public sealed class CanonConnectionSdk(string sdkDllPath) : ICameraConnectionSdk
{
    public string? TestDownloadFolder { get; set; }
    public System.Collections.Concurrent.ConcurrentQueue<string> ReceivedFiles { get; } = new();
    public System.Collections.Concurrent.ConcurrentQueue<string> Notices { get; } = new();
    private ObjectCallback? _objectCallback;
    private StateCallback? _stateCallback;
    private uint _previousSaveTo;
    private bool _restoreSaveTo;
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint ObjectCallback(uint kind, IntPtr item, IntPtr context);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint StateCallback(uint kind, uint parameter, IntPtr context);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint SetObjects(IntPtr camera, uint kind, ObjectCallback callback, IntPtr context);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint SetStates(IntPtr camera, uint kind, StateCallback callback, IntPtr context);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint ReadProperty(IntPtr camera, uint property, int parameter, int size, out uint value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint WriteProperty(IntPtr camera, uint property, int parameter, int size, ref uint value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint SendCommand(IntPtr camera, uint command, int parameter);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint ItemInfo(IntPtr item, out DirectoryInfo info);
    [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi)] private delegate uint CreateStream(string path, uint disposition, uint access, out IntPtr stream);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint Download(IntPtr item, ulong size, IntPtr stream);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate uint SetCapacity(IntPtr camera, Capacity capacity);
    [StructLayout(LayoutKind.Sequential)] private struct Capacity { public int Clusters, SectorSize, Reset; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)] private struct DirectoryInfo
    {
        public ulong Size;
        public int IsFolder;
        public uint Group, Option;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Name;
        public uint Format, CameraTime;
    }
    private IntPtr _library, _camera;
    private readonly Dictionary<string, IntPtr> _devices = [];
    private int _thread;
    private bool _initialized;
    private bool _comInitialized;
    [DllImport("ole32.dll")] private static extern int CoInitializeEx(IntPtr reserved, uint mode);
    [DllImport("ole32.dll")] private static extern void CoUninitialize();
    [DllImport("kernel32.dll", EntryPoint = "LoadLibraryExW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibraryEx(string path, IntPtr file, uint flags);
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
        _library = LoadLibraryEx(path, IntPtr.Zero, 0x1100); // DLL folder and trusted default directories; exclude CWD.
        if (_library == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "Cannot load Canon SDK and its dependencies from the selected folder.");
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
        try
        {
            if (TestDownloadFolder is not null)
            {
                Directory.CreateDirectory(TestDownloadFolder);
                _objectCallback = OnObject;
                _stateCallback = OnState;
                Check(Api<SetObjects>("EdsSetObjectEventHandler")(camera, 0x200, _objectCallback, IntPtr.Zero));
                Check(Api<SetStates>("EdsSetCameraStateEventHandler")(camera, 0x300, _stateCallback, IntPtr.Zero));
                Check(Api<ReadProperty>("EdsGetPropertyData")(camera, 0x0b, 0, 4, out _previousSaveTo));
                _restoreSaveTo = true;
                uint both = 3;
                Check(Api<WriteProperty>("EdsSetPropertyData")(camera, 0x0b, 0, 4, ref both));
                Check(Api<SetCapacity>("EdsSetCapacity")(camera, new Capacity { Clusters = int.MaxValue, SectorSize = 512, Reset = 1 }));
            }
        }
        catch { try { Disconnect(); } catch { } throw; }
    }
    public void Disconnect()
    {
        VerifyThread();
        if (_camera == IntPtr.Zero) return;
        var camera = _camera;
        _camera = IntPtr.Zero;
        if (_restoreSaveTo)
        {
            var code = Api<WriteProperty>("EdsSetPropertyData")(camera, 0x0b, 0, 4, ref _previousSaveTo);
            if (code != 0) Notices.Enqueue($"Could not restore camera save destination: 0x{code:X8}. Check camera settings.");
            _restoreSaveTo = false;
        }
        Check(Api<ReferenceCall>("EdsCloseSession")(camera));
    }
    public void TakeTestPhoto()
    {
        VerifyThread();
        if (_camera == IntPtr.Zero || TestDownloadFolder is null) throw new InvalidOperationException("Connect a test camera first.");
        Check(Api<SendCommand>("EdsSendCommand")(_camera, 0, 0));
    }
    private uint OnState(uint kind, uint parameter, IntPtr context)
    {
        if (kind == 0x301) Notices.Enqueue("Camera disconnected or shut down. Disconnect this session and reconnect to continue.");
        else if (kind == 0x305) Notices.Enqueue($"Camera capture error: 0x{parameter:X8}.");
        return 0;
    }
    private uint OnObject(uint kind, IntPtr item, IntPtr context)
    {
        var acknowledged = false;
        try
        {
            if (kind != 0x208 || item == IntPtr.Zero) return 0;
            Check(Api<ItemInfo>("EdsGetDirectoryItemInfo")(item, out var info));
            if (info.IsFolder != 0 || info.Size == 0 || info.Size > long.MaxValue) throw new InvalidDataException("Unsupported camera item size.");
            var extension = Path.GetExtension(info.Name);
            if (!extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) && !extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Test intake accepts JPEG only. Set the camera to JPEG; RAW files stay on the camera.");
            var folder = TestDownloadFolder ?? throw new InvalidOperationException("No test destination configured.");
            var stem = Path.Combine(folder, Guid.NewGuid().ToString("N"));
            var pending = stem + ".pending";
            Check(Api<CreateStream>("EdsCreateFileStream")(pending, 0, 2, out var stream));
            try { Check(Api<Download>("EdsDownload")(item, info.Size, stream)); }
            finally { Api<ReferenceCall>("EdsRelease")(stream); }
            using (var file = new FileStream(pending, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                if ((ulong)file.Length != info.Size || file.ReadByte() != 0xff || file.ReadByte() != 0xd8 || file.ReadByte() != 0xff)
                    throw new InvalidDataException("Camera JPEG transfer failed size or signature verification.");
                file.Flush(true);
            }
            File.WriteAllText(stem + ".json", System.Text.Json.JsonSerializer.Serialize(new
                { OriginalFileName = info.Name, info.CameraTime, ReceivedUtc = DateTimeOffset.UtcNow, AssignedSubject = (string?)null }));
            Check(Api<ReferenceCall>("EdsDownloadComplete")(item)); acknowledged = true;
            File.Move(pending, stem + ".jpg", false);
            ReceivedFiles.Enqueue(stem + ".jpg");
        }
        catch (Exception exception)
        {
            Notices.Enqueue(exception.Message);
            if (kind == 0x208 && !acknowledged && item != IntPtr.Zero)
                try { Api<ReferenceCall>("EdsDownloadCancel")(item); } catch (Exception cancelError) { Notices.Enqueue(cancelError.Message); }
        }
        finally
        {
            if (item != IntPtr.Zero)
                try { Api<ReferenceCall>("EdsRelease")(item); } catch (Exception releaseError) { Notices.Enqueue(releaseError.Message); }
        }
        return 0;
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
