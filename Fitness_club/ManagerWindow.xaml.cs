using System;
using System.Windows;
using System.Windows.Input;

namespace Fitness_club
{
    public partial class ManagerWindow : Window
    {
        private Users_club _currentUser;

        public ManagerWindow()
        {
            InitializeComponent();
            InitializeWindow();
        }

        public ManagerWindow(Users_club user) : this()
        {
            _currentUser = user;
            DisplayUserInfo();
        }

        private void InitializeWindow()
        {
            this.Icon = new System.Windows.Media.Imaging.BitmapImage(
                new Uri("pack://application:,,,/images/logo1.png"));
        }

        private void DisplayUserInfo()
        {
            if (_currentUser != null)
            {
                UserInfoTextBlock.Text = $"{_currentUser.last_name} {_currentUser.fist_name} {_currentUser.patronymic}";
            }
        }
        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                if (e.ClickCount == 2)
                {
                    ToggleMaximize();
                }
                else
                {
                    this.DragMove();
                }
            }
        }
        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleMaximize();
        }

        private void ToggleMaximize()
        {
            if (this.WindowState == WindowState.Maximized)
            {
                this.WindowState = WindowState.Normal;
                btnMaximize.Content = "□";
                btnMaximize.ToolTip = "Развернуть";
            }
            else
            {
                this.WindowState = WindowState.Maximized;
                btnMaximize.Content = "❐";
                btnMaximize.ToolTip = "Восстановить";
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Вы уверены, что хотите закрыть приложение?",
                "Подтверждение закрытия",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                Application.Current.Shutdown();
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Вы уверены, что хотите выйти из системы?",
                "Подтверждение выхода",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                AuthorizationWindow loginWindow = new AuthorizationWindow();
                loginWindow.Show();
                this.Close();
            }
        }

        private void BtnClients_Click(object sender, RoutedEventArgs e)
        {
            mainFrame.Navigate(new ClientsPage());
        }

        private void BtnTrainerBooking_Click(object sender, RoutedEventArgs e)
        {
            mainFrame.Navigate(new TrainerBookingPage());
        }

        private void BtnTrainerSchedule_Click(object sender, RoutedEventArgs e)
        {
            mainFrame.Navigate(new TrainerSchedulePage());
        }

        private void BtnMemberships_Click(object sender, RoutedEventArgs e)
        {
            mainFrame.Navigate(new MembershipsPage());
        }
    }
}