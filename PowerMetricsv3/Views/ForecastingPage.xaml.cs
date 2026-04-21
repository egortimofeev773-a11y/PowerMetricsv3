using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using MaterialDesignThemes.Wpf;
using PowerMetricsv3.Data;
using PowerMetricsv3.Models;
using PowerMetricsv3.Services;

namespace PowerMetricsv3.Views
{
    public partial class ForecastingPage : Page
    {
        private static readonly Brush GreenBrush  = new SolidColorBrush(Color.FromRgb(16, 185, 129));
        private static readonly Brush YellowBrush = new SolidColorBrush(Color.FromRgb(251, 191, 36));
        private static readonly Brush RedBrush    = new SolidColorBrush(Color.FromRgb(244, 63, 94));
        private static readonly Brush PurpleBrush = new SolidColorBrush(Color.FromRgb(139, 92, 246));
        private static readonly Brush GrayText    = new SolidColorBrush(Color.FromRgb(156, 163, 175));

        private record KpiDef(string Name, Func<FinancialPeriod, double> Calc, string Format, string Suffix);

        private static readonly KpiDef[] Kpis =
        {
            new("Коэфф. текущей ликвидности",   FinancialService.CurrentLiquidityRatio,  "F2", ""),
            new("Коэфф. быстрой ликвидности",   FinancialService.QuickLiquidityRatio,    "F2", ""),
            new("Рентабельность активов (ROA)",  p => FinancialService.ROA(p) * 100,      "F1", "%"),
            new("Рентабельность капитала (ROE)", p => FinancialService.ROE(p) * 100,      "F1", "%"),
            new("Рентабельность продаж (ROS)",   p => FinancialService.ROS(p) * 100,      "F1", "%"),
            new("Коэффициент автономии",         FinancialService.AutonomyRatio,           "F2", ""),
            new("Финансовый леверидж",           FinancialService.FinancialLeverage,        "F2", ""),
            new("Обеспеч. собств. средствами",   FinancialService.OwnWorkingCapitalRatio,  "F2", ""),
            new("Оборачиваемость активов",       FinancialService.AssetTurnover,            "F2", "x"),
            new("Оборачиваемость дебиторки",     FinancialService.ReceivablesDays,          "F0", " дн"),
            new("Платёжеспособность",            FinancialService.SolvencyRatio,            "F2", ""),
        };

        // stored for canvas redraw
        private (List<double> hist, List<double> forecast, List<double> upper, List<double> lower,
                 List<string> histLabels, List<string> forecastLabels) _chartData;

        public ForecastingPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        // ── Initialisation ──────────────────────────────

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            var companies = Database.GetCompanies();
            CbCompany.ItemsSource = companies;
            CbCompany.SelectedIndex = companies.IndexOf(FinancialService.DefaultCompany);
            if (CbCompany.SelectedIndex < 0 && companies.Count > 0) CbCompany.SelectedIndex = 0;

            CbIndicator.ItemsSource = Kpis.Select(k => k.Name).ToList();
            CbIndicator.SelectedIndex = 0;

            CbHorizon.ItemsSource = new[] { "3 месяца", "6 месяцев", "12 месяцев" };
            CbHorizon.SelectedIndex = 0;
        }

        // ── Main action ─────────────────────────────────

