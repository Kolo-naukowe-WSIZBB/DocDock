using DocDock.Database;
using Microsoft.Data.Sqlite;
using Xunit;

namespace DocDock.Database.Tests;

public sealed class FileOperationsTests : IDisposable
{
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.sqlite");
    private readonly FileOperations _operations;

    public FileOperationsTests()
    {
        using var connection = new SqliteConnection($"Data Source={_databasePath};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "migrations", "001_initial_schema.sql"));
        command.ExecuteNonQuery();
        _operations = new FileOperations(_databasePath);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_databasePath);
    }

    [Fact]
    public async Task CreateReadListUpdateAndDeleteMetadata()
    {
        var original = new NewFileMetadata("report", "pdf", 2025, 1, "document", "[1,2]");
        var added = await _operations.AddFileAsync(original);
        Assert.True(added.Id > 0);
        Assert.Equal(added, await _operations.ReadFileAsync(added.Id));
        Assert.Equal(added, Assert.Single(await _operations.ListFileAsync()));

        var updated = added with
        {
            FileName = "revised",
            Extension = "csv",
            Year = 2026,
            Month = 12,
            FileType = "spreadsheet",
            FileTagsJson = null
        };
        Assert.True(await _operations.UpdateFileAsync(updated));
        Assert.Equal(updated, await _operations.ReadFileAsync(added.Id));

        Assert.True(await _operations.DeleteFileAsync(added.Id));
        Assert.Null(await _operations.ReadFileAsync(added.Id));
        Assert.Empty(await _operations.ListFileAsync());
        Assert.False(await _operations.DeleteFileAsync(added.Id));
        Assert.False(await _operations.UpdateFileAsync(updated));
    }

    [Fact]
    public async Task NewFilesReceiveDistinctDatabaseGeneratedIds()
    {
        var first = await _operations.AddFileAsync(new NewFileMetadata("first", "pdf", 2025, 1, "document", null));
        var second = await _operations.AddFileAsync(new NewFileMetadata("second", "pdf", 2025, 1, "document", null));

        Assert.True(first.Id > 0);
        Assert.True(second.Id > 0);
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(first, await _operations.ReadFileAsync(first.Id));
        Assert.Equal(second, await _operations.ReadFileAsync(second.Id));
    }

    [Fact]
    public async Task ConstraintsRejectInvalidDataAndDuplicatePaths()
    {
        var file = new NewFileMetadata("report", "pdf", 2025, 1, "document", "[\"work\"]");
        await _operations.AddFileAsync(file);

        await Assert.ThrowsAsync<SqliteException>(() => _operations.AddFileAsync(file with { FileName = "REPORT" }));
        await Assert.ThrowsAsync<SqliteException>(() => _operations.AddFileAsync(file with { FileName = "other", FileTagsJson = "not json" }));
        await Assert.ThrowsAsync<SqliteException>(() => _operations.AddFileAsync(file with { FileName = "../escape" }));
        Assert.Single(await _operations.ListFileAsync());
    }

    [Fact]
    public async Task FailedUpdateLeavesExistingRecordUnchanged()
    {
        var file = await _operations.AddFileAsync(
            new NewFileMetadata("report", "pdf", 2025, 1, "document", null));
        await Assert.ThrowsAsync<SqliteException>(() =>
            _operations.UpdateFileAsync(file with { Month = 13 }));
        Assert.Equal(file, await _operations.ReadFileAsync(file.Id));
    }

    [Fact]
    public async Task MissingDatabaseDoesNotGetCreated()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.sqlite");
        var operations = new FileOperations(path);

        await Assert.ThrowsAsync<SqliteException>(() => operations.ListFileAsync());
        Assert.False(File.Exists(path));
    }
}
