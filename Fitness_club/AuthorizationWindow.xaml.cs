using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Data.Entity;

namespace Fitness_club
{
    /// <summary>
    /// Interaction logic for AuthorizationWindow.xaml
    /// </summary>
    public partial class AuthorizationWindow : Window
    {
        private fitness_club1_dbEntities _context;
        private Users_club _currentUser;

        public AuthorizationWindow()
        {
            InitializeComponent();
            InitializeWindow();
            InitializeDatabase();
        }

        private void InitializeWindow()
        {
            this.Icon = new System.Windows.Media.Imaging.BitmapImage(
                new Uri("pack://application:,,,/images/logo.png"));

            Loaded += (s, e) => LoginTextBox.Focus();

            LoginTextBox.KeyDown += TextBox_KeyDown;
            PasswordBox.KeyDown += PasswordBox_KeyDown;
        }

        private void InitializeDatabase()
        {
            try
            {
                _context = new fitness_club1_dbEntities();
                _context.Database.Connection.Open();
                _context.Database.Connection.Close();
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка подключения к базе данных: {ex.Message}");
            }
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            await AttemptLoginAsync();
        }

        private async System.Threading.Tasks.Task AttemptLoginAsync()
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrEmpty(login))
            {
                ShowError("Введите логин");
                LoginTextBox.Focus();
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                ShowError("Введите пароль");
                PasswordBox.Focus();
                return;
            }

            SetLoadingState(true, "Проверка учетных данных...");

            try
            {
                _currentUser = await _context.Users_club
                    .Include(u => u.Roles_club)
                    .FirstOrDefaultAsync(u => u.login == login && u.is_active);

                if (_currentUser != null && VerifyPassword(password, _currentUser.password))
                {
                    HideError();
                    SetLoadingState(true, "Вход в систему...");

                    await OpenRoleBasedWindowAsync(_currentUser);
                }
                else
                {
                    ShowError("Неверный логин или пароль");
                    PasswordBox.Focus();
                    PasswordBox.SelectAll();
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка авторизации: {ex.Message}");
            }
            finally
            {
                SetLoadingState(false);
            }
        }

        private bool VerifyPassword(string inputPassword, string storedPassword)
        {
            return inputPassword == storedPassword;
        }

        private async System.Threading.Tasks.Task OpenRoleBasedWindowAsync(Users_club user)
        {
            await _context.Entry(user).Reference(u => u.Roles_club).LoadAsync();

            Window nextWindow = null;

            switch (user.ID_role)
            {
                case 1: // Администратор
                    nextWindow = new AdminWindow(user); 
                    break;
                case 2: // Менеджер
                    nextWindow = new ManagerWindow(user);
                    break;
                case 3: // Тренер
                    nextWindow = new TrainerWindow(user);
                    break;
                default:
                    ShowError("Неизвестная роль пользователя");
                    return;
            }
            nextWindow.Show();
            this.Close();
        }

        private void ShowError(string errorMessage)
        {
            ErrorTextBlock.Text = errorMessage;
            ErrorTextBlock.Visibility = Visibility.Visible;

            var animation = new System.Windows.Media.Animation.DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromSeconds(0.3)
            };
            ErrorTextBlock.BeginAnimation(OpacityProperty, animation);
        }

        private void HideError()
        {
            ErrorTextBlock.Visibility = Visibility.Collapsed;
        }

        private void SetLoadingState(bool isLoading, string message = "")
        {
            LoginButton.IsEnabled = !isLoading;
            LoginTextBox.IsEnabled = !isLoading;
            PasswordBox.IsEnabled = !isLoading;

            if (isLoading)
            {
                LoadingTextBlock.Text = message;
                LoadingTextBlock.Visibility = Visibility.Visible;
                LoginButton.Content = "Подождите...";
            }
            else
            {
                LoadingTextBlock.Visibility = Visibility.Collapsed;
                LoginButton.Content = "Войти в систему";
            }
        }

        private void LoginTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            HideError();
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            HideError();
        }

        private void TextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                PasswordBox.Focus();
                e.Handled = true;
            }
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AttemptLoginAsync();
                e.Handled = true;
            }
        }

        private void ForgotPasswordTextBlock_MouseDown(object sender, MouseButtonEventArgs e)
        {
            MessageBox.Show(
                "Для восстановления пароля обратитесь к системному администратору.\n\n" +
                "Телефон: +7 (900) 001-50-05\n" +
                "Email: admin@fitnessclub.ru",
                "Восстановление пароля",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        protected override void OnClosed(EventArgs e)
        {
            _context?.Dispose();
            base.OnClosed(e);
        }

        public void ClearFields()
        {
            LoginTextBox.Text = "";
            PasswordBox.Password = "";
            HideError();
            LoginTextBox.Focus();
        }
    }
}