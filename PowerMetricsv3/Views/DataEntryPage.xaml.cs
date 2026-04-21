using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using PowerMetricsv3.Data;
using PowerMetricsv3.Models;
using ClosedXML.Excel;
using Microsoft.Win32;

namespace PowerMetricsv3.Views
{
    public partial class DataEntryPage : Page
    {
        private static readonly string[] MonthNames =
        [
            "Январь", "Февраль", "Март", "Апрель", "Май", "Июнь",
            "Июль", "Август", "Сентябрь", "Октябрь", "Ноябрь", "Декабрь"
        ];

        private string? _selectedFilePath;

        public DataEntryPage()
        {
            InitializeComponent();
            Loaded += DataEntryPage_Loaded;
        }

        private void DataEntryPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadStats();
            SetupFileDragDrop();
        }

        private void LoadStats()
        {
            var companies = Database.GetCompanies();
            var totalRecords = Database.GetFinancialDataCount();

            TbTotalRecords.Text = totalRecords.ToString();
            TbTotalCompanies.Text = companies.Count.ToString();
            TbLastUpdate.Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
            
            // Load filter companies
            CbFilterCompany.Items.Clear();
            CbFilterCompany.Items.Add("Все");
            foreach (var c in companies)
                CbFilterCompany.Items.Add(c);
            CbFilterCompany.SelectedIndex = 0;
        }

