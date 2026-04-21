using PowerMetricsv3.Data;
using PowerMetricsv3.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PowerMetricsv3.Services
{
    /// <summary>
    /// Сервис расчёта финансовых показателей (KPI) на основе данных из БД.
    /// </summary>
    public static class FinancialService
    {
        public const string DefaultCompany = "ООО \"ТехноПром\"";

        // ── Индивидуальные коэффициенты ──────────────────

        public static double CurrentLiquidityRatio(FinancialPeriod p)
            => SafeDiv(p.CurrentAssets, p.ShortTermLiabilities);

        public static double QuickLiquidityRatio(FinancialPeriod p)
            => SafeDiv(p.CurrentAssets - p.Inventories, p.ShortTermLiabilities);

        public static double AbsoluteLiquidityRatio(FinancialPeriod p)
            => SafeDiv(p.Cash, p.ShortTermLiabilities);

        public static double ROA(FinancialPeriod p)
            => SafeDiv(p.NetProfit, p.TotalAssets);

        public static double ROE(FinancialPeriod p)
            => SafeDiv(p.NetProfit, p.Equity);

        public static double ROS(FinancialPeriod p)
            => SafeDiv(p.NetProfit, p.Revenue);

        public static double AutonomyRatio(FinancialPeriod p)
            => SafeDiv(p.Equity, p.TotalAssets);

        public static double FinancialLeverage(FinancialPeriod p)
            => SafeDiv(p.LongTermLiabilities + p.ShortTermLiabilities, p.Equity);

        public static double OwnWorkingCapitalRatio(FinancialPeriod p)
            => SafeDiv(p.Equity - p.NonCurrentAssets, p.CurrentAssets);

        public static double AssetTurnover(FinancialPeriod p)
            => SafeDiv(p.Revenue, p.TotalAssets);

        public static double ReceivablesDays(FinancialPeriod p)
            => p.Revenue > 0 ? (p.Receivables / p.Revenue) * 30.0 : 0;

        public static double SolvencyRatio(FinancialPeriod p)
            => SafeDiv(p.Equity + p.LongTermLiabilities, p.TotalAssets);

        // ── Полный набор KPI за период ───────────────────

        public static List<IndicatorResult> CalculateAll(FinancialPeriod current, FinancialPeriod? previous = null)
        {
            var results = new List<IndicatorResult>();

            results.Add(BuildResult("Коэффициент текущей ликвидности",
                "Оборотные Активы / Кратк. Обяз.",
                CurrentLiquidityRatio(current),
                previous != null ? CurrentLiquidityRatio(previous) : (double?)null,
                normMin: 1.5, normMax: 2.5, format: "F2"));

            results.Add(BuildResult("Коэффициент быстрой ликвидности",
                "(ОА − Запасы) / Кратк. Обяз.",
                QuickLiquidityRatio(current),
                previous != null ? QuickLiquidityRatio(previous) : (double?)null,
                normMin: 0.8, normMax: double.MaxValue, format: "F2"));

            results.Add(BuildResult("Рентабельность активов (ROA)",
                "Чистая Прибыль / Активы",
                ROA(current) * 100,
                previous != null ? ROA(previous) * 100 : (double?)null,
                normMin: 5.0, normMax: double.MaxValue, format: "F1", suffix: "%"));

            results.Add(BuildResult("Рентабельность капитала (ROE)",
                "Чистая Прибыль / Собств. Капитал",
                ROE(current) * 100,
                previous != null ? ROE(previous) * 100 : (double?)null,
                normMin: 10.0, normMax: double.MaxValue, format: "F1", suffix: "%"));

            results.Add(BuildResult("Рентабельность продаж (ROS)",
                "Чистая Прибыль / Выручка",
                ROS(current) * 100,
                previous != null ? ROS(previous) * 100 : (double?)null,
                normMin: 12.0, normMax: double.MaxValue, format: "F1", suffix: "%"));

            results.Add(BuildResult("Коэффициент автономии",
                "Собств. Капитал / Валюта Баланса",
                AutonomyRatio(current),
                previous != null ? AutonomyRatio(previous) : (double?)null,
                normMin: 0.5, normMax: 0.8, format: "F2"));

            results.Add(BuildResult("Финансовый леверидж",
                "Обязательства / Собств. Капитал",
                FinancialLeverage(current),
                previous != null ? FinancialLeverage(previous) : (double?)null,
                normMin: 0, normMax: 1.5, format: "F2", invertDeviation: true));

            results.Add(BuildResult("Обеспеч. собств. средствами",
                "(СК − ВнА) / ОА",
                OwnWorkingCapitalRatio(current),
                previous != null ? OwnWorkingCapitalRatio(previous) : (double?)null,
                normMin: 0.1, normMax: double.MaxValue, format: "F2"));

            results.Add(BuildResult("Оборачиваемость активов",
                "Выручка / Активы",
                AssetTurnover(current),
                previous != null ? AssetTurnover(previous) : (double?)null,
                normMin: 0.5, normMax: double.MaxValue, format: "F2", suffix: "x"));

            results.Add(BuildResult("Оборачиваемость дебиторки",
                "(Дебиторка / Выручка) × 30",
                ReceivablesDays(current),
                previous != null ? ReceivablesDays(previous) : (double?)null,
                normMin: 0, normMax: 30.0, format: "F0", suffix: " дн", invertDeviation: true));

            results.Add(BuildResult("Платёжеспособность",
                "(СК + Долг. Обяз.) / Активы",
                SolvencyRatio(current),
                previous != null ? SolvencyRatio(previous) : (double?)null,
                normMin: 0.7, normMax: double.MaxValue, format: "F2"));

            return results;
        }

        // ── Сводный индекс ───────────────────────────────

        public static double CalculateOverallIndex(List<IndicatorResult> indicators)
        {
            if (indicators.Count == 0) return 0;

            double maxPoints = indicators.Count * 100.0;
            double scored = 0;

            foreach (var ind in indicators)
            {
                scored += ind.Status switch
                {
                    IndicatorStatus.Normal => 100.0,
                    IndicatorStatus.Warning => 55.0,
                    IndicatorStatus.Critical => 15.0,
                    _ => 0
                };
            }

            return Math.Round(scored / maxPoints * 100, 1);
        }

        public static string GetOverallStatus(double index) => index switch
        {
            >= 80 => "Устойчивое состояние",
            >= 60 => "Удовлетворительное",
            >= 40 => "Неустойчивое",
            _ => "Критическое"
        };

        public static string GetRiskLevel(double index) => index switch
        {
            >= 80 => "Низкий",
            >= 60 => "Средний",
            >= 40 => "Повышенный",
            _ => "Высокий"
        };

        // ── Вспомогательные ──────────────────────────────

        private static IndicatorResult BuildResult(string name, string formula,
            double value, double? previousValue,
            double normMin, double normMax,
            string format = "F2", string suffix = "",
            bool invertDeviation = false)
        {
            var r = new IndicatorResult
            {
                Name = name,
                Formula = formula,
                Value = value,
                NormMin = normMin,
                NormMax = normMax
            };

            r.ValueText = value.ToString(format) + suffix;

            // Норма
            if (normMax >= double.MaxValue / 2)
                r.NormText = $"≥ {normMin.ToString(format)}";
            else if (normMin <= 0)
                r.NormText = $"≤ {normMax.ToString(format)}";
            else
                r.NormText = $"{normMin.ToString(format)} – {normMax.ToString(format)}";

            // Отклонение от нормы
            if (value >= normMin && (normMax >= double.MaxValue / 2 || value <= normMax))
            {
                r.Status = IndicatorStatus.Normal;
                r.Deviation = 0;
                r.DeviationText = "0" + suffix;
            }
            else
            {
                double closest = value < normMin ? normMin : normMax;
                r.Deviation = invertDeviation ? closest - value : value - closest;
                r.DeviationText = (r.Deviation >= 0 ? "+" : "") + r.Deviation.ToString(format) + suffix;

                double relDev = closest != 0 ? Math.Abs(value - closest) / closest : 1;
                r.Status = relDev > 0.25 ? IndicatorStatus.Critical : IndicatorStatus.Warning;
            }

            // Изменение vs предыдущий период
            if (previousValue.HasValue && previousValue.Value != 0)
            {
                double change = (value - previousValue.Value) / Math.Abs(previousValue.Value) * 100;
                r.ChangePercent = Math.Round(change, 1);
                r.ChangePercentText = (change >= 0 ? "+" : "") + change.ToString("F1") + "%";
            }

            return r;
        }

        private static double SafeDiv(double a, double b) => b != 0 ? a / b : 0;
    }
}
