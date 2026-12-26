using System.Security.Cryptography;
using FolderSync;

namespace FolderSync.Tests;

/// <summary>
/// COAKING-specific regression tests. All paths are disposable local temp folders;
/// no company share, mapped drive, or removable production disk is used.
/// </summary>
public sealed class CoakingValidationTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(), "coaking-filesync-" + Guid.NewGuid().ToString("N"));

    public CoakingValidationTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch { }
    }

    private static SyncConfig Config(params SyncPair[] pairs) => new()
    {
        Pairs = pairs.ToList(),
        RecycleFolderName = "_FolderSyncTrash",
        RecycleDeletedFiles = true,
        GuardLargeDeletions = true,
        ExcludeFiles = new List<string>(),
        ExcludeFolders = new List<string>(),
    };

    [Fact]
    public async Task Eight_independent_one_way_pairs_copy_without_cross_contamination()
    {
        var pairs = new List<SyncPair>();
        var expected = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < 8; i++)
        {
            string source = Path.Combine(_root, $"source-{i}");
            string destination = Path.Combine(_root, $"destination-{i}");
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(destination);

            string name = $"客户资料-{i}-报价单.txt";
            string content = $"COAKING job {i} / 客户资料 / {Guid.NewGuid():N}";
            await File.WriteAllTextAsync(Path.Combine(source, name), content);

            pairs.Add(new SyncPair
            {
                Name = $"COAKING-{i + 1:00}",
                Left = source,
                Right = destination,
                Direction = SyncDirection.ToRight,
                Mirror = false,
            });
            expected[$"{i}|{name}"] = content;
        }

        var result = await new SyncEngine(Config(pairs.ToArray())).RunAsync();

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Targets.Select(t => t.Note)));
        Assert.Equal(8, result.Targets.Count);
        Assert.All(result.Targets, target => Assert.True(target.Success, target.Note));

        for (int i = 0; i < 8; i++)
        {
            string name = $"客户资料-{i}-报价单.txt";
            string actual = await File.ReadAllTextAsync(Path.Combine(_root, $"destination-{i}", name));
            Assert.Equal(expected[$"{i}|{name}"], actual);
            Assert.Single(Directory.GetFiles(Path.Combine(_root, $"destination-{i}")));
        }
    }

    [Fact]
    public async Task Missing_source_folder_never_mirrors_an_empty_tree_over_destination()
    {
        string source = Path.Combine(_root, "source-that-will-not-exist");
        string destination = Path.Combine(_root, "destination");
        Directory.CreateDirectory(destination);

        string protectedFile = Path.Combine(destination, "valuable-company-file.txt");
        await File.WriteAllTextAsync(protectedFile, "must remain untouched");

        var pair = new SyncPair
        {
            Name = "Missing source safety",
            Left = source,
            Right = destination,
            Direction = SyncDirection.ToRight,
            Mirror = true,
        };

        var result = await new SyncEngine(Config(pair)).RunAsync();

        Assert.False(result.Success);
        var outcome = Assert.Single(result.Targets);
        Assert.False(outcome.Skipped);
        Assert.False(outcome.Success);
        Assert.Contains("does not exist", outcome.Note, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("must remain untouched", await File.ReadAllTextAsync(protectedFile));
        Assert.False(Directory.Exists(Path.Combine(destination, "_FolderSyncTrash")));
    }

    [Fact]
    public async Task Large_unicode_file_is_copied_with_identical_sha256()
    {
        string source = Path.Combine(_root, "source");
        string destination = Path.Combine(_root, "destination");
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(destination);

        byte[] payload = new byte[16 * 1024 * 1024];
        new Random(20261226).NextBytes(payload);
        string name = "中文目录-客户报价-大文件.bin";
        string sourceFile = Path.Combine(source, name);
        string destinationFile = Path.Combine(destination, name);
        await File.WriteAllBytesAsync(sourceFile, payload);

        var result = await new SyncEngine(Config(new SyncPair
        {
            Name = "Large Unicode File",
            Left = source,
            Right = destination,
            Direction = SyncDirection.ToRight,
            Mirror = false,
        })).RunAsync();

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Targets.Select(t => t.Note)));
        Assert.True(File.Exists(destinationFile));
        Assert.Equal(new FileInfo(sourceFile).Length, new FileInfo(destinationFile).Length);
        byte[] sourceBytes = await File.ReadAllBytesAsync(sourceFile);
        byte[] destinationBytes = await File.ReadAllBytesAsync(destinationFile);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(sourceBytes)),
                     Convert.ToHexString(SHA256.HashData(destinationBytes)));
    }
    [Fact]
    public async Task Robocopy_can_write_to_a_destination_expressed_as_a_volume_guid_path()
    {
        string source = Path.Combine(_root, "volume-guid-source");
        string destination = Path.Combine(_root, "volume-guid-destination");
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(destination);
        await File.WriteAllTextAsync(Path.Combine(source, "volume-guid-check.txt"), "stable volume path");

        string? stableDestination = PathUtil.ToVolumeGuidPath(destination);
        Assert.NotNull(stableDestination);
        Assert.True(PathUtil.IsVolumeGuidPath(stableDestination!));

        var result = await new SyncEngine(Config(new SyncPair
        {
            Name = "Volume GUID destination",
            Left = source,
            Right = stableDestination!,
            Direction = SyncDirection.ToRight,
            Mirror = false,
        })).RunAsync();

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Targets.Select(t => t.Note)));
        Assert.Equal("stable volume path",
            await File.ReadAllTextAsync(Path.Combine(stableDestination!, "volume-guid-check.txt")));
    }

    [Fact]
    public async Task Deleting_a_source_file_does_not_delete_its_backup_copy()
    {
        string source = Path.Combine(_root, "delete-source");
        string destination = Path.Combine(_root, "delete-destination");
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(destination);
        string sourceFile = Path.Combine(source, "keep-in-backup.txt");
        string destinationFile = Path.Combine(destination, "keep-in-backup.txt");
        await File.WriteAllTextAsync(sourceFile, "backup must survive source deletion");

        var config = Config(new SyncPair
        {
            Name = "COAKING additive backup",
            Left = source,
            Right = destination,
            Direction = SyncDirection.ToRight,
            Mirror = false,
        });

        Assert.True((await new SyncEngine(config).RunAsync()).Success);
        File.Delete(sourceFile);
        Assert.True((await new SyncEngine(config).RunAsync()).Success);

        Assert.False(File.Exists(sourceFile));
        Assert.True(File.Exists(destinationFile));
        Assert.Equal("backup must survive source deletion", await File.ReadAllTextAsync(destinationFile));
    }

    [Fact]
    public async Task Renaming_a_source_file_keeps_old_backup_and_copies_new_name()
    {
        string source = Path.Combine(_root, "rename-source");
        string destination = Path.Combine(_root, "rename-destination");
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(destination);
        string oldSource = Path.Combine(source, "old-name.txt");
        string oldBackup = Path.Combine(destination, "old-name.txt");
        string newBackup = Path.Combine(destination, "new-name.txt");
        await File.WriteAllTextAsync(oldSource, "original content");

        var config = Config(new SyncPair
        {
            Name = "COAKING rename backup",
            Left = source,
            Right = destination,
            Direction = SyncDirection.ToRight,
            Mirror = false,
        });

        Assert.True((await new SyncEngine(config).RunAsync()).Success);
        File.Move(oldSource, Path.Combine(source, "new-name.txt"));
        Assert.True((await new SyncEngine(config).RunAsync()).Success);

        Assert.True(File.Exists(oldBackup));
        Assert.True(File.Exists(newBackup));
        Assert.Equal("original content", await File.ReadAllTextAsync(oldBackup));
        Assert.Equal("original content", await File.ReadAllTextAsync(newBackup));
    }

}
