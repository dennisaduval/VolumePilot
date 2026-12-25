using PilotCapture.Application.Capture;
using Xunit;

namespace PilotCapture.Application.Tests;

public sealed class FolderPreviewSourceTests
{
    [Fact]
    public async Task Existing_and_new_jpegs_are_read_once_after_two_stable_scans_without_changes()
    {
        var root = Path.Combine(Path.GetTempPath(), "pilot-folder-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            byte[] jpeg = [0xff, 0xd8, 0xff, 1, 2, 3];
            var existing = Path.Combine(root, "existing.JPG");
            await File.WriteAllBytesAsync(existing, jpeg, TestContext.Current.CancellationToken);
            var source = new FolderPreviewSource(root);
            Assert.Empty(source.Scan()); Assert.Equal(existing, Assert.Single(source.Scan())); Assert.Empty(source.Scan());
            var next = Path.Combine(root, "new.jpeg");
            await File.WriteAllBytesAsync(next, jpeg, TestContext.Current.CancellationToken);
            Assert.Empty(source.Scan()); Assert.Equal(next, Assert.Single(source.Scan()));
            Assert.Equal(jpeg, await File.ReadAllBytesAsync(existing, TestContext.Current.CancellationToken));
            Assert.Equal(2, Directory.GetFiles(root).Length);
            Assert.Empty(source.Scan());
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void Changing_or_partial_files_wait_until_stable_and_non_jpegs_are_ignored()
    {
        var root = Path.Combine(Path.GetTempPath(), "pilot-folder-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var path = Path.Combine(root, "incoming.jpg");
            File.WriteAllBytes(path, [0xff, 0xd8]);
            File.WriteAllBytes(Path.Combine(root, "ignored.pending"), [0xff, 0xd8, 0xff]);
            File.WriteAllBytes(Path.Combine(root, "invalid.jpg"), [1, 2, 3, 4]);
            var source = new FolderPreviewSource(root);
            Assert.Empty(source.Scan()); Assert.Empty(source.Scan());
            File.WriteAllBytes(path, [0xff, 0xd8, 0xff, 1]);
            Assert.Empty(source.Scan()); Assert.Equal(path, Assert.Single(source.Scan()));
            Assert.Empty(source.Scan());
        }
        finally { Directory.Delete(root, true); }
    }
}
