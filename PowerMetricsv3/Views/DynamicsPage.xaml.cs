using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using PowerMetricsv3.Data;
using PowerMetricsv3.Models;
using PowerMetricsv3.Services;

namespace PowerMetricsv3.Views
{
    public partial class DynamicsPage : Page
    {
        private static readonly string[] MonthShort =
            { "ЯНВ", "ФЕВ", "МАР", "АПР", "МАЙ", "ИЮН", "ИЮЛ", "АВГ", "СЕН", "ОКТ", "НОЯ", "ДЕК" };

        private static readonly (string Name, Func<FinancialPeriod, double> Calc,
            double NormMin, double NormMax, string Fmt, string Suf)[] Kpis =
        [
            ("Текущая ликвидность",    p => FinancialService.CurrentLiquidityRatio(p),   1.5, 2.5,             "F2", ""),
            ("Быстрая ликвидность",    p => FinancialService.QuickLiquidityRatio(p),     0.8, double.MaxValue, "F2", ""),
            ("ROA",                    p => FinancialService.ROA(p) * 100,               5,   double.MaxValue, "F1", "%"),
            ("ROE",                    p => FinancialService.ROE(p) * 100,               10,  double.MaxValue, "F1", "%"),
            ("ROS",                    p => FinancialService.ROS(p) * 100,               12,  double.MaxValue, "F1", "%"),
            ("Автономия",              p => FinancialService.AutonomyRatio(p),           0.5, 0.8,             "F2", ""),
            ("Фин. леверидж",          p => FinancialService.FinancialLeverage(p),       0,   1.5,             "F2", ""),
            ("Обеспеч. собств. ср.",   p => FinancialService.OwnWorkingCapitalRatio(p),  0.1, double.MaxValue, "F2", ""),
            ("Оборач. активов",        p => FinancialService.AssetTurnover(p),           0.5, double.MaxValue, "F2", "x"),
            ("Оборач. дебиторки",      p => FinancialService.ReceivablesDays(p),         0,   30,              "F0", " дн"),
            ("Платёжеспособность",     p => FinancialService.SolvencyRatio(p),           0.7, double.MaxValue, "F2", ""),
        ];

        private static readonly Brush PrimaryBrush = new SolidColorBrush(Color.FromRgb(91, 140, 246));
        private static readonly Brush GreenBrush = new SolidColorBrush(Color.FromRgb(16, 185, 129));
        private static readonly Brush RedBrush = new SolidColorBrush(Color.FromRgb(244, 63, 94));
        private static readonly Brush PinkBrush = new SolidColorBrush(Color.FromRgb(244, 114, 182));
        private static readonly Brush GridLineBrush = new SolidColorBrush(Color.FromRgb(56, 38, 58));
        private static readonly Brush LabelBrush = new SolidColorBrush(Color.FromRgb(107, 107, 123));
        private static readonly Brush GrayText = new SolidColorBrush(Color.FromRgb(156, 163, 175));

        public DynamicsPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            var companies = Database.GetCompanies();
            CbCompany.ItemsSource = companies;
            int idx = companies.IndexOf(FinancialService.DefaultCompany);
            CbCompany.SelectedIndex = idx >= 0 ? idx : 0;

            CbPeriod.ItemsSource = new[] { "Все (12 мес.)", "Последние 6 мес.", "Последние 3 мес." };
            CbPeriod.SelectedIndex = 0;

            CbIndicator.ItemsSource = Kpis.Select(k => k.Name).ToList();
            CbIndicator.SelectedIndex = 0;

            Recalculate();
        }

        private void ShowDynamics_Click(object sender, RoutedEventArgs e) => Recalculate();

        private void Recalculate()
        {
            string? company = CbCompany.SelectedItem as string;
            if (string.IsNullOrEmpty(company)) return;

            var allPeriods = Database.GetFinancialPeriods(company);
            if (allPeriods.Count == 0) return;

            int take = CbPeriod.SelectedIndex switch { 1 => 6, 2 => 3, _ => 12 };
            var periods = allPeriods.TakeLast(Math.Min(take, allPeriods.Count)).ToList();

            int ki = CbIndicator.SelectedIndex;
            if (ki < 0 || ki >= Kpis.Length) ki = 0;
            var kpi = Kpis[ki];

            var values = periods.Select(p => kpi.Calc(p)).ToList();
            var labels = periods.Select(p => MonthShort[p.Month - 1]).ToList();

            UpdateInfoCards(values, labels, kpi);
            DrawLineChart(values, labels);
            DrawAreaChart(values, labels);
            DrawComparisonChart(periods, values, labels, kpi);
            DrawBars(values, labels);
            PopulateTable(periods, values, kpi);
        }

