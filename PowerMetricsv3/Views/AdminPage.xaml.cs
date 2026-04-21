using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MaterialDesignThemes.Wpf;
using PowerMetricsv3.Data;

namespace PowerMetricsv3.Views
{
    public partial class AdminPage : Page
    {
        private List<(int Id, string Login, string FullName, string Position, string Role, bool IsActive, DateTime CreatedAt)> _allUsers = new();
        private string _currentFilter = "Все";

        private static readonly Brush GrayText = new SolidColorBrush(Color.FromRgb(156, 163, 175));

        private static readonly Dictionary<string, (string RoleLabel, Color RoleColor)> RoleMap = new()
        {
            ["Administrator"] = ("АДМИНИСТРАТОР", Color.FromRgb(139, 92, 246)),
            ["Analyst"]       = ("АНАЛИТИК",      Color.FromRgb(59, 130, 246)),
            ["Viewer"]        = ("ПРОСМОТР",      Color.FromRgb(156, 163, 175)),
        };

        public AdminPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            RefreshData();
        }

        // ── Data ──

        private void RefreshData()
        {
            _allUsers = Database.GetAllUsers();
            UpdateStats();
            RenderUsers();
        }

        private void UpdateStats()
        {
            TbTotalUsers.Text = _allUsers.Count.ToString();
            TbActiveUsers.Text = _allUsers.Count(u => u.IsActive).ToString();
            TbNewUsers.Text = _allUsers.Count(u => u.CreatedAt.Year == DateTime.Now.Year && u.CreatedAt.Month == DateTime.Now.Month).ToString();
        }

        private void RenderUsers()
        {
            UsersListPanel.Children.Clear();

            var filtered = _currentFilter switch
            {
                "Админы" => _allUsers.Where(u => u.Role == "Administrator").ToList(),
                "Аналитики" => _allUsers.Where(u => u.Role == "Analyst").ToList(),
                _ => _allUsers
            };

            foreach (var user in filtered)
                UsersListPanel.Children.Add(CreateUserRow(user));

            TbUsersCount.Text = $"Показано {filtered.Count} из {_allUsers.Count} пользователей";
        }

        // ── Row builder ──

