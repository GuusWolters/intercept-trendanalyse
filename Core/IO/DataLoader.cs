using System.Text.RegularExpressions;
using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;
using Microsoft.Extensions.Logging;

namespace Core.IO;

public class DataLoader : IDataLoader
{
    private static readonly Regex DatePattern = new(@"^\d{8}$", RegexOptions.Compiled);
    private readonly ILogger _logger;
    private readonly Dictionary<string, string> _csvSignatures;

    public DataLoader(ILogger<DataLoader> logger)
    {
        _logger = logger;
        _csvSignatures = CsvSignatures.GetSignatures();
    }

    public async Task<List<(DateTime Date, DirectoryInfo Path)>> ScanDateFoldersAsync(string rootDir)
    {
        var rootDirectory = new DirectoryInfo(rootDir);
        if (!rootDirectory.Exists)
        {
            _logger.LogError("Root directory {RootDir} does not exist", rootDir);
            return new List<(DateTime, DirectoryInfo)>();
        }

        var found = new List<(DateTime Date, DirectoryInfo Path)>();

        foreach (var directory in rootDirectory.GetDirectories())
        {
            if (DatePattern.IsMatch(directory.Name))
            {
                if (DateTime.TryParseExact(directory.Name, "yyyyMMdd", 
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                {
                    found.Add((date, directory));
                }
            }
        }

        found.Sort((a, b) => a.Date.CompareTo(b.Date));
        _logger.LogInformation("Found {Count} date folders in {RootDir}", found.Count, rootDir);
        
        return found;
    }

    public FileInfo? FindFileBySignature(DirectoryInfo folder, string signature)
    {
        var pattern = new Regex(signature, RegexOptions.IgnoreCase);
        return folder.GetFiles("*.csv")
            .FirstOrDefault(f => pattern.IsMatch(f.Name));
    }

    private async Task<List<Dictionary<string, object>>?> LoadCsvSafelyAsync(FileInfo path)
    {
        try
        {
            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                BadDataFound = null, // Skip bad lines
                MissingFieldFound = null
            };

            using var reader = new StreamReader(path.FullName);
            using var csv = new CsvReader(reader, config);

            var records = new List<Dictionary<string, object>>();
            await csv.ReadAsync();
            csv.ReadHeader();
            
            var headers = csv.HeaderRecord?.Select(h => h.Trim().ToLowerInvariant()).ToArray();
            if (headers == null) return null;

            while (await csv.ReadAsync())
            {
                var record = new Dictionary<string, object>();
                for (int i = 0; i < headers.Length; i++)
                {
                    record[headers[i]] = csv.GetField(i) ?? string.Empty;
                }
                records.Add(record);
            }

            return records;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load CSV {Path}", path.FullName);
            return null;
        }
    }

    public async Task<Dictionary<string, List<Dictionary<string, object>>>> LoadDailyDataAsync(
        DirectoryInfo dateFolder)
    {
        var data = new Dictionary<string, List<Dictionary<string, object>>>();

        foreach (var (key, signature) in _csvSignatures)
        {
            var file = FindFileBySignature(dateFolder, signature);
            if (file != null)
            {
                var df = await LoadCsvSafelyAsync(file);
                if (df != null)
                {
                    data[key] = df;
                }
            }
        }

        return data;
    }
}