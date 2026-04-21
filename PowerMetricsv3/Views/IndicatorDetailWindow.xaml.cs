using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using MaterialDesignThemes.Wpf;
using PowerMetricsv3.Models;
using PowerMetricsv3.Services;

namespace PowerMetricsv3.Views
{
    public partial class IndicatorDetailWindow : Window
    {
        private static readonly Dictionary<string, string> Descriptions = new()
        {
            ["Коэффициент текущей ликвидности"] =
                "Показывает способность компании погашать краткосрочные обязательства за счёт оборотных активов. Значение ниже нормы указывает на риск кассовых разрывов.",
            ["Коэффициент быстрой ликвидности"] =
                "Оценивает покрытие краткосрочных долгов наиболее ликвидными активами (без запасов). Критичен при оценке платёжеспособности в краткосрочной перспективе.",
            ["Рентабельность активов (ROA)"] =
                "Отражает эффективность использования всех активов для генерации прибыли. Низкий ROA может свидетельствовать об избыточных или неработающих активах.",
            ["Рентабельность капитала (ROE)"] =
                "Показывает доходность вложенного собственниками капитала. Ключевой показатель для инвесторов — чем выше, тем лучше используются средства.",
            ["Рентабельность продаж (ROS)"] =
                "Показывает долю чистой прибыли в выручке. Снижение указывает на рост себестоимости или падение маржинальности бизнеса.",
            ["Коэффициент автономии"] =
                "Характеризует долю собственного капитала в структуре баланса. Высокий коэффициент говорит о финансовой независимости от внешних кредиторов.",
            ["Финансовый леверидж"] =
                "Соотношение заёмных и собственных средств. Высокий леверидж увеличивает как потенциальную доходность, так и финансовые риски.",
            ["Обеспеч. собств. средствами"] =
                "Показывает, какая часть оборотных активов финансируется за счёт собственного капитала. Значение ниже нормы — признак зависимости от заёмных средств.",
            ["Оборачиваемость активов"] =
                "Измеряет интенсивность использования активов для получения выручки. Чем выше — тем эффективнее предприятие управляет ресурсами.",
            ["Оборачиваемость дебиторки"] =
                "Среднее число дней, за которое контрагенты оплачивают задолженность. Рост показателя сигнализирует о проблемах с собираемостью платежей.",
            ["Платёжеспособность"] =
                "Оценивает долгосрочную способность предприятия погашать все обязательства. Высокий коэффициент — залог стабильности бизнеса."
        };

        private static readonly Dictionary<string, PackIconKind> Icons = new()
        {
            ["Коэффициент текущей ликвидности"] = PackIconKind.WaterOutline,
            ["Коэффициент быстрой ликвидности"] = PackIconKind.FlashOutline,
            ["Рентабельность активов (ROA)"] = PackIconKind.ChartAreaspline,
            ["Рентабельность капитала (ROE)"] = PackIconKind.TrendingUp,
            ["Рентабельность продаж (ROS)"] = PackIconKind.CashMultiple,
            ["Коэффициент автономии"] = PackIconKind.ShieldCheckOutline,
            ["Финансовый леверидж"] = PackIconKind.ScaleBalance,
            ["Обеспеч. собств. средствами"] = PackIconKind.SafeSquareOutline,
            ["Оборачиваемость активов"] = PackIconKind.Sync,
            ["Оборачиваемость дебиторки"] = PackIconKind.ClockOutline,
            ["Платёжеспособность"] = PackIconKind.CheckDecagram
        };

        public IndicatorDetailWindow(List<IndicatorResult> indicators, double overallIndex)
        {
            InitializeComponent();
            Populate(indicators, overallIndex);
        }

        private void Populate(List<IndicatorResult> indicators, double overallIndex)
        {
            int normalCount = indicators.Count(i => i.Status == IndicatorStatus.Normal);
            int warningCount = indicators.Count(i => i.Status == IndicatorStatus.Warning);
            int criticalCount = indicators.Count(i => i.Status == IndicatorStatus.Critical);

            // Hero
            HeroIndexText.Text = Math.Round(overallIndex, 0).ToString();
            HeroStatusText.Text = FinancialService.GetOverallStatus(overallIndex);
            HeroDescriptionText.Text =
                $"Из {indicators.Count} показателей: {normalCount} в норме, {warningCount} требуют внимания, " +
                $"{criticalCount} ниже нормы.";

            string risk = FinancialService.GetRiskLevel(overallIndex);
            HeroRiskText.Text = risk;
            HeroRiskText.Foreground = new SolidColorBrush(risk switch
            {
                "Низкий" => (Color)ColorConverter.ConvertFromString("#10B981"),
                "Средний" => (Color)ColorConverter.ConvertFromString("#F59E0B"),
                "Повышенный" => (Color)ColorConverter.ConvertFromString("#F97316"),
                _ => (Color)ColorConverter.ConvertFromString("#FF6B6B")
            });

            DrawArc(overallIndex);

            // Counters
            CountNormal.Text = normalCount.ToString();
            CountWarning.Text = warningCount.ToString();
            CountCritical.Text = criticalCount.ToString();

            // Cards
            foreach (var ind in indicators)
                IndicatorCardsPanel.Children.Add(CreateIndicatorCard(ind));
        }

