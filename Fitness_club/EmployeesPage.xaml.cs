using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace Fitness_club
{
    public partial class EmployeesPage : Page
    {
        private fitness_club1_dbEntities _context;
        private List<Users_club> _allEmployees;
        private const string PhotoBasePath = @"D:\photo\";

        public EmployeesPage()
        {
            InitializeComponent();
            _context = new fitness_club1_dbEntities();
            LoadEmployees();
            LoadRolesFilter();
        }

        private void LoadEmployees()
        {
            try
            {
                _context.Users_club
                    .Include(u => u.Roles_club)
                    .Load();

                _allEmployees = _context.Users_club.Local.ToList();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки сотрудников: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadRolesFilter()
        {
            try
            {
                RoleFilterComboBox.Items.Clear();
                RoleFilterComboBox.Items.Add(new ComboBoxItem { Content = "Все роли" });

                var roles = _context.Roles_club.ToList();
                foreach (var role in roles)
                {
                    RoleFilterComboBox.Items.Add(new ComboBoxItem
                    {
                        Content = role.name_role,
                        Tag = role.ID_role
                    });
                }

                RoleFilterComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки ролей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyFilters()
        {
            var filteredEmployees = _allEmployees.AsQueryable();

            var searchText = SearchTextBox.Text?.ToLower();
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                filteredEmployees = filteredEmployees.Where(e =>
                    e.last_name.ToLower().Contains(searchText) ||
                    e.fist_name.ToLower().Contains(searchText) ||
                    e.patronymic.ToLower().Contains(searchText) ||
                    e.phone.Contains(searchText) ||
                    e.email.ToLower().Contains(searchText) ||
                    e.login.ToLower().Contains(searchText));
            }

            if (StatusFilterComboBox.SelectedIndex == 1) 
            {
                filteredEmployees = filteredEmployees.Where(e => e.is_active);
            }
            else if (StatusFilterComboBox.SelectedIndex == 2) 
            {
                filteredEmployees = filteredEmployees.Where(e => !e.is_active);
            }

            if (RoleFilterComboBox.SelectedItem is ComboBoxItem roleItem && roleItem.Tag != null)
            {
                int roleId = (int)roleItem.Tag;
                filteredEmployees = filteredEmployees.Where(e => e.ID_role == roleId);
            }

            var result = filteredEmployees.ToList();

            var displayEmployees = result.Select(e => new
            {
                e.ID_user,
                e.last_name,
                e.fist_name,
                e.patronymic,
                e.birth_date,
                e.phone,
                e.email,
                e.hire_date,
                e.dismissal_date,
                e.ID_role,
                e.is_active,
                e.login,
                e.password,
                e.passport_details,
                e.Roles_club,
                FormattedBirthDate = e.birth_date.ToString("dd.MM.yyyy"),
                FormattedHireDate = e.hire_date.ToString("dd.MM.yyyy"),
                ShortPhone = e.phone.Length > 12 ? e.phone.Substring(0, 12) + "..." : e.phone,
                ShortEmail = e.email.Length > 20 ? e.email.Substring(0, 17) + "..." : e.email,
                StatusText = e.is_active ? "Активен" : "Неактивен",
                StatusStyle = e.is_active ?
                    (Style)FindResource("StatusActiveStyle") :
                    (Style)FindResource("StatusInactiveStyle"),
                PhotoPath = GetPhotoPath(e.photo)
            }).ToList();

            EmployeesList.ItemsSource = displayEmployees;
            NoEmployeesText.Visibility = displayEmployees.Any() ? Visibility.Collapsed : Visibility.Visible;
        }

        private string GetPhotoPath(string photoFileName)
        {
            if (string.IsNullOrWhiteSpace(photoFileName))
            {
                return "/images/logo.png"; 
            }

            var fullPath = Path.Combine(PhotoBasePath, photoFileName);
            return File.Exists(fullPath) ? fullPath : "/images/logo.png";
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void StatusFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void RoleFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ClearSearchButton_Click(object sender, RoutedEventArgs e)
        {
            SearchTextBox.Text = "";
            StatusFilterComboBox.SelectedIndex = 0;
            RoleFilterComboBox.SelectedIndex = 0;
            ApplyFilters();
        }

        private void AddEmployee_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new EmployeeEditDialog();
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    var newEmployee = new Users_club
                    {
                        last_name = dialog.LastName,
                        fist_name = dialog.FirstName,
                        patronymic = dialog.Patronymic,
                        birth_date = dialog.BirthDate,
                        passport_details = dialog.PassportDetails,
                        phone = dialog.Phone,
                        email = dialog.Email,
                        hire_date = dialog.HireDate,
                        ID_role = dialog.RoleId,
                        is_active = true,
                        login = dialog.Login,
                        password = dialog.Password,
                        photo = dialog.PhotoFileName
                    };

                    _context.Users_club.Add(newEmployee);
                    _context.SaveChanges();

                    if (!string.IsNullOrEmpty(dialog.PhotoFileName) && dialog.PhotoData != null)
                    {
                        SaveEmployeePhoto(dialog.PhotoFileName, dialog.PhotoData);
                    }

                    LoadEmployees();
                    MessageBox.Show("Сотрудник успешно добавлен", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка добавления сотрудника: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void EditEmployee_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int employeeId)
            {
                var employee = _context.Users_club.Find(employeeId);
                if (employee != null)
                {
                    var dialog = new EmployeeEditDialog(employee);
                    if (dialog.ShowDialog() == true)
                    {
                        try
                        {
                            employee.last_name = dialog.LastName;
                            employee.fist_name = dialog.FirstName;
                            employee.patronymic = dialog.Patronymic;
                            employee.birth_date = dialog.BirthDate;
                            employee.passport_details = dialog.PassportDetails;
                            employee.phone = dialog.Phone;
                            employee.email = dialog.Email;
                            employee.hire_date = dialog.HireDate;
                            employee.dismissal_date = dialog.DismissalDate;
                            employee.ID_role = dialog.RoleId;
                            employee.is_active = dialog.IsActive;
                            employee.login = dialog.Login;

                            if (!string.IsNullOrEmpty(dialog.Password))
                            {
                                employee.password = dialog.Password;
                            }

                            bool photoChanged = false;
                            if (!string.IsNullOrEmpty(dialog.PhotoFileName))
                            {
                                employee.photo = dialog.PhotoFileName;
                                if (dialog.PhotoData != null)
                                {
                                    SaveEmployeePhoto(dialog.PhotoFileName, dialog.PhotoData);
                                    photoChanged = true;
                                }
                            }
                            else if (dialog.PhotoFileName == null && !string.IsNullOrEmpty(employee.photo))
                            {
                                employee.photo = null;
                                photoChanged = true;
                            }

                            _context.SaveChanges();
                            if (photoChanged)
                            {
                                var currentItems = EmployeesList.ItemsSource;
                                EmployeesList.ItemsSource = null;
                                EmployeesList.ItemsSource = currentItems;
                            }

                            LoadEmployees(); 
                            MessageBox.Show("Данные сотрудника успешно обновлены", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Ошибка обновления сотрудника: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
        }

        private void DeleteEmployee_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int employeeId)
            {
                var employee = _context.Users_club.Find(employeeId);
                if (employee != null)
                {
                    var hasSchedule = _context.Schedule_club.Any(s => s.ID_trener == employeeId);
                    if (hasSchedule)
                    {
                        MessageBox.Show("Невозможно удалить сотрудника, так как у него есть записи в расписании.",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var result = MessageBox.Show(
                        $"Вы уверены, что хотите удалить сотрудника {employee.last_name} {employee.fist_name} {employee.patronymic}?",
                        "Подтверждение удаления",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        try
                        {
                            _context.Users_club.Remove(employee);
                            _context.SaveChanges();
                            LoadEmployees();
                            MessageBox.Show("Сотрудник успешно удален", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Ошибка удаления сотрудника: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
        }

        private void SaveEmployeePhoto(string fileName, byte[] photoData)
        {
            try
            {
                if (!Directory.Exists(PhotoBasePath))
                {
                    Directory.CreateDirectory(PhotoBasePath);
                }

                var fullPath = Path.Combine(PhotoBasePath, fileName);
                File.WriteAllBytes(fullPath, photoData);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения фото: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}