using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Data.Entity;

namespace Fitness_club
{
    public partial class TrainerProfilePage : Page
    {
        private Users_club _currentUser;
        private fitness_club1_dbEntities _context;
        private bool _hasChanges = false;

        public TrainerProfilePage(Users_club user)
        {
            InitializeComponent();
            _currentUser = user;
            _context = new fitness_club1_dbEntities();

            LoadUserData();
        }

        private void LoadUserData()
        {
            if (_currentUser == null) return;

            try
            {
                _currentUser = _context.Users_club.Find(_currentUser.ID_user);

                txtPhone.Text = _currentUser.phone ?? "";
                txtEmail.Text = _currentUser.email ?? "";

                txtLastName.Text = _currentUser.last_name ?? "";
                txtFirstName.Text = _currentUser.fist_name ?? "";
                txtPatronymic.Text = _currentUser.patronymic ?? "";
                txtBirthDate.Text = _currentUser.birth_date.ToString("dd.MM.yyyy") ?? "Не указана";
                txtHireDate.Text = _currentUser.hire_date.ToString("dd.MM.yyyy") ?? "Не указана";
                txtRole.Text = _currentUser.Roles_club?.name_role ?? "Тренер";

                txtLogin.Text = _currentUser.login ?? "";

                _hasChanges = false;
                UpdateSaveButtonState();
            }
            catch (Exception ex)
            {
                ShowStatus($"Ошибка загрузки данных: {ex.Message}", false);
            }
        }

        #region Валидация полей

        private void ValidatePhone(object sender, RoutedEventArgs e)
        {
            string phone = txtPhone.Text.Trim();

            if (string.IsNullOrEmpty(phone))
            {
                ShowError(txtPhoneError, "Телефон обязателен для заполнения");
                return;
            }

            if (!Regex.IsMatch(phone, @"^[\d\s\-\+\(\)]+$"))
            {
                ShowError(txtPhoneError, "Неверный формат телефона");
                return;
            }

            if (phone.Length < 5)
            {
                ShowError(txtPhoneError, "Телефон слишком короткий");
                return;
            }

            HideError(txtPhoneError);
        }

        private void ValidateEmail(object sender, RoutedEventArgs e)
        {
            string email = txtEmail.Text.Trim();

            if (string.IsNullOrEmpty(email))
            {
                ShowError(txtEmailError, "Email обязателен для заполнения");
                return;
            }

            if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ShowError(txtEmailError, "Неверный формат email");
                return;
            }

            HideError(txtEmailError);
        }

        private bool ValidateAllFields()
        {
            bool isValid = true;

            if (string.IsNullOrEmpty(txtPhone.Text.Trim()))
            {
                ShowError(txtPhoneError, "Телефон обязателен для заполнения");
                isValid = false;
            }
            else if (txtPhone.Text.Trim().Length < 5)
            {
                ShowError(txtPhoneError, "Телефон слишком короткий");
                isValid = false;
            }
            else
            {
                HideError(txtPhoneError);
            }

            if (string.IsNullOrEmpty(txtEmail.Text.Trim()))
            {
                ShowError(txtEmailError, "Email обязателен для заполнения");
                isValid = false;
            }
            else if (!Regex.IsMatch(txtEmail.Text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ShowError(txtEmailError, "Неверный формат email");
                isValid = false;
            }
            else
            {
                HideError(txtEmailError);
            }

            return isValid;
        }

        private void ShowError(TextBlock errorControl, string message)
        {
            errorControl.Text = message;
            errorControl.Visibility = Visibility.Visible;
            errorControl.Foreground = new SolidColorBrush(Color.FromArgb(255, 211, 47, 47));
        }

        private void HideError(TextBlock errorControl)
        {
            errorControl.Visibility = Visibility.Collapsed;
        }

        #endregion

        #region Обработчики событий

        private void OnFieldTextChanged(object sender, TextChangedEventArgs e)
        {
            _hasChanges = true;
            UpdateSaveButtonState();

            if (sender == txtPhone)
            {
                ValidatePhone(sender, null);
            }
            else if (sender == txtEmail)
            {
                ValidateEmail(sender, null);
            }
        }

        private void UpdateSaveButtonState()
        {
            btnSave.IsEnabled = _hasChanges && ValidateAllFields();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateAllFields())
            {
                ShowStatus("Исправьте ошибки в форме", false);
                return;
            }

            try
            {
                _currentUser.phone = txtPhone.Text.Trim();
                _currentUser.email = txtEmail.Text.Trim();

                _context.SaveChanges();

                _hasChanges = false;
                UpdateSaveButtonState();

                ShowStatus("Контактные данные успешно сохранены", true);
            }
            catch (Exception ex)
            {
                ShowStatus($"Ошибка сохранения: {ex.Message}", false);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            if (_hasChanges)
            {
                var result = MessageBox.Show(
                    "Есть несохраненные изменения. Вы уверены, что хотите отменить?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.No)
                    return;
            }

            LoadUserData();
            ShowStatus("Изменения отменены", true);
        }

        #endregion

        private void ShowStatus(string message, bool isSuccess)
        {
            txtStatus.Text = message;

            if (isSuccess)
            {
                statusBorder.Background = new SolidColorBrush(Color.FromArgb(255, 237, 247, 237));
                txtStatus.Foreground = new SolidColorBrush(Color.FromArgb(255, 46, 125, 50));
            }
            else
            {
                statusBorder.Background = new SolidColorBrush(Color.FromArgb(255, 253, 237, 237));
                txtStatus.Foreground = new SolidColorBrush(Color.FromArgb(255, 211, 47, 47));
            }

            statusBorder.Visibility = Visibility.Visible;
        }
    }
}