using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using MaterialDesignThemes.Wpf;
using PowerMetricsv3.Data;
using PowerMetricsv3.Models;
using PowerMetricsv3.Services;

namespace PowerMetricsv3.Views
{
    public partial class ComparisonPage : Page
    {
        private static readonly Brush GreenBrush = new SolidColorBrush(Color.FromRgb(16, 185, 129));
        private static readonly Brush YellowBrush = new SolidColorBrush(Color.FromRgb(251, 191, 36));
        private static readonly Brush RedBrush = new SolidColorBrush(Color.FromRgb(244, 63, 94));
        private static readonly Brush GrayText = new SolidColorBrush(Color.FromRgb(156, 163, 175));
        private static readonly Brush DimText = new SolidColorBrush(Color.FromRgb(107, 107, 123));

        public ComparisonPage()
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

            CbMonth.ItemsSource = Enumerable.Range(1, 12)
                .Select(m => new { Value = m, Label = new DateTime(2023, m, 1).ToString("MMMM", new CultureInfo("ru-RU")) })
                .ToList();
            CbMonth.DisplayMemberPath = "Label";
            CbMonth.SelectedValuePath = "Value";
            CbMonth.SelectedIndex = 11;

            Recalculate();
        }

        private void ShowComparison_Click(object sender, RoutedEventArgs e) => Recalculate();

        private void Recalculate()
        {
            string? company = CbCompany.SelectedItem as string;
            if (string.IsNullOrEmpty(company)) return;

            int month = CbMonth.SelectedValue is int m ? m : 12;
            var current = Database.GetFinancialPeriod(company, 2023, month);
            if (current == null) return;

            FinancialPeriod? previous = month > 1 ? Database.GetFinancialPeriod(company, 2023, month - 1) : null;
            var indicators = FinancialService.CalculateAll(current, previous);
            double index = FinancialService.CalculateOverallIndex(indicators);

            PopulateKpiCards(indicators, index);
            PopulateChart(indicators);
            PopulateAnalysis(indicators, index);
            PopulateTable(indicators);
        }

        // ── KPI summary cards ───────────────────────────────

        private void PopulateKpiCards(List<IndicatorResult> indicators, double index)
        {
            KpiCardsPanel.Children.Clear();

            int normal = indicators.Count(i => i.Status == IndicatorStatus.Normal);
            int warning = indicators.Count(i => i.Status == IndicatorStatus.Warning);
            int critical = indicators.Count(i => i.Status == IndicatorStatus.Critical);

            KpiCardsPanel.Children.Add(MakeKpiCard("В норме", normal.ToString(), $"из {indicators.Count} показателей", "#10B981", PackIconKind.CheckCircleOutline));
            KpiCardsPanel.Children.Add(MakeKpiCard("Внимание", warning.ToString(), "требуют анализа", "#FBBF24", PackIconKind.AlertOutline));
            KpiCardsPanel.Children.Add(MakeKpiCard("Критические", critical.ToString(), "ниже нормы", "#F43F5E", PackIconKind.AlertCircleOutline));
            KpiCardsPanel.Children.Add(MakeKpiCard("Общий индекс", $"{index:F0}%", FinancialService.GetOverallStatus(index), "#8B5CF6", PackIconKind.ChartBoxOutline));
        }

        private static Border MakeKpiCard(string title, string value, string sub, string accentHex, PackIconKind icon)
        {
            var accent = (Color)ColorConverter.ConvertFromString(accentHex);
            var accentBrush = new SolidColorBrush(accent);

            // Outer card
            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(21, 18, 37)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(40, accent.R, accent.G, accent.B)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(18),
                Margin = new Thickness(0, 0, 10, 0),
                Effect = new DropShadowEffect
                {
                    Color = accent,
                    BlurRadius = 24,
                    ShadowDepth = 0,
                    Opacity = 0.18
                }
            };

            var outerStack = new StackPanel();

            // Top row: icon + title
            var topRow = new Grid();
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topRow.ColumnDefinitions.Add(new ColumnDefinition());

