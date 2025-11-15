using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Fitness_club
{
    public partial class ClientsPage : Page
    {
        private fitness_club1_dbEntities _context;
        private List<ClientViewModel> _allClients;

        public ClientsPage()
        {
            InitializeComponent();
            _context = new fitness_club1_dbEntities();
            LoadClients();
        }

        private void LoadClients()
        {
            try
            {
                var clients = _context.Clients_club
                    .AsNoTracking()
                    .ToList();

                _allClients = clients.Select(c => new ClientViewModel
                {
                    ID_client = c.ID_client,
                    fist_name = c.fist_name,
                    last_name = c.last_name,
                    patronymic = c.patronymic,
                    birth_date = c.birth_date,
                    phone = c.phone,
                    email = c.email,
                    registration_date = c.registration_date,
                    is_active = c.is_active,
                    StatusText = c.is_active ? "Активен" : "Неактивен",
                    StatusColor = c.is_active ? "#4CAF50" : "#F44336",
                    FullName = $"{c.last_name} {c.fist_name} {c.patronymic}"
                }).ToList();

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки клиентов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyFilters()
        {
            if (_allClients == null) return;

            var filteredClients = _allClients.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchTextBox.Text))
            {
                var searchText = SearchTextBox.Text.ToLower();
                filteredClients = filteredClients.Where(c =>
                    c.last_name.ToLower().Contains(searchText) ||
                    c.fist_name.ToLower().Contains(searchText) ||
                    c.patronymic.ToLower().Contains(searchText) ||
                    c.phone.ToLower().Contains(searchText) ||
                    c.email.ToLower().Contains(searchText));
            }

            if (StatusFilterComboBox.SelectedIndex > 0)
            {
                var filterActive = StatusFilterComboBox.SelectedIndex == 1;
                filteredClients = filteredClients.Where(c => c.is_active == filterActive);
            }

            ClientsList.ItemsSource = filteredClients.ToList();
            UpdateNoClientsVisibility();
        }

        private void UpdateNoClientsVisibility()
        {
            var items = ClientsList.ItemsSource as List<ClientViewModel>;
            NoClientsText.Visibility = items == null || items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void AddClient_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new ClientEditWindow();
            if (editWindow.ShowDialog() == true)
            {
                try
                {
                    var newClient = new Clients_club
                    {
                        fist_name = editWindow.Client.fist_name,
                        last_name = editWindow.Client.last_name,
                        patronymic = editWindow.Client.patronymic,
                        birth_date = editWindow.Client.birth_date,
                        phone = editWindow.Client.phone,
                        email = editWindow.Client.email,
                        registration_date = DateTime.Now,
                        is_active = editWindow.Client.is_active
                    };

                    _context.Clients_club.Add(newClient);
                    _context.SaveChanges();

                    MessageBox.Show("Клиент успешно добавлен", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadClients();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при добавлении клиента: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void EditClient_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int clientId)
            {
                try
                {
                    var client = _context.Clients_club.Find(clientId);
                    if (client != null)
                    {
                        var editWindow = new ClientEditWindow(client);
                        if (editWindow.ShowDialog() == true)
                        {
                            client.fist_name = editWindow.Client.fist_name;
                            client.last_name = editWindow.Client.last_name;
                            client.patronymic = editWindow.Client.patronymic;
                            client.birth_date = editWindow.Client.birth_date;
                            client.phone = editWindow.Client.phone;
                            client.email = editWindow.Client.email;
                            client.is_active = editWindow.Client.is_active;

                            _context.SaveChanges();

                            MessageBox.Show("Данные клиента успешно обновлены", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            LoadClients();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при редактировании клиента: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void DeleteClient_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int clientId)
            {
                try
                {
                    var client = _context.Clients_club.Find(clientId);
                    if (client != null)
                    {
                        var clientName = $"{client.last_name} {client.fist_name} {client.patronymic}";
                        var result = MessageBox.Show($"Вы уверены, что хотите удалить клиента {clientName}?",
                            "Подтверждение удаления",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Question);

                        if (result == MessageBoxResult.Yes)
                        {
                            bool hasRelatedRecords = CheckRelatedRecords(clientId);

                            if (hasRelatedRecords)
                            {
                                var confirmResult = MessageBox.Show("У клиента есть связанные записи (абонементы, посещения). " +
                                    "При удалении клиента эти записи также будут удалены. Продолжить?",
                                    "Внимание",
                                    MessageBoxButton.YesNo,
                                    MessageBoxImage.Warning);

                                if (confirmResult != MessageBoxResult.Yes)
                                    return;
                            }

                            _context.Clients_club.Remove(client);
                            _context.SaveChanges();

                            MessageBox.Show("Клиент успешно удален", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            LoadClients();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при удалении клиента: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ViewMemberships_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int clientId)
            {
                try
                {
                    var client = _context.Clients_club.Find(clientId);
                    if (client != null)
                    {
                        var membershipsWindow = new ClientMembershipsWindow(clientId);
                        membershipsWindow.ShowDialog();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при загрузке абонементов: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private bool CheckRelatedRecords(int clientId)
        {
            return _context.Client_memberships.Any(m => m.ID_client == clientId) ||
                   _context.Visits_client.Any(v => v.ID_clients == clientId);
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void StatusFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ClearSearchButton_Click(object sender, RoutedEventArgs e)
        {
            SearchTextBox.Text = string.Empty;
            StatusFilterComboBox.SelectedIndex = 0;
        }

        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);
            this.Unloaded += (s, args) => _context?.Dispose();
        }

        private void EditEmployee_Click(object sender, RoutedEventArgs e)
        {

        }
    }

    public class ClientViewModel
    {
        public int ID_client { get; set; }
        public string fist_name { get; set; }
        public string last_name { get; set; }
        public string patronymic { get; set; }
        public DateTime birth_date { get; set; }
        public string phone { get; set; }
        public string email { get; set; }
        public DateTime registration_date { get; set; }
        public bool is_active { get; set; }

        // Вычисляемые свойства для UI
        public string StatusText { get; set; }
        public string StatusColor { get; set; }
        public string FullName { get; set; }

        // Форматированные данные для отображения
        public string FormattedBirthDate => birth_date.ToString("dd.MM.yyyy");
        public string FormattedRegistrationDate => registration_date.ToString("dd.MM.yyyy");
        public string ShortPhone => phone.Length > 15 ? phone.Substring(0, 15) + "..." : phone;
        public string ShortEmail => email?.Length > 20 ? email.Substring(0, 20) + "..." : email;
    }
}