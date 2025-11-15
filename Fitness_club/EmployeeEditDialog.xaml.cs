using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Fitness_club
{
    public partial class EmployeeEditDialog : Window
    {
        private fitness_club1_dbEntities _context;
        private Users_club _employee;
        private const string PhotoBasePath = @"D:\photo\";

        public string LastName { get; private set; }
        public string FirstName { get; private set; }
        public string Patronymic { get; private set; }
        public DateTime BirthDate { get; private set; }
        public string PassportDetails { get; private set; }
        public string Phone { get; private set; }
        public string Email { get; private set; }
        public DateTime HireDate { get; private set; }
        public DateTime? DismissalDate { get; private set; }
        public int RoleId { get; private set; }
        public bool IsActive { get; private set; }
        public string Login { get; private set; }
        public string Password { get; private set; }
        public string PhotoFileName { get; private set; }
        public byte[] PhotoData { get; private set; }

        public EmployeeEditDialog()
        {
            InitializeComponent();
            _context = new fitness_club1_dbEntities();
            InitializeDialog();
            this.Left = 100;
            this.Top = 50;
        }

        private void Border_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                this.DragMove();
            }
        }

        public EmployeeEditDialog(Users_club employee) : this()
        {
            _employee = employee;
            WindowTitle.Text = "Редактирование сотрудника";
            LoadEmployeeData();
        }

        private void InitializeDialog()
        {
            var roles = _context.Roles_club.ToList();
            RoleComboBox.ItemsSource = roles;
            RoleComboBox.SelectedIndex = 0;

            HireDatePicker.SelectedDate = DateTime.Today;

            BirthDatePicker.DisplayDateEnd = DateTime.Today.AddYears(-18);

            DismissalDatePicker.IsEnabled = false;
            NoDismissalDateCheckBox.IsChecked = true;
        }

        private void LoadEmployeeData()
        {
            if (_employee == null) return;

            LastNameTextBox.Text = _employee.last_name;
            FirstNameTextBox.Text = _employee.fist_name;
            PatronymicTextBox.Text = _employee.patronymic;
            BirthDatePicker.SelectedDate = _employee.birth_date;
            PassportTextBox.Text = _employee.passport_details;
            PhoneTextBox.Text = _employee.phone;
            EmailTextBox.Text = _employee.email;
            HireDatePicker.SelectedDate = _employee.hire_date;

            if (_employee.dismissal_date.HasValue)
            {
                DismissalDatePicker.SelectedDate = _employee.dismissal_date.Value;
                DismissalDatePicker.IsEnabled = true;
                NoDismissalDateCheckBox.IsChecked = false;
            }
            else
            {
                DismissalDatePicker.SelectedDate = null;
                DismissalDatePicker.IsEnabled = false;
                NoDismissalDateCheckBox.IsChecked = true;
            }

            foreach (Roles_club role in RoleComboBox.Items)
            {
                if (role.ID_role == _employee.ID_role)
                {
                    RoleComboBox.SelectedItem = role;
                    break;
                }
            }

            LoginTextBox.Text = _employee.login;
            IsActiveCheckBox.IsChecked = _employee.is_active;

            LoadEmployeePhoto(_employee.photo);
        }

        private void LoadEmployeePhoto(string photoFileName)
        {
            try
            {
                if (!string.IsNullOrEmpty(photoFileName))
                {
                    var fullPath = Path.Combine(PhotoBasePath, photoFileName);
                    if (File.Exists(fullPath))
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(fullPath);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        EmployeePhoto.Source = bitmap;
                        PhotoFileName = photoFileName;
                    }
                    else
                    {
                        SetDefaultPhoto();
                    }
                }
                else
                {
                    SetDefaultPhoto();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки фото: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                SetDefaultPhoto();
            }
        }

        private void SetDefaultPhoto()
        {
            EmployeePhoto.Source = new BitmapImage(new Uri("pack://application:,,,/images/logo.png"));
            PhotoFileName = null;
        }

        private void SelectPhotoButton_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Image files (*.jpg; *.jpeg; *.png; *.bmp)|*.jpg;*.jpeg;*.png;*.bmp",
                Title = "Выберите фото сотрудника"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(openFileDialog.FileName);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    EmployeePhoto.Source = bitmap;

                    PhotoFileName = Path.GetFileName(openFileDialog.FileName);
                    PhotoData = File.ReadAllBytes(openFileDialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки фото: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void RemovePhotoButton_Click(object sender, RoutedEventArgs e)
        {
            SetDefaultPhoto();
            PhotoData = null;
        }

        private void NoDismissalDateCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            DismissalDatePicker.IsEnabled = !NoDismissalDateCheckBox.IsChecked.Value;
            if (NoDismissalDateCheckBox.IsChecked.Value)
            {
                DismissalDatePicker.SelectedDate = null;
            }
        }

        private void IsActiveCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (IsActiveCheckBox.IsChecked.Value)
            {
                NoDismissalDateCheckBox.IsChecked = true;
                DismissalDatePicker.IsEnabled = false;
                DismissalDatePicker.SelectedDate = null;
            }
            else
            {
                NoDismissalDateCheckBox.IsChecked = false;
                DismissalDatePicker.IsEnabled = true;
                if (DismissalDatePicker.SelectedDate == null)
                {
                    DismissalDatePicker.SelectedDate = DateTime.Today;
                }
            }
        }

        private bool ValidateForm()
        {
            if (string.IsNullOrWhiteSpace(LastNameTextBox.Text))
            {
                MessageBox.Show("Введите фамилию сотрудника", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                LastNameTextBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(FirstNameTextBox.Text))
            {
                MessageBox.Show("Введите имя сотрудника", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                FirstNameTextBox.Focus();
                return false;
            }

            if (BirthDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату рождения", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                BirthDatePicker.Focus();
                return false;
            }

            if (BirthDatePicker.SelectedDate.Value > DateTime.Today.AddYears(-18))
            {
                MessageBox.Show("Сотрудник должен быть старше 18 лет", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                BirthDatePicker.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(PhoneTextBox.Text))
            {
                MessageBox.Show("Введите телефон сотрудника", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                PhoneTextBox.Focus();
                return false;
            }

            if (HireDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату приема", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                HireDatePicker.Focus();
                return false;
            }

            if (RoleComboBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите роль сотрудника", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                RoleComboBox.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(LoginTextBox.Text))
            {
                MessageBox.Show("Введите логин сотрудника", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                LoginTextBox.Focus();
                return false;
            }

            if (_employee == null)
            {
                var existingUser = _context.Users_club.FirstOrDefault(u => u.login == LoginTextBox.Text.Trim());
                if (existingUser != null)
                {
                    MessageBox.Show("Пользователь с таким логином уже существует", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    LoginTextBox.Focus();
                    return false;
                }

                if (string.IsNullOrEmpty(PasswordBox.Password))
                {
                    MessageBox.Show("Введите пароль для нового сотрудника", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    PasswordBox.Focus();
                    return false;
                }
            }

            if (DismissalDatePicker.IsEnabled && DismissalDatePicker.SelectedDate.HasValue)
            {
                if (DismissalDatePicker.SelectedDate.Value < HireDatePicker.SelectedDate.Value)
                {
                    MessageBox.Show("Дата увольнения не может быть раньше даты приема", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    DismissalDatePicker.Focus();
                    return false;
                }
            }

            return true;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm())
                return;

            try
            {
                LastName = LastNameTextBox.Text.Trim();
                FirstName = FirstNameTextBox.Text.Trim();
                Patronymic = PatronymicTextBox.Text.Trim();
                BirthDate = BirthDatePicker.SelectedDate.Value;
                PassportDetails = PassportTextBox.Text.Trim();
                Phone = PhoneTextBox.Text.Trim();
                Email = EmailTextBox.Text.Trim();
                HireDate = HireDatePicker.SelectedDate.Value;

                if (NoDismissalDateCheckBox.IsChecked.Value)
                {
                    DismissalDate = null;
                }
                else
                {
                    DismissalDate = DismissalDatePicker.SelectedDate;
                }

                RoleId = ((Roles_club)RoleComboBox.SelectedItem).ID_role;
                IsActive = IsActiveCheckBox.IsChecked.Value;
                Login = LoginTextBox.Text.Trim();
                Password = PasswordBox.Password;

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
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

        protected override void OnClosed(EventArgs e)
        {
            _context?.Dispose();
            base.OnClosed(e);
        }
    }
}