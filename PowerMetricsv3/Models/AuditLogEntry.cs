using System;

namespace PowerMetricsv3.Models
{
    public class AuditLogEntry
    {
        public int Id { get; set; }
        public DateTime Timestamp { get; set; }
        public string UserLogin { get; set; } = "";
        public string Action { get; set; } = "";
        public string Details { get; set; } = "";
        public string Category { get; set; } = "";
    }
}