        // ── Info Cards ───────────────────────────────────────

        private void UpdateInfoCards(List<double> values, List<string> labels,
            (string Name, Func<FinancialPeriod, double> Calc, double NormMin, double NormMax, string Fmt, string Suf) kpi)
        {
            double first = values[0], last = values[^1];
            double pct = Math.Abs(first) > 0.0001 ? (last - first) / Math.Abs(first) * 100 : 0;

            TrendValue.Text = pct > 1 ? "Рост" : pct < -1 ? "Снижение" : "Стабильно";
            TrendChange.Text = $"{(pct >= 0 ? "+" : "")}{pct:F1}% за период";
            TrendChange.Foreground = pct >= 0 ? GreenBrush : RedBrush;

            double worstDrop = 0; int worstIdx = -1;
            for (int i = 1; i < values.Count; i++)
            {
                double d = values[i] - values[i - 1];
                if (d < worstDrop) { worstDrop = d; worstIdx = i; }
            }
            if (worstIdx >= 0)
            {
                WarningValue.Text = $"Снижение в {labels[worstIdx]}";
                WarningChange.Text = $"{worstDrop.ToString(kpi.Fmt, CultureInfo.CurrentCulture)}{kpi.Suf}";
            }
            else
            {
                WarningValue.Text = "Нет проблем";
                WarningChange.Text = "Все периоды стабильны";
            }

            double avg = values.Average();
            AvgValue.Text = avg.ToString(kpi.Fmt) + kpi.Suf;
            bool inNorm = avg >= kpi.NormMin && (kpi.NormMax >= double.MaxValue / 2 || avg <= kpi.NormMax);
            AvgSubtext.Text = inNorm ? "В пределах нормы" : "Отклонение от нормы";
        }

        // ── Line Chart ──────────────────────────────────────

        private void DrawLineChart(List<double> values, List<string> labels)
        {
            LineChartCanvas.Children.Clear();
            if (values.Count < 2) return;

            const double cw = 520, ch = 140, mx = 25, mt = 10, mb = 25;
            double pw = cw - 2 * mx, ph = ch - mt - mb;
            Span(values, out double vMin, out double vMax);

            AddGridLines(LineChartCanvas, cw, mt, ph, 3);

            var pts = BuildPoints(values, mx, mt, pw, ph, vMin, vMax);
            string data = PointsToPath(pts);

            LineChartCanvas.Children.Add(new Path
            {
                Stroke = PrimaryBrush, StrokeThickness = 10, Opacity = 0.12,
                StrokeLineJoin = PenLineJoin.Round, Data = Geometry.Parse(data),
                Effect = new BlurEffect { Radius = 6 }
            });
            LineChartCanvas.Children.Add(new Path
            {
                Stroke = PrimaryBrush, StrokeThickness = 2.2, Opacity = 0.98,
                StrokeLineJoin = PenLineJoin.Round, Data = Geometry.Parse(data)
            });

            foreach (var p in pts) AddDot(LineChartCanvas, p, PrimaryBrush);
            AddLabels(LineChartCanvas, pts, labels, ch - mb + 4);
        }

        // ── Area Chart ──────────────────────────────────────

        private void DrawAreaChart(List<double> values, List<string> labels)
        {
            AreaChartCanvas.Children.Clear();
            if (values.Count < 2) return;

            const double cw = 520, ch = 140, mx = 25, mt = 10, mb = 25;
            double pw = cw - 2 * mx, ph = ch - mt - mb;
            Span(values, out double vMin, out double vMax);

            AddGridLines(AreaChartCanvas, cw, mt, ph, 3);

            var pts = BuildPoints(values, mx, mt, pw, ph, vMin, vMax);
            string line = PointsToPath(pts);
            double bottom = ch - mb;

            var sb = new StringBuilder(line);
            sb.Append(F($" L{pts[^1].X},{bottom} L{pts[0].X},{bottom} Z"));

            AreaChartCanvas.Children.Add(new Path
            {
                Stroke = PrimaryBrush, Fill = PrimaryBrush, Opacity = 0.12,
                StrokeThickness = 2, Data = Geometry.Parse(sb.ToString())
            });
            AreaChartCanvas.Children.Add(new Path
            {
                Stroke = PrimaryBrush, StrokeThickness = 2, Opacity = 0.95,
                StrokeLineJoin = PenLineJoin.Round, Data = Geometry.Parse(line)
            });

            foreach (var p in pts) AddDot(AreaChartCanvas, p, PrimaryBrush);
            AddLabels(AreaChartCanvas, pts, labels, ch - mb + 4);
        }

