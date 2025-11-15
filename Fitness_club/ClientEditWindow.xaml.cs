using System;
using System.Windows;

namespace Fitness_club
{
    public partial class ClientEditWindow : Window
    {
        public Clients_club Client { get; private set; }

        public ClientEditWindow()
        {
            InitializeComponent();
            Client = new Clients_club();
            WindowTitle.Text = "Добавление клиента";
            BirthDatePicker.SelectedDate = DateTime.Now.AddYears(-18);
        }

        public ClientEditWindow(Clients_club client) : this()
        {
            Client = client;
            WindowTitle.Text = "Редактирование клиента";
            LoadClientData();
        }
        private void Border_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                this.DragMove();
            }
        }

        private void LoadClientData()
        {
            if (Client != null)
            {
                LastNameTextBox.Text = Client.last_name;
                FirstNameTextBox.Text = Client.fist_name;
                PatronymicTextBox.Text = Client.patronymic;

                if (Client.birth_date != DateTime.MinValue)
                    BirthDatePicker.SelectedDate = Client.birth_date;

                PhoneTextBox.Text = Client.phone;
                EmailTextBox.Text = Client.email;
                IsActiveCheckBox.IsChecked = Client.is_active;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput())
                return;

            try
            {
                Client.last_name = LastNameTextBox.Text.Trim();
                Client.fist_name = FirstNameTextBox.Text.Trim();
                Client.patronymic = PatronymicTextBox.Text?.Trim();
                Client.birth_date = BirthDatePicker.SelectedDate.Value;
                Client.phone = PhoneTextBox.Text.Trim();
                Client.email = string.IsNullOrWhiteSpace(EmailTextBox.Text) ? null : EmailTextBox.Text.Trim();
                Client.is_active = IsActiveCheckBox.IsChecked ?? false;

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(LastNameTextBox.Text))
            {
                MessageBox.Show("Введите фамилию клиента", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                LastNameTextBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(FirstNameTextBox.Text))
            {
                MessageBox.Show("Введите имя клиента", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                FirstNameTextBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(PhoneTextBox.Text))
            {
                MessageBox.Show("Введите телефон клиента", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                PhoneTextBox.Focus();
                return false;
            }

            if (BirthDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату рождения", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                BirthDatePicker.Focus();
                return false;
            }

            if (BirthDatePicker.SelectedDate.Value > DateTime.Now.AddYears(-14))
            {
                MessageBox.Show("Клиент должен быть старше 14 лет", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                BirthDatePicker.Focus();
                return false;
            }

            return true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}