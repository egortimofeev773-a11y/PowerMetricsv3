using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PowerMetricsv3.Data;
using PowerMetricsv3.Models;
using PowerMetricsv3.Services;

namespace PowerMetricsv3.Views
{
    public partial class IndicatorsPage : Page
    {
        private List<IndicatorResult> _lastIndicators = new();
        private double _lastIndex;

        public IndicatorsPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            var companies = Database.GetCompanies();
            CbCompany.ItemsSource = companies;
            CbCompany.SelectedIndex = companies.IndexOf(FinancialService.DefaultCompany);
            if (CbCompany.SelectedIndex < 0 && companies.Count > 0) CbCompany.SelectedIndex = 0;

            CbMonth.ItemsSource = Enumerable.Range(1, 12)
                .Select(m => new { Value = m, Label = new DateTime(2023, m, 1).ToString("MMMM") })
                .ToList();
            CbMonth.DisplayMemberPath = "Label";
            CbMonth.SelectedValuePath = "Value";
            CbMonth.SelectedIndex = 11;

            Recalculate();
        }

        private void Recalculate_Click(object sender, RoutedEventArgs e) => Recalculate();

        private void Recalculate()
        {
            string? company = CbCompany.SelectedItem as string;
            if (string.IsNullOrEmpty(company)) return;

            int month = CbMonth.SelectedValue is int m ? m : 12;
            int year = 2023;

            var current = Database.GetFinancialPeriod(company, year, month);
            if (current == null) return;

            FinancialPeriod? previous = month > 1
                ? Database.GetFinancialPeriod(company, year, month - 1)
                : null;

            var indicators = FinancialService.CalculateAll(current, previous);
            double index = FinancialService.CalculateOverallIndex(indicators);

            _lastIndicators = indicators;
            _lastIndex = index;

            // Card mapping:
            UpdateCard(Card1Value, Card1Norm, Card1Change, Card1ChangeBg, Card1Dot, indicators[0]);
            UpdateCard(Card2Value, Card2Norm, Card2Change, Card2ChangeBg, Card2Dot, indicators[5]);
            UpdateCard(Card3Value, Card3Norm, Card3Change, Card3ChangeBg, Card3Dot, indicators[3]);
            UpdateCard(Card4Value, Card4Norm, Card4Change, Card4ChangeBg, Card4Dot, indicators[8]);
            UpdateCard(Card5Value, Card5Norm, Card5Change, Card5ChangeBg, Card5Dot, indicators[10]);
            UpdateCard(Card6Value, Card6Norm, Card6Change, Card6ChangeBg, Card6Dot, indicators[9]);

            PopulateTable(indicators);

            // Summary
            SummaryIndexText.Text = Math.Round(index, 0).ToString();
            SummaryStatusText.Text = FinancialService.GetOverallStatus(index);

            int normalCount = indicators.Count(i => i.Status == IndicatorStatus.Normal);
            int warningCount = indicators.Count(i => i.Status == IndicatorStatus.Warning);
            int criticalCount = indicators.Count(i => i.Status == IndicatorStatus.Critical);
            SummaryDescription.Text =
                $"Из {indicators.Count} показателей: {normalCount} в норме, {warningCount} требуют внимания, {criticalCount} ниже нормы. " +
                $"Уровень риска: {FinancialService.GetRiskLevel(index)}.";

            DrawSummaryArc(index);
        }

        private static void UpdateCard(TextBlock value, TextBlock norm, TextBlock change,
            Border changeBg, Ellipse dot, IndicatorResult ind)
        {
            value.Text = ind.ValueText;
            norm.Text = $"Норма: {ind.NormText}";
            change.Text = ind.ChangePercentText;

            var color = (Color)ColorConverter.ConvertFromString(ind.StatusColor);
            dot.Fill = new SolidColorBrush(color);
            dot.Effect = new System.Windows.Media.Effects.DropShadowEffect
            { Color = color, BlurRadius = 8, ShadowDepth = 0, Opacity = 0.85 };

            string bgHex = ind.Status switch
            {
                IndicatorStatus.Normal => "#1020A874",
                IndicatorStatus.Warning => "#10D4AF37",
                _ => "#10F46363"
            };
            changeBg.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bgHex));
            change.Foreground = new SolidColorBrush(color);
        }

        private void PopulateTable(List<IndicatorResult> indicators)
        {
            TableRowsPanel.Children.Clear();
            foreach (var ind in indicators)
                TableRowsPanel.Children.Add(CreateTableRow(ind));
        }

        private static Border CreateTableRow(IndicatorResult ind)
        {
            var grid = new Grid { Margin = new Thickness(0, 0, 0, 2) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });

            var colName = new TextBlock { Text = ind.Name, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(colName, 0); grid.Children.Add(colName);

            var colFormula = new TextBlock { Text = ind.Formula, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9CA3AF")), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(colFormula, 1); grid.Children.Add(colFormula);

            var colValue = new TextBlock { Text = ind.ValueText, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(colValue, 2); grid.Children.Add(colValue);

            var colNorm = new TextBlock { Text = ind.NormText, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9CA3AF")), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(colNorm, 3); grid.Children.Add(colNorm);

            var colDev = new TextBlock { Text = ind.DeviationText, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(ind.StatusColor)), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(colDev, 4); grid.Children.Add(colDev);

            var statusColor = (Color)ColorConverter.ConvertFromString(ind.StatusColor);
            var statusBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(30, statusColor.R, statusColor.G, statusColor.B)),
                CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 4, 10, 4),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            };
            statusBorder.Child = new TextBlock { Text = ind.StatusText, Foreground = new SolidColorBrush(statusColor), FontWeight = FontWeights.SemiBold, FontSize = 12 };
            Grid.SetColumn(statusBorder, 5); grid.Children.Add(statusBorder);

            return new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(12, 255, 255, 255)),
                CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 2, 0, 2), Child = grid
            };
        }

        private void ShowDetails_Click(object sender, RoutedEventArgs e)
        {
            if (_lastIndicators.Count == 0) return;
            var window = new IndicatorDetailWindow(_lastIndicators, _lastIndex);
            window.Owner = Window.GetWindow(this);
            window.ShowDialog();
        }

        private void DrawSummaryArc(double percent)
        {
            if (SummaryProgressArc == null) return;
            percent = Math.Clamp(percent, 0, 100);

            double size = 140, stroke = 10;
            double radius = (size / 2.0) - (stroke / 2.0);
            var center = new Point(size / 2.0, size / 2.0);
            var start = new Point(center.X, center.Y - radius);

            if (percent <= 0) { SummaryProgressArc.Data = null; return; }
            if (percent >= 100) { SummaryProgressArc.Data = new EllipseGeometry(center, radius, radius); return; }

            double angle = percent / 100.0 * 360.0;
            double endAngle = -90.0 + angle;
            double rad = endAngle * Math.PI / 180.0;
            var end = new Point(center.X + radius * Math.Cos(rad), center.Y + radius * Math.Sin(rad));

            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(start, false, false);
                ctx.ArcTo(end, new Size(radius, radius), 0, angle > 180, SweepDirection.Clockwise, true, false);
            }
            geo.Freeze();
            SummaryProgressArc.Data = geo;
        }
    }
}
