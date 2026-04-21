using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;
using PowerMetricsv3.Data;
using PowerMetricsv3.Models;
using PowerMetricsv3.Services;

namespace PowerMetricsv3.Views
{
    public partial class ReportsPage : Page
    {
        private static readonly Brush GrayText = new SolidColorBrush(Color.FromRgb(156, 163, 175));
        private bool _pdfSelected = true;
        private int _reportCounter;
        private List<FinancialPeriod> _periodsList = new();

        private static readonly string[] ReportTypes =
        {
            "Финансовые показатели",
            "Сравнение с нормативами",
            "Итоговая оценка",
            "Динамика показателей"
        };

        private static readonly (PackIconKind Icon, string Color)[] ReportTypeStyles =
        {
            (PackIconKind.ChartLine,           "#3B82F6"),
            (PackIconKind.Compare,             "#F97316"),
            (PackIconKind.ShieldCheckOutline,   "#10B981"),
            (PackIconKind.TrendingUp,          "#A855F7")
        };

        public ReportsPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        // ── Initialisation ──────────────────────────────

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            var companies = Database.GetCompanies();
            CbCompany.SelectionChanged += CbCompany_SelectionChanged;
            CbCompany.ItemsSource = companies;
            CbCompany.SelectedIndex = companies.IndexOf(FinancialService.DefaultCompany);
            if (CbCompany.SelectedIndex < 0 && companies.Count > 0) CbCompany.SelectedIndex = 0;

            CbReportType.ItemsSource = ReportTypes;
            CbReportType.SelectedIndex = 0;

            SelectPdf();
            LoadReportHistory();
        }

        private void LoadReportHistory()
        {
            var history = Database.GetReportHistory();
            if (history.Count == 0) return;

            EmptyListText.Visibility = Visibility.Collapsed;

            foreach (var entry in history)
            {
                int typeIdx = entry.ReportTypeIndex;
                if (typeIdx < 0 || typeIdx >= ReportTypeStyles.Length) typeIdx = 0;
                var (icon, color) = ReportTypeStyles[typeIdx];

                string subtitle = $"{entry.Company} \u2022 {entry.Timestamp:dd MMM yyyy HH:mm} \u2022 {entry.Format}";
                var card = CreateReportCard(entry.ReportType, subtitle, entry.Summary, icon, color, entry.Period, entry.FilePath);
                ReportsListPanel.Children.Add(card);
            }

            _reportCounter = history.Count;
        }