        // ── Comparison Chart ────────────────────────────────

        private void DrawComparisonChart(List<FinancialPeriod> periods, List<double> values,
            List<string> labels,
            (string Name, Func<FinancialPeriod, double> Calc, double NormMin, double NormMax, string Fmt, string Suf) kpi)
        {
            ComparisonCanvas.Children.Clear();
            if (values.Count < 2) return;

            double cw = ComparisonCanvas.ActualWidth > 0 ? ComparisonCanvas.ActualWidth : 540;
            double ch = 140;
            double mx = 40, mt = 5, mb = 30;
            double pw = cw - 2 * mx, ph = ch - mt - mb;

            double normVal = kpi.NormMin;
            var allVals = values.Concat(new[] { normVal }).ToList();
            Span(allVals, out double vMin, out double vMax);

            var pts = BuildPoints(values, mx, mt, pw, ph, vMin, vMax);
            string mainPath = PointsToPath(pts);

            double normY = mt + ph - (normVal - vMin) / (vMax - vMin) * ph;
            string normPath = F($"M{mx},{normY} L{cw - mx},{normY}");

            ComparisonCanvas.Children.Add(new Path
            {
                Stroke = new SolidColorBrush(Color.FromRgb(124, 58, 237)),
                StrokeThickness = 2, StrokeDashArray = new DoubleCollection(new[] { 4.0, 4.0 }),
                Data = Geometry.Parse(normPath)
            });
            ComparisonCanvas.Children.Add(new Path
            {
                Stroke = PrimaryBrush, StrokeThickness = 2,
                StrokeLineJoin = PenLineJoin.Round, Data = Geometry.Parse(mainPath)
            });

            var legend = new StackPanel { Orientation = Orientation.Horizontal };
            legend.Children.Add(MakeLegendItem(PrimaryBrush, "Факт"));
            legend.Children.Add(MakeLegendItem(new SolidColorBrush(Color.FromRgb(244, 114, 182)), "Норма"));
            Canvas.SetLeft(legend, 6);
            Canvas.SetTop(legend, ch - 20);
            ComparisonCanvas.Children.Add(legend);
        }

