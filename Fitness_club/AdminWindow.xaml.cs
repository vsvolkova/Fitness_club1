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

namespace Fitness_club
{
    /// <summary>
    /// Interaction logic for AdminWindow.xaml
    /// </summary>
    public partial class AdminWindow : Window
    {
        private Users_club _currentUser;
        public AdminWindow()
        {
            InitializeComponent();
            InitializeWindow();
        }

        public AdminWindow(Users_club user) : this()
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
                string fullName = $"{_currentUser.last_name} {_currentUser.fist_name}";

                if (!string.IsNullOrEmpty(_currentUser.patronymic))
                {
                    fullName += $" {_currentUser.patronymic}";
                }

                UserInfoTextBlock.Text = fullName;
            }
            else
            {
                UserInfoTextBlock.Text = "Администратор";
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

        private void BtnMemberships_Click(object sender, RoutedEventArgs e)
        {
            mainFrame.Navigate(new MembershipsPageAdmin());
        }

        private void BtnUserss_Click(object sender, RoutedEventArgs e)
        {
            mainFrame.Navigate(new EmployeesPage());
        }

        private void BtnGumRoom_Click(object sender, RoutedEventArgs e)
        {
            mainFrame.Navigate(new GymRoomsPage());
        }

        private void BtnWorkout_Click(object sender, RoutedEventArgs e)
        {
            mainFrame.Navigate(new WorkoutTypesPage());
        }

        private void BtnTrainerBooking_Click(object sender, RoutedEventArgs e)
        {
            mainFrame.Navigate(new TrainerSchedulePage());
        }
    }
}