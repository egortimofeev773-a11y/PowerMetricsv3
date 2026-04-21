using System;

namespace PowerMetricsv3.Models
{
    public class ReportHistoryEntry
    {
        public int Id { get; set; }
        public DateTime Timestamp { get; set; }
        public string Company { get; set; } = "";
        public string ReportType { get; set; } = "";
        public int ReportTypeIndex { get; set; }
        public string Period { get; set; } = "";
        public string Format { get; set; } = "";
        public string Summary { get; set; } = "";
        public string FilePath { get; set; } = "";
    }
}