        private static StackPanel MakeLegendItem(Brush color, string text)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 12, 0) };
            sp.Children.Add(new Ellipse { Width = 8, Height = 8, Fill = color, Margin = new Thickness(0, 0, 6, 0) });
            sp.Children.Add(new TextBlock { Text = text, Foreground = GrayText });
            return sp;
        }

        // ── Bars Chart ──────────────────────────────────────

        private void DrawBars(List<double> values, List<string> labels)
        {
            BarsGrid.ColumnDefinitions.Clear();
            BarsGrid.Children.Clear();
            BarsLabelsGrid.ColumnDefinitions.Clear();
            BarsLabelsGrid.Children.Clear();

            if (values.Count < 2) return;

            var changes = new List<double>();
            for (int i = 1; i < values.Count; i++)
            {
                double prev = values[i - 1];
                changes.Add(Math.Abs(prev) > 0.0001 ? (values[i] - prev) / Math.Abs(prev) * 100 : 0);
            }

            double maxAbs = changes.Max(v => Math.Abs(v));
            if (maxAbs < 0.01) maxAbs = 1;

            for (int i = 0; i < changes.Count; i++)
            {
                BarsGrid.ColumnDefinitions.Add(new ColumnDefinition());
                BarsLabelsGrid.ColumnDefinitions.Add(new ColumnDefinition());

                double h = Math.Abs(changes[i]) / maxAbs * 128;
                string hex = changes[i] >= 0 ? "#0F6C5F" : "#8E2F40";

                var bar = new Border
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Height = Math.Max(h, 4),
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)),
                    CornerRadius = new CornerRadius(8),
                    Margin = new Thickness(6, 0, 6, 0),
                    MinWidth = 24
                };
                Grid.SetColumn(bar, i);
                BarsGrid.Children.Add(bar);

                var lbl = new TextBlock
                {
                    Text = labels[i + 1],
                    Foreground = LabelBrush, FontSize = 11,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Grid.SetColumn(lbl, i);
                BarsLabelsGrid.Children.Add(lbl);
            }
        }

        // ── Table ───────────────────────────────────────────

        private void PopulateTable(List<FinancialPeriod> periods, List<double> values,
            (string Name, Func<FinancialPeriod, double> Calc, double NormMin, double NormMax, string Fmt, string Suf) kpi)
        {
            TableRowsPanel.Children.Clear();

            for (int i = periods.Count - 1; i >= 0; i--)
            {
                double change = i > 0 ? values[i] - values[i - 1] : 0;
                string monthYear = new DateTime(periods[i].Year, periods[i].Month, 1)
                    .ToString("MMMM yyyy", new CultureInfo("ru-RU"));
                monthYear = char.ToUpper(monthYear[0]) + monthYear[1..];

                bool inNorm = values[i] >= kpi.NormMin && (kpi.NormMax >= double.MaxValue / 2 || values[i] <= kpi.NormMax);

                bool isLast = i == 0;
                var row = CreateTableRow(monthYear,
                    values[i].ToString(kpi.Fmt) + kpi.Suf,
                    change, inNorm, isLast);
                TableRowsPanel.Children.Add(row);
            }
        }

        private static Border CreateTableRow(string period, string value, double change, bool inNorm, bool isLast)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Add(grid, 0, new TextBlock { Text = period, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center });
            Add(grid, 1, new TextBlock { Text = value, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center });

            string changeText = change >= 0 ? $"+{change:F2}" : $"{change:F2}";
            Brush changeBr = change >= 0 ? GreenBrush : RedBrush;
            Add(grid, 2, new TextBlock { Text = changeText, Foreground = changeBr, VerticalAlignment = VerticalAlignment.Center });

            string statusText = inNorm ? "НОРМА" : "ВНИМАНИЕ";
            string bgHex = inNorm ? "#0F2F27" : "#2E1220";
            string fgHex = inNorm ? "#10B981" : "#F43F5E";

            var tag = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bgHex)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(6),
                HorizontalAlignment = HorizontalAlignment.Left,
                Child = new TextBlock { Text = statusText, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(fgHex)), FontSize = 11 }
            };
            Grid.SetColumn(tag, 3);
            grid.Children.Add(tag);

            return new Border
            {
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#141217")),
                BorderThickness = isLast ? new Thickness(0) : new Thickness(0, 0, 0, 1),
                Padding = new Thickness(14),
                CornerRadius = isLast ? new CornerRadius(0, 0, 12, 12) : new CornerRadius(0),
                Child = grid
            };
        }

        private static void Add(Grid g, int col, UIElement el)
        {
            Grid.SetColumn(el, col);
            g.Children.Add(el);
        }

        // ── Chart helpers ───────────────────────────────────

        private static void Span(IEnumerable<double> vals, out double vMin, out double vMax)
        {
            vMin = vals.Min(); vMax = vals.Max();
            double margin = (vMax - vMin) * 0.12;
            if (margin < 0.001) margin = Math.Max(Math.Abs(vMax) * 0.1, 1);
            vMin -= margin; vMax += margin;
        }

        private static List<Point> BuildPoints(List<double> values,
            double mx, double mt, double pw, double ph, double vMin, double vMax)
        {
            var pts = new List<Point>();
            for (int i = 0; i < values.Count; i++)
            {
                double x = mx + (values.Count > 1 ? i * pw / (values.Count - 1) : pw / 2);
                double y = mt + ph - (values[i] - vMin) / (vMax - vMin) * ph;
                pts.Add(new Point(x, y));
            }
            return pts;
        }

        private static string PointsToPath(List<Point> pts)
        {
            if (pts.Count == 0) return "";
            var sb = new StringBuilder();
            sb.Append(F($"M{pts[0].X},{pts[0].Y}"));
            for (int i = 1; i < pts.Count; i++)
                sb.Append(F($" L{pts[i].X},{pts[i].Y}"));
            return sb.ToString();
        }

        private static string F(FormattableString s) =>
            s.ToString(CultureInfo.InvariantCulture);

        private static void AddGridLines(Canvas c, double cw, double mt, double ph, int count)
        {
            for (int i = 0; i < count; i++)
            {
                double y = mt + ph * i / (count - 1.0);
                c.Children.Add(new Path
                {
                    Stroke = GridLineBrush, StrokeThickness = 1,
                    Data = Geometry.Parse(F($"M0,{y} L{cw},{y}"))
                });
            }
        }

        private static void AddDot(Canvas c, Point p, Brush fill)
        {
            var dot = new Ellipse { Width = 6, Height = 6, Fill = fill };
            Canvas.SetLeft(dot, p.X - 3);
            Canvas.SetTop(dot, p.Y - 3);
            c.Children.Add(dot);
        }

        private static void AddLabels(Canvas c, List<Point> pts, List<string> labels, double y)
        {
            for (int i = 0; i < Math.Min(pts.Count, labels.Count); i++)
            {
                var tb = new TextBlock { Text = labels[i], Foreground = LabelBrush, FontSize = 10 };
                Canvas.SetLeft(tb, pts[i].X - 10);
                Canvas.SetTop(tb, y);
                c.Children.Add(tb);
            }
        }
    }
}
