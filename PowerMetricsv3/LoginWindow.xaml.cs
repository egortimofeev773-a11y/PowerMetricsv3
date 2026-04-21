using System.Windows;
using System.Windows.Controls;
using PowerMetricsv3.Data;
using PowerMetricsv3.Services;

namespace PowerMetricsv3
{
    public partial class LoginWindow : Window
    {
        private bool _isPasswordVisible;
        private readonly LocalSettings _settings;

        public LoginWindow()
        {
            InitializeComponent();

            _settings = LocalSettings.Load();

            RememberMeCheckBox.IsChecked = _settings.RememberMe;

            if (_settings.RememberMe)
            {
                if (!string.IsNullOrWhiteSpace(_settings.SavedLogin))
                    LoginTextBox.Text = _settings.SavedLogin;

                // Подставляем пароль (в скрытое поле)
                var savedPassword = _settings.GetPassword();
                if (!string.IsNullOrEmpty(savedPassword))
                {
                    PasswordHidden.Password = savedPassword;

                    // Если сейчас включен режим видимого пароля — тоже обновим
                    if (_isPasswordVisible)
                        PasswordVisible.Text = savedPassword;
                }
            }

            UpdatePasswordEmptyState();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            var login = (LoginTextBox.Text ?? "").Trim();
            var password = PasswordHidden.Password ?? "";

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите логин и пароль.", "PowerMetrics",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (!Database.TryLogin(login, password))
            {
                Database.LogAction(login, "Авторизация", "Неудачный вход", "Неверный логин или пароль");
                MessageBox.Show("Неверный логин или пароль.", "PowerMetrics",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Database.LogAction(login, "Авторизация", "Вход в систему", "Успешная авторизация");

            // ===== Запомнить меня (логин + пароль) =====
            var remember = RememberMeCheckBox.IsChecked == true;

            _settings.RememberMe = remember;
            _settings.SavedLogin = remember ? login : null;

            if (remember)
                _settings.SetPassword(password);
            else
                _settings.SetPassword(null);

            _settings.Save();

            var main = new MainWindow();
            main.CurrentLogin = login;
            Application.Current.MainWindow = main;
            // Open main window full screen after successful login
            main.WindowState = WindowState.Maximized;
            main.Show();

            Close();
        }

        private void Recovery_Click(object sender, RoutedEventArgs e)
        {
            var window = new Views.RecoveryWindow();
            window.Owner = this;
            window.ShowDialog();
        }

        private void TogglePassword_Click(object sender, RoutedEventArgs e)
        {
            _isPasswordVisible = !_isPasswordVisible;

            if (_isPasswordVisible)
            {
                PasswordVisible.Text = PasswordHidden.Password;
                PasswordHidden.Visibility = Visibility.Collapsed;
                PasswordVisible.Visibility = Visibility.Visible;

                EyeIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.EyeOutline;

                PasswordVisible.Focus();
                PasswordVisible.CaretIndex = PasswordVisible.Text.Length;
            }
            else
            {
                PasswordHidden.Password = PasswordVisible.Text;
                PasswordVisible.Visibility = Visibility.Collapsed;
                PasswordHidden.Visibility = Visibility.Visible;

                EyeIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.EyeOffOutline;

                PasswordHidden.Focus();
            }

            UpdatePasswordEmptyState();
        }

        private void PasswordHidden_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_isPasswordVisible)
                PasswordVisible.Text = PasswordHidden.Password;

            UpdatePasswordEmptyState();
        }

        private void PasswordVisible_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isPasswordVisible)
            {
                PasswordHidden.Password = PasswordVisible.Text;
                UpdatePasswordEmptyState();
            }
        }

        private void UpdatePasswordEmptyState()
        {
            PasswordHidden.Tag = string.IsNullOrEmpty(PasswordHidden.Password) ? "Empty" : "Filled";
        }
    }
}
