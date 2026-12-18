using Microsoft.Data.Sqlite;

namespace DocDock.Database;

//new records can't have Id
public sealed record NewFileMetadata(
    string FileName,
    string Extension,
    int Year,
    int Month,
    string FileType,
    string? FileTagsJson);

//returned records have defined Id
public sealed record FileMetadata(
    long Id,
    string FileName,
    string Extension,
    int Year,
    int Month,
    string FileType,
    string? FileTagsJson);

public sealed class FileOperations
{
    private readonly string _connectionString;

    public FileOperations(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.GetFullPath(databasePath),
            Mode = SqliteOpenMode.ReadWrite,
            ForeignKeys = true
        }.ToString();
    }

    public async Task<FileMetadata> AddFileAsync(
        NewFileMetadata file,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);

        await using var connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO files (file_name, extension, file_tags, year, month, file_type)
            VALUES ($fileName, $extension, $fileTags, $year, $month, $fileType)
            RETURNING Id
            """;
        AddParameters(command, file.FileName, file.Extension, file.Year, file.Month, file.FileType, file.FileTagsJson);
        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        if (result is not long id)
        {
            throw new InvalidOperationException("Inserting a file did not return an ID.");
        }

        return new FileMetadata(
            id, file.FileName, file.Extension, file.Year, file.Month, file.FileType, file.FileTagsJson);
    }

    public async Task<FileMetadata?> ReadFileAsync(long id, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, file_name, extension, year, month, file_type, file_tags
            FROM files WHERE Id = $id
            """;
        command.Parameters.AddWithValue("$id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        return await reader.ReadAsync(cancellationToken).ConfigureAwait(false) ? ReadFile(reader) : null;
    }

    public async Task<IReadOnlyList<FileMetadata>> ListFileAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, file_name, extension, year, month, file_type, file_tags
            FROM files ORDER BY year DESC, month DESC, file_name COLLATE NOCASE, Id
            """;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var files = new List<FileMetadata>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            files.Add(ReadFile(reader));
        }

        return files;
    }

    public async Task<bool> UpdateFileAsync(
        FileMetadata file,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        await using var connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE files
            SET file_name = $fileName, extension = $extension, file_tags = $fileTags,
                year = $year, month = $month, file_type = $fileType
            WHERE Id = $id
            """;
        AddParameters(command, file.FileName, file.Extension, file.Year, file.Month, file.FileType, file.FileTagsJson);
        command.Parameters.AddWithValue("$id", file.Id);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 1;
    }

    public async Task<bool> DeleteFileAsync(long id, CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM files WHERE Id = $id";
        command.Parameters.AddWithValue("$id", id);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) == 1;
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static void AddParameters(
        SqliteCommand command,
        string fileName,
        string extension,
        int year,
        int month,
        string fileType,
        string? fileTagsJson)
    {
        command.Parameters.AddWithValue("$fileName", (object?)fileName ?? DBNull.Value);
        command.Parameters.AddWithValue("$extension", (object?)extension ?? DBNull.Value);
        command.Parameters.AddWithValue("$fileTags", (object?)fileTagsJson ?? DBNull.Value);
        command.Parameters.AddWithValue("$year", year);
        command.Parameters.AddWithValue("$month", month);
        command.Parameters.AddWithValue("$fileType", (object?)fileType ?? DBNull.Value);
    }

    private static FileMetadata ReadFile(SqliteDataReader reader) => new(
        reader.GetInt64(0),
        reader.GetString(1),
        reader.GetString(2),
        reader.GetInt32(3),
        reader.GetInt32(4),
        reader.GetString(5),
        reader.IsDBNull(6) ? null : reader.GetString(6));
}
