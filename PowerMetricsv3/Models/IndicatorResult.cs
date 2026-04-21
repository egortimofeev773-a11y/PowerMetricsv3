namespace PowerMetricsv3.Models
{
    public enum IndicatorStatus
    {
        Normal,
        Warning,
        Critical,
        NoData
    }

    /// <summary>
    /// Результат расчёта одного финансового показателя.
    /// </summary>
    public class IndicatorResult
    {
        public string Name { get; set; } = string.Empty;
        public string Formula { get; set; } = string.Empty;

        public double Value { get; set; }
        public string ValueText { get; set; } = "—";

        public string NormText { get; set; } = "";
        public double NormMin { get; set; }
        public double NormMax { get; set; }

        public double Deviation { get; set; }
        public string DeviationText { get; set; } = "";

        public double ChangePercent { get; set; }
        public string ChangePercentText { get; set; } = "";

        public IndicatorStatus Status { get; set; } = IndicatorStatus.NoData;

        public string StatusText => Status switch
        {
            IndicatorStatus.Normal => "В норме",
            IndicatorStatus.Warning => "Внимание",
            IndicatorStatus.Critical => "Ниже нормы",
            _ => "Нет данных"
        };

        public string StatusColor => Status switch
        {
            IndicatorStatus.Normal => "#10B981",
            IndicatorStatus.Warning => "#D3A417",
            IndicatorStatus.Critical => "#FF6B6B",
            _ => "#9CA3AF"
        };
    }
}