            // Icon circle
            var iconBorder = new Border
            {
                Width = 40, Height = 40,
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(Color.FromArgb(25, accent.R, accent.G, accent.B)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(50, accent.R, accent.G, accent.B)),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 12, 0),
                Child = new PackIcon
                {
                    Kind = icon,
                    Width = 20, Height = 20,
                    Foreground = accentBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            Grid.SetColumn(iconBorder, 0);
            topRow.Children.Add(iconBorder);

            // Title + sub
            var titleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = title,
                Foreground = GrayText,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = sub,
                Foreground = DimText,
                FontSize = 11,
                Margin = new Thickness(0, 2, 0, 0)
            });
            Grid.SetColumn(titleStack, 1);
            topRow.Children.Add(titleStack);

            outerStack.Children.Add(topRow);

            // Big value
            outerStack.Children.Add(new TextBlock
            {
                Text = value,
                Foreground = accentBrush,
                FontSize = 36,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 12, 0, 0)
            });

            // Accent bar at bottom
            var barTrack = new Border
            {
                Height = 4,
                CornerRadius = new CornerRadius(2),
                Background = new SolidColorBrush(Color.FromArgb(20, accent.R, accent.G, accent.B)),
                Margin = new Thickness(0, 14, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            var barGrid = new Grid { Height = 4, Margin = new Thickness(0, 14, 0, 0) };
            barGrid.Children.Add(barTrack);

            // Filled portion — parse value as a ratio for visual effect
            double fillPct = 0.5;
            if (double.TryParse(value.TrimEnd('%'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double parsed))
            {
                if (value.Contains('%')) fillPct = Math.Clamp(parsed / 100.0, 0, 1);
                else fillPct = Math.Clamp(parsed / 11.0, 0.08, 1); // out of 11 indicators
            }

            var barFill = new Border
            {
                Height = 4,
                CornerRadius = new CornerRadius(2),
                HorizontalAlignment = HorizontalAlignment.Left,
                Background = new LinearGradientBrush(
                    Color.FromArgb(200, accent.R, accent.G, accent.B),
                    accent, new Point(0, 0), new Point(1, 0))
            };
            barGrid.Children.Add(barFill);
            barGrid.SizeChanged += (_, ev) => barFill.Width = ev.NewSize.Width * fillPct;

            outerStack.Children.Add(barGrid);

            card.Child = outerStack;
            return card;
        }

        // ── Horizontal bar chart ────────────────────────────

        private void PopulateChart(List<IndicatorResult> indicators)
        {
            ChartBarsPanel.Children.Clear();

            foreach (var ind in indicators)
            {
                ChartBarsPanel.Children.Add(CreateBarRow(ind));
            }
        }

        private static Border CreateBarRow(IndicatorResult ind)
        {
            double normMax = ind.NormMax >= double.MaxValue / 2 ? ind.NormMin * 2.5 : ind.NormMax;
            double barMax = Math.Max(normMax, ind.Value) * 1.15;
            if (barMax < 0.001) barMax = 1;

            double factPct = Math.Clamp(ind.Value / barMax, 0, 1);
            double normMinPct = Math.Clamp(ind.NormMin / barMax, 0, 1);
            double normMaxPct = Math.Clamp(normMax / barMax, 0, 1);

            var statusBrush = ind.Status switch
            {
                IndicatorStatus.Normal => GreenBrush,
                IndicatorStatus.Warning => YellowBrush,
                _ => RedBrush
            };

            var row = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            row.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            row.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Label row
            var labelGrid = new Grid();
            labelGrid.ColumnDefinitions.Add(new ColumnDefinition());
            labelGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var name = new TextBlock { Text = ind.Name, Foreground = Brushes.White, FontSize = 12 };
            Grid.SetColumn(name, 0);
            labelGrid.Children.Add(name);

            var valText = new TextBlock { Text = ind.ValueText, Foreground = statusBrush, FontWeight = FontWeights.SemiBold, FontSize = 12 };
            Grid.SetColumn(valText, 1);
            labelGrid.Children.Add(valText);

            Grid.SetRow(labelGrid, 0);
            row.Children.Add(labelGrid);

            // Bar row
            var barContainer = new Grid { Height = 8, Margin = new Thickness(0, 4, 0, 0) };

            // Track background
            barContainer.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(30, 28, 44)),
                CornerRadius = new CornerRadius(4)
            });

            // Norm zone (semi-transparent)
            var normZone = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)),
                CornerRadius = new CornerRadius(4),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0
            };
            barContainer.Children.Add(normZone);
            barContainer.SizeChanged += (_, ev) =>
            {
                normZone.Margin = new Thickness(normMinPct * ev.NewSize.Width, 0, 0, 0);
                normZone.Width = Math.Max(0, (normMaxPct - normMinPct) * ev.NewSize.Width);
            };

            // Fact bar
            var factBar = new Border
            {
                Background = statusBrush,
                CornerRadius = new CornerRadius(4),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0
            };
            barContainer.Children.Add(factBar);
            barContainer.SizeChanged += (_, ev) =>
            {
                factBar.Width = factPct * ev.NewSize.Width;
            };

            Grid.SetRow(barContainer, 1);
            row.Children.Add(barContainer);

            return new Border { Child = row, Padding = new Thickness(0, 2, 0, 2) };
        }

        // ── Analysis conclusions ────────────────────────────

        private void PopulateAnalysis(List<IndicatorResult> indicators, double index)
        {
            AnalysisPanel.Children.Clear();

            string status = FinancialService.GetOverallStatus(index);
            string risk = FinancialService.GetRiskLevel(index);

            // Overall index — color by score
            Color indexColor = index >= 80 ? Color.FromRgb(16, 185, 129)
                             : index >= 60 ? Color.FromRgb(251, 191, 36)
                             : Color.FromRgb(244, 63, 94);
            AddConclusion(PackIconKind.ChartBoxOutline, indexColor,
                $"Общий индекс: {index:F0}%", status);

            // Risk level
            Color riskColor = risk.Contains("низк", StringComparison.OrdinalIgnoreCase) ? Color.FromRgb(16, 185, 129)
                            : risk.Contains("средн", StringComparison.OrdinalIgnoreCase) ? Color.FromRgb(251, 191, 36)
                            : Color.FromRgb(244, 63, 94);
            AddConclusion(PackIconKind.ShieldAlertOutline, riskColor,
                $"Уровень риска", risk);

            int normal = indicators.Count(i => i.Status == IndicatorStatus.Normal);
            int warning = indicators.Count(i => i.Status == IndicatorStatus.Warning);
            int critical = indicators.Count(i => i.Status == IndicatorStatus.Critical);

            AddConclusion(PackIconKind.CheckCircleOutline, Color.FromRgb(16, 185, 129),
                $"В норме", $"{normal} из {indicators.Count} показателей");

            if (warning > 0)
            {
                var names = indicators.Where(i => i.Status == IndicatorStatus.Warning).Select(i => i.Name);
                AddConclusion(PackIconKind.AlertOutline, Color.FromRgb(251, 191, 36),
                    "Требуют внимания", string.Join(", ", names));
            }

            if (critical > 0)
            {
                var names = indicators.Where(i => i.Status == IndicatorStatus.Critical).Select(i => i.Name);
                AddConclusion(PackIconKind.AlertCircleOutline, Color.FromRgb(244, 63, 94),
                    "Критические", string.Join(", ", names));
            }

            // Recommendation
            string recText = index >= 80
                ? "Поддерживать текущую стратегию управления."
                : index >= 60
                    ? "Пересмотреть структуру затрат и оптимизировать оборотные средства."
                    : "Требуется срочный пересмотр финансовой стратегии.";
            AddConclusion(PackIconKind.LightbulbOnOutline, Color.FromRgb(139, 92, 246),
                "Рекомендация", recText);
        }

        private void AddConclusion(PackIconKind iconKind, Color accent, string title, string description)
        {
            var accentBrush = new SolidColorBrush(accent);

            // Card container with colored left border
            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(25, accent.R, accent.G, accent.B)),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 10),
                BorderBrush = new SolidColorBrush(Color.FromArgb(40, accent.R, accent.G, accent.B)),
                BorderThickness = new Thickness(1)
            };

            var row = new DockPanel { LastChildFill = true };

            // Icon circle
            var iconBorder = new Border
            {
                Width = 36,
                Height = 36,
                CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(Color.FromArgb(40, accent.R, accent.G, accent.B)),
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 0, 12, 0)
            };
            var icon = new PackIcon
            {
                Kind = iconKind,
                Width = 18,
                Height = 18,
                Foreground = accentBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            iconBorder.Child = icon;
            DockPanel.SetDock(iconBorder, Dock.Left);
            row.Children.Add(iconBorder);

            // Text area
            var textPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            textPanel.Children.Add(new TextBlock
            {
                Text = title,
                Foreground = accentBrush,
                FontWeight = FontWeights.SemiBold,
                FontSize = 13
            });
            textPanel.Children.Add(new TextBlock
            {
                Text = description,
                Foreground = GrayText,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3, 0, 0)
            });
            row.Children.Add(textPanel);

            card.Child = row;
            AnalysisPanel.Children.Add(card);
        }

        // ── Deviation table ─────────────────────────────────

        private void PopulateTable(List<IndicatorResult> indicators)
        {
            DeviationTableRows.Children.Clear();
            foreach (var ind in indicators)
                DeviationTableRows.Children.Add(CreateTableRow(ind));
        }

        private static Border CreateTableRow(IndicatorResult ind)
        {
            var grid = new Grid { Margin = new Thickness(0, 2, 0, 2) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.2, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var statusBrush = ind.Status switch
            {
                IndicatorStatus.Normal => GreenBrush,
                IndicatorStatus.Warning => YellowBrush,
                _ => RedBrush
            };

            // Name
            var nameBlock = new TextBlock { Text = ind.Name, Foreground = Brushes.White, FontSize = 13, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(nameBlock, 0);
            grid.Children.Add(nameBlock);

            // Value
            var valBlock = new TextBlock { Text = ind.ValueText, Foreground = Brushes.White, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(valBlock, 1);
            grid.Children.Add(valBlock);

            // Norm
            var normBlock = new TextBlock { Text = ind.NormText, Foreground = GrayText, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(normBlock, 2);
            grid.Children.Add(normBlock);

            // Deviation
            string devText = ind.DeviationText ?? "0";
            var devBlock = new TextBlock { Text = devText, Foreground = statusBrush, FontWeight = FontWeights.SemiBold, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(devBlock, 3);
            grid.Children.Add(devBlock);

            // Mini progress bar
            var miniBar = new Grid { Width = 60, Height = 6, VerticalAlignment = VerticalAlignment.Center };
            miniBar.Children.Add(new Border { Background = new SolidColorBrush(Color.FromRgb(30, 28, 44)), CornerRadius = new CornerRadius(3) });

            double pct = ind.Status == IndicatorStatus.Normal ? 1.0
                       : ind.Status == IndicatorStatus.Warning ? 0.6
                       : 0.3;
            miniBar.Children.Add(new Border
            {
                Background = statusBrush,
                CornerRadius = new CornerRadius(3),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = pct * 60
            });
            Grid.SetColumn(miniBar, 4);
            grid.Children.Add(miniBar);

            // Status badge
            string statusText = ind.Status switch
            {
                IndicatorStatus.Normal => "НОРМА",
                IndicatorStatus.Warning => "ВНИМАНИЕ",
                _ => "КРИТИЧНО"
            };
            string bgHex = ind.Status switch
            {
                IndicatorStatus.Normal => "#0F2F27",
                IndicatorStatus.Warning => "#2E2A10",
                _ => "#2E1220"
            };
            var badge = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bgHex)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 4, 10, 4),
                HorizontalAlignment = HorizontalAlignment.Center,
                MinWidth = 100,
                Child = new TextBlock
                {
                    Text = statusText,
                    Foreground = statusBrush,
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center
                }
            };
            Grid.SetColumn(badge, 5);
            grid.Children.Add(badge);

            return new Border
            {
                BorderBrush = new SolidColorBrush(Color.FromRgb(20, 18, 23)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(0, 8, 0, 8),
                Child = grid
            };
        }
    }
}
