using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

public sealed class SearchFileTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DocDockDbContext _context;
    private readonly SearchFile _search;

    public SearchFileTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();
        var options = new DbContextOptionsBuilder<DocDockDbContext>()
            .UseSqlite(_connection)
            .Options;
        _context = new DocDockDbContext(options);
        _context.Database.EnsureCreated();
        _search = new SearchFile(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    [Theory]
    [InlineData("document")]
    [InlineData("spreadsheet")]
    [InlineData("script")]
    public async Task SearchAcceptsCurrentFileTypes(string fileType)
    {
        _context.Files.Add(new FileRecord
        {
            FileName = "report",
            Extension = "r",
            Year = 2025,
            Month = 1,
            FileType = fileType
        });
        await _context.SaveChangesAsync();

        var results = await _search.HasTagsAsync(Array.Empty<long>(), fileType: fileType);

        Assert.Single(results);
        Assert.Equal(fileType, results[0].FileType);
    }

    [Fact]
    public async Task SearchRejectsObsoleteTextFileType()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => _search.HasTagsAsync(Array.Empty<long>(), fileType: "text"));
    }

    [Fact]
    public async Task ExtensionSearchUsesDotlessCaseInsensitiveValues()
    {
        _context.Files.Add(new FileRecord
        {
            FileName = "report",
            Extension = "pdf",
            Year = 2025,
            Month = 1,
            FileType = "document"
        });
        await _context.SaveChangesAsync();

        var results = await _search.HasExtentionAsync("PDF");

        Assert.Single(results);
        Assert.Equal("pdf", results[0].Extension);
    }

    [Theory]
    [InlineData("")]
    [InlineData(".pdf")]
    [InlineData("tar.gz")]
    [InlineData("pdf/other")]
    [InlineData("pdf\\other")]
    public async Task ExtensionSearchRejectsInvalidValues(string extension)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _search.HasExtentionAsync(extension));
    }

    [Theory]
    [InlineData("report", ".pdf")]
    [InlineData("../report", "pdf")]
    public async Task ModelRejectsPathsInvalidForTheSchema(string name, string extension)
    {
        _context.Files.Add(new FileRecord
        {
            FileName = name,
            Extension = extension,
            Year = 2025,
            Month = 1,
            FileType = "document"
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => _context.SaveChangesAsync());
    }

    [Fact]
    public async Task ModelRejectsObsoleteFileType()
    {
        _context.Files.Add(new FileRecord
        {
            FileName = "report",
            Extension = "txt",
            Year = 2025,
            Month = 1,
            FileType = "text"
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => _context.SaveChangesAsync());
    }

    [Fact]
    public async Task ModelRejectsCaseInsensitivePathDuplicates()
    {
        _context.Files.Add(new FileRecord
        {
            FileName = "report",
            Extension = "pdf",
            Year = 2025,
            Month = 1,
            FileType = "document"
        });
        await _context.SaveChangesAsync();
        _context.Files.Add(new FileRecord
        {
            FileName = "REPORT",
            Extension = "PDF",
            Year = 2025,
            Month = 1,
            FileType = "document"
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => _context.SaveChangesAsync());
    }
}
