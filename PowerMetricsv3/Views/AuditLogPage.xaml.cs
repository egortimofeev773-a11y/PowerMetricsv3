using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PowerMetricsv3.Data;
using PowerMetricsv3.Models;

namespace PowerMetricsv3.Views
{
    public partial class AuditLogPage : Page
    {
        private static readonly Dictionary<string, (Color Bg, Color Fg)> CategoryColors = new()
        {
            ["Авторизация"] = (Color.FromArgb(0x20, 0x8B, 0x5C, 0xF6), Color.FromRgb(0xA7, 0x8B, 0xFA)),
            ["Админ"]       = (Color.FromArgb(0x20, 0xF4, 0x3F, 0x5E), Color.FromRgb(0xFB, 0x71, 0x85)),
            ["Данные"]      = (Color.FromArgb(0x20, 0x3B, 0x82, 0xF6), Color.FromRgb(0x60, 0xA5, 0xFA)),
            ["Система"]     = (Color.FromArgb(0x20, 0x10, 0xB9, 0x81), Color.FromRgb(0x34, 0xD3, 0x99)),
        };

        public AuditLogPage()
        {
            InitializeComponent();
            Loaded += AuditLogPage_Loaded;
        }

        private void AuditLogPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadFilters();
            LoadStats();
            RefreshTable();
        }

        private void LoadFilters()
        {
            CbFilterUser.Items.Clear();
            CbFilterUser.Items.Add("Все");
            foreach (var u in Database.GetAuditLogUsers())
                CbFilterUser.Items.Add(u);
            CbFilterUser.SelectedIndex = 0;

            CbFilterCategory.Items.Clear();
            CbFilterCategory.Items.Add("Все");
            CbFilterCategory.Items.Add("Авторизация");
            CbFilterCategory.Items.Add("Админ");
            CbFilterCategory.Items.Add("Данные");
            CbFilterCategory.Items.Add("Система");
            CbFilterCategory.SelectedIndex = 0;
        }

        private void LoadStats()
        {
            var (total, today, unique) = Database.GetAuditLogStats();
            TbTotalEntries.Text = total.ToString();
            TbTodayEntries.Text = today.ToString();
            TbUniqueUsers.Text = unique.ToString();
        }

        private void Filter_Changed(object sender, object e)
        {
            if (!IsLoaded) return;
            RefreshTable();
        }

        private void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            CbFilterUser.SelectedIndex = 0;
            CbFilterCategory.SelectedIndex = 0;
            DpFrom.SelectedDate = null;
            DpTo.SelectedDate = null;
            RefreshTable();
        }

        private void BtnClearLog_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Вы уверены, что хотите очистить весь журнал действий?\nЭто действие необратимо.",
                "PowerMetrics", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                Database.ClearAuditLog();
                LoadStats();
                RefreshTable();
            }
        }

        private void RefreshTable()
        {
            LogTablePanel.Children.Clear();

            var filterUser = CbFilterUser.SelectedItem?.ToString();
            var filterCategory = CbFilterCategory.SelectedItem?.ToString();
            DateTime? from = DpFrom.SelectedDate;
            DateTime? to = DpTo.SelectedDate;

            var logs = Database.GetAuditLogs(filterUser, filterCategory, from, to);

            if (logs.Count == 0)
            {
                TbNoData.Visibility = Visibility.Visible;
                TbNoData.Text = "Нет записей по заданным фильтрам";
                TbResultCount.Text = "";
                return;
            }

            TbNoData.Visibility = Visibility.Collapsed;
            TbResultCount.Text = $"Показано записей: {logs.Count}";

            // Header
            var header = CreateLogRow(null, isHeader: true);
            LogTablePanel.Children.Add(header);

            for (int i = 0; i < logs.Count; i++)
            {
                var row = CreateLogRow(logs[i], isHeader: false, isEven: i % 2 == 0);
                LogTablePanel.Children.Add(row);
            }
        }

        private static Border CreateLogRow(AuditLogEntry? entry, bool isHeader, bool isEven = false)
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
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });  // Дата
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });  // Пользователь
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });  // Категория
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });  // Действие
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Детали

            if (isHeader)
            {
                string[] headers = ["Дата и время", "Пользователь", "Категория", "Действие", "Детали"];
                for (int i = 0; i < headers.Length; i++)
                {
                    var tb = new TextBlock
                    {
                        Text = headers[i],
                        Foreground = fg,
                        FontWeight = weight,
                        FontSize = fontSize,
                        VerticalAlignment = VerticalAlignment.Center,
                        Padding = new Thickness(10, 0, 8, 0)
                    };
                    Grid.SetColumn(tb, i);
                    grid.Children.Add(tb);
                }
            }
            else if (entry != null)
            {
                // Date
                var tbDate = new TextBlock
                {
                    Text = entry.Timestamp.ToString("dd.MM.yyyy HH:mm:ss"),
                    Foreground = fg,
                    FontSize = fontSize,
                    FontWeight = weight,
                    VerticalAlignment = VerticalAlignment.Center,
                    Padding = new Thickness(10, 0, 8, 0)
                };
                Grid.SetColumn(tbDate, 0);
                grid.Children.Add(tbDate);

                // User
                var tbUser = new TextBlock
                {
                    Text = entry.UserLogin,
                    Foreground = fg,
                    FontSize = fontSize,
                    FontWeight = weight,
                    VerticalAlignment = VerticalAlignment.Center,
                    Padding = new Thickness(10, 0, 8, 0)
                };
                Grid.SetColumn(tbUser, 1);
                grid.Children.Add(tbUser);

                // Category badge
                var defaultColor = (Bg: Color.FromArgb(0x20, 0x9C, 0xA3, 0xAF), Fg: Color.FromRgb(0x9C, 0xA3, 0xAF));
                var catColors = CategoryColors.TryGetValue(entry.Category, out var cc) ? cc : defaultColor;
                var badge = new Border
                {
                    Background = new SolidColorBrush(catColors.Bg),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 3, 8, 3),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 0, 8, 0),
                    Child = new TextBlock
                    {
                        Text = entry.Category,
                        Foreground = new SolidColorBrush(catColors.Fg),
                        FontSize = 10,
                        FontWeight = FontWeights.SemiBold
                    }
                };
                Grid.SetColumn(badge, 2);
                grid.Children.Add(badge);

                // Action
                var tbAction = new TextBlock
                {
                    Text = entry.Action,
                    Foreground = Brushes.White,
                    FontSize = fontSize,
                    FontWeight = FontWeights.Medium,
                    VerticalAlignment = VerticalAlignment.Center,
                    Padding = new Thickness(10, 0, 8, 0)
                };
                Grid.SetColumn(tbAction, 3);
                grid.Children.Add(tbAction);

                // Details
                var tbDetails = new TextBlock
                {
                    Text = entry.Details,
                    Foreground = fg,
                    FontSize = fontSize,
                    FontWeight = weight,
                    VerticalAlignment = VerticalAlignment.Center,
                    Padding = new Thickness(10, 0, 8, 0),
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Grid.SetColumn(tbDetails, 4);
                grid.Children.Add(tbDetails);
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
    }
}