        private static Border CreateIndicatorCard(IndicatorResult ind)
        {
            var statusColor = (Color)ColorConverter.ConvertFromString(ind.StatusColor);
            string description = Descriptions.TryGetValue(ind.Name, out var d) ? d : "";
            var icon = Icons.TryGetValue(ind.Name, out var ic) ? ic : PackIconKind.ChartLine;

            // Main container
            var outerBorder = new Border
            {
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(20, 16, 20, 16),
                Margin = new Thickness(0, 0, 0, 10),
                Background = new SolidColorBrush(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x18, statusColor.R, statusColor.G, statusColor.B)),
                BorderThickness = new Thickness(1)
            };

            var mainGrid = new Grid();
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            mainGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });

            // Left side
            var leftPanel = new StackPanel();

            // Title row: icon + name + status badge
            var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };

            var iconBorder = new Border
            {
                Width = 32, Height = 32, CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush(Color.FromArgb(0x1A, statusColor.R, statusColor.G, statusColor.B)),
                VerticalAlignment = VerticalAlignment.Center
            };
            var packIcon = new PackIcon
            {
                Kind = icon, Width = 16, Height = 16,
                Foreground = new SolidColorBrush(statusColor),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            iconBorder.Child = packIcon;
            titleRow.Children.Add(iconBorder);

            var nameBlock = new TextBlock
            {
                Text = ind.Name, FontSize = 14, FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0)
            };
            titleRow.Children.Add(nameBlock);

            var statusBadge = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x22, statusColor.R, statusColor.G, statusColor.B)),
                CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center
            };
            statusBadge.Child = new TextBlock
            {
                Text = ind.StatusText, FontSize = 11, FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(statusColor)
            };
            titleRow.Children.Add(statusBadge);

            leftPanel.Children.Add(titleRow);

            // Formula
            var formulaBlock = new TextBlock
            {
                Text = $"Формула: {ind.Formula}",
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7C7394")),
                FontSize = 12, Margin = new Thickness(0, 0, 0, 6)
            };
            leftPanel.Children.Add(formulaBlock);

            // Description
            if (!string.IsNullOrEmpty(description))
            {
                var descBlock = new TextBlock
                {
                    Text = description,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9CA3AF")),
                    FontSize = 12, TextWrapping = TextWrapping.Wrap, LineHeight = 18,
                    Margin = new Thickness(0, 0, 0, 0)
                };
                leftPanel.Children.Add(descBlock);
            }

            Grid.SetColumn(leftPanel, 0);
            mainGrid.Children.Add(leftPanel);

            // Right side: metrics
            var rightPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };

            // Value
            var valueRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 0, 6) };
            valueRow.Children.Add(new TextBlock
            {
                Text = ind.ValueText, FontSize = 26, FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(statusColor)
            });
            rightPanel.Children.Add(valueRow);

            // Norm
            var normRow = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 0, 4) };
            normRow.Children.Add(new TextBlock
            {
                Text = $"Норма: {ind.NormText}",
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9CA3AF")),
                FontSize = 12
            });
            rightPanel.Children.Add(normRow);

            // Deviation + change
            var devRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            devRow.Children.Add(new TextBlock
            {
                Text = $"Откл: {ind.DeviationText}",
                Foreground = new SolidColorBrush(Color.FromArgb(0xCC, statusColor.R, statusColor.G, statusColor.B)),
                FontSize = 11, Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            if (!string.IsNullOrEmpty(ind.ChangePercentText))
            {
                var changeBadge = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(0x18, statusColor.R, statusColor.G, statusColor.B)),
                    CornerRadius = new CornerRadius(6), Padding = new Thickness(6, 2, 6, 2),
                    VerticalAlignment = VerticalAlignment.Center
                };
                changeBadge.Child = new TextBlock
                {
                    Text = ind.ChangePercentText, FontSize = 11,
                    Foreground = new SolidColorBrush(statusColor)
                };
                devRow.Children.Add(changeBadge);
            }
            rightPanel.Children.Add(devRow);

            Grid.SetColumn(rightPanel, 1);
            mainGrid.Children.Add(rightPanel);

            outerBorder.Child = mainGrid;
            return outerBorder;
        }

        private void DrawArc(double percent)
        {
            if (HeroArc == null) return;
            percent = Math.Clamp(percent, 0, 100);

            double size = 100, stroke = 8;
            double radius = (size / 2.0) - (stroke / 2.0);
            var center = new Point(size / 2.0, size / 2.0);
            var start = new Point(center.X, center.Y - radius);

            if (percent <= 0) { HeroArc.Data = null; return; }
            if (percent >= 100) { HeroArc.Data = new EllipseGeometry(center, radius, radius); return; }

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
            HeroArc.Data = geo;
        }

        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
                DragMove();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
    }
}
