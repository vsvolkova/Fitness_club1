using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Fitness_club
{
    public partial class AssignMembershipWindow : Window
    {
        private fitness_club1_dbEntities _context;
        private int _membershipTypeId;
        private int _clientId;
        private Membership_types _currentMembershipType;
        private decimal _basePrice;
        private decimal _finalCost;
        private List<dynamic> _allClients;

        public AssignMembershipWindow(int membershipTypeId, int clientId = 0)
        {
            InitializeComponent();
            _context = new fitness_club1_dbEntities();
            _membershipTypeId = membershipTypeId;
            _clientId = clientId;
            LoadMembershipInfo();
            LoadClients();
            InitializeDefaultDates();

            if (_clientId > 0)
            {
                SelectClientById(_clientId);
            }
        }

        private void SelectClientById(int clientId)
        {
            try
            {
                var client = _context.Clients_club.Find(clientId);
                if (client != null)
                {
                    foreach (var item in ClientComboBox.Items)
                    {
                        dynamic clientItem = item;
                        if (clientItem.ID_client == clientId)
                        {
                            ClientComboBox.SelectedItem = item;
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка выбора клиента: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadMembershipInfo()
        {
            try
            {
                _currentMembershipType = _context.Membership_types.Find(_membershipTypeId);
                if (_currentMembershipType != null)
                {
                    _basePrice = _currentMembershipType.price;

                    if (_currentMembershipType.with_a_coach)
                    {
                        WithCoachCheckBox.IsChecked = true;
                        WithCoachCheckBox.IsEnabled = false; 
                    }
                    else
                    {
                        WithCoachCheckBox.IsChecked = false;
                        WithCoachCheckBox.IsEnabled = true;
                    }

                    UpdateCostDisplay();

                    MembershipInfoText.Text = $"{_currentMembershipType.name_types}\n{_currentMembershipType.description}\nБазовая цена: {_currentMembershipType.price:N0} ₽";
                    WindowTitle.Text = $"Запись на: {_currentMembershipType.name_types}";

                    UpdateMembershipDurationInfo();

                    UpdateEndDateInfo();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки информации об абонементе: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateCostDisplay()
        {
            _finalCost = CalculateFinalCost();
            CostText.Text = $"{_finalCost:N0} ₽";
        }

        private decimal CalculateFinalCost()
        {
            decimal cost = _basePrice;

            if (WithCoachCheckBox.IsChecked == true && !_currentMembershipType.with_a_coach)
            {
                cost += GetCoachCost();
            }

            return cost;
        }

        private decimal GetCoachCost()
        {
            if (_currentMembershipType?.duration_days.HasValue == true)
            {
                int days = _currentMembershipType.duration_days.Value;

                switch (days)
                {
                    case 30:
                        return 30000; 
                    case 90:
                        return 10000;
                    case 180:
                        return 15000; 
                    case 365:
                        return 45000; 
                    default:
                        return (days / 30m) * 8000;
                }
            }

            return 30000;
        }

        private void WithCoachCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            UpdateCostDisplay();
        }

        private void UpdateMembershipDurationInfo()
        {
            if (_currentMembershipType != null)
            {
                string durationInfo = GetDurationInfoForMembership();
                MembershipDurationText.Text = durationInfo;
            }
        }

        private string GetDurationInfoForMembership()
        {
            if (_currentMembershipType?.duration_days.HasValue == true)
            {
                int days = _currentMembershipType.duration_days.Value;

                switch (days)
                {
                    case 30:
                        return "Продолжительность: 1 месяц";
                    case 90:
                        return "Продолжительность: 3 месяца";
                    case 180:
                        return "Продолжительность: 6 месяцев";
                    case 365:
                        return "Продолжительность: 1 год";
                    default:
                        return $"Продолжительность: {days} дней";
                }
            }
            return "Без ограничения по времени";
        }

        private void LoadClients()
        {
            try
            {
                _allClients = _context.Clients_club
                    .Where(c => c.is_active)
                    .AsNoTracking()
                    .ToList()
                    .Select(c => new
                    {
                        ID_client = c.ID_client,
                        FullName = $"{c.last_name} {c.fist_name} {c.patronymic}"
                    })
                    .Cast<dynamic>()
                    .ToList();

                ClientComboBox.ItemsSource = _allClients;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки клиентов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClientSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                string searchText = ClientSearchTextBox.Text.Trim();

                if (string.IsNullOrEmpty(searchText))
                {
                    ClientComboBox.ItemsSource = _allClients;
                }
                else
                {
                    var filteredClients = _allClients
                        .Where(c => c.FullName.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0)
                        .ToList();

                    ClientComboBox.ItemsSource = filteredClients;

                    if (filteredClients.Any() && !ClientComboBox.IsDropDownOpen)
                    {
                        ClientComboBox.IsDropDownOpen = true;
                    }
                }

                if (ClientComboBox.SelectedItem != null && !string.IsNullOrEmpty(searchText))
                {
                    var selected = ClientComboBox.SelectedItem as dynamic;
                    if (selected != null && !selected.FullName.ToLower().Contains(searchText.ToLower()))
                    {
                        ClientComboBox.SelectedItem = null;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при поиске клиента: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClientComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ClientComboBox.SelectedItem != null)
            {
                ClientSearchTextBox.Text = "";
            }
        }

        private void InitializeDefaultDates()
        {
            StartDatePicker.SelectedDate = DateTime.Today;

            StartDatePicker.SelectedDateChanged += StartDatePicker_SelectedDateChanged;
        }

        private void StartDatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateEndDateInfo();
        }

        private void UpdateEndDateInfo()
        {
            if (StartDatePicker.SelectedDate.HasValue && _currentMembershipType != null)
            {
                var endDate = CalculateEndDate();
                if (endDate.HasValue)
                {
                    string durationInfo = GetDurationInfo();
                    EndDateInfoText.Text = $"Дата окончания: {endDate.Value:dd.MM.yyyy}\n{durationInfo}";
                    EndDateInfoBorder.Visibility = Visibility.Visible;
                }
                else
                {
                    EndDateInfoText.Text = "Абонемент без ограничения по времени";
                    EndDateInfoBorder.Visibility = Visibility.Visible;
                }
            }
            else
            {
                EndDateInfoBorder.Visibility = Visibility.Collapsed;
            }
        }

        private string GetDurationInfo()
        {
            if (_currentMembershipType?.duration_days.HasValue == true)
            {
                int days = _currentMembershipType.duration_days.Value;

                switch (days)
                {
                    case 30:
                        return "Продолжительность: 1 месяц";
                    case 90:
                        return "Продолжительность: 3 месяца";
                    case 180:
                        return "Продолжительность: 6 месяцев";
                    case 365:
                        return "Продолжительность: 1 год";
                    default:
                        return $"Продолжительность: {days} дней";
                }
            }
            return "Без ограничения по времени";
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput())
                return;

            try
            {
                var selectedClient = ClientComboBox.SelectedItem as dynamic;
                if (selectedClient == null) return;

                var newMembership = new Client_memberships
                {
                    ID_client = selectedClient.ID_client,
                    ID_types = _membershipTypeId,
                    purchase_date = DateTime.Now,
                    start_date = StartDatePicker.SelectedDate.Value,
                    end_date = CalculateEndDate(),
                    remaining_visits = GetRemainingVisits(),
                    is_active = true,
                    with_a_coach = WithCoachCheckBox.IsChecked ?? false,
                    cost = _finalCost 
                };

                _context.Client_memberships.Add(newMembership);
                _context.SaveChanges();

                MessageBox.Show("Клиент успешно записан на абонемент!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при записи клиента: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private DateTime? CalculateEndDate()
        {
            if (_currentMembershipType?.duration_days.HasValue == true && StartDatePicker.SelectedDate.HasValue)
            {
                return StartDatePicker.SelectedDate.Value.AddDays(_currentMembershipType.duration_days.Value);
            }
            return null;
        }

        private int? GetRemainingVisits()
        {
            if (_currentMembershipType != null)
            {
                switch (_membershipTypeId)
                {
                    case 3:
                    case 4:
                    case 8:
                        return _currentMembershipType.visit_count;
                    default:
                        return null;
                }
            }
            return null;
        }

        private bool ValidateInput()
        {
            if (ClientComboBox.SelectedItem == null)
            {
                MessageBox.Show("Выберите клиента", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                ClientComboBox.Focus();
                return false;
            }

            if (StartDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату начала", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                StartDatePicker.Focus();
                return false;
            }

            if (StartDatePicker.SelectedDate.Value < DateTime.Today)
            {
                MessageBox.Show("Дата начала не может быть в прошлом", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                StartDatePicker.Focus();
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

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _context?.Dispose();
        }
    }
}