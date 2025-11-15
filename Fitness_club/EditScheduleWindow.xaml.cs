using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Data.Entity;

namespace Fitness_club
{
    public partial class EditScheduleWindow : Window
    {
        private fitness_club1_dbEntities _context;
        private Schedule_club _schedule;
        private List<Time_club> _allTimeSlots;
        private List<Schedule_club> _existingSchedules;
        private bool _isInitializing = true;

        public EditScheduleWindow(fitness_club1_dbEntities context)
        {
            InitializeComponent();
            _context = context;
            InitializeDialog();
        }

        public EditScheduleWindow(fitness_club1_dbEntities context, int scheduleId) : this(context)
        {
            _schedule = _context.Schedule_club.Find(scheduleId);
            if (_schedule != null)
            {
                WindowTitle.Text = "Редактирование тренировки";
                LoadScheduleData();
            }
        }

        private void InitializeDialog()
        {
            try
            {
                _isInitializing = true;

                LoadTrainers();
                LoadWorkoutTypes();
                LoadTimeSlots();
                LoadRooms();
                LoadExistingSchedules();

                DatePicker.SelectedDate = DateTime.Today;

                UpdateTimeSlots();
                UpdateSaveButton();

                if (_schedule == null)
                {
                    ResetForm();
                }

                _isInitializing = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ResetForm()
        {
            TrainerComboBox.SelectedIndex = -1;
            WorkoutTypeComboBox.SelectedIndex = -1;
            StartTimeComboBox.SelectedIndex = -1;
            EndTimeComboBox.SelectedIndex = -1;
            RoomComboBox.SelectedIndex = -1;
            MaxParticipantsTextBox.Text = "10";
            DatePicker.SelectedDate = DateTime.Today;

            ResetErrorMessages();
            ConflictWarningBorder.Visibility = Visibility.Collapsed;
        }

        private void LoadTrainers()
        {
            var trainers = _context.Users_club
                .Where(u => u.ID_role == 3 && u.is_active)
                .ToList()
                .Select(u => new
                {
                    ID_user = u.ID_user,
                    FullName = $"{u.last_name} {u.fist_name} {u.patronymic ?? ""}"
                })
                .ToList();

            TrainerComboBox.ItemsSource = trainers;
        }

        private void LoadWorkoutTypes()
        {
            var workoutTypes = _context.Workout_types
                .Where(w => true)
                .ToList();

            // ИСПРАВЛЕНИЕ: присваиваем ItemsSource для ComboBox
            WorkoutTypeComboBox.ItemsSource = workoutTypes;
            WorkoutTypeComboBox.DisplayMemberPath = "name_workout_type";
        }

        private void LoadTimeSlots()
        {
            _allTimeSlots = _context.Time_club
                .OrderBy(t => t.value)
                .ToList();

            StartTimeComboBox.ItemsSource = _allTimeSlots;
            EndTimeComboBox.ItemsSource = _allTimeSlots;
        }

        private void LoadRooms()
        {
            var rooms = _context.Gym_rooms.ToList();
            RoomComboBox.ItemsSource = rooms;
        }

        private void LoadExistingSchedules()
        {
            _existingSchedules = _context.Schedule_club
                .Include("Time_club")
                .Include("Time_club1")
                .Include("Users_club")
                .Include("Gym_rooms")
                .ToList();
        }

        private void LoadScheduleData()
        {
            if (_schedule == null) return;

            foreach (var item in TrainerComboBox.Items)
            {
                dynamic trainer = item;
                if (trainer.ID_user == _schedule.ID_trener)
                {
                    TrainerComboBox.SelectedItem = item;
                    break;
                }
            }

            foreach (var item in WorkoutTypeComboBox.Items)
            {
                var workoutType = item as Workout_types;
                if (workoutType?.ID_workout_type == _schedule.ID_workout_type)
                {
                    WorkoutTypeComboBox.SelectedItem = item;
                    break;
                }
            }

            DatePicker.SelectedDate = _schedule.start_date;

            foreach (var item in StartTimeComboBox.Items)
            {
                var time = item as Time_club;
                if (time?.ID_time == _schedule.ID_start_time)
                {
                    StartTimeComboBox.SelectedItem = item;
                    break;
                }
            }

            foreach (var item in EndTimeComboBox.Items)
            {
                var time = item as Time_club;
                if (time?.ID_time == _schedule.ID_end_time)
                {
                    EndTimeComboBox.SelectedItem = item;
                    break;
                }
            }

            foreach (var item in RoomComboBox.Items)
            {
                var room = item as Gym_rooms;
                if (room?.ID_gym_room == _schedule.ID_gym_rooms)
                {
                    RoomComboBox.SelectedItem = item;
                    break;
                }
            }

            MaxParticipantsTextBox.Text = (_schedule.max_participants ?? 10).ToString();
        }

        private void UpdateTimeSlots()
        {
            var selectedStartTime = StartTimeComboBox.SelectedItem as Time_club;
            if (selectedStartTime == null) return;

            var availableEndTimes = _allTimeSlots
                .Where(t => IsTimeLater(t.value, selectedStartTime.value))
                .ToList();

            EndTimeComboBox.ItemsSource = availableEndTimes;

            var currentEndTime = EndTimeComboBox.SelectedItem as Time_club;
            if (currentEndTime == null || !availableEndTimes.Contains(currentEndTime))
            {
                EndTimeComboBox.SelectedIndex = availableEndTimes.Any() ? 0 : -1;
            }
        }

        private bool IsTimeLater(string time1, string time2)
        {
            return TimeSpan.Parse(time1) > TimeSpan.Parse(time2);
        }

        private void UpdateAvailableTimeSlots()
        {
            var selectedTrainer = TrainerComboBox.SelectedItem;
            var selectedDate = DatePicker.SelectedDate;

            if (selectedTrainer == null || !selectedDate.HasValue) return;

            dynamic trainer = selectedTrainer;
            int trainerId = trainer.ID_user;
            DateTime date = selectedDate.Value;

            var trainerBusyIntervals = _existingSchedules
                .Where(s => s.ID_trener == trainerId &&
                           s.start_date.Date == date.Date &&
                           s.ID_schedule != (_schedule?.ID_schedule ?? 0))
                .Select(s => new
                {
                    Start = TimeSpan.Parse(s.Time_club.value),
                    End = TimeSpan.Parse(s.Time_club1.value)
                })
                .ToList();

            var availableStartTimes = _allTimeSlots
                .Where(t =>
                {
                    var slotTime = TimeSpan.Parse(t.value);

                    foreach (var interval in trainerBusyIntervals)
                    {
                        if (slotTime < interval.End && slotTime.Add(TimeSpan.FromMinutes(30)) > interval.Start)
                        {
                            return false;
                        }
                    }
                    return true;
                })
                .ToList();

            StartTimeComboBox.ItemsSource = availableStartTimes;

            var currentStartTime = StartTimeComboBox.SelectedItem as Time_club;
            if (currentStartTime == null || !availableStartTimes.Contains(currentStartTime))
            {
                StartTimeComboBox.SelectedIndex = availableStartTimes.Any() ? 0 : -1;
            }

            UpdateAvailableRooms();
        }

        private void UpdateAvailableRooms()
        {
            var selectedDate = DatePicker.SelectedDate;
            var selectedStartTime = StartTimeComboBox.SelectedItem as Time_club;
            var selectedEndTime = EndTimeComboBox.SelectedItem as Time_club;

            if (!selectedDate.HasValue || selectedStartTime == null || selectedEndTime == null)
            {
                RoomComboBox.ItemsSource = _context.Gym_rooms.ToList();
                return;
            }

            var newStartTime = TimeSpan.Parse(selectedStartTime.value);
            var newEndTime = TimeSpan.Parse(selectedEndTime.value);

            var busyRooms = _existingSchedules
                .Where(s => s.start_date.Date == selectedDate.Value.Date &&
                           s.ID_schedule != (_schedule?.ID_schedule ?? 0) &&
                           HasTimeConflict(
                               TimeSpan.Parse(s.Time_club.value),
                               TimeSpan.Parse(s.Time_club1.value),
                               newStartTime,
                               newEndTime))
                .Select(s => s.ID_gym_rooms)
                .Distinct()
                .ToList();

            var allRooms = _context.Gym_rooms.ToList();

            var availableRooms = allRooms
                .Where(r => !busyRooms.Contains(r.ID_gym_room))
                .ToList();

            RoomComboBox.ItemsSource = availableRooms;

            var currentRoom = RoomComboBox.SelectedItem as Gym_rooms;
            if (currentRoom != null && availableRooms.Contains(currentRoom))
            {
                RoomComboBox.SelectedItem = currentRoom;
            }
            else if (availableRooms.Any())
            {
                RoomComboBox.SelectedIndex = 0;
            }
            else
            {
                RoomComboBox.SelectedIndex = -1;
            }
        }

        private bool HasTimeConflict(TimeSpan existingStart, TimeSpan existingEnd, TimeSpan newStart, TimeSpan newEnd)
        {
            return newStart < existingEnd && newEnd > existingStart;
        }

        private void CheckForConflicts()
        {
            var conflicts = new List<string>();
            var selectedTrainer = TrainerComboBox.SelectedItem;
            var selectedDate = DatePicker.SelectedDate;
            var selectedStartTime = StartTimeComboBox.SelectedItem as Time_club;
            var selectedEndTime = EndTimeComboBox.SelectedItem as Time_club;
            var selectedRoom = RoomComboBox.SelectedItem as Gym_rooms;

            if (selectedTrainer != null && selectedDate.HasValue &&
                selectedStartTime != null && selectedEndTime != null)
            {
                dynamic trainer = selectedTrainer;
                int trainerId = trainer.ID_user;
                var newStart = TimeSpan.Parse(selectedStartTime.value);
                var newEnd = TimeSpan.Parse(selectedEndTime.value);

                var trainerConflicts = _existingSchedules
                    .Where(s => s.ID_trener == trainerId &&
                               s.start_date.Date == selectedDate.Value.Date &&
                               s.ID_schedule != (_schedule?.ID_schedule ?? 0) &&
                               HasTimeConflict(
                                   TimeSpan.Parse(s.Time_club.value),
                                   TimeSpan.Parse(s.Time_club1.value),
                                   newStart, newEnd))
                    .ToList();

                if (trainerConflicts.Any())
                {
                    conflicts.Add("Тренер уже занят в это время");
                }

                if (selectedRoom != null)
                {
                    var roomConflicts = _existingSchedules
                        .Where(s => s.ID_gym_rooms == selectedRoom.ID_gym_room &&
                                   s.start_date.Date == selectedDate.Value.Date &&
                                   s.ID_schedule != (_schedule?.ID_schedule ?? 0) &&
                                   HasTimeConflict(
                                       TimeSpan.Parse(s.Time_club.value),
                                       TimeSpan.Parse(s.Time_club1.value),
                                       newStart, newEnd))
                        .ToList();

                    if (roomConflicts.Any())
                    {
                        conflicts.Add("Зал уже занят в это время");
                    }
                }
            }

            if (conflicts.Any())
            {
                ConflictWarningText.Text = string.Join("\n", conflicts);
                ConflictWarningBorder.Visibility = Visibility.Visible;
            }
            else
            {
                ConflictWarningBorder.Visibility = Visibility.Collapsed;
            }
        }

        private void UpdateSaveButton()
        {
            if (_isInitializing) return;

            bool isValid = ValidateForm();
            SaveButton.IsEnabled = isValid;
        }

        private bool ValidateForm()
        {
            ResetErrorMessages();
            bool isValid = true;

            if (TrainerComboBox.SelectedItem == null)
            {
                ShowError(TrainerErrorText, "Выберите тренера");
                isValid = false;
            }

            if (!DatePicker.SelectedDate.HasValue)
            {
                ShowError(DateErrorText, "Выберите дату");
                isValid = false;
            }
            else if (DatePicker.SelectedDate.Value < DateTime.Today)
            {
                ShowError(DateErrorText, "Дата не может быть в прошлом");
                isValid = false;
            }

            if (StartTimeComboBox.SelectedItem == null)
            {
                ShowError(StartTimeErrorText, "Выберите время начала");
                isValid = false;
            }

            if (EndTimeComboBox.SelectedItem == null)
            {
                ShowError(EndTimeErrorText, "Выберите время окончания");
                isValid = false;
            }
            else if (StartTimeComboBox.SelectedItem != null)
            {
                var startTime = (StartTimeComboBox.SelectedItem as Time_club)?.value;
                var endTime = (EndTimeComboBox.SelectedItem as Time_club)?.value;

                if (startTime != null && endTime != null &&
                    TimeSpan.Parse(endTime) <= TimeSpan.Parse(startTime))
                {
                    ShowError(EndTimeErrorText, "Время окончания должно быть позже времени начала");
                    isValid = false;
                }
            }

            if (RoomComboBox.SelectedItem == null)
            {
                ShowError(RoomErrorText, "Выберите зал");
                isValid = false;
            }

            if (!int.TryParse(MaxParticipantsTextBox.Text, out int participants) || participants <= 0)
            {
                ShowError(ParticipantsErrorText, "Введите корректное количество участников");
                isValid = false;
            }

            return isValid;
        }

        private void ResetErrorMessages()
        {
            TrainerErrorText.Visibility = Visibility.Collapsed;
            WorkoutTypeErrorText.Visibility = Visibility.Collapsed;
            DateErrorText.Visibility = Visibility.Collapsed;
            StartTimeErrorText.Visibility = Visibility.Collapsed;
            EndTimeErrorText.Visibility = Visibility.Collapsed;
            RoomErrorText.Visibility = Visibility.Collapsed;
            ParticipantsErrorText.Visibility = Visibility.Collapsed;
        }

        private void ShowError(TextBlock errorControl, string message)
        {
            errorControl.Text = message;
            errorControl.Visibility = Visibility.Visible;
        }

        private void TrainerComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // ИСПРАВЛЕНИЕ: не показываем ошибки при первоначальном выборе
            if (_isInitializing) return;

            UpdateAvailableTimeSlots();
            CheckForConflicts();
            UpdateSaveButton();
        }

        private void DatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;

            UpdateAvailableTimeSlots();
            CheckForConflicts();
            UpdateSaveButton();
        }

