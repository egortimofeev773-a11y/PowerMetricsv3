using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using MaterialDesignThemes.Wpf;
using PowerMetricsv3.Data;
using PowerMetricsv3.Models;
using PowerMetricsv3.Services;

namespace PowerMetricsv3.Views
{
    public partial class TotalGragePage : Page
    {
        private static readonly Brush GreenBrush  = new SolidColorBrush(Color.FromRgb(16, 185, 129));
        private static readonly Brush YellowBrush = new SolidColorBrush(Color.FromRgb(251, 191, 36));
        private static readonly Brush RedBrush    = new SolidColorBrush(Color.FromRgb(244, 63, 94));
        private static readonly Brush PurpleBrush = new SolidColorBrush(Color.FromRgb(139, 92, 246));
        private static readonly Brush GrayText    = new SolidColorBrush(Color.FromRgb(156, 163, 175));
        private static readonly Brush DimText     = new SolidColorBrush(Color.FromRgb(107, 107, 123));

        private List<IndicatorResult> _indicators;

        public TotalGragePage()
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

            CbCompany.SelectionChanged += (_, __) => LoadPeriods();
            LoadPeriods();
        }

        private void LoadPeriods()
        {
            if (CbCompany.SelectedItem is not string company) return;
            var periods = Database.GetFinancialPeriods(company);
            var labels = periods.Select(p =>
            {
                string monthName = new DateTime(p.Year, p.Month, 1).ToString("MMMM yyyy", new CultureInfo("ru-RU"));
                return monthName[0..1].ToUpper() + monthName[1..];
            }).ToList();
            CbPeriod.ItemsSource = labels;
            if (labels.Count > 0) CbPeriod.SelectedIndex = labels.Count - 1;
        }

        // ── Main action ─────────────────────────────────

        private void ShowScore_Click(object sender, RoutedEventArgs e)
        {
            if (CbCompany.SelectedItem is not string company) return;
            if (CbPeriod.SelectedIndex < 0) return;

            var periods = Database.GetFinancialPeriods(company);
            if (periods.Count == 0) return;

            int idx = CbPeriod.SelectedIndex;
            var current = periods[idx];
            var previous = idx > 0 ? periods[idx - 1] : null;

            _indicators = FinancialService.CalculateAll(current, previous);
            double index = FinancialService.CalculateOverallIndex(_indicators);

            // ── Score card ──────────────────────────────
            ScoreValue.Text = $"{index:F0}";

            string status = FinancialService.GetOverallStatus(index);
            StatusText.Text = status;

            Color statusColor = index >= 80 ? Color.FromRgb(16, 185, 129)
                              : index >= 60 ? Color.FromRgb(251, 191, 36)
                              : Color.FromRgb(244, 63, 94);
            var statusBrush = new SolidColorBrush(statusColor);

            StatusDot.Fill = statusBrush;
            StatusText.Foreground = statusBrush;
            StatusBadge.Background = new SolidColorBrush(Color.FromArgb(40, statusColor.R, statusColor.G, statusColor.B));

            // Comparison with previous
            if (previous != null)
            {
                var prevIndicators = FinancialService.CalculateAll(previous);
                double prevIndex = FinancialService.CalculateOverallIndex(prevIndicators);
                double diff = index - prevIndex;
                ScoreComparison.Text = diff >= 0
                    ? $"▲ +{diff:F1} от предыдущего периода"
                    : $"▼ {diff:F1} от предыдущего периода";
                ScoreComparison.Foreground = diff >= 0 ? GreenBrush : RedBrush;
            }
            else
            {
                ScoreComparison.Text = "";
            }

            Subtitle.Text = $"Комплексная оценка — {company}";

            // ── All sections ────────────────────────────
            DrawRadarChart(_indicators);
            PopulateKpiSummary(_indicators);
            PopulateStrengthsAndRisks(_indicators);
            GenerateConclusion(_indicators, index, company);
        }

