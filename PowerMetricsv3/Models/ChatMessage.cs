using System;

namespace PowerMetricsv3.Models
{
    public class ChatMessage
    {
        public int Id { get; set; }
        public string FromLogin { get; set; } = "";
        public string ToLogin { get; set; } = "";
        public string Text { get; set; } = "";
        public DateTime Timestamp { get; set; }
        public bool IsRead { get; set; }
        public string FilePath { get; set; } = "";
    }
}
