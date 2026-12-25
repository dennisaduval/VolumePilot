namespace PilotCapture.Application.Capture;

/// <summary>The SDK adapter owns native references and runs these calls on its SDK thread.</summary>
public interface ICameraFileTransfer
{
    long ExpectedLength { get; }
    Task DownloadAsync(string temporaryPath, CancellationToken cancellationToken);
    Task AcknowledgeAsync(CancellationToken cancellationToken);
    Task CancelAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Receives a camera file outside the watched folder, verifies it and durably
/// stages it before acknowledgment. Publishes only fully acknowledged files.
/// This does not assign subjects or delete camera originals.
/// </summary>
public sealed class CameraTransferPublisher
{
    public async Task<string> ReceiveAsync(ICameraFileTransfer transfer, string stagingFolder,
        string incomingFolder, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transfer);
        if (transfer.ExpectedLength <= 0) throw new ArgumentException("The camera file size is unavailable.", nameof(transfer));
        var staging = Path.GetFullPath(stagingFolder);
        var incoming = Path.GetFullPath(incomingFolder);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (string.Equals(Path.TrimEndingDirectorySeparator(staging), Path.TrimEndingDirectorySeparator(incoming), comparison)
            || staging.StartsWith(Path.TrimEndingDirectorySeparator(incoming) + Path.DirectorySeparatorChar, comparison))
            throw new ArgumentException("Camera staging must be outside the incoming folder.", nameof(stagingFolder));
        Directory.CreateDirectory(staging);
        Directory.CreateDirectory(incoming);
        var id = Guid.NewGuid().ToString("N");
        var temporary = Path.Combine(staging, id + ".pending");
        var destination = Path.Combine(incoming, id + ".jpg");
        var acknowledged = false;
        try
        {
            await transfer.DownloadAsync(temporary, cancellationToken);
            await using (var stream = new FileStream(temporary, FileMode.Open, FileAccess.ReadWrite, FileShare.None,
                4096, FileOptions.Asynchronous))
            {
                if (stream.Length != transfer.ExpectedLength)
                    throw new InvalidDataException("Camera download is incomplete; the file remains staged for recovery.");
                var header = new byte[3];
                await stream.ReadExactlyAsync(header, cancellationToken);
                if (header[0] != 0xff || header[1] != 0xd8 || header[2] != 0xff)
                    throw new InvalidDataException("This camera intake accepts JPEG files only.");
                await stream.FlushAsync(cancellationToken);
                stream.Flush(flushToDisk: true);
            }
            cancellationToken.ThrowIfCancellationRequested();
            await transfer.AcknowledgeAsync(cancellationToken);
            acknowledged = true;
            // Copy to a hidden, non-JPEG name in the destination filesystem first.
            // The final rename is atomic even when staging is on another volume.
            var publishing = Path.Combine(incoming, id + ".publishing");
            await using (var source = new FileStream(temporary, FileMode.Open, FileAccess.Read, FileShare.Read,
                65536, FileOptions.Asynchronous))
            await using (var output = new FileStream(publishing, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                65536, FileOptions.Asynchronous))
            {
                await source.CopyToAsync(output, CancellationToken.None);
                await output.FlushAsync(CancellationToken.None);
                output.Flush(flushToDisk: true);
            }
            File.Move(publishing, destination, overwrite: false);
            // Keep the durable staged copy until the future receipt/assignment
            // coordinator confirms ingestion; interrupted transfers are never replayed blindly.
            return destination;
        }
        catch
        {
            if (!acknowledged)
            {
                try { await transfer.CancelAsync(CancellationToken.None); }
                catch { /* Preserve the original failure and every staged byte. */ }
            }
            throw;
        }
    }
}
