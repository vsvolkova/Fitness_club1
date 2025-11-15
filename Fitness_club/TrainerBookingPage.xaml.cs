using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using static Fitness_club.TrainerSchedulePage;

namespace Fitness_club
{
    public partial class TrainerBookingPage : Page
    {
        private fitness_club1_dbEntities _context;
        private List<ScheduleViewModel> _availableWorkouts;
        private List<ScheduleViewModel> _filteredWorkouts;
        private List<dynamic> _allClients;
        private List<dynamic> _filteredClients;
        private int? _selectedClientId;
        private int? _selectedScheduleId;

        private CollectionViewSource _clientsViewSource;

        public TrainerBookingPage()
        {
            InitializeComponent();
            _context = new fitness_club1_dbEntities();
            _clientsViewSource = new CollectionViewSource();
            LoadData();
            InitializeFilters();
            ClientComboBox.SelectedIndex = -1;
        }

        private void InitializeFilters()
        {
            DateFromPicker.SelectedDate = DateTime.Today;
        }

        private void LoadData()
        {
            try
            {
                LoadClients();
                LoadAvailableWorkouts();
                ApplyFilters();
                _selectedClientId = null;
                UpdateSelectedClientInfo();
                UpdateBookingButtonState();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadClients()
        {
            try
            {
                _allClients = _context.Client_memberships
                    .Where(cm => cm.is_active &&
                                cm.with_a_coach &&
                                cm.start_date <= DateTime.Now &&
                                (!cm.end_date.HasValue || cm.end_date.Value >= DateTime.Now))
                    .Include(cm => cm.Clients_club)
                    .Select(cm => new
                    {
                        ID_client = cm.Clients_club.ID_client,
                        FullName = cm.Clients_club.last_name + " " +
                                  cm.Clients_club.fist_name + " " +
                                  (cm.Clients_club.patronymic ?? ""),
                        LastName = cm.Clients_club.last_name,
                        FirstName = cm.Clients_club.fist_name,
                        Patronymic = cm.Clients_club.patronymic ?? "",
                        Phone = cm.Clients_club.phone ?? "",
                        Email = cm.Clients_club.email ?? ""
                    })
                    .Distinct()
                    .ToList<dynamic>();

                SetupClientsComboBoxFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки клиентов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SetupClientsComboBoxFilter()
        {
            _clientsViewSource.Source = _allClients;
            _clientsViewSource.Filter += ClientsViewSource_Filter;
            ClientComboBox.ItemsSource = _clientsViewSource.View;
            ClientComboBox.SelectedIndex = -1;
        }

        private void ClientsViewSource_Filter(object sender, FilterEventArgs e)
        {
            if (_allClients == null || string.IsNullOrEmpty(ClientComboBox.Text))
            {
                e.Accepted = true;
                return;
            }

            var searchText = ClientComboBox.Text.Trim().ToLower();
            var client = e.Item as dynamic;

            if (client != null)
            {
                bool matches = client.FullName.ToLower().Contains(searchText) ||
                              client.LastName.ToLower().Contains(searchText) ||
                              client.FirstName.ToLower().Contains(searchText) ||
                              (client.Patronymic != null && client.Patronymic.ToLower().Contains(searchText)) ||
                              client.Phone.Contains(searchText) ||
                              client.Email.ToLower().Contains(searchText);

                e.Accepted = matches;
            }
            else
            {
                e.Accepted = false;
            }
        }

        private void ClientComboBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (ClientComboBox.IsDropDownOpen)
            {
                _clientsViewSource.View.Refresh();

                if (!ClientComboBox.IsDropDownOpen && !string.IsNullOrEmpty(ClientComboBox.Text))
                {
                    ClientComboBox.IsDropDownOpen = true;
                }
            }
        }

        private void ApplyClientFilter()
        {
            if (_allClients == null) return;

            var searchText = ClientSearchTextBox.Text?.Trim().ToLower();

            if (!string.IsNullOrEmpty(searchText))
            {
                ClientComboBox.Text = searchText;
                ClientComboBox.IsDropDownOpen = true;
                _clientsViewSource.View.Refresh();
            }
            else
            {
                ClientComboBox.Text = "";
                _clientsViewSource.View.Refresh();
            }
        }

        private void LoadAvailableWorkouts()
        {
            try
            {
                var now = DateTime.Now;

                var scheduleData = _context.Schedule_club
                    .Where(s => s.start_date >= now.Date)
                    .Include(s => s.Users_club)
                    .Include(s => s.Workout_types)
                    .Include(s => s.Gym_rooms)
                    .Include(s => s.Time_club) 
                    .Include(s => s.Time_club1) 
                    .Include(s => s.Visits_client)
                    .AsNoTracking()
                    .ToList();

                _availableWorkouts = scheduleData
                    .Select(s => new ScheduleViewModel
                    {
                        ID_schedule = s.ID_schedule,
                        WorkoutTypeName = s.Workout_types.name_workout_type,
                        TrainerName = s.Users_club.last_name + " " + s.Users_club.fist_name,
                        TrainerId = s.ID_trener,
                        StartDate = s.start_date,
                        StartTimeString = s.Time_club1.value, 
                        EndTimeString = s.Time_club.value,  
                        RoomName = s.Gym_rooms.name,
                        MaxParticipants = s.max_participants ?? 0,
                        CurrentParticipants = s.Visits_client.Count,
                        StatusText = GetWorkoutStatus(s),
                        StatusColor = GetWorkoutStatusColor(s)
                    })
                    .Where(s => s.CurrentParticipants < s.MaxParticipants)
                    .OrderBy(s => s.StartDate)
                    .ThenBy(s => s.StartTimeString)
                    .ToList();

                InitializeScheduleComboBox();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки тренировок: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyFilters()
        {
            if (_availableWorkouts == null) return;

            var filtered = _availableWorkouts.AsEnumerable();

            if (DateFromPicker.SelectedDate.HasValue)
            {
                filtered = filtered.Where(w => w.StartDate >= DateFromPicker.SelectedDate.Value.Date);
            }

            var searchText = WorkoutSearchTextBox.Text?.Trim().ToLower();
            if (!string.IsNullOrEmpty(searchText))
            {
                filtered = filtered.Where(w =>
                    w.TrainerName.ToLower().Contains(searchText) ||
                    w.WorkoutTypeName.ToLower().Contains(searchText) ||
                    w.RoomName.ToLower().Contains(searchText));
            }

            _filteredWorkouts = filtered.ToList();
            AvailableWorkoutsList.ItemsSource = _filteredWorkouts;

            UpdateResultsCount();
            UpdateNoWorkoutsVisibility();
        }

        private void UpdateResultsCount()
        {
            var count = _filteredWorkouts?.Count ?? 0;
            ResultsCountText.Text = $"Найдено: {count}";
        }

        private void UpdateNoWorkoutsVisibility()
        {
            var hasWorkouts = _availableWorkouts?.Count > 0;
            var hasFilteredWorkouts = _filteredWorkouts?.Count > 0;
            var hasSearchText = !string.IsNullOrEmpty(WorkoutSearchTextBox.Text?.Trim());

            if (!hasWorkouts)
            {
                NoWorkoutsText.Visibility = Visibility.Visible;
                NoResultsText.Visibility = Visibility.Collapsed;
            }
            else if (!hasFilteredWorkouts && hasSearchText)
            {
                NoWorkoutsText.Visibility = Visibility.Collapsed;
                NoResultsText.Visibility = Visibility.Visible;
            }
            else if (!hasFilteredWorkouts)
            {
                NoWorkoutsText.Visibility = Visibility.Collapsed;
                NoResultsText.Visibility = Visibility.Collapsed;
            }
            else
            {
                NoWorkoutsText.Visibility = Visibility.Collapsed;
                NoResultsText.Visibility = Visibility.Collapsed;
            }
        }

        private void UpdateSelectedClientInfo()
        {
            if (_selectedClientId.HasValue)
            {
                var client = _allClients?.FirstOrDefault(c => c.ID_client == _selectedClientId.Value);
                if (client != null)
                {
                    SelectedClientInfo.Text = $"Выбран: {client.FullName}";
                    ClearClientButton.Visibility = Visibility.Visible;
                }
                else
                {
                    SelectedClientInfo.Text = "Клиент не выбран";
                    ClearClientButton.Visibility = Visibility.Collapsed;
                }
            }
            else
            {
                SelectedClientInfo.Text = "Клиент не выбран";
                ClearClientButton.Visibility = Visibility.Collapsed;
            }
        }

        private void InitializeScheduleComboBox()
        {
            ScheduleComboBox.ItemsSource = _availableWorkouts;
            ScheduleComboBox.DisplayMemberPath = "ScheduleInfo";
            ScheduleComboBox.SelectedValuePath = "ID_schedule";
        }

        private string GetWorkoutStatus(Schedule_club schedule)
        {
            var now = DateTime.Now;
            var scheduleDateTime = schedule.start_date;

            if (scheduleDateTime < now)
                return "Завершена";

            if (scheduleDateTime.Date == now.Date)
                return "Сегодня";

            if (scheduleDateTime.Date == now.Date.AddDays(1))
                return "Завтра";

            return "Запланирована";
        }

        private string GetWorkoutStatusColor(Schedule_club schedule)
        {
            var now = DateTime.Now;
            var scheduleDateTime = schedule.start_date;

            if (scheduleDateTime < now)
                return "#9E9E9E";

            if (scheduleDateTime.Date == now.Date)
                return "#4CAF50";

            if (scheduleDateTime.Date == now.Date.AddDays(1))
                return "#2196F3";

            return "#FF9800";
        }

        private void ClientComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ClientComboBox.SelectedItem != null)
            {
                dynamic selectedClient = ClientComboBox.SelectedItem;
                _selectedClientId = selectedClient.ID_client;
                UpdateSelectedClientInfo();
                UpdateBookingButtonState();

                ClientComboBox.IsDropDownOpen = false;
            }
            else
            {
                _selectedClientId = null;
                UpdateSelectedClientInfo();
                UpdateBookingButtonState();
            }
        }

        private void ScheduleComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ScheduleComboBox.SelectedItem != null)
            {
                var selectedSchedule = ScheduleComboBox.SelectedItem as ScheduleViewModel;
                _selectedScheduleId = selectedSchedule?.ID_schedule;
                UpdateBookingButtonState();
            }
            else
            {
                _selectedScheduleId = null;
                UpdateBookingButtonState();
            }
        }

        private void SelectWorkout_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int scheduleId)
            {
                _selectedScheduleId = scheduleId;

                var selectedWorkout = _availableWorkouts.FirstOrDefault(w => w.ID_schedule == scheduleId);
                if (selectedWorkout != null)
                {
                    ScheduleComboBox.SelectedItem = selectedWorkout;
                    ScheduleComboBox.IsEnabled = true;
                }

                UpdateBookingButtonState();
            }
        }

