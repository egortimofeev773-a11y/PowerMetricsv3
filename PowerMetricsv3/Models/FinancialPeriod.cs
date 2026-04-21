namespace PowerMetricsv3.Models
{
    /// <summary>
    /// Данные баланса и отчёта о прибылях/убытках за один период (год + месяц).
    /// </summary>
    public class FinancialPeriod
    {
        public string Company { get; set; } = string.Empty;
        public int Year { get; set; }
        public int Month { get; set; }

        // ── Актив ──
        public double CurrentAssets { get; set; }
        public double NonCurrentAssets { get; set; }
        public double Inventories { get; set; }
        public double Receivables { get; set; }
        public double Cash { get; set; }

        // ── Пассив ──
        public double Equity { get; set; }
        public double LongTermLiabilities { get; set; }
        public double ShortTermLiabilities { get; set; }

        // ── Отчёт о прибылях и убытках ──
        public double Revenue { get; set; }
        public double CostOfGoodsSold { get; set; }
        public double OperatingExpenses { get; set; }
        public double NetProfit { get; set; }

        // ── Вычисляемые ──
        public double TotalAssets => CurrentAssets + NonCurrentAssets;
        public double TotalLiabilities => LongTermLiabilities + ShortTermLiabilities;
        public double GrossProfit => Revenue - CostOfGoodsSold;
        public double OperatingProfit => GrossProfit - OperatingExpenses;

        public string PeriodLabel
        {
            get
            {
                var months = new[] { "", "Январь", "Февраль", "Март", "Апрель", "Май", "Июнь",
                    "Июль", "Август", "Сентябрь", "Октябрь", "Ноябрь", "Декабрь" };
                return $"{months[Month]} {Year}";
            }
        }
    }
}