        private void CbCompany_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshPeriods();
        }

        private void RefreshPeriods()
        {
            if (CbCompany.SelectedItem is not string company) return;
            _periodsList = Database.GetFinancialPeriods(company);

            var culture = new CultureInfo("ru-RU");
            var labels = _periodsList
                .Select(p => char.ToUpper(culture.DateTimeFormat.GetMonthName(p.Month)[0])
                             + culture.DateTimeFormat.GetMonthName(p.Month).Substring(1)
                             + " " + p.Year)
                .ToList();

            CbPeriod.ItemsSource = labels;
            if (labels.Count > 0)
                CbPeriod.SelectedIndex = labels.Count - 1;
        }

        // ── Format toggle ───────────────────────────────

        private void SelectPdf()
        {
            _pdfSelected = true;
            var primary = TryFindResource("PmPrimaryBrush") as Brush ?? Brushes.Purple;
            var surface = TryFindResource("PmSurfaceInputBrush") as Brush ?? new SolidColorBrush(Color.FromRgb(20, 18, 23));
            PdfBorder.Background = primary;
            ExcelBorder.Background = surface;
            PdfButton.Foreground = Brushes.White;
            ExcelButton.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C1BCCB"));
        }

        private void SelectExcel()
        {
            _pdfSelected = false;
            var primary = TryFindResource("PmPrimaryBrush") as Brush ?? Brushes.Purple;
            var surface = TryFindResource("PmSurfaceInputBrush") as Brush ?? new SolidColorBrush(Color.FromRgb(20, 18, 23));
            PdfBorder.Background = surface;
            ExcelBorder.Background = primary;
            PdfButton.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C1BCCB"));
            ExcelButton.Foreground = Brushes.White;
        }

        private void PdfButton_Click(object sender, RoutedEventArgs e) => SelectPdf();
        private void ExcelButton_Click(object sender, RoutedEventArgs e) => SelectExcel();

        // ── Generate report ─────────────────────────────

        private void GenerateReport_Click(object sender, RoutedEventArgs e)
        {
            if (CbCompany.SelectedItem is not string company) return;
            if (CbReportType.SelectedIndex < 0) return;

            int typeIdx = CbReportType.SelectedIndex;
            string typeName = ReportTypes[typeIdx];
            string format = _pdfSelected ? "PDF" : "Excel";
            var (icon, color) = ReportTypeStyles[typeIdx];

            if (CbPeriod.SelectedIndex < 0 || CbPeriod.SelectedIndex >= _periodsList.Count) return;
            int selIdx = CbPeriod.SelectedIndex;
            var latest = _periodsList[selIdx];
            var prev = selIdx > 0 ? _periodsList[selIdx - 1] : null;
            var indicators = FinancialService.CalculateAll(latest, prev);
            double index = FinancialService.CalculateOverallIndex(indicators);

            _reportCounter++;
            EmptyListText.Visibility = Visibility.Collapsed;

            // Build summary based on report type
            string summary = typeIdx switch
            {
                0 => BuildKpiSummary(indicators),
                1 => BuildComparisonSummary(indicators),
                2 => BuildScoreSummary(indicators, index),
                _ => BuildDynamicsSummary(indicators)
            };

            // Export to file
            string exportedPath;
            try
            {
                if (_pdfSelected)
                    exportedPath = ExportService.ExportPdf(company, typeName, indicators, index, latest);
                else
                    exportedPath = ExportService.ExportExcel(company, typeName, indicators, index, latest);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            string monthName = new DateTime(latest.Year, latest.Month, 1).ToString("MMMM yyyy", new CultureInfo("ru-RU"));
            var now = DateTime.Now;
            string subtitle = $"{company} • {now:dd MMM yyyy HH:mm} • {format}";

            Database.SaveReportHistory(new Models.ReportHistoryEntry
            {
                Timestamp = now,
                Company = company,
                ReportType = typeName,
                ReportTypeIndex = typeIdx,
                Period = monthName,
                Format = format,
                Summary = summary,
                FilePath = exportedPath
            });

            var card = CreateReportCard(typeName, subtitle, summary, icon, color, monthName, exportedPath);
            ReportsListPanel.Children.Insert(0, card);
        }

        private static string BuildKpiSummary(List<IndicatorResult> indicators)
        {
            int ok = indicators.Count(i => i.Status == IndicatorStatus.Normal);
            int warn = indicators.Count(i => i.Status == IndicatorStatus.Warning);
            int crit = indicators.Count(i => i.Status == IndicatorStatus.Critical);
            return $"Показателей: {indicators.Count}  |  В норме: {ok}  |  Внимание: {warn}  |  Критич.: {crit}";
        }

        private static string BuildComparisonSummary(List<IndicatorResult> indicators)
        {
            var worst = indicators.Where(i => i.Status == IndicatorStatus.Critical).Select(i => i.Name);
            string names = worst.Any() ? string.Join(", ", worst) : "нет";
            return $"Критические отклонения: {names}";
        }

        private static string BuildScoreSummary(List<IndicatorResult> indicators, double index)
        {
            string status = FinancialService.GetOverallStatus(index);
            string risk = FinancialService.GetRiskLevel(index);
            return $"Индекс: {index:F0}/100  |  Статус: {status}  |  Риск: {risk}";
        }

        private static string BuildDynamicsSummary(List<IndicatorResult> indicators)
        {
            int up = indicators.Count(i => i.ChangePercent > 0);
            int down = indicators.Count(i => i.ChangePercent < 0);
            return $"Рост: {up} показателей  |  Снижение: {down} показателей";
        }

        // ── Report card UI ──────────────────────────────

        private Border CreateReportCard(string title, string subtitle, string summary,
            PackIconKind iconKind, string colorHex, string period, string filePath)
        {
            var accent = (Color)ColorConverter.ConvertFromString(colorHex);
            var accentBrush = new SolidColorBrush(accent);

            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(180, 30, 27, 46)),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14),
                Margin = new Thickness(0, 0, 0, 10)
            };

            var outerStack = new StackPanel();

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Icon
            var iconBorder = new Border
            {
                Width = 44, Height = 44,
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(Color.FromArgb(30, accent.R, accent.G, accent.B)),
                VerticalAlignment = VerticalAlignment.Center
            };
            iconBorder.Child = new PackIcon
            {
                Kind = iconKind, Width = 20, Height = 20,
                Foreground = accentBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(iconBorder, 0);
            grid.Children.Add(iconBorder);

            // Text
            var textPanel = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            textPanel.Children.Add(new TextBlock
            {
                Text = title,
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                FontSize = 14
            });
            textPanel.Children.Add(new TextBlock
            {
                Text = subtitle,
                Foreground = GrayText,
                FontSize = 12,
                Margin = new Thickness(0, 4, 0, 0)
            });
            textPanel.Children.Add(new TextBlock
            {
                Text = summary,
                Foreground = accentBrush,
                FontSize = 11,
                Margin = new Thickness(0, 4, 0, 0)
            });
            Grid.SetColumn(textPanel, 1);
            grid.Children.Add(textPanel);

            // Period badge
            var badge = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(25, accent.R, accent.G, accent.B)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 4, 10, 4),
                VerticalAlignment = VerticalAlignment.Center
            };
            badge.Child = new TextBlock
            {
                Text = period,
                Foreground = accentBrush,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold
            };
            Grid.SetColumn(badge, 2);
            grid.Children.Add(badge);

            outerStack.Children.Add(grid);

            // File path row with action buttons
            var actionRow = new Grid { Margin = new Thickness(0, 10, 0, 0) };
            actionRow.ColumnDefinitions.Add(new ColumnDefinition());
            actionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            actionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var pathText = new TextBlock
            {
                Text = filePath,
                Foreground = new SolidColorBrush(Color.FromRgb(107, 107, 123)),
                FontSize = 11,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(pathText, 0);
            actionRow.Children.Add(pathText);

            var openBtn = CreateActionButton("Открыть", PackIconKind.OpenInNew, accentBrush);
            openBtn.MouseLeftButtonUp += (_, _) => OpenFile(filePath);
            Grid.SetColumn(openBtn, 1);
            actionRow.Children.Add(openBtn);

            var folderBtn = CreateActionButton("Папка", PackIconKind.FolderOpenOutline, GrayText);
            folderBtn.MouseLeftButtonUp += (_, _) => OpenFolder(filePath);
            Grid.SetColumn(folderBtn, 2);
            actionRow.Children.Add(folderBtn);

            outerStack.Children.Add(actionRow);

            card.Child = outerStack;
            return card;
        }

        private static Border CreateActionButton(string text, PackIconKind icon, Brush foreground)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(6, 0, 0, 0),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new PackIcon
            {
                Kind = icon, Width = 14, Height = 14,
                Foreground = foreground,
                VerticalAlignment = VerticalAlignment.Center
            });
            sp.Children.Add(new TextBlock
            {
                Text = text,
                Foreground = foreground,
                FontSize = 11,
                Margin = new Thickness(5, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            });

            border.Child = sp;
            return border;
        }

        private static void OpenFile(string path)
        {
            try
            {
                if (File.Exists(path))
                    Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch { }
        }

        private static void OpenFolder(string path)
        {
            try
            {
                string? dir = Path.GetDirectoryName(path);
                if (dir != null && Directory.Exists(dir))
                    Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
            }
            catch { }
        }

        // ── Clear history ───────────────────────────────

        private void ClearHistory_Click(object sender, MouseButtonEventArgs e)
        {
            Database.ClearReportHistory();
            ReportsListPanel.Children.Clear();
            _reportCounter = 0;
            EmptyListText.Visibility = Visibility.Visible;
            ReportsListPanel.Children.Add(EmptyListText);
        }

        // ── Quick export helpers ────────────────────────

        private void QuickExportPdf_Click(object sender, RoutedEventArgs e) => QuickExport(pdf: true);
        private void QuickExportExcel_Click(object sender, RoutedEventArgs e) => QuickExport(pdf: false);

        private void QuickExportComparison_Click(object sender, RoutedEventArgs e)
        {
            string company = CbCompany.SelectedItem as string ?? FinancialService.DefaultCompany;
            var (latest, prev) = GetSelectedPeriodPair(company);
            if (latest == null) { MessageBox.Show("Нет данных. Выберите период.", "Внимание"); return; }
            var indicators = FinancialService.CalculateAll(latest, prev);
            double index = FinancialService.CalculateOverallIndex(indicators);

            try
            {
                string path = ExportService.ExportExcel(company, "Сравнение с нормативами", indicators, index, latest);
                OpenFile(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void QuickExport(bool pdf)
        {
            string company = CbCompany.SelectedItem as string ?? FinancialService.DefaultCompany;
            var (latest, prev) = GetSelectedPeriodPair(company);
            if (latest == null) { MessageBox.Show("Нет данных. Выберите период.", "Внимание"); return; }
            var indicators = FinancialService.CalculateAll(latest, prev);
            double index = FinancialService.CalculateOverallIndex(indicators);

            try
            {
                string path = pdf
                    ? ExportService.ExportPdf(company, "Финансовые показатели", indicators, index, latest)
                    : ExportService.ExportExcel(company, "Финансовые показатели", indicators, index, latest);
                OpenFile(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenHelp_Click(object sender, MouseButtonEventArgs e)
        {
            var help = new HelpWindow { Owner = Window.GetWindow(this) };
            help.ShowDialog();
        }

        private (FinancialPeriod? selected, FinancialPeriod? previous) GetSelectedPeriodPair(string company)
        {
            if (_periodsList.Count == 0 || CbPeriod.SelectedIndex < 0)
            {
                var fallback = Database.GetFinancialPeriods(company);
                if (fallback.Count == 0) return (null, null);
                return (fallback.Last(), fallback.Count > 1 ? fallback[^2] : null);
            }
            int idx = CbPeriod.SelectedIndex;
            var sel = _periodsList[idx];
            var prv = idx > 0 ? _periodsList[idx - 1] : null;
            return (sel, prv);
        }
    }
}
