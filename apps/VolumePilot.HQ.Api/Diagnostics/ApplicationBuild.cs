using System.Reflection;

namespace VolumePilot.HQ.Api.Diagnostics;

public sealed record ApplicationBuild(string Version, string BuildId, string Runtime)
{
    public static ApplicationBuild Current { get; } = Create();

    private static ApplicationBuild Create()
    {
        var assembly = typeof(ApplicationBuild).Assembly;
        var info = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion ?? "unknown";
        var parts = info.Split('+', 2);
        return new ApplicationBuild(parts[0], parts.Length == 2 ? parts[1] : "development",
            System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription);
    }
}
