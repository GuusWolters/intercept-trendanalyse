namespace Core.IO;

public static class CsvSignatures
{
    public static Dictionary<string, string> GetSignatures() => new()
    {
        ["security_alerts"] = "SecurityAlerts",
        ["backup_jobs"] = "BackupJobReport",
        ["advisor_score"] = "AdvisorScoreReport",
        ["ticket_stats"] = "TicketStatistics",
        ["qr_recommendations"] = @"QuickReview-.*\.recommendations",
        ["qr_defender"] = @"QuickReview-.*\.defenderRecommendations",
        ["qr_inventory"] = @"QuickReview-.*\.inventory",
        ["qr_impacted"] = @"QuickReview-.*\.impacted",
        ["qr_outofscope"] = @"QuickReview-.*\.outofscope",
        ["qr_advisor"] = @"QuickReview-.*\.advisor"
    };
}