        private void UpdateBookingButtonState()
        {
            BookTrainingButton.IsEnabled = _selectedClientId.HasValue && _selectedScheduleId.HasValue;
        }

        private void ClientSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyClientFilter();
        }

        private void WorkoutSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void DateFilter_Changed(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ClearClientButton_Click(object sender, RoutedEventArgs e)
        {
            _selectedClientId = null;
            ClientComboBox.SelectedIndex = -1;
            ClientComboBox.Text = "";
            UpdateSelectedClientInfo();
            UpdateBookingButtonState();
        }

        private void ResetFilters_Click(object sender, RoutedEventArgs e)
        {
            ClientSearchTextBox.Text = string.Empty;
            ClientComboBox.Text = "";
            _clientsViewSource.View.Refresh();
            ApplyClientFilter();

            WorkoutSearchTextBox.Text = string.Empty;

            DateFromPicker.SelectedDate = DateTime.Today;

            ApplyFilters();
        }

        private void BookTraining_Click(object sender, RoutedEventArgs e)
        {
            if (!_selectedClientId.HasValue || !_selectedScheduleId.HasValue)
            {
                MessageBox.Show("Выберите клиента и тренировку", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var existingVisit = _context.Visits_client
                    .FirstOrDefault(v => v.ID_clients == _selectedClientId.Value &&
                                       v.ID_schedule == _selectedScheduleId.Value);

                if (existingVisit != null)
                {
                    MessageBox.Show("Клиент уже записан на эту тренировку", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var schedule = _context.Schedule_club
                    .Include(s => s.Visits_client)
                    .FirstOrDefault(s => s.ID_schedule == _selectedScheduleId.Value);

                if (schedule == null)
                {
                    MessageBox.Show("Тренировка не найдена", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                int currentParticipants = schedule.Visits_client.Count;

                if (schedule.max_participants.HasValue && currentParticipants >= schedule.max_participants.Value)
                {
                    MessageBox.Show("На эту тренировку уже нет свободных мест", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                var newVisit = new Visits_client
                {
                    ID_clients = _selectedClientId.Value,
                    ID_schedule = _selectedScheduleId.Value,
                };

                _context.Visits_client.Add(newVisit);

                var clientMembership = _context.Client_memberships
                    .FirstOrDefault(cm => cm.ID_client == _selectedClientId.Value &&
                                         cm.is_active &&
                                         cm.with_a_coach);

                if (clientMembership?.remaining_visits.HasValue == true)
                {
                    clientMembership.remaining_visits--;

                    if (clientMembership.remaining_visits <= 0)
                    {
                        clientMembership.is_active = false;
                        clientMembership.end_date = DateTime.Now;
                    }
                }

                _context.SaveChanges();

                MessageBox.Show("Клиент успешно записан на тренировку!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                ResetSelection();
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при записи на тренировку: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ResetSelection()
        {
            _selectedClientId = null;
            _selectedScheduleId = null;
            ClientComboBox.SelectedIndex = -1;
            ClientComboBox.Text = "";
            ScheduleComboBox.SelectedIndex = -1;
            ScheduleComboBox.IsEnabled = false;
            UpdateSelectedClientInfo();
            UpdateBookingButtonState();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
            ResetSelection();
        }
    }

    public class ScheduleViewModel
    {
        public int ID_schedule { get; set; }
        public string WorkoutTypeName { get; set; }
        public string TrainerName { get; set; }
        public int TrainerId { get; set; }
        public DateTime StartDate { get; set; }
        public string StartTimeString { get; set; }
        public string EndTimeString { get; set; }
        public string RoomName { get; set; }
        public int MaxParticipants { get; set; }
        public int CurrentParticipants { get; set; }
        public string StatusText { get; set; }
        public string StatusColor { get; set; }

        // Вычисляемые свойства для XAML
        public string FormattedDate => StartDate.ToString("dd.MM.yyyy");
        public string TimeRange => $"{StartTimeString} - {EndTimeString}";
        public string ParticipantsInfo => $"{CurrentParticipants}/{MaxParticipants} участников";
        public string ScheduleInfo => $"{WorkoutTypeName} - {FormattedDate} {TimeRange} ({TrainerName})";
    }
}