        private void BuildForecast_Click(object sender, RoutedEventArgs e)
        {
            if (CbCompany.SelectedItem is not string company) return;
            if (CbIndicator.SelectedIndex < 0) return;

            var kpi = Kpis[CbIndicator.SelectedIndex];
            int horizon = CbHorizon.SelectedIndex switch { 1 => 6, 2 => 12, _ => 3 };

            var periods = Database.GetFinancialPeriods(company);
            if (periods.Count < 2) return;

            // Historical KPI values
            var histValues = periods.Select(p => kpi.Calc(p)).ToList();
            var histLabels = periods.Select(p => $"{p.Month:D2}.{p.Year}").ToList();

            // ── Linear regression ───────────────────────
            int n = histValues.Count;
            double[] xs = Enumerable.Range(0, n).Select(i => (double)i).ToArray();
            double[] ys = histValues.ToArray();

            double xMean = xs.Average();
            double yMean = ys.Average();
            double ssXY = xs.Zip(ys, (x, y) => (x - xMean) * (y - yMean)).Sum();
            double ssXX = xs.Sum(x => (x - xMean) * (x - xMean));
            double slope = ssXX != 0 ? ssXY / ssXX : 0;
            double intercept = yMean - slope * xMean;

            double stdErr = Math.Sqrt(
                xs.Sum(x => { double r = ys[(int)x] - (intercept + slope * x); return r * r; })
                / Math.Max(1, n - 2));

            // ── Forecast extrapolation ──────────────────
            var forecastValues = new List<double>();
            var forecastLabels = new List<string>();
            var forecastUpper  = new List<double>();
            var forecastLower  = new List<double>();

            int curYear = periods.Last().Year;
            int curMonth = periods.Last().Month;

            for (int i = 1; i <= horizon; i++)
            {
                curMonth++;
                if (curMonth > 12) { curMonth = 1; curYear++; }

                double xf = n - 1 + i;
                double predicted = intercept + slope * xf;
                forecastValues.Add(predicted);
                forecastLabels.Add($"{curMonth:D2}.{curYear}");
                forecastUpper.Add(predicted + 1.5 * stdErr);
                forecastLower.Add(predicted - 1.5 * stdErr);
            }

            // ── Chart ───────────────────────────────────
            ChartTitle.Text = kpi.Name;
            ChartSubtitle.Text = $"Прогноз на {horizon} мес. — {company}";
            DrawForecastChart(histValues, forecastValues, forecastUpper, forecastLower, histLabels, forecastLabels);

            // ── Scenario cards ──────────────────────────
            double lastHist     = histValues.Last();
            double baseForecast = forecastValues.Last();
            double optimistic   = baseForecast * 1.15;
            double pessimistic  = baseForecast * 0.85;

            string fmt = kpi.Format;
            string sfx = kpi.Suffix;

            OptimisticValue.Text  = optimistic.ToString(fmt) + sfx;
            OptimisticDelta.Text  = lastHist != 0
                ? $"+{((optimistic / lastHist - 1) * 100):F1}% от текущего" : "";

            BaseValue.Text = baseForecast.ToString(fmt) + sfx;

            PessimisticValue.Text = pessimistic.ToString(fmt) + sfx;
            PessimisticDelta.Text = lastHist != 0
                ? $"{((pessimistic / lastHist - 1) * 100):F1}% от текущего" : "";

            // ── Bottom stats ────────────────────────────
            ExpectedValue.Text = baseForecast.ToString(fmt) + sfx;
            ExpectedSub.Text   = $"через {horizon} мес.";

            double growthPerMonth = lastHist != 0 ? (baseForecast / lastHist - 1) * 100 / horizon : 0;
            GrowthRate.Text       = $"{growthPerMonth:+0.0;-0.0}%";
            GrowthRate.Foreground = growthPerMonth >= 0 ? GreenBrush : RedBrush;

            double cv = lastHist != 0 ? stdErr / Math.Abs(lastHist) : 0;
            string riskText = cv < 0.05 ? "Низкий" : cv < 0.15 ? "Средний" : "Высокий";
            RiskLabel.Text       = riskText;
            RiskLabel.Foreground = cv < 0.05 ? GreenBrush : cv < 0.15 ? YellowBrush : RedBrush;

            PopulateConclusions(histValues, baseForecast, lastHist, growthPerMonth, riskText, horizon);
        }

        // ── Chart drawing ───────────────────────────────

        private void DrawForecastChart(List<double> hist, List<double> forecast,
            List<double> upper, List<double> lower,
            List<string> histLabels, List<string> forecastLabels)
        {
            ForecastCanvas.Children.Clear();
            ForecastCanvas.SizeChanged -= OnCanvasSizeChanged;
            _chartData = (hist, forecast, upper, lower, histLabels, forecastLabels);
            ForecastCanvas.SizeChanged += OnCanvasSizeChanged;

            if (ForecastCanvas.ActualWidth > 0 && ForecastCanvas.ActualHeight > 0)
                RenderChart();
        }

        private void OnCanvasSizeChanged(object sender, SizeChangedEventArgs e) => RenderChart();

        private void RenderChart()
        {
            var (hist, forecast, upper, lower, histLabels, forecastLabels) = _chartData;
            if (hist == null || hist.Count == 0) return;

            ForecastCanvas.Children.Clear();

            double w = ForecastCanvas.ActualWidth;
            double h = ForecastCanvas.ActualHeight;
            if (w < 10 || h < 10) return;

            double padL = 50, padR = 16, padT = 12, padB = 28;
            double plotW = w - padL - padR;
            double plotH = h - padT - padB;

            int total = hist.Count + forecast.Count;
            double allMin = hist.Concat(forecast).Concat(lower).Min();
            double allMax = hist.Concat(forecast).Concat(upper).Max();
            double range = allMax - allMin;
            if (range < 0.001) range = 1;
            allMin -= range * 0.08;
            allMax += range * 0.08;

            double xStep = total > 1 ? plotW / (total - 1) : plotW;
            double XPos(int i) => padL + i * xStep;
            double YPos(double v) => padT + plotH - (v - allMin) / (allMax - allMin) * plotH;

            // Grid lines
            for (int g = 0; g <= 4; g++)
            {
                double gy  = padT + plotH * g / 4.0;
                double val = allMax - (allMax - allMin) * g / 4.0;

                ForecastCanvas.Children.Add(new Line
                {
                    X1 = padL, X2 = w - padR, Y1 = gy, Y2 = gy,
                    Stroke = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)),
                    StrokeThickness = 1
                });

