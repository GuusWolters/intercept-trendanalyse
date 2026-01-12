namespace Core.Reporting;

public static class Translations
{
    private static readonly Dictionary<string, Dictionary<string, string>> _translations = new()
    {
        ["en"] = new()
        {
            ["title"] = "Daily Trends Analysis Report",
            ["generated_on"] = "Generated on",
            ["period"] = "Analysis Period",
            ["to"] = "to",
            ["simple_overview"] = "Simple Overview",
            ["simple_desc"] = "Here is a plain-English explanation of what is happening in your environment.",
            ["exec_summary"] = "Executive Summary",
            ["anomalies"] = "Anomalies Detected",
            ["no_anomalies"] = "No statistical anomalies detected.",
            ["risks"] = "Risks",
            ["correlations"] = "Correlations",
            ["corr_desc"] = "Analysis of potentially related metrics (e.g. Tickets vs Backup Failures).",
            ["corr_logic"] = "- *Logic*: Comparing Ticket Volume spikes with Backup Failures.",
            ["insufficient_data"] = "Insufficient data for correlation analysis.",
            ["legend"] = "Legend",
            ["legend_current"] = "- **Current**: Value on the last day of the analysis period.",
            ["legend_min"] = "- **Min**: Minimum value during the analysis period.",
            ["legend_max"] = "- **Max**: Maximum value during the analysis period.",
            ["legend_avg"] = "- **Avg**: Average (mean) value across the analysis period.",
            ["legend_trend"] = "- **Trend**: Direction calculated using the slope of the entire analysis window.",
            ["col_metric"] = "Metric",
            ["col_current"] = "Current",
            ["col_min"] = "Min",
            ["col_max"] = "Max",
            ["col_avg"] = "Avg",
            ["col_trend"] = "Trend",
            ["col_analysis"] = "Analysis",
            ["action_investigate"] = "Action: Investigate failure logs.",
            
            // Narrative
            ["sec_up"] = "**Security**: Threat levels are rising. Review recent alerts.",
            ["sec_down"] = "**Security**: Threat levels are decreasing. Good trend.",
            ["sec_stable"] = "**Security**: Activity is stable. No big changes in threat levels.",
            
            ["backup_fail"] = "**Backup**: Failures occurred during the period ({0:F1}% min success), although the latest status is healthy. **Consequence**: Intermittent issues detected. Check past job reports.",
            ["backup_past_fail"] = "**Backup**: Past failures detected (min success rate: {0:F1}%). Current status is healthy but monitor closely.",
            ["backup_safe"] = "**Backup**: All backups successful. No issues detected.",
            
            ["advisor_high_up"] = "**Advisor**: High-impact recommendations are increasing ({0:F0} items). **Action**: Review and prioritize.",
            ["advisor_high_stable"] = "**Advisor**: {0:F0} high-impact recommendation(s) pending. Status stable.",
            ["advisor_clean"] = "**Advisor**: No high-impact recommendations. Environment is optimized.",
            
            ["tickets_up"] = "**Tickets**: Volume is increasing (current: {0:F0}). Potential capacity issue.",
            ["tickets_down"] = "**Tickets**: Volume is decreasing (current: {0:F0}). Positive trend.",
            ["tickets_stable"] = "**Tickets**: Volume is stable (current: {0:F0}). Normal operations.",
            
            ["quickreview_good"] = "**Quick Review**: Excellent score ({0:F1}). Environment is healthy.",
            ["quickreview_moderate"] = "**Quick Review**: Moderate score ({0:F1}). Some improvements needed.",
            ["quickreview_poor"] = "**Quick Review**: Low score ({0:F1}). **Action**: Immediate review required."
        },
        ["nl"] = new()
        {
            ["title"] = "Dagelijkse Trendanalyse Rapportage",
            ["generated_on"] = "Gegenereerd op",
            ["period"] = "Analyseperiode",
            ["to"] = "tot",
            ["simple_overview"] = "Eenvoudig Overzicht",
            ["simple_desc"] = "Hier is een uitleg in gewone taal van wat er in uw omgeving gebeurt.",
            ["exec_summary"] = "Managementsamenvatting",
            ["anomalies"] = "Afwijkingen Gedetecteerd",
            ["no_anomalies"] = "Geen statistische afwijkingen gedetecteerd.",
            ["risks"] = "Risico's",
            ["correlations"] = "Correlaties",
            ["corr_desc"] = "Analyse van mogelijk gerelateerde statistieken (bijv. Tickets vs Backup Fouten).",
            ["corr_logic"] = "- *Logica*: Vergelijken van pieken in Ticketvolume met Backup Fouten.",
            ["insufficient_data"] = "Onvoldoende data voor correlatieanalyse.",
            ["legend"] = "Legenda",
            ["legend_current"] = "- **Huidig**: Waarde op de laatste dag van de analyseperiode.",
            ["legend_min"] = "- **Min**: Minimale waarde gedurende de analyseperiode.",
            ["legend_max"] = "- **Max**: Maximale waarde gedurende de analyseperiode.",
            ["legend_avg"] = "- **Gem**: Gemiddelde waarde over de analyseperiode.",
            ["legend_trend"] = "- **Trend**: Richting berekend met de helling van het gehele analysevenster.",
            ["col_metric"] = "Metriek",
            ["col_current"] = "Huidig",
            ["col_min"] = "Min",
            ["col_max"] = "Max",
            ["col_avg"] = "Gem",
            ["col_trend"] = "Trend",
            ["col_analysis"] = "Analyse",
            ["action_investigate"] = "Actie: Onderzoek foutlogs.",

            // Narrative
            ["sec_up"] = "**Beveiliging**: Dreigingsniveaus stijgen. Controleer recente waarschuwingen.",
            ["sec_down"] = "**Beveiliging**: Dreigingsniveaus dalen. Goede trend.",
            ["sec_stable"] = "**Beveiliging**: Activiteit is stabiel. Geen grote wijzigingen in dreigingsniveaus.",
            
            ["backup_fail"] = "**Backup**: Fouten opgetreden tijdens de periode ({0:F1}% min. succes), hoewel de laatste status gezond is. **Gevolg**: Intermitterende problemen gedetecteerd. Controleer eerdere job-rapporten.",
            ["backup_past_fail"] = "**Backup**: Eerdere fouten gedetecteerd (min. succespercentage: {0:F1}%). Huidige status is gezond maar monitor nauwlettend.",
            ["backup_safe"] = "**Backup**: Alle backups succesvol. Geen problemen gedetecteerd.",
            
            ["advisor_high_up"] = "**Advisor**: High-impact aanbevelingen nemen toe ({0:F0} items). **Actie**: Controleren en prioriteren.",
            ["advisor_high_stable"] = "**Advisor**: {0:F0} high-impact aanbeveling(en) in behandeling. Status stabiel.",
            ["advisor_clean"] = "**Advisor**: Geen high-impact aanbevelingen. Omgeving is geoptimaliseerd.",
            
            ["tickets_up"] = "**Tickets**: Volume neemt toe (huidig: {0:F0}). Mogelijk capaciteitsprobleem.",
            ["tickets_down"] = "**Tickets**: Volume neemt af (huidig: {0:F0}). Positieve trend.",
            ["tickets_stable"] = "**Tickets**: Volume is stabiel (huidig: {0:F0}). Normale operaties.",
            
            ["quickreview_good"] = "**Quick Review**: Uitstekende score ({0:F1}). Omgeving is gezond.",
            ["quickreview_moderate"] = "**Quick Review**: Matige score ({0:F1}). Enkele verbeteringen nodig.",
            ["quickreview_poor"] = "**Quick Review**: Lage score ({0:F1}). **Actie**: Directe controle vereist."
        }
    };

    public static Dictionary<string, string> GetTranslations(string language) =>
        _translations.TryGetValue(language, out var trans) ? trans : _translations["en"];
}