        private UIElement CreateUserRow(
            (int Id, string Login, string FullName, string Position, string Role, bool IsActive, DateTime CreatedAt) user)
        {
            var grid = new Grid { Margin = new Thickness(0, 0, 0, 2) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.2, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.8, GridUnitType.Star) });

            var row = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(10, 255, 255, 255)),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(0, 10, 0, 10),
                Margin = new Thickness(0, 2, 0, 2),
                Child = grid
            };

            // col 0: Avatar + Name
            var namePanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var initials = GetInitials(user.FullName);
            var avatarColor = GetAvatarColor(user.Role);
            var avatar = new Border
            {
                Width = 36, Height = 36,
                CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(Color.FromArgb(40, avatarColor.R, avatarColor.G, avatarColor.B)),
                Margin = new Thickness(0, 0, 10, 0),
                ClipToBounds = true
            };

            // Try to show user avatar image
            var avatarPath = Database.GetUserAvatarById(user.Id);
            if (avatarPath != null && File.Exists(avatarPath))
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.DecodePixelWidth = 72;
                    bitmap.UriSource = new Uri(avatarPath, UriKind.Absolute);
                    bitmap.EndInit();
                    bitmap.Freeze();

                    var ellipse = new System.Windows.Shapes.Ellipse
                    {
                        Width = 36, Height = 36,
                        Fill = new ImageBrush { ImageSource = bitmap, Stretch = Stretch.UniformToFill }
                    };
                    avatar.Child = ellipse;
                }
                catch
                {
                    avatar.Child = new TextBlock
                    {
                        Text = initials,
                        Foreground = new SolidColorBrush(avatarColor),
                        FontWeight = FontWeights.Bold,
                        FontSize = 12,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }
            }
            else
            {
                avatar.Child = new TextBlock
                {
                    Text = initials,
                    Foreground = new SolidColorBrush(avatarColor),
                    FontWeight = FontWeights.Bold,
                    FontSize = 12,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }
            namePanel.Children.Add(avatar);
            namePanel.Children.Add(new TextBlock
            {
                Text = user.FullName,
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetColumn(namePanel, 0);
            grid.Children.Add(namePanel);

            // col 1: Login
            var loginTb = new TextBlock
            {
                Text = user.Login,
                Foreground = GrayText,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(loginTb, 1);
            grid.Children.Add(loginTb);

            // col 2: Role badge
            if (!RoleMap.TryGetValue(user.Role, out var roleEntry))
                roleEntry = ("ПРОСМОТР", Color.FromRgb(156, 163, 175));
            string roleLabel = roleEntry.RoleLabel;
            Color roleColor = roleEntry.RoleColor;
            var roleBadge = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(30, roleColor.R, roleColor.G, roleColor.B)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 4, 10, 4),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left
            };
            roleBadge.Child = new TextBlock
            {
                Text = roleLabel,
                Foreground = new SolidColorBrush(roleColor),
                FontSize = 10,
                FontWeight = FontWeights.Bold
            };
            Grid.SetColumn(roleBadge, 2);
            grid.Children.Add(roleBadge);

            // col 3: Status dot
            var statusPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var dot = new Border
            {
                Width = 8, Height = 8,
                CornerRadius = new CornerRadius(4),
                Background = new SolidColorBrush(user.IsActive ? Color.FromRgb(16, 185, 129) : Color.FromRgb(107, 107, 123)),
                Margin = new Thickness(0, 0, 0, 0)
            };
            statusPanel.Children.Add(dot);
            Grid.SetColumn(statusPanel, 3);
            grid.Children.Add(statusPanel);

            // col 4: Date
            var dateTb = new TextBlock
            {
                Text = user.CreatedAt.ToString("dd.MM.yyyy"),
                Foreground = GrayText,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(dateTb, 4);
            grid.Children.Add(dateTb);

            // col 5: Action buttons
            var actionsPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

            var toggleBtn = new Border
            {
                Width = 28, Height = 28,
                CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)),
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 0, 4, 0),
                ToolTip = user.IsActive ? "Деактивировать" : "Активировать"
            };
            toggleBtn.Child = new PackIcon
            {
                Kind = user.IsActive ? PackIconKind.EyeOffOutline : PackIconKind.EyeOutline,
                Width = 14, Height = 14,
                Foreground = GrayText,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            int toggleId = user.Id;
            string toggleLogin = user.Login;
            bool toggleActive = user.IsActive;
            toggleBtn.MouseLeftButtonUp += (_, _) => { Database.ToggleUserActive(toggleId); Database.LogAction("admin", "Админ", toggleActive ? "Блокировка пользователя" : "Разблокировка пользователя", toggleLogin); RefreshData(); };
            actionsPanel.Children.Add(toggleBtn);

            var deleteBtn = new Border
            {
                Width = 28, Height = 28,
                CornerRadius = new CornerRadius(6),
                Background = new SolidColorBrush(Color.FromArgb(20, 244, 63, 94)),
                Cursor = Cursors.Hand,
                ToolTip = "Удалить"
            };
            deleteBtn.Child = new PackIcon
            {
                Kind = PackIconKind.DeleteOutline,
                Width = 14, Height = 14,
                Foreground = new SolidColorBrush(Color.FromRgb(244, 63, 94)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            int delId = user.Id;
            deleteBtn.MouseLeftButtonUp += (_, _) =>
            {
                if (MessageBox.Show($"Удалить пользователя «{user.FullName}»?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    Database.DeleteUser(delId);
                    Database.LogAction("admin", "Админ", "Удаление пользователя", user.FullName);
                    RefreshData();
                }
            };
            actionsPanel.Children.Add(deleteBtn);

            Grid.SetColumn(actionsPanel, 5);
            grid.Children.Add(actionsPanel);

            return row;
        }

        // ── Create user ──

        private void CreateUser_Click(object sender, RoutedEventArgs e)
        {
            string fullName = TbFullName.Text.Trim();
            string login = TbLogin.Text.Trim();
            string password = PbPassword.Password;
            string role = CbRole.SelectedIndex switch
            {
                0 => "Administrator",
                1 => "Analyst",
                _ => "Viewer"
            };

            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Заполните все поля.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!Database.AddUser(login, password, fullName, "Сотрудник", role))
            {
                MessageBox.Show("Пользователь с таким логином уже существует.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            Database.LogAction("admin", "Админ", "Создание пользователя", $"{fullName} ({login}) — {role}");

            ClearForm_Click(sender, e);
            RefreshData();
        }

        private void ClearForm_Click(object sender, RoutedEventArgs e)
        {
            TbFullName.Text = "";
            TbLogin.Text = "";
            PbPassword.Password = "";
            CbRole.SelectedIndex = 0;
        }

        // ── Filters ──

        private void FilterAll_Click(object sender, MouseButtonEventArgs e) => ApplyFilter("Все");
        private void FilterAdmin_Click(object sender, MouseButtonEventArgs e) => ApplyFilter("Админы");
        private void FilterAnalyst_Click(object sender, MouseButtonEventArgs e) => ApplyFilter("Аналитики");

        private void ApplyFilter(string filter)
        {
            _currentFilter = filter;

            var primary = (Brush)FindResource("PmPrimaryBrush");
            var inactive = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255));

            FilterAll.Background = filter == "Все" ? primary : inactive;
            FilterAdmin.Background = filter == "Админы" ? primary : inactive;
            FilterAnalyst.Background = filter == "Аналитики" ? primary : inactive;

            SetFilterText(FilterAll, filter == "Все");
            SetFilterText(FilterAdmin, filter == "Админы");
            SetFilterText(FilterAnalyst, filter == "Аналитики");

            RenderUsers();
        }

        private static void SetFilterText(Border border, bool active)
        {
            if (border.Child is TextBlock tb)
                tb.Foreground = active ? Brushes.White : new SolidColorBrush(Color.FromRgb(156, 163, 175));
        }

        // ── Helpers ──

        private static string GetInitials(string fullName)
        {
            var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
                return $"{parts[0][0]}.{parts[1][0]}";
            return parts.Length > 0 ? parts[0][..Math.Min(2, parts[0].Length)].ToUpper() : "?";
        }

        private static Color GetAvatarColor(string role) => role switch
        {
            "Administrator" => Color.FromRgb(139, 92, 246),
            "Analyst" => Color.FromRgb(59, 130, 246),
            _ => Color.FromRgb(156, 163, 175),
        };
    }
}
