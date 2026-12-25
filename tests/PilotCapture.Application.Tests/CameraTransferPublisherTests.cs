using PilotCapture.Application.Capture;
using Xunit;

namespace PilotCapture.Application.Tests;

public sealed class CameraTransferPublisherTests
{
    [Fact]
    public async Task Staging_inside_the_watched_folder_is_rejected_before_downloading()
    {
        var root = Path.Combine(Path.GetTempPath(), "pilot-camera-" + Guid.NewGuid().ToString("N"));
        var transfer = new Transfer(false, false, root);
        await Assert.ThrowsAsync<ArgumentException>(() => new CameraTransferPublisher().ReceiveAsync(
            transfer, Path.Combine(root, "staging"), root, TestContext.Current.CancellationToken));
        Assert.False(Directory.Exists(root));
        Assert.False(transfer.Acknowledged);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Only_complete_acknowledged_transfers_become_visible(bool incomplete, bool acknowledgmentFails)
    {
        var root = Path.Combine(Path.GetTempPath(), "pilot-camera-" + Guid.NewGuid().ToString("N"));
        try
        {
            var incoming = Path.Combine(root, "incoming");
            var staging = Path.Combine(root, "staging");
            var transfer = new Transfer(incomplete, acknowledgmentFails, incoming);
            var publisher = new CameraTransferPublisher();
            if (incomplete || acknowledgmentFails)
            {
                await Assert.ThrowsAnyAsync<Exception>(() => publisher.ReceiveAsync(transfer, staging, incoming, TestContext.Current.CancellationToken));
                Assert.Empty(Directory.GetFiles(incoming, "*.jpg"));
                Assert.True(transfer.Canceled);
            }
            else
            {
                var path = await publisher.ReceiveAsync(transfer, staging, incoming, TestContext.Current.CancellationToken);
                Assert.True(transfer.Acknowledged);
                Assert.Equal(transfer.Bytes, await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken));
                Assert.False(transfer.Canceled);
            }
            Assert.Single(Directory.GetFiles(staging, "*.pending"));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    private sealed class Transfer(bool incomplete, bool acknowledgmentFails, string incoming) : ICameraFileTransfer
    {
        public byte[] Bytes { get; } = [0xff, 0xd8, 0xff, 0xe0, 1, 2, 3, 4];
        public long ExpectedLength => Bytes.Length;
        public bool Canceled { get; private set; }
        public bool Acknowledged { get; private set; }
        public async Task DownloadAsync(string path, CancellationToken cancellationToken) =>
            await File.WriteAllBytesAsync(path, incomplete ? Bytes[..4] : Bytes, cancellationToken);
        public Task AcknowledgeAsync(CancellationToken cancellationToken)
        {
            Assert.Empty(Directory.GetFiles(incoming, "*.jpg"));
            if (acknowledgmentFails) throw new IOException("Simulated SDK acknowledgment failure");
            Acknowledged = true;
            return Task.CompletedTask;
        }
        public Task CancelAsync(CancellationToken cancellationToken) { Canceled = true; return Task.CompletedTask; }
    }
}
