namespace Core.IO;

public interface IDataLoader
{
    Task<List<(DateTime Date, DirectoryInfo Path)>> ScanDateFoldersAsync(string rootDir);
    Task<Dictionary<string, List<Dictionary<string, object>>>> LoadDailyDataAsync(DirectoryInfo dateFolder);
}