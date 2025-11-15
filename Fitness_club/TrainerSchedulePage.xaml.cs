using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Fitness_club
{
    public partial class TrainerSchedulePage : Page
    {
        private fitness_club1_dbEntities _context;
        private List<ScheduleViewModel> _allSchedules;

        public TrainerSchedulePage()
        {
            InitializeComponent();
            _context = new fitness_club1_dbEntities();
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                LoadTrainers();
                LoadSchedules();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTrainers()
        {
            try
            {
                var activeTrainers = _context.Users_club
                    .Where(u => u.ID_role == 3 && u.is_active == true)
                    .ToList()
                    .Select(u => new
                    {
                        ID_user = u.ID_user,
                        FullName = $"{u.last_name} {u.fist_name} {u.patronymic ?? ""}".Trim(),
                        IsActive = u.is_active
                    })
                    .OrderBy(u => u.FullName)
                    .ToList();

                var allTrainers = new List<object>();
                allTrainers.Add(new { ID_user = 0, FullName = "Все тренеры" });
                allTrainers.AddRange(activeTrainers);

                TrainerFilterComboBox.ItemsSource = allTrainers;
                TrainerFilterComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки тренеров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadSchedules()
        {
            try
            {
                var scheduleData = _context.Schedule_club
                    .Include(s => s.Users_club)
                    .Include(s => s.Workout_types)
                    .Include(s => s.Gym_rooms)
                    .Include(s => s.Time_club)
                    .Include(s => s.Time_club1)
                    .Include(s => s.Visits_client)
                    .Where(s => s.Users_club.is_active)
                    .AsNoTracking()
                    .ToList();

                _allSchedules = scheduleData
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
                        RoomId = s.ID_gym_rooms,
                        MaxParticipants = s.max_participants ?? 0,
                        CurrentParticipants = s.Visits_client.Count,
                        StatusText = GetScheduleStatus(s),
                        StatusColor = GetScheduleStatusColor(s),
                        HasConflicts = CheckForConflicts(s, scheduleData)
                    })
                    .ToList();

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки расписания: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool CheckForConflicts(Schedule_club currentSchedule, List<Schedule_club> allSchedules)
        {
            var roomConflicts = allSchedules
                .Where(s => s.ID_schedule != currentSchedule.ID_schedule &&
                           s.ID_gym_rooms == currentSchedule.ID_gym_rooms &&
                           s.start_date.Date == currentSchedule.start_date.Date &&
                           ((s.Time_club.value.CompareTo(currentSchedule.Time_club.value) >= 0 &&
                             s.Time_club.value.CompareTo(currentSchedule.Time_club1.value) < 0) ||
                            (s.Time_club1.value.CompareTo(currentSchedule.Time_club.value) > 0 &&
                             s.Time_club1.value.CompareTo(currentSchedule.Time_club1.value) <= 0) ||
                            (s.Time_club.value.CompareTo(currentSchedule.Time_club.value) <= 0 &&
                             s.Time_club1.value.CompareTo(currentSchedule.Time_club1.value) >= 0)))
                .Any();

            var trainerConflicts = allSchedules
                .Where(s => s.ID_schedule != currentSchedule.ID_schedule &&
                           s.ID_trener == currentSchedule.ID_trener &&
                           s.start_date.Date == currentSchedule.start_date.Date &&
                           ((s.Time_club.value.CompareTo(currentSchedule.Time_club.value) >= 0 &&
                             s.Time_club.value.CompareTo(currentSchedule.Time_club1.value) < 0) ||
                            (s.Time_club1.value.CompareTo(currentSchedule.Time_club.value) > 0 &&
                             s.Time_club1.value.CompareTo(currentSchedule.Time_club1.value) <= 0) ||
                            (s.Time_club.value.CompareTo(currentSchedule.Time_club.value) <= 0 &&
                             s.Time_club1.value.CompareTo(currentSchedule.Time_club1.value) >= 0)))
                .Any();

            return roomConflicts || trainerConflicts;
        }

        private string GetScheduleStatus(Schedule_club schedule)
        {
            try
            {
                var now = DateTime.Now;

                if (!TimeSpan.TryParse(schedule.Time_club1.value, out TimeSpan startTime) ||
                    !TimeSpan.TryParse(schedule.Time_club.value, out TimeSpan endTime))
                {
                    return "Ошибка времени";
                }

                var workoutStart = schedule.start_date.Date + startTime;
                var workoutEnd = schedule.start_date.Date + endTime;

                if (workoutEnd < now)
                    return "Завершена";

                if (workoutStart <= now && workoutEnd >= now)
                    return "Идет сейчас";

                if (workoutStart.Date == now.Date)
                    return "Сегодня";

                if (workoutStart.Date == now.Date.AddDays(1))
                    return "Завтра";

                return "Запланирована";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка определения статуса: {ex.Message}");
                return "Неизвестно";
            }
        }

        private string GetScheduleStatusColor(Schedule_club schedule)
        {
            var now = DateTime.Now;

            var startTime = TimeSpan.Parse(schedule.Time_club1.value);
            var endTime = TimeSpan.Parse(schedule.Time_club.value);

            var workoutStart = schedule.start_date.Date + startTime;
            var workoutEnd = schedule.start_date.Date + endTime;

            if (workoutEnd < now)
                return "#9E9E9E"; // Серый - завершена

            if (workoutStart <= now && workoutEnd >= now)
                return "#FF5722"; // Оранжево-красный - идет сейчас

            if (workoutStart.Date == now.Date)
                return "#4CAF50"; // Зеленый - сегодня

            if (workoutStart.Date == now.Date.AddDays(1))
                return "#2196F3"; // Синий - завтра

            return "#FF9800"; // Оранжевый - запланирована
        }

        private void ApplyFilters()
        {
            if (_allSchedules == null) return;

            var filteredSchedules = _allSchedules.AsEnumerable();

            if (TrainerFilterComboBox.SelectedItem != null)
            {
                dynamic selectedTrainer = TrainerFilterComboBox.SelectedItem;
                int trainerId = selectedTrainer.ID_user;
                if (trainerId != 0) 
                {
                    filteredSchedules = filteredSchedules.Where(s => s.TrainerId == trainerId);
                }
            }

            if (DateFilterPicker.SelectedDate.HasValue)
            {
                var selectedDate = DateFilterPicker.SelectedDate.Value;
                filteredSchedules = filteredSchedules.Where(s => s.StartDate.Date == selectedDate.Date);
            }

            ScheduleList.ItemsSource = filteredSchedules.ToList();
            UpdateNoScheduleVisibility();
        }

        private void UpdateNoScheduleVisibility()
        {
            var items = ScheduleList.ItemsSource as List<ScheduleViewModel>;
            NoScheduleText.Visibility = items == null || items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void TrainerFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void DateFilterPicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ClearFiltersButton_Click(object sender, RoutedEventArgs e)
        {
            TrainerFilterComboBox.SelectedIndex = 0;
            DateFilterPicker.SelectedDate = null;
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
            ClearFiltersButton_Click(sender, e);
        }

        private void AddScheduleButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new EditScheduleWindow(_context);
            if (dialog.ShowDialog() == true)
            {
                LoadData();
            }
        }

        private void EditScheduleButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var schedule = button?.DataContext as ScheduleViewModel;

            if (schedule != null)
            {
                var dialog = new EditScheduleWindow(_context, schedule.ID_schedule);
                if (dialog.ShowDialog() == true)
                {
                    LoadData();
                }
            }
        }

        private void DeleteScheduleButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var schedule = button?.DataContext as ScheduleViewModel;

            if (schedule != null)
            {
                var result = MessageBox.Show($"Вы уверены, что хотите удалить тренировку '{schedule.WorkoutTypeName}' " +
                                           $"на {schedule.FormattedDate} {schedule.TimeRange}?",
                                           "Подтверждение удаления",
                                           MessageBoxButton.YesNo,
                                           MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        var scheduleToDelete = _context.Schedule_club
                            .Include(s => s.Visits_client)
                            .FirstOrDefault(s => s.ID_schedule == schedule.ID_schedule);

                        if (scheduleToDelete != null)
                        {
                            if (scheduleToDelete.Visits_client.Any())
                            {
                                MessageBox.Show("Невозможно удалить тренировку, на которую есть записи клиентов.",
                                                "Ошибка",
                                                MessageBoxButton.OK,
                                                MessageBoxImage.Error);
                                return;
                            }

                            _context.Schedule_club.Remove(scheduleToDelete);
                            _context.SaveChanges();
                            LoadData();

                            MessageBox.Show("Тренировка успешно удалена.", "Успех",
                                            MessageBoxButton.OK,
                                            MessageBoxImage.Information);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при удалении тренировки: {ex.Message}", "Ошибка",
                                        MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void ViewConflictsButton_Click(object sender, RoutedEventArgs e)
        {
            var conflicts = _allSchedules?.Where(s => s.HasConflicts).ToList();

            if (conflicts?.Any() == true)
            {
                var conflictMessage = "Обнаружены конфликты в расписании:\n\n";
                foreach (var conflict in conflicts)
                {
                    conflictMessage += $"- {conflict.TrainerName}: {conflict.FormattedDate} {conflict.TimeRange} (Зал: {conflict.RoomName})\n";
                }

                MessageBox.Show(conflictMessage, "Конфликты в расписании",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else
            {
                MessageBox.Show("Конфликтов в расписании не обнаружено.", "Информация",
                                MessageBoxButton.OK, MessageBoxImage.Information);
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
            public int RoomId { get; set; }
            public int MaxParticipants { get; set; }
            public int CurrentParticipants { get; set; }
            public bool HasConflicts { get; set; }

            // Вычисляемые свойства
            public string FormattedDate => StartDate.ToString("dd.MM.yyyy");
            public string TimeRange => $"{StartTimeString} - {EndTimeString}";
            public string ParticipantsInfo => $"{CurrentParticipants}/{MaxParticipants}";

            public string ConflictInfo => HasConflicts ? "КОНФЛИКТ" : "OK";
            public string ConflictColor => HasConflicts ? "#F44336" : "#4CAF50";

            public string StatusText { get; set; }
            public string StatusColor { get; set; }
        }
    }
}