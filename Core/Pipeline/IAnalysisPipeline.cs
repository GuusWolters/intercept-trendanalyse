using Core.Models;

namespace Core.Pipeline;

public interface IAnalysisPipeline
{
    Task RunPipelineAsync(string companyName, string dataDir, string outDir, AnalysisConfig config);
}
