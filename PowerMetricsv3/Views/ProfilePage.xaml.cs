using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using MaterialDesignThemes.Wpf;
using Microsoft.Win32;
using PowerMetricsv3.Data;
using PowerMetricsv3.Services;

namespace PowerMetricsv3.Views
{
    public partial class ProfilePage : Page
    {
        public ProfilePage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            var login = (Application.Current.MainWindow as MainWindow)?.CurrentLogin;

            PopulateUserInfo(login);
            PopulateStatBlocks();
            PopulateCompanyCards();
        }

        private void PopulateUserInfo(string? login)
        {
            if (string.IsNullOrEmpty(login))
                return;

            var info = Database.GetUserInfo(login);
            if (info is null)
                return;

            var (fullName, position, role) = info.Value;

            UserFullName.Text = fullName;
            UserPosition.Text = position;

            string roleDisplay = role switch
            {
                "Administrator" => "Администратор",
                "Analyst" => "Аналитик",
                "Manager" => "Менеджер",
                _ => role
            };
            UserRole.Text = roleDisplay;
            LastActivity.Text = $"ПОСЛЕДНЯЯ АКТИВНОСТЬ: {DateTime.Now:dd.MM.yyyy HH:mm}";

            // Avatar initials (first letters of first two words)
            var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            AvatarInitials.Text = parts.Length >= 2
                ? $"{parts[0][0]}{parts[1][0]}".ToUpper()
                : fullName.Length > 0 ? fullName[..1].ToUpper() : "?";

            // Load avatar image if available
            LoadAvatar(login);

            // Populate detail panel
            DetailLogin.Text = login;
            DetailRole.Text = roleDisplay;
            DetailPosition.Text = position;

            // Get extended info from users list
            var allUsers = Database.GetAllUsers();
            var userEntry = allUsers.FirstOrDefault(u => u.Login == login);
            if (userEntry.Login != null)
            {
                DetailCreatedAt.Text = userEntry.CreatedAt != DateTime.MinValue
                    ? userEntry.CreatedAt.ToString("dd.MM.yyyy HH:mm")
                    : "—";

                if (userEntry.IsActive)
                {
                    DetailStatus.Text = "Активен";
                    DetailStatus.Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129));
                    DetailStatusDot.Fill = new SolidColorBrush(Color.FromRgb(16, 185, 129));
                }
                else
                {
                    DetailStatus.Text = "Заблокирован";
                    DetailStatus.Foreground = new SolidColorBrush(Color.FromRgb(248, 113, 113));
                    DetailStatusDot.Fill = new SolidColorBrush(Color.FromRgb(248, 113, 113));
                }
            }

            var lastSeen = Database.GetLastSeen(login);
            DetailLastSeen.Text = lastSeen.HasValue
                ? lastSeen.Value.ToString("dd.MM.yyyy HH:mm")
                : "—";
        }

        private void LoadAvatar(string? login)
        {
            if (string.IsNullOrEmpty(login)) return;

            var avatarPath = Database.GetUserAvatar(login);
            if (avatarPath != null && File.Exists(avatarPath))
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new Uri(avatarPath, UriKind.Absolute);
                    bitmap.EndInit();
                    bitmap.Freeze();

                    AvatarImageBrush.ImageSource = bitmap;
                    AvatarImageEllipse.Visibility = Visibility.Visible;
                    AvatarInitials.Visibility = Visibility.Collapsed;
                }
                catch
                {
                    AvatarImageEllipse.Visibility = Visibility.Collapsed;
                    AvatarInitials.Visibility = Visibility.Visible;
                }
            }
            else
            {
                AvatarImageEllipse.Visibility = Visibility.Collapsed;
                AvatarInitials.Visibility = Visibility.Visible;
            }
        }

        private void ChangeAvatar_Click(object sender, MouseButtonEventArgs e)
        {
            var login = (Application.Current.MainWindow as MainWindow)?.CurrentLogin;
            if (string.IsNullOrEmpty(login)) return;

            var dialog = new OpenFileDialog
            {
                Title = "Выберите аватарку",
                Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp;*.gif|Все файлы|*.*"
            };

            if (dialog.ShowDialog() != true) return;

            try
            {
                var avatarsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "avatars");
                Directory.CreateDirectory(avatarsDir);

                string ext = Path.GetExtension(dialog.FileName);
                string destFile = Path.Combine(avatarsDir, $"{login}{ext}");

                File.Copy(dialog.FileName, destFile, overwrite: true);

                Database.UpdateUserAvatar(login, destFile);

                LoadAvatar(login);

                // Refresh avatar in MainWindow dashboard
                if (Application.Current.MainWindow is MainWindow mw)
                    mw.RefreshDashboardAvatar();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось сохранить аватар: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PopulateStatBlocks()
        {
            var companies = Database.GetCompanies();
            int totalPeriods = 0;
            string lastCompany = "—";

            foreach (var c in companies)
            {
                var periods = Database.GetFinancialPeriods(c);
                totalPeriods += periods.Count;
                if (periods.Count > 0)
                    lastCompany = c;
            }

            AnalysisCount.Text = totalPeriods.ToString();
            AnalysisTrend.Text = $"+{companies.Count} компании";
            ReportsCount.Text = companies.Count.ToString();
            LastAnalysisCompany.Text = lastCompany;
        }

        private void PopulateCompanyCards()
        {
            CompanyCardsPanel.Children.Clear();
            var companies = Database.GetCompanies();

            foreach (var company in companies)
            {
                var periods = Database.GetFinancialPeriods(company);
                if (periods.Count == 0) continue;

                var last = periods[^1];
                var results = FinancialService.CalculateAll(last);
                double index = FinancialService.CalculateOverallIndex(results);
                string status = FinancialService.GetOverallStatus(index);

                var card = CreateCompanyCard(company, periods.Count, index, status, last);
                CompanyCardsPanel.Children.Add(card);
            }

            CompanyCardsPanel.Columns = Math.Max(companies.Count, 1);
        }

        private Border CreateCompanyCard(string company, int periodCount, double index, string status, Models.FinancialPeriod last)
        {
            var statusColor = index >= 70 ? Color.FromRgb(16, 185, 129)
                            : index >= 40 ? Color.FromRgb(251, 191, 36)
                            : Color.FromRgb(248, 113, 113);

            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(21, 18, 37)),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14),
                BorderBrush = new SolidColorBrush(Color.FromRgb(15, 14, 26)),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 12, 0),
            };

            border.MouseEnter += (_, _) =>
            {
                border.BorderBrush = (Brush)FindResource("PmPrimaryLightBrush");
                border.Effect = new DropShadowEffect
                {
                    Color = Color.FromArgb(56, 91, 140, 246),
                    BlurRadius = 18,
                    ShadowDepth = 0,
                    Opacity = 0.22
                };
            };
            border.MouseLeave += (_, _) =>
            {
                border.BorderBrush = new SolidColorBrush(Color.FromRgb(15, 14, 26));
                border.Effect = null;
            };

            var stack = new StackPanel();

            // Company name
            var nameBlock = new TextBlock
            {
                Text = company,
                Foreground = Brushes.White,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 0, 8)
            };
            stack.Children.Add(nameBlock);

            // Period count
            var periodBlock = new TextBlock
            {
                Text = $"Периодов: {periodCount}",
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 6)
            };
            stack.Children.Add(periodBlock);

            // Last period
            string monthName = new DateTime(last.Year, last.Month, 1).ToString("MMMM yyyy", new CultureInfo("ru-RU"));
            var lastPeriodBlock = new TextBlock
            {
                Text = $"Последний: {monthName}",
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 10)
            };
            stack.Children.Add(lastPeriodBlock);

            // Index row
            var indexRow = new StackPanel { Orientation = Orientation.Horizontal };

            var indexLabel = new TextBlock
            {
                Text = "Индекс: ",
                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            indexRow.Children.Add(indexLabel);

            var indexValue = new TextBlock
            {
                Text = $"{index:F1}%",
                Foreground = new SolidColorBrush(statusColor),
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            indexRow.Children.Add(indexValue);

            var statusTag = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(30, statusColor.R, statusColor.G, statusColor.B)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(10, 0, 0, 0),
                Child = new TextBlock
                {
                    Text = status,
                    Foreground = new SolidColorBrush(statusColor),
                    FontSize = 11,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            indexRow.Children.Add(statusTag);

            stack.Children.Add(indexRow);
            border.Child = stack;
            return border;
        }
    }
}