                var lbl = new TextBlock
                {
                    Text = val.ToString("F1"),
                    Foreground = new SolidColorBrush(Color.FromRgb(107, 107, 123)),
                    FontSize = 10
                };
                Canvas.SetLeft(lbl, 2);
                Canvas.SetTop(lbl, gy - 7);
                ForecastCanvas.Children.Add(lbl);
            }

            // Confidence band
            if (forecast.Count > 0)
            {
                var pts = new PointCollection();
                pts.Add(new Point(XPos(hist.Count - 1), YPos(hist.Last())));
                for (int i = 0; i < forecast.Count; i++)
                    pts.Add(new Point(XPos(hist.Count + i), YPos(upper[i])));
                for (int i = forecast.Count - 1; i >= 0; i--)
                    pts.Add(new Point(XPos(hist.Count + i), YPos(lower[i])));
                pts.Add(new Point(XPos(hist.Count - 1), YPos(hist.Last())));

                ForecastCanvas.Children.Add(new Polygon
                {
                    Points = pts,
                    Fill = new SolidColorBrush(Color.FromArgb(25, 139, 92, 246)),
                    StrokeThickness = 0
                });
            }

            // Area under historical line
            if (hist.Count > 1)
            {
                var ap = new PointCollection();
                ap.Add(new Point(XPos(0), YPos(allMin)));
                for (int i = 0; i < hist.Count; i++)
                    ap.Add(new Point(XPos(i), YPos(hist[i])));
                ap.Add(new Point(XPos(hist.Count - 1), YPos(allMin)));

                ForecastCanvas.Children.Add(new Polygon
                {
                    Points = ap,
                    Fill = new LinearGradientBrush(
                        Color.FromArgb(40, 139, 92, 246),
                        Color.FromArgb(0, 139, 92, 246), 90),
                    StrokeThickness = 0
                });
            }

            // Historical line
            if (hist.Count > 1)
            {
                var pl = new Polyline
                {
                    Stroke = PurpleBrush,
                    StrokeThickness = 2.5,
                    StrokeLineJoin = PenLineJoin.Round
                };
                for (int i = 0; i < hist.Count; i++)
                    pl.Points.Add(new Point(XPos(i), YPos(hist[i])));
                ForecastCanvas.Children.Add(pl);
            }

            // Forecast dashed line
            if (forecast.Count > 0)
            {
                var fl = new Polyline
                {
                    Stroke = new SolidColorBrush(Color.FromRgb(167, 139, 250)),
                    StrokeThickness = 2.5,
                    StrokeDashArray = new DoubleCollection { 5, 3 },
                    StrokeLineJoin = PenLineJoin.Round
                };
                fl.Points.Add(new Point(XPos(hist.Count - 1), YPos(hist.Last())));
                for (int i = 0; i < forecast.Count; i++)
                    fl.Points.Add(new Point(XPos(hist.Count + i), YPos(forecast[i])));
                ForecastCanvas.Children.Add(fl);
            }

            // Dots – historical
            for (int i = 0; i < hist.Count; i++)
            {
                var dot = new Ellipse { Width = 6, Height = 6, Fill = PurpleBrush };
                Canvas.SetLeft(dot, XPos(i) - 3);
                Canvas.SetTop(dot, YPos(hist[i]) - 3);
                ForecastCanvas.Children.Add(dot);
            }

            // Dots – forecast
            for (int i = 0; i < forecast.Count; i++)
            {
                var dot = new Ellipse
                {
                    Width = 6, Height = 6,
                    Fill = new SolidColorBrush(Color.FromRgb(167, 139, 250)),
                    Stroke = new SolidColorBrush(Color.FromRgb(15, 14, 26)),
                    StrokeThickness = 1.5
                };
                Canvas.SetLeft(dot, XPos(hist.Count + i) - 3);
                Canvas.SetTop(dot, YPos(forecast[i]) - 3);
                ForecastCanvas.Children.Add(dot);
            }

            // Separator between fact & forecast
            double sepX = XPos(hist.Count - 1) + xStep * 0.5;
            ForecastCanvas.Children.Add(new Line
            {
                X1 = sepX, X2 = sepX, Y1 = padT, Y2 = h - padB,
                Stroke = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                StrokeThickness = 1,
                StrokeDashArray = new DoubleCollection { 3, 3 }
            });

            // X-axis labels
            var allLabels = histLabels.Concat(forecastLabels).ToList();
            int step = Math.Max(1, total / 8);
            for (int i = 0; i < total; i += step)
                AddXLabel(allLabels[i], XPos(i), h - padB + 6, i < hist.Count);

            if (total > 0 && (total - 1) % step != 0)
                AddXLabel(allLabels.Last(), XPos(total - 1), h - padB + 6, false);
        }

        private void AddXLabel(string text, double x, double y, bool isHistorical)
        {
            var lbl = new TextBlock
            {
                Text = text,
                FontSize = 9,
                Foreground = isHistorical
                    ? new SolidColorBrush(Color.FromRgb(107, 107, 123))
                    : new SolidColorBrush(Color.FromRgb(167, 139, 250))
            };
            Canvas.SetLeft(lbl, x - 16);
            Canvas.SetTop(lbl, y);
            ForecastCanvas.Children.Add(lbl);
        }

        // ── Conclusions ─────────────────────────────────

        private void PopulateConclusions(List<double> hist, double baseForecast,
            double lastHist, double growthPerMonth, string risk, int horizon)
        {
            ConclusionsPanel.Children.Clear();

            double change = lastHist != 0 ? (baseForecast / lastHist - 1) * 100 : 0;
            string dir = change >= 0 ? "рост" : "снижение";

            Color trendColor = change >= 0
                ? Color.FromRgb(139, 92, 246)
                : Color.FromRgb(244, 63, 94);
            AddConclusion(PackIconKind.TrendingUp, trendColor,
                $"Ожидаемый {dir}",
                $"{Math.Abs(change):F1}% за {horizon} мес.");

            if (growthPerMonth >= 0)
                AddConclusion(PackIconKind.CheckCircleOutline, Color.FromRgb(16, 185, 129),
                    "Положительная динамика",
                    $"+{growthPerMonth:F1}% в месяц");
            else
                AddConclusion(PackIconKind.AlertCircleOutline, Color.FromRgb(244, 63, 94),
                    "Отрицательная динамика",
                    $"{growthPerMonth:F1}% в месяц");

            Color riskColor = risk == "Низкий"  ? Color.FromRgb(16, 185, 129)
                            : risk == "Средний" ? Color.FromRgb(251, 191, 36)
                            : Color.FromRgb(244, 63, 94);
            AddConclusion(PackIconKind.ShieldAlertOutline, riskColor,
                "Неопределённость",
                $"Уровень: {risk.ToLower()}");

            if (hist.Count >= 3)
            {
                double delta = hist.Last() - hist[hist.Count - 3];
                string trend = delta > 0 ? "восходящий" : delta < 0 ? "нисходящий" : "стабильный";
                AddConclusion(PackIconKind.ChartLineVariant, Color.FromRgb(156, 163, 175),
                    "Тренд 3 периодов",
                    trend[0..1].ToUpper() + trend[1..]);
            }
        }

        private void AddConclusion(PackIconKind iconKind, Color accent, string title, string description)
        {
            var accentBrush = new SolidColorBrush(accent);

            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(22, accent.R, accent.G, accent.B)),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 0, 8),
                BorderBrush = new SolidColorBrush(Color.FromArgb(35, accent.R, accent.G, accent.B)),
                BorderThickness = new Thickness(1)
            };

            var row = new DockPanel { LastChildFill = true };

            // Icon circle
            var iconBorder = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(15),
                Background = new SolidColorBrush(Color.FromArgb(40, accent.R, accent.G, accent.B)),
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 0, 10, 0)
            };
            iconBorder.Child = new PackIcon
            {
                Kind = iconKind,
                Width = 15,
                Height = 15,
                Foreground = accentBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(iconBorder, Dock.Left);
            row.Children.Add(iconBorder);

            // Text
            var textPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            textPanel.Children.Add(new TextBlock
            {
                Text = title,
                Foreground = accentBrush,
                FontWeight = FontWeights.SemiBold,
                FontSize = 12
            });
            textPanel.Children.Add(new TextBlock
            {
                Text = description,
                Foreground = GrayText,
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            });
            row.Children.Add(textPanel);

            card.Child = row;
            ConclusionsPanel.Children.Add(card);
        }
    }
}
