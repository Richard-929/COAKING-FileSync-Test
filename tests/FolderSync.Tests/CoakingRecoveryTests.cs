using System.Security.Cryptography;
using FolderSync;

namespace FolderSync.Tests;

/// <summary>
/// COAKING-specific regression tests. These use disposable local directories only:
/// no company SMB share, mapped drive, removable disk, or production path is accessed.
/// </summary>
public sealed class CoakingRecoveryTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(), "coaking-filesync-" + Guid.NewGuid().ToString("N"));

    public CoakingRecoveryTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try { if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true); }
        catch { /* best effort cleanup of disposable test data */ }
    }

    private string Folder(string name)
    {
        string path = Path.Combine(_root, name);
        Directory.CreateDirectory(path);
        return path;
    }

    private static SyncConfig Config(params SyncPair[] pairs) => new()
    {
        Pairs = pairs.ToList(),
        RecycleFolderName = "_Trash",
        RecycleDeletedFiles = true,
        ExcludeFiles = new List<string>(),
        ExcludeFolders = new List<string>(),
    };

    [Fact]
    public async Task Missing_source_folder_never_clears_a_nonempty_mirror_destination()
    {
        string missingSource = Path.Combine(_root, "temporarily-unavailable-source");
        string destination = Folder("destination");
        for (int i = 0; i < 40; i++)
            File.WriteAllText(Path.Combine(destination, $"important-{i:D2}.dat"), $"keep-{i}");

        var config = Config(new SyncPair
        {
            Name = "COAKING missing source safety",
            Left = missingSource,
            Right = destination,
            Direction = SyncDirection.ToRight,
            Mirror = true,
        });

        SyncResult result = await new SyncEngine(config).RunAsync();

        Assert.False(result.Success);
        Assert.Equal(40, Directory.GetFiles(destination, "*.dat").Length);
        Assert.All(Directory.GetFiles(destination, "*.dat"),
            file => Assert.StartsWith("keep-", File.ReadAllText(file)));
        Assert.False(Directory.Exists(Path.Combine(destination, "_Trash")));
    }

    [Fact]
    public async Task One_unavailable_pair_does_not_prevent_an_independent_pair_from_syncing()
    {
        string missingSource = Path.Combine(_root, "offline-source");
        string protectedDestination = Folder("protected-destination");
        File.WriteAllText(Path.Combine(protectedDestination, "keep.txt"), "do-not-delete");

        string availableSource = Folder("available-source");
        string availableDestination = Folder("available-destination");
        File.WriteAllText(Path.Combine(availableSource, "new.txt"), "expected-content");

        var config = Config(
            new SyncPair
            {
                Name = "Unavailable pair",
                Left = missingSource,
                Right = protectedDestination,
                Direction = SyncDirection.ToRight,
                Mirror = true,
            },
            new SyncPair
            {
                Name = "Available pair",
                Left = availableSource,
                Right = availableDestination,
                Direction = SyncDirection.ToRight,
                Mirror = false,
            });

        SyncResult result = await new SyncEngine(config).RunAsync();

        Assert.False(result.Success); // one pair is unavailable, so the overall run must not claim full success
        Assert.Equal("do-not-delete", File.ReadAllText(Path.Combine(protectedDestination, "keep.txt")));
        Assert.Equal("expected-content", File.ReadAllText(Path.Combine(availableDestination, "new.txt")));
    }

    [Fact]
    public async Task Unicode_names_and_large_content_are_copied_without_content_changes()
    {
        string source = Folder("unicode-source");
        string destination = Folder("unicode-destination");
        string name = "客户资料-广州-测试文件.bin";
        byte[] payload = new byte[2 * 1024 * 1024];
        RandomNumberGenerator.Fill(payload);
        string sourceFile = Path.Combine(source, name);
        await File.WriteAllBytesAsync(sourceFile, payload);

        var config = Config(new SyncPair
        {
            Name = "COAKING unicode and large file",
            Left = source,
            Right = destination,
            Direction = SyncDirection.ToRight,
            Mirror = false,
        });

        SyncResult result = await new SyncEngine(config).RunAsync();

        Assert.True(result.Success);
        string destinationFile = Path.Combine(destination, name);
        Assert.True(File.Exists(destinationFile));
        Assert.Equal(SHA256.HashData(payload), SHA256.HashData(await File.ReadAllBytesAsync(destinationFile)));
    }

    [Fact]
    public async Task Repeated_reconciliation_is_idempotent_after_a_missed_change()
    {
        string source = Folder("reconcile-source");
        string destination = Folder("reconcile-destination");
        string path = Path.Combine(source, "changed-after-offline.txt");
        File.WriteAllText(path, "first");
        var config = Config(new SyncPair
        {
            Name = "COAKING reconciliation",
            Left = source,
            Right = destination,
            Direction = SyncDirection.ToRight,
            Mirror = false,
        });

        Assert.True((await new SyncEngine(config).RunAsync()).Success);
        File.WriteAllText(path, "updated while destination was unavailable");

        // The next ordinary run represents startup/scheduled reconciliation after an outage.
        Assert.True((await new SyncEngine(config).RunAsync()).Success);
        Assert.Equal("updated while destination was unavailable",
            File.ReadAllText(Path.Combine(destination, "changed-after-offline.txt")));

        // A further run must not damage or duplicate the reconciled result.
        Assert.True((await new SyncEngine(config).RunAsync()).Success);
        Assert.Equal("updated while destination was unavailable",
            File.ReadAllText(Path.Combine(destination, "changed-after-offline.txt")));
    }
}