        private void StartTimeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;

            UpdateTimeSlots();
            UpdateAvailableRooms();
            CheckForConflicts();
            UpdateSaveButton();
        }

        private void EndTimeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;

            UpdateAvailableRooms();
            CheckForConflicts();
            UpdateSaveButton();
        }

        private void RoomComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing) return;

            CheckForConflicts();
            UpdateSaveButton();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm()) return;

            try
            {
                if (_schedule == null)
                {
                    _schedule = new Schedule_club();
                    _context.Schedule_club.Add(_schedule);
                }

                dynamic trainer = TrainerComboBox.SelectedItem;
                var workoutType = WorkoutTypeComboBox.SelectedItem as Workout_types;
                var startTime = StartTimeComboBox.SelectedItem as Time_club;
                var endTime = EndTimeComboBox.SelectedItem as Time_club;
                var room = RoomComboBox.SelectedItem as Gym_rooms;

                _schedule.ID_trener = trainer.ID_user;
                _schedule.ID_workout_type = workoutType.ID_workout_type;
                _schedule.ID_gym_rooms = room.ID_gym_room;
                _schedule.start_date = DatePicker.SelectedDate.Value;
                _schedule.ID_start_time = startTime.ID_time;
                _schedule.ID_end_time = endTime.ID_time;
                _schedule.max_participants = int.Parse(MaxParticipantsTextBox.Text);

                _context.SaveChanges();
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
    }
}