        // ── Radar chart ─────────────────────────────────

        private void DrawRadarChart(List<IndicatorResult> indicators)
        {
            RadarCanvas.Children.Clear();
            RadarCanvas.SizeChanged -= OnRadarSizeChanged;
            _indicators = indicators;
            RadarCanvas.SizeChanged += OnRadarSizeChanged;

            if (RadarCanvas.ActualWidth > 0 && RadarCanvas.ActualHeight > 0)
                RenderRadar();
        }

        private void OnRadarSizeChanged(object sender, SizeChangedEventArgs e) => RenderRadar();

        private void RenderRadar()
        {
            if (_indicators == null || _indicators.Count == 0) return;
            RadarCanvas.Children.Clear();

            double w = RadarCanvas.ActualWidth;
            double h = RadarCanvas.ActualHeight;
            if (w < 10 || h < 10) return;

            double cx = w / 2;
            double cy = h / 2;
            double radius = Math.Min(cx, cy) - 36;
            int count = _indicators.Count;
            double angleStep = 2 * Math.PI / count;

            // Grid rings
            for (int ring = 1; ring <= 4; ring++)
            {
                double r = radius * ring / 4.0;
                var ellipse = new Ellipse
                {
                    Width = r * 2,
                    Height = r * 2,
                    Stroke = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)),
                    StrokeThickness = 1
                };
                Canvas.SetLeft(ellipse, cx - r);
                Canvas.SetTop(ellipse, cy - r);
                RadarCanvas.Children.Add(ellipse);
            }

            // Spokes + labels
            for (int i = 0; i < count; i++)
            {
                double angle = -Math.PI / 2 + i * angleStep;
                double ex = cx + radius * Math.Cos(angle);
                double ey = cy + radius * Math.Sin(angle);

                RadarCanvas.Children.Add(new Line
                {
                    X1 = cx, Y1 = cy, X2 = ex, Y2 = ey,
                    Stroke = new SolidColorBrush(Color.FromArgb(15, 255, 255, 255)),
                    StrokeThickness = 1
                });

                // Short label
                string shortName = ShortenName(_indicators[i].Name);
                double lx = cx + (radius + 20) * Math.Cos(angle);
                double ly = cy + (radius + 20) * Math.Sin(angle);
                var lbl = new TextBlock
                {
                    Text = shortName,
                    Foreground = DimText,
                    FontSize = 9,
                    TextAlignment = TextAlignment.Center,
                    Width = 70
                };
                Canvas.SetLeft(lbl, lx - 35);
                Canvas.SetTop(lbl, ly - 7);
                RadarCanvas.Children.Add(lbl);
            }

            // Value polygon
            var points = new PointCollection();
            for (int i = 0; i < count; i++)
            {
                double score = IndicatorScore(_indicators[i]);
                double angle = -Math.PI / 2 + i * angleStep;
                double r = radius * score;
                points.Add(new Point(cx + r * Math.Cos(angle), cy + r * Math.Sin(angle)));
            }

            // Fill
            RadarCanvas.Children.Add(new Polygon
            {
                Points = points,
                Fill = new SolidColorBrush(Color.FromArgb(35, 139, 92, 246)),
                StrokeThickness = 0
            });

            // Stroke
            RadarCanvas.Children.Add(Polygon(points, new SolidColorBrush(Color.FromRgb(139, 92, 246)), 2));

            // Dots
            foreach (var pt in points)
            {
                var dot = new Ellipse
                {
                    Width = 7, Height = 7,
                    Fill = PurpleBrush,
                    Stroke = new SolidColorBrush(Color.FromRgb(15, 14, 26)),
                    StrokeThickness = 1.5
                };
                Canvas.SetLeft(dot, pt.X - 3.5);
                Canvas.SetTop(dot, pt.Y - 3.5);
                RadarCanvas.Children.Add(dot);
            }
        }

        private static Polygon Polygon(PointCollection pts, Brush stroke, double thickness)
            => new Polygon { Points = pts, Stroke = stroke, StrokeThickness = thickness, Fill = Brushes.Transparent };

        private static double IndicatorScore(IndicatorResult ind)
        {
            return ind.Status switch
            {
                IndicatorStatus.Normal => 1.0,
                IndicatorStatus.Warning => 0.55,
                _ => 0.2
            };
        }

        private static string ShortenName(string name)
        {
            if (name.Contains("текущей")) return "Тек. ликв.";
            if (name.Contains("быстрой")) return "Быстр. ликв.";
            if (name.Contains("ROA")) return "ROA";
            if (name.Contains("ROE")) return "ROE";
            if (name.Contains("ROS")) return "ROS";
            if (name.Contains("автономии")) return "Автономия";
            if (name.Contains("леверидж")) return "Леверидж";
            if (name.Contains("Обеспеч")) return "Обесп. СС";
            if (name.Contains("Оборач") && name.Contains("актив")) return "Обор. акт.";
            if (name.Contains("дебитор")) return "Обор. деб.";
            if (name.Contains("Платёж")) return "Платёжесп.";
            return name.Length > 12 ? name[..12] + "…" : name;
        }

        // ── KPI summary cards ───────────────────────────

        private void PopulateKpiSummary(List<IndicatorResult> indicators)
        {
            KpiSummaryPanel.Children.Clear();

            const int cols = 4;
            var cards = indicators.Select(MakeKpiCard).ToList();

            for (int i = 0; i < cards.Count; i += cols)
            {
                int rowCount = Math.Min(cols, cards.Count - i);
                var row = new UniformGrid { Columns = rowCount, Rows = 1, Margin = new Thickness(0, 0, 0, 10) };
                for (int j = 0; j < rowCount; j++)
                    row.Children.Add(cards[i + j]);
                KpiSummaryPanel.Children.Add(row);
            }
        }

        private static Border MakeKpiCard(IndicatorResult ind)
        {
            Color accent = ind.Status switch
            {
                IndicatorStatus.Normal => Color.FromRgb(16, 185, 129),
                IndicatorStatus.Warning => Color.FromRgb(251, 191, 36),
                _ => Color.FromRgb(244, 63, 94)
            };
            var accentBrush = new SolidColorBrush(accent);

            PackIconKind icon = ind.Status switch
            {
                IndicatorStatus.Normal => PackIconKind.CheckCircleOutline,
                IndicatorStatus.Warning => PackIconKind.AlertOutline,
                _ => PackIconKind.AlertCircleOutline
            };

            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(18, accent.R, accent.G, accent.B)),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(0, 0, 10, 0),
                BorderBrush = new SolidColorBrush(Color.FromArgb(30, accent.R, accent.G, accent.B)),
                BorderThickness = new Thickness(1)
            };

            var content = new Grid();
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            content.ColumnDefinitions.Add(new ColumnDefinition());
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Icon circle
            var iconBorder = new Border
            {
                Width = 36, Height = 36,
                CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(Color.FromArgb(40, accent.R, accent.G, accent.B)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0)
            };
            iconBorder.Child = new PackIcon
            {
                Kind = icon, Width = 18, Height = 18,
                Foreground = accentBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(iconBorder, 0);
            content.Children.Add(iconBorder);

            // Name + norm
            var textPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            textPanel.Children.Add(new TextBlock
            {
                Text = ind.Name,
                Foreground = Brushes.White,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            textPanel.Children.Add(new TextBlock
            {
                Text = $"Норма: {ind.NormText}",
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                FontSize = 11,
                Margin = new Thickness(0, 3, 0, 0)
            });
            Grid.SetColumn(textPanel, 1);
            content.Children.Add(textPanel);

            // Value
            var valBlock = new TextBlock
            {
                Text = ind.ValueText,
                Foreground = accentBrush,
                FontWeight = FontWeights.Bold,
                FontSize = 18,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0)
            };
            Grid.SetColumn(valBlock, 2);
            content.Children.Add(valBlock);

            card.Child = content;
            return card;
        }

        // ── Strengths & Risks ───────────────────────────

        private void PopulateStrengthsAndRisks(List<IndicatorResult> indicators)
        {
            StrengthsPanel.Children.Clear();
            RisksPanel.Children.Clear();

            var strengths = indicators.Where(i => i.Status == IndicatorStatus.Normal).ToList();
            var risks = indicators.Where(i => i.Status != IndicatorStatus.Normal).ToList();

            if (strengths.Count == 0)
                StrengthsPanel.Children.Add(new TextBlock { Text = "Нет показателей в норме", Foreground = GrayText, FontSize = 13 });

            foreach (var s in strengths)
                AddListItem(StrengthsPanel, s.Name, $"{s.ValueText} (норма {s.NormText})", Color.FromRgb(16, 185, 129));

            if (risks.Count == 0)
                RisksPanel.Children.Add(new TextBlock { Text = "Все показатели в норме", Foreground = GrayText, FontSize = 13 });

            foreach (var r in risks)
            {
                Color c = r.Status == IndicatorStatus.Warning
                    ? Color.FromRgb(251, 191, 36)
                    : Color.FromRgb(244, 63, 94);
                AddListItem(RisksPanel, r.Name, $"{r.ValueText} — отклонение {r.DeviationText}", c);
            }
        }

        private static void AddListItem(StackPanel panel, string title, string detail, Color accent)
        {
            var accentBrush = new SolidColorBrush(accent);

            var row = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(15, accent.R, accent.G, accent.B)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 12, 8),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var dp = new DockPanel();

            var dot = new Ellipse
            {
                Width = 8, Height = 8,
                Fill = accentBrush,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 5, 10, 0)
            };
            DockPanel.SetDock(dot, Dock.Left);
            dp.Children.Add(dot);

            var sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                Foreground = Brushes.White,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold
            });
            sp.Children.Add(new TextBlock
            {
                Text = detail,
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                FontSize = 11,
                Margin = new Thickness(0, 2, 0, 0)
            });
            dp.Children.Add(sp);

            row.Child = dp;
            panel.Children.Add(row);
        }

        // ── Conclusion ──────────────────────────────────

        private void GenerateConclusion(List<IndicatorResult> indicators, double index, string company)
        {
            string status = FinancialService.GetOverallStatus(index);
            string risk = FinancialService.GetRiskLevel(index);

            int normal = indicators.Count(i => i.Status == IndicatorStatus.Normal);
            int warning = indicators.Count(i => i.Status == IndicatorStatus.Warning);
            int critical = indicators.Count(i => i.Status == IndicatorStatus.Critical);

            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"По результатам комплексного анализа финансовых показателей, предприятие «{company}» получает итоговую оценку {index:F0} из 100 баллов, что соответствует статусу «{status}».");
            sb.AppendLine();

            sb.AppendLine($"Из {indicators.Count} анализируемых коэффициентов {normal} находятся в пределах нормы" +
                (warning > 0 ? $", {warning} требуют внимания" : "") +
                (critical > 0 ? $", {critical} находятся в критической зоне" : "") + ".");
            sb.AppendLine();

            sb.AppendLine($"Уровень финансового риска оценивается как «{risk}».");

            if (index >= 80)
                sb.AppendLine("Рекомендуется поддерживать текущую стратегию управления и укреплять достигнутые позиции.");
            else if (index >= 60)
                sb.AppendLine("Рекомендуется оптимизировать структуру расходов, пересмотреть политику управления оборотным капиталом.");
            else
                sb.AppendLine("Необходим срочный пересмотр финансовой стратегии. Рекомендуется привлечение дополнительного финансирования и реструктуризация обязательств.");

            ConclusionText.Text = sb.ToString().Trim();
        }
    }
}
