using System.Globalization;
using System.IO;
using System.Text;
using AiSocDashboard.Models;
using Microsoft.Win32;

namespace AiSocDashboard.Services;

public interface IReportExportService
{
    string? ExportAlertsToCsv(IEnumerable<SecurityAlert> alerts);
    string? ExportReport(GeneratedReportRecord report, IEnumerable<SiemEventRecord> events, IEnumerable<IncidentRecord> incidents);
    string? ExportIncidentReport(IncidentRecord incident);
}

/// <summary>
/// Exports SOC reports and alert queues to standard CSV or dependency-free valid PDF 1.4 documents
/// using native Windows SaveFileDialog.
/// </summary>
public sealed class ReportExportService : IReportExportService
{
    public string? ExportAlertsToCsv(IEnumerable<SecurityAlert> alerts)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export SOC Alerts (CSV)",
            Filter = "CSV File (*.csv)|*.csv",
            FileName = $"soc-alerts-{DateTime.Now:yyyyMMdd-HHmm}.csv"
        };

        if (dialog.ShowDialog() != true) return null;

        var sb = new StringBuilder();
        sb.AppendLine("AlertId,Timestamp,Severity,DetectionType,SourceComponent,SourceIp,DestinationIp,Protocol,RelatedFlowId,VerificationState,Status,IsDemoData");
        foreach (var a in alerts)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(a.AlertId),
                EscapeCsv(a.FullTimestampDisplay),
                EscapeCsv(a.SeverityDisplay),
                EscapeCsv(a.DetectionType),
                EscapeCsv(a.SourceComponentDisplay),
                EscapeCsv(a.SourceIp),
                EscapeCsv(a.DestinationIp),
                EscapeCsv(a.Protocol),
                EscapeCsv(a.RelatedFlowId),
                EscapeCsv(a.VerificationDisplay),
                EscapeCsv(a.StatusDisplay),
                a.IsDemoData.ToString()));
        }

        File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
        return dialog.FileName;
    }

    public string? ExportReport(GeneratedReportRecord report, IEnumerable<SiemEventRecord> events, IEnumerable<IncidentRecord> incidents)
    {
        var isPdf = report.Format == ExportFormat.Pdf;
        var dialog = new SaveFileDialog
        {
            Title = $"Export {report.Title}",
            Filter = isPdf ? "PDF Document (*.pdf)|*.pdf" : "CSV File (*.csv)|*.csv",
            FileName = $"{SanitizeFileName(report.ReportId)}.{(isPdf ? "pdf" : "csv")}"
        };

        if (dialog.ShowDialog() != true) return null;

        if (!isPdf)
        {
            var sb = new StringBuilder();
            sb.AppendLine("EventId,Timestamp,SourceComponent,EventType,Severity,SourceIp,DestinationIp,RelatedFlowId,RelatedIncidentId,Summary,IsDemoData");
            foreach (var e in events)
            {
                sb.AppendLine(string.Join(",",
                    EscapeCsv(e.EventId),
                    EscapeCsv(e.TimeDisplay),
                    EscapeCsv(e.SourceComponent),
                    EscapeCsv(e.EventType),
                    EscapeCsv(e.SeverityDisplay),
                    EscapeCsv(e.SourceIp),
                    EscapeCsv(e.DestinationIp),
                    EscapeCsv(e.RelatedFlowId ?? "Not Available"),
                    EscapeCsv(e.RelatedIncidentDisplay),
                    EscapeCsv(e.Summary),
                    e.IsDemoData.ToString()));
            }
            File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
            return dialog.FileName;
        }

        var lines = new List<string>
        {
            "AI-POWERED SOC WINDOWS DESKTOP DASHBOARD",
            $"Report Title: {report.Title}",
            $"Report ID: {report.ReportId} | Range: {report.DateRange}",
            $"Generated At: {report.GeneratedAtDisplay}",
            report.IsDemoData ? "DATA NOTICE: DEMO / MOCK DATA (Not Live Production Telemetry)" : "DATA SOURCE: Live SOC Backend",
            "------------------------------------------------------------------------",
            $"Summary: {report.Summary}",
            "",
            "INCIDENTS OVERVIEW:"
        };

        foreach (var inc in incidents.Take(10))
        {
            lines.Add($"  * {inc.IncidentId} [{inc.SeverityDisplay}] ({inc.StatusDisplay}) - {inc.Title}");
            lines.Add($"    Detected By: {inc.DetectedBy} | AI Confidence: {inc.AiConfidenceDisplay} | Anomaly Score: {inc.AiAnomalyScoreDisplay}");
        }

        lines.Add("");
        lines.Add("RECENT SIEM EVENTS:");
        foreach (var ev in events.Take(12))
        {
            lines.Add($"  * {ev.TimeDisplay} | {ev.SeverityDisplay} | {ev.EventType} | {ev.SourceIp} -> {ev.DestinationIp}");
        }

        WriteSimplePdf(dialog.FileName, lines);
        return dialog.FileName;
    }

    public string? ExportIncidentReport(IncidentRecord incident)
    {
        var dialog = new SaveFileDialog
        {
            Title = $"Export Incident Report — {incident.IncidentId}",
            Filter = "PDF Document (*.pdf)|*.pdf|Text Report (*.txt)|*.txt",
            FileName = $"{SanitizeFileName(incident.IncidentId)}-report.pdf"
        };

        if (dialog.ShowDialog() != true) return null;

        var lines = new List<string>
        {
            "AI-POWERED SOC — INCIDENT INVESTIGATION REPORT",
            $"Incident ID: {incident.IncidentId}",
            $"Title: {incident.Title}",
            $"Severity: {incident.SeverityDisplay} | Status: {incident.StatusDisplay}",
            $"Verification State: {incident.VerificationState}",
            $"Detected By: {incident.DetectedBy}",
            $"Affected Hosts: {incident.AffectedHostsDisplay}",
            $"First Seen: {incident.FirstSeenDisplay} | Last Seen: {incident.LastSeenDisplay}",
            $"AI Confidence: {incident.AiConfidenceDisplay} | AI Anomaly Score: {incident.AiAnomalyScoreDisplay}",
            incident.IsDemoData ? "DATA NOTICE: DEMO / MOCK DATA" : "DATA SOURCE: Live Backend",
            "------------------------------------------------------------------------",
            "SUMMARY:",
            incident.Summary,
            "",
            "EVENT TIMELINE:"
        };

        foreach (var ev in incident.Timeline)
            lines.Add($"  [{ev.TimeDisplay}] {ev.Title} ({ev.Source}) - {ev.Description}");

        lines.Add("");
        lines.Add("ANALYST NOTES:");
        if (incident.Notes.Count == 0)
            lines.Add("  Not Available");
        else
            foreach (var note in incident.Notes)
                lines.Add($"  [{note.CreatedAtDisplay}] {note.Author}: {note.Content}");

        if (dialog.FileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            File.WriteAllText(dialog.FileName, string.Join(Environment.NewLine, lines), Encoding.UTF8);
        else
            WriteSimplePdf(dialog.FileName, lines);

        return dialog.FileName;
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Where(c => !invalid.Contains(c) && c != '#').ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "soc-report" : cleaned;
    }

    /// <summary>
    /// Writes a minimal, standards-compliant single-page PDF 1.4 file with Helvetica typography.
    /// </summary>
    private static void WriteSimplePdf(string path, IEnumerable<string> lines)
    {
        var contentBuilder = new StringBuilder();
        contentBuilder.AppendLine("BT");
        contentBuilder.AppendLine("/F1 10 Tf");
        contentBuilder.AppendLine("42 750 Td");
        contentBuilder.AppendLine("14 TL");

        foreach (var rawLine in lines.Take(48))
        {
            var safe = EscapePdfText(rawLine.Length > 105 ? rawLine[..102] + "..." : rawLine);
            contentBuilder.AppendLine($"({safe}) Tj T*");
        }

        contentBuilder.AppendLine("ET");
        var streamBytes = Encoding.ASCII.GetBytes(contentBuilder.ToString());

        using var ms = new MemoryStream();
        using var writer = new StreamWriter(ms, Encoding.ASCII, leaveOpen: true);

        writer.Write("%PDF-1.4\n");
        writer.Flush();

        var offsets = new List<long> { 0 };

        void WriteObj(int id, string body)
        {
            offsets.Add(ms.Position);
            writer.Write($"{id} 0 obj\n{body}\nendobj\n");
            writer.Flush();
        }

        WriteObj(1, "<< /Type /Catalog /Pages 2 0 R >>");
        WriteObj(2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        WriteObj(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>");
        WriteObj(4, $"<< /Length {streamBytes.Length} >>\nstream\n{Encoding.ASCII.GetString(streamBytes)}endstream");
        WriteObj(5, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");

        var xrefPos = ms.Position;
        writer.Write($"xref\n0 {offsets.Count}\n");
        writer.Write("0000000000 65535 f \n");
        for (var i = 1; i < offsets.Count; i++)
        {
            writer.Write(string.Format(CultureInfo.InvariantCulture, "{0:D10} 00000 n \n", offsets[i]));
        }

        writer.Write($"trailer\n<< /Size {offsets.Count} /Root 1 0 R >>\nstartxref\n{xrefPos}\n%%EOF\n");
        writer.Flush();

        File.WriteAllBytes(path, ms.ToArray());
    }

    private static string EscapePdfText(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (ch is '(' or ')' or '\\')
                sb.Append('\\').Append(ch);
            else if (ch >= 32 && ch <= 126)
                sb.Append(ch);
            else
                sb.Append(' ');
        }
        return sb.ToString();
    }
}