        private void SetupFileDragDrop()
        {
            AllowDrop = true;
            DragEnter += (s, e) =>
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                    e.Effects = DragDropEffects.Copy;
                else
                    e.Effects = DragDropEffects.None;
                e.Handled = true;
            };
            DragOver += (s, e) =>
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                    e.Effects = DragDropEffects.Copy;
                else
                    e.Effects = DragDropEffects.None;
                e.Handled = true;
            };
            Drop += (s, e) =>
            {
                if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
                {
                    var file = files[0];
                    if (file.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                    {
                        SelectFile(file);
                    }
                    else
                    {
                        MessageBox.Show("Пожалуйста, выберите файл формата .xlsx", "PowerMetrics", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                e.Handled = true;
            };
        }

        private void FileSelectionArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            BtnSelectFile_Click(null, null);
        }

        private void BtnSelectFile_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Excel файлы (*.xlsx)|*.xlsx|Все файлы (*.*)|*.*",
                Title = "Выберите Excel файл"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                SelectFile(openFileDialog.FileName);
            }
        }

        private void SelectFile(string filePath)
        {
            _selectedFilePath = filePath;
            var fileName = Path.GetFileName(filePath);
            TbSelectedFile.Text = $"✓ {fileName}";
            BtnImport.IsEnabled = true;
        }

        private void BtnImport_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedFilePath))
            {
                MessageBox.Show("Сначала выберите файл Excel.", "PowerMetrics", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!File.Exists(_selectedFilePath))
            {
                MessageBox.Show("Файл не найден.", "PowerMetrics", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var periods = ReadExcelFile(_selectedFilePath);
                
                if (periods.Count == 0)
                {
                    MessageBox.Show("В файле не найдены данные для импорта.", "PowerMetrics", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                ImportPeriods(periods);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при чтении файла:\n{ex.Message}", "PowerMetrics", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private List<FinancialPeriod> ReadExcelFile(string filePath)
        {
            var periods = new List<FinancialPeriod>();

            using (var workbook = new XLWorkbook(filePath))
            {
                var worksheet = workbook.Worksheets.FirstOrDefault();
                if (worksheet == null)
                    return periods;

                var rows = worksheet.RangeUsed().RowsUsed().ToList();
                if (rows.Count < 2)
                    return periods;

                // Получить индексы столбцов из заголовка
                var headerRow = rows[0];
                var headers = new Dictionary<string, int>();
                
                var requiredHeaders = new[]
                {
                    "Company", "Year", "Month", "CurrentAssets", "NonCurrentAssets",
                    "Inventories", "Receivables", "Cash", "Equity", "LongTermLiabilities",
                    "ShortTermLiabilities", "Revenue", "CostOfGoodsSold", "OperatingExpenses", "NetProfit"
                };

                for (int col = 1; col <= (headerRow.LastCellUsed()?.Address.ColumnNumber ?? 0); col++)
                {
                    var headerCell = headerRow.Cell(col);
                    var headerValue = headerCell.GetString().Trim();
                    headers[headerValue] = col;
                }

                // Проверить наличие всех необходимых столбцов
                foreach (var required in requiredHeaders)
                {
                    if (!headers.ContainsKey(required))
                        throw new Exception($"Столбец '{required}' не найден в Excel файле.");
                }

                // Читать данные из остальных строк
                ProgressPanel.Visibility = Visibility.Visible;
                ProgressBar.Maximum = rows.Count - 1;

                for (int i = 1; i < rows.Count; i++)
                {
                    var row = rows[i];
                    
                    ProgressBar.Value = i;
                    TbProgress.Text = $"Обработка... {i}/{rows.Count - 1}";
                    
                    try
                    {
                        var period = new FinancialPeriod
                        {
                            Company = row.Cell(headers["Company"]).GetString().Trim(),
                            Year = (int)row.Cell(headers["Year"]).GetValue<double>(),
                            Month = (int)row.Cell(headers["Month"]).GetValue<double>(),
                            CurrentAssets = row.Cell(headers["CurrentAssets"]).GetValue<double>(),
                            NonCurrentAssets = row.Cell(headers["NonCurrentAssets"]).GetValue<double>(),
                            Inventories = row.Cell(headers["Inventories"]).GetValue<double>(),
                            Receivables = row.Cell(headers["Receivables"]).GetValue<double>(),
                            Cash = row.Cell(headers["Cash"]).GetValue<double>(),
                            Equity = row.Cell(headers["Equity"]).GetValue<double>(),
                            LongTermLiabilities = row.Cell(headers["LongTermLiabilities"]).GetValue<double>(),
                            ShortTermLiabilities = row.Cell(headers["ShortTermLiabilities"]).GetValue<double>(),
                            Revenue = row.Cell(headers["Revenue"]).GetValue<double>(),
                            CostOfGoodsSold = row.Cell(headers["CostOfGoodsSold"]).GetValue<double>(),
                            OperatingExpenses = row.Cell(headers["OperatingExpenses"]).GetValue<double>(),
                            NetProfit = row.Cell(headers["NetProfit"]).GetValue<double>()
                        };

                        if (!string.IsNullOrWhiteSpace(period.Company) && period.Year >= 2000 && period.Year <= 2100 && period.Month >= 1 && period.Month <= 12)
                        {
                            periods.Add(period);
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Ошибка при чтении строки {i + 1}: {ex.Message}");
                    }
                }

                ProgressPanel.Visibility = Visibility.Collapsed;
            }

            return periods;
        }

        private void ImportPeriods(List<FinancialPeriod> periods)
        {
            int successCount = 0;
            int skipCount = 0;

            ProgressPanel.Visibility = Visibility.Visible;
            ProgressBar.Maximum = periods.Count;
            ProgressBar.Value = 0;

            foreach (var period in periods)
            {
                ProgressBar.Value++;
                TbProgress.Text = $"Импортирование... {ProgressBar.Value}/{periods.Count}";

                try
                {
                    // Проверить, существует ли уже такой период
                    var existing = Database.GetFinancialPeriods(period.Company)
                        .FirstOrDefault(p => p.Year == period.Year && p.Month == period.Month);

                    if (existing != null)
                    {
                        skipCount++;
                        continue;
                    }

                    Database.AddFinancialPeriod(period);
                    Database.LogAction("user", "Данные", "Импорт периода", $"{period.Company} — {MonthNames[period.Month - 1]} {period.Year}");
                    successCount++;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка при добавлении периода: {ex.Message}");
                }
            }

            ProgressPanel.Visibility = Visibility.Collapsed;

            var message = $"Импорт завершён!\n\n✓ Успешно импортировано: {successCount}\n⊘ Пропущено (уже существует): {skipCount}";
            MessageBox.Show(message, "PowerMetrics", MessageBoxButton.OK, MessageBoxImage.Information);

            // Очистить выбранный файл
            _selectedFilePath = null;
            TbSelectedFile.Text = "";
            BtnImport.IsEnabled = false;

            // Обновить статистику и таблицу
            LoadStats();
            RefreshTable();
        }

        private void CbFilterCompany_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshTable();
        }

        private void RefreshTable()
        {
            DataTablePanel.Children.Clear();

            var selected = CbFilterCompany.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(selected) || selected == "Все")
            {
                TbNoData.Visibility = Visibility.Visible;
                TbNoData.Text = "Выберите предприятие для просмотра данных";
                return;
            }

            var periods = Database.GetFinancialPeriods(selected);
            if (periods.Count == 0)
            {
                TbNoData.Visibility = Visibility.Visible;
                TbNoData.Text = "Нет данных для выбранного предприятия";
                return;
            }

            TbNoData.Visibility = Visibility.Collapsed;

            // Header row
            var header = CreateTableRow(
                "Период", "ОА", "ВнА", "Запасы", "ДС", "СК", "Выручка", "ЧП", "",
                isHeader: true);
            DataTablePanel.Children.Add(header);

            for (int i = 0; i < periods.Count; i++)
            {
                var p = periods[i];
                var row = CreateTableRow(
                    p.PeriodLabel,
                    FormatNum(p.CurrentAssets),
                    FormatNum(p.NonCurrentAssets),
                    FormatNum(p.Inventories),
                    FormatNum(p.Cash),
                    FormatNum(p.Equity),
                    FormatNum(p.Revenue),
                    FormatNum(p.NetProfit),
                    "✕",
                    isHeader: false,
                    isEven: i % 2 == 0,
                    deleteAction: () => DeletePeriod(p));
                DataTablePanel.Children.Add(row);
            }
        }

        private void DeletePeriod(FinancialPeriod p)
        {
            var result = MessageBox.Show(
                $"Удалить данные за {p.PeriodLabel} для «{p.Company}»?",
                "PowerMetrics", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                Database.DeleteFinancialPeriod(p.Company, p.Year, p.Month);
                Database.LogAction("user", "Данные", "Удаление периода", $"{p.Company} — {p.PeriodLabel}");
                LoadStats();
                RefreshTable();
            }
        }

        private static Border CreateTableRow(
            string c1, string c2, string c3, string c4, string c5,
            string c6, string c7, string c8, string c9,
            bool isHeader, bool isEven = false, Action? deleteAction = null)
        {
            var bg = isHeader
                ? new SolidColorBrush(Color.FromArgb(0x33, 0x59, 0x0D, 0xF2))
                : isEven
                    ? new SolidColorBrush(Color.FromArgb(0x0A, 0xFF, 0xFF, 0xFF))
                    : Brushes.Transparent;

            var fg = isHeader ? Brushes.White : new SolidColorBrush(Color.FromRgb(0xD1, 0xD5, 0xDB));
            var weight = isHeader ? FontWeights.SemiBold : FontWeights.Normal;
            var fontSize = isHeader ? 11.0 : 12.0;

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });

            string[] values = [c1, c2, c3, c4, c5, c6, c7, c8];
            for (int i = 0; i < values.Length; i++)
            {
                var tb = new TextBlock
                {
                    Text = values[i],
                    Foreground = fg,
                    FontWeight = weight,
                    FontSize = fontSize,
                    VerticalAlignment = VerticalAlignment.Center,
                    Padding = new Thickness(8, 0, 8, 0)
                };
                Grid.SetColumn(tb, i);
                grid.Children.Add(tb);
            }

            if (!isHeader && deleteAction != null)
            {
                var btn = new Button
                {
                    Content = "✕",
                    Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x6B, 0x6B)),
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    FontSize = 14,
                    Cursor = System.Windows.Input.Cursors.Hand,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    ToolTip = "Удалить"
                };
                btn.Click += (_, _) => deleteAction();
                Grid.SetColumn(btn, 8);
                grid.Children.Add(btn);
            }

            return new Border
            {
                Background = bg,
                CornerRadius = isHeader ? new CornerRadius(8, 8, 0, 0) : new CornerRadius(0),
                Padding = new Thickness(0, 10, 0, 10),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x15, 0xFF, 0xFF, 0xFF)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = grid
            };
        }

        private static string FormatNum(double value)
        {
            return value >= 1000
                ? (value / 1000).ToString("N1", CultureInfo.GetCultureInfo("ru-RU")) + " тыс."
                : value.ToString("N0", CultureInfo.GetCultureInfo("ru-RU"));
        }
    }
}
