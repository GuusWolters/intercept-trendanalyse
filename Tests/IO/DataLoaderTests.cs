using Core.IO;
using Xunit;
using Microsoft.Extensions.Logging.Abstractions;

namespace Tests.IO;

public class DataLoaderTests
{
    private readonly DataLoader _dataLoader;

    public DataLoaderTests()
    {
        _dataLoader = new DataLoader(NullLogger<DataLoader>.Instance);
    }

    [Fact]
    public async Task ScanDateFolders_ValidFolders_ReturnsCorrectDates()
    {
        // Arrange
        var tmpPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmpPath);
        
        try
        {
            Directory.CreateDirectory(Path.Combine(tmpPath, "20230101"));
            Directory.CreateDirectory(Path.Combine(tmpPath, "20230102"));
            Directory.CreateDirectory(Path.Combine(tmpPath, "invalid"));
            Directory.CreateDirectory(Path.Combine(tmpPath, "20239999")); // Invalid date

            // Act
            var found = await _dataLoader.ScanDateFoldersAsync(tmpPath);

            // Assert
            Assert.Equal(2, found.Count);
            Assert.Contains(found, f => f.Date == new DateTime(2023, 1, 1));
            Assert.Contains(found, f => f.Date == new DateTime(2023, 1, 2));
        }
        finally
        {
            Directory.Delete(tmpPath, true);
        }
    }

    [Fact]
    public void FindFileBySignature_MatchingFile_ReturnsFile()
    {
        // Arrange
        var tmpPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmpPath);
        
        try
        {
            var csvFile = Path.Combine(tmpPath, "Bince-SecurityAlerts-20230101.csv");
            File.WriteAllText(csvFile, "header\ndata");

            var folder = new DirectoryInfo(tmpPath);

            // Act
            var result = _dataLoader.FindFileBySignature(folder, "SecurityAlerts");

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Bince-SecurityAlerts-20230101.csv", result.Name);
        }
        finally
        {
            Directory.Delete(tmpPath, true);
        }
    }

    [Fact]
    public void FindFileBySignature_NoMatch_ReturnsNull()
    {
        // Arrange
        var tmpPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tmpPath);
        
        try
        {
            var folder = new DirectoryInfo(tmpPath);

            // Act
            var result = _dataLoader.FindFileBySignature(folder, "Backup");

            // Assert
            Assert.Null(result);
        }
        finally
        {
            Directory.Delete(tmpPath, true);
        }
    }
}