using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using PowerMetricsv3.Data;
using PowerMetricsv3.Models;
using PowerMetricsv3.Services;
using PowerMetricsv3.Views;
using System.Windows.Threading;

namespace PowerMetricsv3
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private bool _isSidebarExpanded = false;
        private const double SidebarCollapsedWidth = 72.0;
        private const double SidebarExpandedWidth = 240.0;
        private DispatcherTimer? _lastSeenTimer;

        public string? CurrentLogin { get; set; }
        // Progress percent (0..100) — made a DependencyProperty for binding/animation
        public static readonly DependencyProperty ProgressPercentProperty = DependencyProperty.Register(
            nameof(ProgressPercent), typeof(double), typeof(MainWindow), new PropertyMetadata(0.0, OnProgressPercentChanged));

        public double ProgressPercent
        {
            get => (double)GetValue(ProgressPercentProperty);
            set => SetValue(ProgressPercentProperty, value);
        }

        public MainWindow()
        {
            InitializeComponent();

            Loaded += MainWindow_Loaded;
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void MenuToggleButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleSidebar();
        }

        private void ToggleSidebar()
        {
            _isSidebarExpanded = !_isSidebarExpanded;

            // animate width
            var widthAnim = new System.Windows.Media.Animation.DoubleAnimation(
                _isSidebarExpanded ? SidebarExpandedWidth : SidebarCollapsedWidth,
                TimeSpan.FromMilliseconds(220))
            { EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut } };
            SidebarBorder.BeginAnimation(WidthProperty, widthAnim);

            // animate labels: find children with Tag="SidebarLabel"
            foreach (var child in FindVisualChildren<System.Windows.Controls.TextBlock>(SidebarBorder))
            {
                if (child.Tag is string tag && tag == "SidebarLabel")
                {
                    // opacity
                    var opacityAnim = new System.Windows.Media.Animation.DoubleAnimation(_isSidebarExpanded ? 1.0 : 0.0, TimeSpan.FromMilliseconds(200))
                    { EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut } };
                    child.BeginAnimation(OpacityProperty, opacityAnim);

                    // translate X
                    if (child.RenderTransform is TranslateTransform tt)
                    {
                        var transAnim = new System.Windows.Media.Animation.DoubleAnimation(_isSidebarExpanded ? 0.0 : 10.0, TimeSpan.FromMilliseconds(200))
                        { EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut } };
                        tt.BeginAnimation(TranslateTransform.XProperty, transAnim);
                    }
                    // make clickable: ensure IsHitTestVisible true
                    child.IsHitTestVisible = true;
                }
            }
        }

        private void SidebarLabel_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is System.Windows.Controls.TextBlock tb)
            {
                // find the label text and act as if the corresponding icon button was clicked
                var label = tb.Text;
                // Simple routing: you can replace with navigation logic
                if (label == "Выход")
                {
                    // Sign out: open login window and close main window so user can re-authenticate
                    var login = new LoginWindow();
                    login.Show();
                    // close this main window
                    this.Close();
                    return;
                }

                if (label == "Профиль")
                {
                    try
                    {
                        ContentFrameNavigate(new Views.ProfilePage());
                    }
                    catch
                    {
                        MessageBox.Show("Не удалось открыть профиль.", "Навигация", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }

                    return;
                }

                if (label == "Справка")
                {
                    try
                    {
                        ContentFrameNavigate(new Views.FAQPage());
                    }
                    catch
                    {
                        MessageBox.Show("Не удалось открыть справку.", "Навигация", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }

                    return;
                }

                if (label == "Ввод данных")
                {
                    try
                    {
                        ContentFrameNavigate(new Views.DataEntryPage());
                    }
                    catch
                    {
                        MessageBox.Show("Не удалось открыть страницу ввода данных.", "Навигация", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }

                    return;
                }

                if (label == "Админ-панель")
                {
                    try
                    {
                        ContentFrameNavigate(new Views.AdminPage());
                    }
                    catch
                    {
                        MessageBox.Show("Не удалось открыть админ-панель.", "Навигация", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }

                    return;
                }

                if (label == "Предприятия")
                {
                    try
                    {
                        ContentFrameNavigate(new Views.EnterprisesPage());
                    }
                    catch
                    {
                        MessageBox.Show("Не удалось открыть страницу предприятий.", "Навигация", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }

                    return;
                }

                if (label == "Журнал действий")
                {
                    try
                    {
                        ContentFrameNavigate(new Views.AuditLogPage());
                    }
                    catch
                    {
                        MessageBox.Show("Не удалось открыть журнал действий.", "Навигация", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }

                    return;
                }

                if (label == "Сообщения")
                {
                    try
                    {
                        ContentFrameNavigate(new Views.MessengerPage());
                    }
                    catch
                    {
                        MessageBox.Show("Не удалось открыть мессенджер.", "Навигация", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }

                    return;
                }

                if (label == "Главная")
                {
                    // return to main dashboard: hide navigation frame and show main scroll content
                    try
                    {
                        if (this.ContentFrame != null)
                        {
                            this.ContentFrame.Visibility = Visibility.Collapsed;
                            this.ContentFrame.Content = null;
                        }

                        if (this.MainScroll != null)
                        {
                            this.MainScroll.Visibility = Visibility.Visible;
                        }

                        HeaderPageTitle.Text = "Главная";
                    }
                    catch
                    {
                        // ignore any issues restoring main view
                    }

                    return;
                }

                MessageBox.Show($"Нажата кнопка: {label}", "Навигация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            // Sign out: open login window and close main window
            var login = new LoginWindow();
            login.Show();
            this.Close();
        }

        private void SidebarButton_Click(object sender, RoutedEventArgs e)
        {
            // if button is inside sidebar, find associated label by searching sibling TextBlock with Tag="SidebarLabel"
            if (sender is Button btn)
            {
                var parent = VisualTreeHelper.GetParent(btn);
                // walk up until we find the StackPanel that contains the pair
                while (parent != null && !(parent is StackPanel))
                {
                    parent = VisualTreeHelper.GetParent(parent);
                }

                if (parent is StackPanel sp)
                {
                    foreach (var child in sp.Children)
                    {
                        if (child is TextBlock tb && tb.Tag is string tag && tag == "SidebarLabel")
                        {
                            // trigger same logic as clicking the label
                            SidebarLabel_Click(tb, null);
                            return;
                        }
                    }
                }

                // fallback: if tooltip present, use it
                if (btn.ToolTip is string tt && !string.IsNullOrWhiteSpace(tt))
                {
                    MessageBox.Show($"Нажата кнопка: {tt}", "Навигация", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        // Card click handlers: navigate to simple Pages in Views
        private void Card1_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // navigate to the indicators design page so user can preview it
            try
            {
                ContentFrameNavigate(new Views.IndicatorsPage());
            }
            catch
            {
                // fallback: show a message if navigation fails
                MessageBox.Show("Не удалось открыть страницу показателей.", "Навигация", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Card2_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                ContentFrameNavigate(new Views.ReportsPage());
            }
            catch
            {
                MessageBox.Show("Не удалось открыть страницу отчётов.", "Навигация", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Card3_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                ContentFrameNavigate(new Views.DynamicsPage());
            }
            catch
            {
                MessageBox.Show("Не удалось открыть страницу динамики.", "Навигация", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Card4_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                ContentFrameNavigate(new Views.ComparisonPage());
            }
            catch
            {
                MessageBox.Show("Не удалось открыть страницу сравнения.", "Навигация", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Card5_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                ContentFrameNavigate(new Views.TotalGragePage());
            }
            catch
            {
                MessageBox.Show("Не удалось открыть итоговую оценку.", "Навигация", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Card6_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                ContentFrameNavigate(new Views.ForecastingPage());
            }
            catch
            {
                MessageBox.Show("Не удалось открыть страницу прогнозирования.", "Навигация", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ContentFrameNavigate(Page page)
        {
            UpdateHeaderTitle(page);

            // Prefer the XAML-declared ContentFrame (x:Name="ContentFrame")
            try
            {
                if (this.ContentFrame != null)
                {
                    // hide the main scroll viewer to reveal the frame
                    if (this.MainScroll != null)
                        this.MainScroll.Visibility = Visibility.Collapsed;

                    this.ContentFrame.Visibility = Visibility.Visible;
                    this.ContentFrame.Navigate(page);
                    return;
                }
            }
            catch
            {
                // fallthrough to dynamic creation if for some reason named elements are not available
            }

            // Fallback: create frame dynamically without using empty element name lookups
            var frame = new System.Windows.Controls.Frame() { NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden };
            Grid.SetColumn(frame, 1);
            Grid.SetRow(frame, 1);
            var root = this.Content as Grid;
            root.Children.Add(frame);
            frame.Navigate(page);
        }

        private void UpdateHeaderTitle(Page page)
        {
            var title = page switch
            {
                Views.IndicatorsPage => "Показатели",
                Views.ReportsPage => "Отчёты",
                Views.DynamicsPage => "Динамика",
                Views.ComparisonPage => "Сравнение с нормативами",
                Views.TotalGragePage => "Итоговая оценка",
                Views.ForecastingPage => "Прогнозирование",
                Views.ProfilePage => "Профиль",
                Views.FAQPage => "Справка",
                Views.DataEntryPage => "Ввод данных",
                Views.AdminPage => "Админ-панель",
                Views.EnterprisesPage => "Предприятия",
                Views.AuditLogPage => "Журнал действий",
                Views.MessengerPage => "Сообщения",
                _ => page.Title ?? "Главная"
            };

            HeaderPageTitle.Text = title;
        }

        // utility: find visual children
        private static System.Collections.Generic.IEnumerable<T> FindVisualChildren<T>(DependencyObject depObj) where T : DependencyObject
        {
            if (depObj == null) yield break;
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(depObj); i++)
            {
                DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(depObj, i);
                if (child is T t) yield return t;
                foreach (T childOfChild in FindVisualChildren<T>(child))
                {
                    yield return childOfChild;
                }
            }
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            PopulateUserInfo();

            // Update online presence
            if (!string.IsNullOrWhiteSpace(CurrentLogin))
            {
                Database.UpdateLastSeen(CurrentLogin);
                _lastSeenTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
                _lastSeenTimer.Tick += (_, _) =>
                {
                    if (!string.IsNullOrWhiteSpace(CurrentLogin))
                        Database.UpdateLastSeen(CurrentLogin);
                };
                _lastSeenTimer.Start();
            }

            var months = new[] { "", "Января", "Февраля", "Марта", "Апреля", "Мая", "Июня",
                "Июля", "Августа", "Сентября", "Октября", "Ноября", "Декабря" };
            var now = DateTime.Now;
            if (DashSubtitle != null)
                DashSubtitle.Text = $"Ключевые показатели эффективности (KPI) на {now.Day} {months[now.Month]} {now.Year}";

            PopulateDashboardKpi();

            if (ProgressArc != null)
                ProgressArc.SizeChanged += (s, ev) => DrawProgressArc(ProgressPercent);
        }

        private void PopulateUserInfo()
        {
            if (string.IsNullOrWhiteSpace(CurrentLogin)) return;
            var info = Database.GetUserInfo(CurrentLogin);
            if (info == null) return;
            var (fullName, position, role) = info.Value;
            if (DashUserName != null) DashUserName.Text = fullName;
            if (DashUserRole != null)
                DashUserRole.Text = role switch { "Administrator" => "Администратор", "Analyst" => "Аналитик", "Manager" => "Менеджер", _ => position };
            if (DashUserAvatar != null && fullName.Length > 0)
                DashUserAvatar.Text = fullName[..1].ToUpper();

            if (role == "Administrator")
            {
                if (AdminSeparator != null) AdminSeparator.Visibility = Visibility.Visible;
                if (AdminSidebarItem != null) AdminSidebarItem.Visibility = Visibility.Visible;
                if (EnterprisesSidebarItem != null) EnterprisesSidebarItem.Visibility = Visibility.Visible;
                if (AuditLogSidebarItem != null) AuditLogSidebarItem.Visibility = Visibility.Visible;
            }

            LoadDashboardAvatar();
        }

        public void RefreshDashboardAvatar()
        {
            LoadDashboardAvatar();
        }

        private void LoadDashboardAvatar()
        {
            if (string.IsNullOrWhiteSpace(CurrentLogin)) return;

            var avatarPath = Database.GetUserAvatar(CurrentLogin);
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

                    if (DashAvatarImageBrush != null)
                    {
                        DashAvatarImageBrush.ImageSource = bitmap;
                        DashAvatarImageEllipse.Visibility = Visibility.Visible;
                        DashUserAvatar.Visibility = Visibility.Collapsed;
                    }
                }
                catch
                {
                    if (DashAvatarImageEllipse != null)
                        DashAvatarImageEllipse.Visibility = Visibility.Collapsed;
                    if (DashUserAvatar != null)
                        DashUserAvatar.Visibility = Visibility.Visible;
                }
            }
            else
            {
                if (DashAvatarImageEllipse != null)
                    DashAvatarImageEllipse.Visibility = Visibility.Collapsed;
                if (DashUserAvatar != null)
                    DashUserAvatar.Visibility = Visibility.Visible;
            }
        }

        private void PopulateDashboardKpi()
        {
            string company = FinancialService.DefaultCompany;
            var periods = Database.GetFinancialPeriods(company);
            if (periods.Count == 0) { AnimateIndex(0); return; }

            var current = periods[^1];
            FinancialPeriod? previous = periods.Count >= 2 ? periods[^2] : null;
            var indicators = FinancialService.CalculateAll(current, previous);
            double index = FinancialService.CalculateOverallIndex(indicators);
            string status = FinancialService.GetOverallStatus(index);
            string risk = FinancialService.GetRiskLevel(index);

            double indexNorm = Math.Round(index / 100.0, 2);
            if (DashIndex != null) DashIndex.Text = indexNorm.ToString("F2");

            if (previous != null && DashIndexChange != null && DashTrendIcon != null)
            {
                var prevInd = FinancialService.CalculateAll(previous);
                double prevIdx = FinancialService.CalculateOverallIndex(prevInd);
                double delta = Math.Round((index - prevIdx) / 100.0, 2);
                DashIndexChange.Text = (delta >= 0 ? "+" : "") + delta.ToString("F2");
                if (delta >= 0)
                { DashTrendIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.TrendingUp; DashTrendIcon.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981")); DashIndexChange.Foreground = DashTrendIcon.Foreground; }
                else
                { DashTrendIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.TrendingDown; DashTrendIcon.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF6B6B")); DashIndexChange.Foreground = DashTrendIcon.Foreground; }
            }

            if (DashStatus != null) DashStatus.Text = status;
            if (DashStatusDot != null)
            {
                var c = StatusColor(index);
                DashStatusDot.Fill = new SolidColorBrush(c);
                DashStatusDot.Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = c, BlurRadius = 8, ShadowDepth = 0, Opacity = 0.45 };
            }
            if (DashRisk != null) { DashRisk.Text = risk; DashRisk.Foreground = new SolidColorBrush(RiskColor(risk)); }
            if (DashCompliance != null)
            {
                int n = indicators.Count(i => i.Status == IndicatorStatus.Normal);
                DashCompliance.Text = (indicators.Count > 0 ? (int)Math.Round(n * 100.0 / indicators.Count) : 0) + "%";
            }
            if (DashRecommendation != null) DashRecommendation.Text = BuildRecommendation(indicators, index);
            AnimateIndex(index);
        }

        private void AnimateIndex(double target)
        {
            ProgressPercent = 0;
            var anim = new System.Windows.Media.Animation.DoubleAnimation(target, TimeSpan.FromMilliseconds(900))
            { EasingFunction = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut } };
            BeginAnimation(ProgressPercentProperty, anim);
        }

        private static Color StatusColor(double index) => index switch
        {
            >= 80 => (Color)ColorConverter.ConvertFromString("#10B981"),
            >= 60 => (Color)ColorConverter.ConvertFromString("#D4AF37"),
            >= 40 => (Color)ColorConverter.ConvertFromString("#F59E0B"),
            _     => (Color)ColorConverter.ConvertFromString("#FF6B6B")
        };

        private static Color RiskColor(string risk) => risk switch
        {
            "Низкий"      => (Color)ColorConverter.ConvertFromString("#10B981"),
            "Средний"     => (Color)ColorConverter.ConvertFromString("#F59E0B"),
            "Повышенный"  => (Color)ColorConverter.ConvertFromString("#F97316"),
            _             => (Color)ColorConverter.ConvertFromString("#FF6B6B")
        };

        private static string BuildRecommendation(List<IndicatorResult> indicators, double index)
        {
            var critical = indicators.Where(i => i.Status == IndicatorStatus.Critical).Select(i => i.Name).ToList();
            var warning  = indicators.Where(i => i.Status == IndicatorStatus.Warning).Select(i => i.Name).ToList();
            if (critical.Count == 0 && warning.Count == 0)
                return "Все показатели в пределах нормы. Предприятие демонстрирует стабильное финансово-экономическое состояние.";
            var parts = new List<string>();
            if (critical.Count > 0) parts.Add($"Критические отклонения: {string.Join(", ", critical)}");
            if (warning.Count > 0) parts.Add($"Требуют внимания: {string.Join(", ", warning)}");
            parts.Add(index < 60 ? "Рекомендуется оптимизация структуры капитала и оборотных активов." : "Состояние удовлетворительное, однако отдельные показатели требуют корректировки.");
            return string.Join(". ", parts) + ".";
        }

        private static void OnProgressPercentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is MainWindow mw && e.NewValue is double v)
            {
                mw.DrawProgressArc(v);
                if (mw.PctText != null)
                {
                    mw.PctText.Text = ((int)Math.Round(v)).ToString() + "%";
                }
            }
        }

        private void DrawProgressArc(double percent)
        {
            if (ProgressArc == null)
                return;

            // clamp
            percent = Math.Max(0, Math.Min(100, percent));

            double w = ProgressArc.ActualWidth;
            double h = ProgressArc.ActualHeight;

            // If control not measured yet, try reading parent size (fallback to 180)
            if (w <= 0 || h <= 0)
            {
                w = ProgressArc.Width;
                h = ProgressArc.Height;
            }

            double size = Math.Min(w, h);
            double stroke = ProgressArc.StrokeThickness;
            double radius = Math.Max(0, (size / 2.0) - (stroke / 2.0));

            Point center = new Point(w / 2.0, h / 2.0);
            Point start = new Point(center.X, center.Y - radius); // top center

            if (percent <= 0)
            {
                ProgressArc.Data = null;
                return;
            }

            if (percent >= 100)
            {
                // full circle
                ProgressArc.Data = new EllipseGeometry(center, radius, radius);
                return;
            }

            double angle = percent / 100.0 * 360.0;
            double endAngle = -90.0 + angle; // start from top (-90deg) and go clockwise
            double radians = endAngle * Math.PI / 180.0;

            Point end = new Point(
                center.X + radius * Math.Cos(radians),
                center.Y + radius * Math.Sin(radians));

            bool isLargeArc = angle > 180.0;

            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(start, false, false);
                ctx.ArcTo(end, new Size(radius, radius), 0.0, isLargeArc, SweepDirection.Clockwise, true, false);
            }
            geometry.Freeze();

            ProgressArc.Data = geometry;
        }
    }
}