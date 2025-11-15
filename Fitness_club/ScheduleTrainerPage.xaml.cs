using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Fitness_club
{
    public partial class ScheduleTrainerPage : Page, INotifyPropertyChanged
    {
        private Users_club _currentTrainer;
        private DateTime _currentDate;
        private ObservableCollection<TrainerScheduleEvent> _scheduleEvents;
        private fitness_club1_dbEntities _context;

        public event PropertyChangedEventHandler PropertyChanged;

        public ScheduleTrainerPage(Users_club trainer)
        {
            InitializeComponent();
            _currentTrainer = trainer;
            _context = new fitness_club1_dbEntities();
            _currentDate = DateTime.Today;

            _scheduleEvents = new ObservableCollection<TrainerScheduleEvent>();

            InitializePage();
            LoadScheduleData();
        }

        public ScheduleTrainerPage()
        {
            InitializeComponent();
        }

        private void InitializePage()
        {
            if (_currentTrainer != null)
            {
                tbTrainerInfo.Text = $"Расписание тренера: {_currentTrainer.last_name} {_currentTrainer.fist_name} {_currentTrainer.patronymic}";

                Console.WriteLine($"Тренер: {_currentTrainer.last_name} {_currentTrainer.fist_name}, ID: {_currentTrainer.ID_user}");
            }
            else
            {
                tbTrainerInfo.Text = "Тренер не определен";
                Console.WriteLine("Ошибка: _currentTrainer is null");
            }

            dpSelectedDate.SelectedDate = _currentDate;

            cmbViewType.SelectionChanged += ViewTypeChanged;
            dpSelectedDate.SelectedDateChanged += DateChanged;
            btnPrev.Click += (s, e) => ChangeDate(-1);
            btnNext.Click += (s, e) => ChangeDate(1);
            btnToday.Click += (s, e) => SetToday();

            InitializeDayButtons();
            ShowDayView();
        }

        private void InitializeDayButtons()
        {
            var dayButtons = new List<RadioButton>
            {
                rbMonday, rbTuesday, rbWednesday, rbThursday,
                rbFriday, rbSaturday, rbSunday
            };

            foreach (var button in dayButtons)
            {
                if (button != null)
                    button.Checked += DayButtonChecked;
            }
        }

        private void LoadScheduleData()
        {
            try
            {
                if (_currentTrainer == null) return;

                var schedules = _context.Schedule_club
                    .Where(s => s.ID_trener == _currentTrainer.ID_user)
                    .Include(s => s.Workout_types)
                    .Include(s => s.Gym_rooms)
                    .Include(s => s.Time_club) 
                    .Include(s => s.Time_club1) 
                    .Include(s => s.Visits_client)
                    .ToList();

                _scheduleEvents.Clear();

                foreach (var schedule in schedules)
                {
                    var scheduleEvent = new TrainerScheduleEvent
                    {
                        ScheduleId = schedule.ID_schedule,
                        TrainerId = schedule.ID_trener,
                        WorkoutTypeId = schedule.ID_workout_type,
                        GymRoomId = schedule.ID_gym_rooms,
                        Date = schedule.start_date,
                        StartTimeId = schedule.ID_start_time,
                        EndTimeId = schedule.ID_end_time,
                        MaxParticipants = schedule.max_participants,
                        WorkoutTypeName = schedule.Workout_types?.name_workout_type ?? "Неизвестный тип",
                        GymRoomName = schedule.Gym_rooms?.name ?? "Неизвестный зал",
                        StartTime = schedule.Time_club1?.value,
                        EndTime = schedule.Time_club?.value,
                        CurrentParticipants = schedule.Visits_client?.Count ?? 0,
                        WorkoutType = schedule.Workout_types,
                        GymRoom = schedule.Gym_rooms,
                        TimeStart = schedule.Time_club,
                        TimeEnd = schedule.Time_club1
                    };

                    _scheduleEvents.Add(scheduleEvent);
                }

                UpdateScheduleDisplay();
                UpdateWorkoutCount();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки расписания: {ex.Message}");
            }
        }

        private Brush GetWorkoutTypeBrush(string workoutType)
        {
            if (string.IsNullOrEmpty(workoutType))
                return new SolidColorBrush(Color.FromRgb(158, 158, 158));

            string lowerType = workoutType.ToLower();

            // Разные цвета для разных типов тренировок
            if (lowerType.Contains("йога"))
                return new SolidColorBrush(Color.FromRgb(5, 139, 140));
            else if (lowerType.Contains("кардио"))
                return new SolidColorBrush(Color.FromRgb(0, 137, 182));
            else if (lowerType.Contains("силовая") || lowerType.Contains("силовой"))
                return new SolidColorBrush(Color.FromRgb(15, 48, 82));
            else if (lowerType.Contains("пилатес"))
                return new SolidColorBrush(Color.FromRgb(99, 125, 150));
            else if (lowerType.Contains("кроссфит"))
                return new SolidColorBrush(Color.FromRgb(34, 95, 120));
            else if (lowerType.Contains("стретчинг") || lowerType.Contains("стрейчинг"))
                return new SolidColorBrush(Color.FromRgb(15, 76, 100));
            else if (lowerType.Contains("бокс"))
                return new SolidColorBrush(Color.FromRgb(43, 58, 68));
            else if (lowerType.Contains("танцевальная") || lowerType.Contains("аэробика"))
                return new SolidColorBrush(Color.FromRgb(66, 105, 140));
            else if (lowerType.Contains("функциональный"))
                return new SolidColorBrush(Color.FromRgb(60, 116, 96));
            else if (lowerType.Contains("персональная"))
                return new SolidColorBrush(Color.FromRgb(99, 125, 150));
            else
                return new SolidColorBrush(Color.FromRgb(158, 158, 158));
        }

        private void UpdateScheduleDisplay()
        {
            if (cmbViewType.SelectedIndex == 0)
            {
                UpdateDayView();
            }
            else
            {
                UpdateWeekView();
            }
        }

        private void UpdateDayView()
        {
            try
            {
                if (spDayEvents == null) return;

                spDayEvents.Children.Clear();

                var selectedDate = GetSelectedDate();
                var dayEvents = _scheduleEvents?.Where(e => e.Date?.Date == selectedDate.Date).ToList() ?? new List<TrainerScheduleEvent>();

                dayEvents = dayEvents.OrderBy(e => e.StartTime).ToList();

                for (int hour = 6; hour <= 23; hour++)
                {
                    var hourContainer = new Grid();
                    hourContainer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
                    hourContainer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                    var timeLabel = new TextBlock
                    {
                        Text = $"{hour:00}:00",
                        Style = (Style)FindResource("TimeLabelStyle")
                    };
                    Grid.SetColumn(timeLabel, 0);

                    var hourEvents = dayEvents.Where(e =>
                        e.TimeStart != null &&
                        !string.IsNullOrEmpty(e.TimeStart.value) &&
                        GetHourFromTimeString(e.TimeStart.value) == hour).ToList();

                    int eventCount = hourEvents.Count;
                    int rows = (int)Math.Ceiling(eventCount / 2.0);
                    int containerHeight = Math.Max(80, rows * 85); 

                    var eventsContainer = new Border
                    {
                        Style = (Style)FindResource("TimeSlotStyle"),
                        Height = containerHeight
                    };
                    Grid.SetColumn(eventsContainer, 1);

                    var uniformGrid = new UniformGrid
                    {
                        Columns = 2, // Фиксированное количество колонок
                        Rows = rows, // Динамическое количество строк
                        Margin = new Thickness(2)
                    };

                    if (hourEvents.Any())
                    {
                        foreach (var hourEvent in hourEvents)
                        {
                            var eventBorder = CreateEventBorder(hourEvent);
                            eventBorder.Margin = new Thickness(1);
                            eventBorder.Height = 80;
                            uniformGrid.Children.Add(eventBorder);
                        }
                    }

                    eventsContainer.Child = uniformGrid;
                    hourContainer.Children.Add(timeLabel);
                    hourContainer.Children.Add(eventsContainer);
                    spDayEvents.Children.Add(hourContainer);
                }

                if (tbDayHeader != null)
                {
                    tbDayHeader.Text = $"Расписание на {selectedDate:dd.MM.yyyy} ({selectedDate:dddd})";
                }

                if (!dayEvents.Any())
                {
                    var noEventsText = new TextBlock
                    {
                        Text = "На этот день нет запланированных тренировок",
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        FontStyle = FontStyles.Italic,
                        Foreground = Brushes.Gray,
                        Margin = new Thickness(0, 20, 0, 0)
                    };
                    spDayEvents.Children.Add(noEventsText);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при обновлении дневного представления: {ex.Message}");
            }
        }

        private int GetHourFromTimeString(string timeString)
        {
            if (TimeSpan.TryParse(timeString, out TimeSpan time))
            {
                return time.Hours;
            }
            return 0;
        }

        private Border CreateEventBorder(TrainerScheduleEvent scheduleEvent)
        {
            var eventBorder = new Border
            {
                Style = (Style)FindResource("EventStyle"),
                Background = GetWorkoutTypeBrush(scheduleEvent.WorkoutTypeName),
                ToolTip = CreateEventToolTip(scheduleEvent),
                MinWidth = 150,
                MaxWidth = 220,
                Height = 80
            };

            var eventStack = new StackPanel { Margin = new Thickness(3) };

            var timeText = new TextBlock
            {
                Text = $"{scheduleEvent.StartTime} - {scheduleEvent.EndTime}",
                FontSize = 9,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White, 
                Margin = new Thickness(0, 0, 0, 2),
                TextWrapping = TextWrapping.Wrap
            };

            var workoutTypeText = new TextBlock
            {
                Text = scheduleEvent.WorkoutTypeName,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White, 
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 2)
            };

            var roomText = new TextBlock
            {
                Text = $"🏢 {scheduleEvent.GymRoomName}",
                FontSize = 9,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.LightGray,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 2)
            };

            var participantsText = new TextBlock
            {
                Text = $"👥 {scheduleEvent.CurrentParticipants}/{scheduleEvent.MaxParticipants ?? 0}",
                FontSize = 8,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.LightGray 
            };

            var detailsButton = new Button
            {
                Content = "Подробнее",
                Style = (Style)FindResource("DetailsButtonStyle"),
                Tag = scheduleEvent,
                Padding = new Thickness(2, 1, 2, 1),
                FontSize = 8,
                Margin = new Thickness(0, 3, 0, 0)
            };
            detailsButton.Click += DetailsButton_Click;

            eventStack.Children.Add(timeText);
            eventStack.Children.Add(workoutTypeText);
            eventStack.Children.Add(roomText);
            eventStack.Children.Add(participantsText);
            eventStack.Children.Add(detailsButton);
            eventBorder.Child = eventStack;

            return eventBorder;
        }

        private void UpdateWeekView()
        {
            try
            {
                ClearWeekEvents();

                var startOfWeek = GetStartOfWeek(GetSelectedDate());
                var weekEvents = _scheduleEvents?.Where(e =>
                    e.Date >= startOfWeek && e.Date < startOfWeek.AddDays(7)).ToList() ?? new List<TrainerScheduleEvent>();

                for (int day = 0; day < 7; day++)
                {
                    var currentDate = startOfWeek.AddDays(day);
                    var dayEvents = weekEvents.Where(e => e.Date?.Date == currentDate.Date).ToList();
                    UpdateDayColumn(day, dayEvents);
                }

                UpdateWeekHeaders(startOfWeek);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при обновлении недельного представления: {ex.Message}");
            }
        }

        private void UpdateDayColumn(int dayIndex, List<TrainerScheduleEvent> dayEvents)
        {
            StackPanel dayPanel = GetDayPanel(dayIndex);
            if (dayPanel == null) return;

            dayPanel.Children.Clear();

            foreach (var dayEvent in dayEvents)
            {
                var eventContainer = new Border
                {
                    Style = (Style)FindResource("TimeSlotStyle"),
                    Height = 70,
                    Margin = new Thickness(0, 0, 0, 2)
                };

                var eventBorder = CreateCompactEventBorder(dayEvent);
                eventContainer.Child = eventBorder;
                dayPanel.Children.Add(eventContainer);
            }
        }

        private Border CreateCompactEventBorder(TrainerScheduleEvent scheduleEvent)
        {
            var eventBorder = new Border
            {
                Style = (Style)FindResource("EventStyle"),
                Background = GetWorkoutTypeBrush(scheduleEvent.WorkoutTypeName),
                ToolTip = CreateEventToolTip(scheduleEvent),
                MaxHeight = 65
            };

            var eventStack = new StackPanel { Margin = new Thickness(1) };

            var timeText = new TextBlock
            {
                Text = $"{scheduleEvent.StartTime} - {scheduleEvent.EndTime}",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            };

            var workoutType = scheduleEvent.WorkoutTypeName.Length > 12 ?
                scheduleEvent.WorkoutTypeName.Substring(0, 9) + "..." : scheduleEvent.WorkoutTypeName;

            var workoutTypeText = new TextBlock
            {
                Text = workoutType,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap
            };

            var detailsButton = new Button
            {
                Content = "Подробнее",
                FontSize = 8,
                Background = Brushes.LightGreen,
                Foreground = Brushes.Black,
                BorderThickness = new Thickness(0.5),
                BorderBrush = Brushes.DarkGreen,
                Padding = new Thickness(2, 0, 2, 0),
                Height = 14,
                Tag = scheduleEvent
            };
            detailsButton.Click += DetailsButton_Click;

            eventStack.Children.Add(timeText);
            eventStack.Children.Add(workoutTypeText);
            eventStack.Children.Add(detailsButton);
            eventBorder.Child = eventStack;

            return eventBorder;
        }

        private ToolTip CreateEventToolTip(TrainerScheduleEvent scheduleEvent)
        {
            var toolTip = new ToolTip
            {
                Content = $"Время: {scheduleEvent.StartTime} - {scheduleEvent.EndTime}\n" +
                         $"Тип тренировки: {scheduleEvent.WorkoutTypeName}\n" +
                         $"Зал: {scheduleEvent.GymRoomName}\n" +
                         $"Участники: {scheduleEvent.CurrentParticipants}/{scheduleEvent.MaxParticipants ?? 0}\n" +
                         $"Дата: {scheduleEvent.Date:dd.MM.yyyy}\n\n" +
                         "Нажмите 'Подробнее' для полной информации",
                Background = Brushes.LightYellow,
                BorderBrush = Brushes.Gray,
                BorderThickness = new Thickness(1)
            };

            return toolTip;
        }

        private void DetailsButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is TrainerScheduleEvent scheduleEvent)
            {
                ShowEventDetails(scheduleEvent);
            }
        }

        private void ShowEventDetails(TrainerScheduleEvent scheduleEvent)
        {
            try
            {
                var parentWindow = Window.GetWindow(this);
                var detailsWindow = new Window
                {
                    Title = "Подробности тренировки",
                    Width = 450,
                    Height = 350,
                    WindowStartupLocation = parentWindow != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
                    Owner = parentWindow,
                    ResizeMode = ResizeMode.NoResize
                };

                var stackPanel = new StackPanel { Margin = new Thickness(20) };

                var headerText = new TextBlock
                {
                    Text = "Детальная информация о тренировке",
                    FontSize = 16,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 0, 0, 15),
                    HorizontalAlignment = HorizontalAlignment.Center
                };

                var timeInfo = new TextBlock
                {
                    Text = $"🕒 Время: {scheduleEvent.StartTime} - {scheduleEvent.EndTime}",
                    FontSize = 14,
                    Margin = new Thickness(0, 0, 0, 10)
                };

                var dateInfo = new TextBlock
                {
                    Text = $"📅 Дата: {scheduleEvent.Date:dd.MM.yyyy}",
                    FontSize = 14,
                    Margin = new Thickness(0, 0, 0, 10)
                };

                var workoutInfo = new TextBlock
                {
                    Text = $"💪 Тип тренировки: {scheduleEvent.WorkoutTypeName}",
                    FontSize = 14,
                    Margin = new Thickness(0, 0, 0, 10)
                };

                var roomInfo = new TextBlock
                {
                    Text = $"🏢 Зал: {scheduleEvent.GymRoomName}",
                    FontSize = 14,
                    Margin = new Thickness(0, 0, 0, 10)
                };

                var participantsInfo = new TextBlock
                {
                    Text = $"👥 Участники: {scheduleEvent.CurrentParticipants}/{scheduleEvent.MaxParticipants ?? 0}",
                    FontSize = 14,
                    Margin = new Thickness(0, 0, 0, 10)
                };

                var closeButton = new Button
                {
                    Content = "Закрыть",
                    Width = 100,
                    Height = 30,
                    Margin = new Thickness(0, 20, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                closeButton.Click += (s, e) => detailsWindow.Close();

                stackPanel.Children.Add(headerText);
                stackPanel.Children.Add(timeInfo);
                stackPanel.Children.Add(dateInfo);
                stackPanel.Children.Add(workoutInfo);
                stackPanel.Children.Add(roomInfo);
                stackPanel.Children.Add(participantsInfo);
                stackPanel.Children.Add(closeButton);

                detailsWindow.Content = stackPanel;
                detailsWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при отображении деталей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private StackPanel GetDayPanel(int dayIndex)
        {
            switch (dayIndex)
            {
                case 0: return spMonEvents;
                case 1: return spTueEvents;
                case 2: return spWedEvents;
                case 3: return spThuEvents;
                case 4: return spFriEvents;
                case 5: return spSatEvents;
                case 6: return spSunEvents;
                default: return spMonEvents;
            }
        }

        private void ClearWeekEvents()
        {
            var dayPanels = new[] { spMonEvents, spTueEvents, spWedEvents, spThuEvents, spFriEvents, spSatEvents, spSunEvents };
            foreach (var panel in dayPanels)
            {
                panel?.Children.Clear();
            }
        }

        private void UpdateWeekHeaders(DateTime startOfWeek)
        {
            if (tbMonHeader != null) tbMonHeader.Text = $"Пн\n{startOfWeek:dd.MM}";
            if (tbTueHeader != null) tbTueHeader.Text = $"Вт\n{startOfWeek.AddDays(1):dd.MM}";
            if (tbWedHeader != null) tbWedHeader.Text = $"Ср\n{startOfWeek.AddDays(2):dd.MM}";
            if (tbThuHeader != null) tbThuHeader.Text = $"Чт\n{startOfWeek.AddDays(3):dd.MM}";
            if (tbFriHeader != null) tbFriHeader.Text = $"Пт\n{startOfWeek.AddDays(4):dd.MM}";
            if (tbSatHeader != null) tbSatHeader.Text = $"Сб\n{startOfWeek.AddDays(5):dd.MM}";
            if (tbSunHeader != null) tbSunHeader.Text = $"Вс\n{startOfWeek.AddDays(6):dd.MM}";
        }

        private void UpdateWorkoutCount()
        {
            try
            {
                var selectedDate = GetSelectedDate();
                var dayWorkouts = _scheduleEvents?.Count(e => e.Date?.Date == selectedDate.Date) ?? 0;

                if (tbWorkHours != null)
                    tbWorkHours.Text = $"Тренировок: {dayWorkouts}";
            }
            catch (Exception ex)
            {
                if (tbWorkHours != null)
                    tbWorkHours.Text = "Ошибка расчета";
            }
        }

        private DateTime GetStartOfWeek(DateTime date)
        {
            int diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
            return date.AddDays(-1 * diff).Date;
        }

        private DateTime GetSelectedDate()
        {
            return dpSelectedDate.SelectedDate ?? _currentDate;
        }

        private void ShowDayView()
        {
            if (svDayView != null) svDayView.Visibility = Visibility.Visible;
            if (svWeekView != null) svWeekView.Visibility = Visibility.Collapsed;
            if (pnlWeekDays != null) pnlWeekDays.Visibility = Visibility.Visible;
            UpdateDayView();
        }

        private void ShowWeekView()
        {
            if (svDayView != null) svDayView.Visibility = Visibility.Collapsed;
            if (svWeekView != null) svWeekView.Visibility = Visibility.Visible;
            if (pnlWeekDays != null) pnlWeekDays.Visibility = Visibility.Collapsed;
            UpdateWeekView();
        }

        private void ViewTypeChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbViewType.SelectedIndex == 0)
                ShowDayView();
            else
                ShowWeekView();
        }

        private void DateChanged(object sender, SelectionChangedEventArgs e)
        {
            _currentDate = GetSelectedDate();
            UpdateScheduleDisplay();
            UpdateWorkoutCount();
        }

        private void DayButtonChecked(object sender, RoutedEventArgs e)
        {
            var button = sender as RadioButton;
            if (button != null && button.IsChecked == true)
            {
                int dayOffset = 0;
                switch (button.Name)
                {
                    case "rbMonday": dayOffset = 0; break;
                    case "rbTuesday": dayOffset = 1; break;
                    case "rbWednesday": dayOffset = 2; break;
                    case "rbThursday": dayOffset = 3; break;
                    case "rbFriday": dayOffset = 4; break;
                    case "rbSaturday": dayOffset = 5; break;
                    case "rbSunday": dayOffset = 6; break;
                }

                var startOfWeek = GetStartOfWeek(_currentDate);
                _currentDate = startOfWeek.AddDays(dayOffset);
                dpSelectedDate.SelectedDate = _currentDate;
                UpdateDayView();
            }
        }

        private void ChangeDate(int daysToAdd)
        {
            if (cmbViewType.SelectedIndex == 0)
            {
                _currentDate = _currentDate.AddDays(daysToAdd);
            }
            else
            {
                _currentDate = _currentDate.AddDays(daysToAdd * 7);
            }

            dpSelectedDate.SelectedDate = _currentDate;
            UpdateScheduleDisplay();
            UpdateWorkoutCount();
        }

        private void SetToday()
        {
            _currentDate = DateTime.Today;
            dpSelectedDate.SelectedDate = _currentDate;
            UpdateScheduleDisplay();
            UpdateWorkoutCount();
        }

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class TrainerScheduleEvent
    {
        public int ScheduleId { get; set; }
        public int TrainerId { get; set; }
        public int WorkoutTypeId { get; set; }
        public int GymRoomId { get; set; }
        public DateTime? Date { get; set; }
        public int StartTimeId { get; set; }
        public int EndTimeId { get; set; }
        public int? MaxParticipants { get; set; }
        public int CurrentParticipants { get; set; }
        public string WorkoutTypeName { get; set; }
        public string GymRoomName { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
        public Workout_types WorkoutType { get; set; }
        public Gym_rooms GymRoom { get; set; }
        public Time_club TimeStart { get; set; }
        public Time_club TimeEnd { get; set; }
    }
}