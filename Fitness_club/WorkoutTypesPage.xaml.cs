using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Fitness_club
{
    public partial class WorkoutTypesPage : Page
    {
        private fitness_club1_dbEntities _context;
        private List<Workout_types> _allWorkoutTypes;

        public WorkoutTypesPage()
        {
            InitializeComponent();
            _context = new fitness_club1_dbEntities();
            LoadWorkoutTypes();
        }

        private void LoadWorkoutTypes()
        {
            try
            {
                _context.Workout_types
                    .Include(w => w.Schedule_club)
                    .Load();

                _allWorkoutTypes = _context.Workout_types.Local.ToList();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                ShowStatus($"Ошибка загрузки: {ex.Message}", false);
            }
        }

        private void ApplyFilters()
        {
            var filteredWorkoutTypes = _allWorkoutTypes.AsQueryable();

            var searchText = SearchTextBox.Text?.ToLower();
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                filteredWorkoutTypes = filteredWorkoutTypes.Where(w =>
                    w.name_workout_type.ToLower().Contains(searchText));
            }

            var result = filteredWorkoutTypes.ToList();

            var displayWorkoutTypes = result.Select(w => new
            {
                w.ID_workout_type,
                w.name_workout_type,
                ScheduleCount = w.Schedule_club.Count
            }).ToList();

            WorkoutTypesList.ItemsSource = displayWorkoutTypes;
            NoWorkoutTypesText.Visibility = displayWorkoutTypes.Any() ? Visibility.Collapsed : Visibility.Visible;
        }

        private void UpdateStats(List<dynamic> workoutTypes)
        {
            var totalTypes = workoutTypes.Count;
            var totalSchedules = workoutTypes.Sum(w => (int)w.ScheduleCount);

            var statsText = new TextBlock
            {
                Text = $"Всего типов тренировок: {totalTypes} | Всего занятий: {totalSchedules}",
                Foreground = System.Windows.Media.Brushes.White,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };

            var headerGrid = FindName("HeaderGrid") as Grid;
            if (headerGrid != null && headerGrid.Children.Count > 1)
            {
                headerGrid.Children.RemoveAt(1);
            }

            if (headerGrid != null)
            {
                Grid.SetColumn(statsText, 1);
                headerGrid.Children.Add(statsText);
            }
        }

        private void ShowStatus(string message, bool isSuccess)
        {
            if (!isSuccess)
            {
                MessageBox.Show(message, "Информация", MessageBoxButton.OK,
                    isSuccess ? MessageBoxImage.Information : MessageBoxImage.Error);
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ClearSearchButton_Click(object sender, RoutedEventArgs e)
        {
            SearchTextBox.Text = "";
            ApplyFilters();
        }

        private void BtnAddWorkoutType_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new WorkoutTypeEditDialog();
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    var newWorkoutType = new Workout_types
                    {
                        name_workout_type = dialog.WorkoutTypeName
                    };

                    _context.Workout_types.Add(newWorkoutType);
                    _context.SaveChanges();
                    LoadWorkoutTypes();
                    ShowStatus("Тип тренировки успешно добавлен", true);
                }
                catch (Exception ex)
                {
                    ShowStatus($"Ошибка добавления: {ex.Message}", false);
                }
            }
        }

        private void BtnEditWorkoutType_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int workoutTypeId)
            {
                var workoutType = _context.Workout_types.Find(workoutTypeId);
                if (workoutType != null)
                {
                    var dialog = new WorkoutTypeEditDialog(workoutType);
                    if (dialog.ShowDialog() == true)
                    {
                        try
                        {
                            workoutType.name_workout_type = dialog.WorkoutTypeName;
                            _context.SaveChanges();
                            LoadWorkoutTypes();
                            ShowStatus("Тип тренировки успешно обновлен", true);
                        }
                        catch (Exception ex)
                        {
                            ShowStatus($"Ошибка обновления: {ex.Message}", false);
                        }
                    }
                }
            }
        }

        private void BtnDeleteWorkoutType_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int workoutTypeId)
            {
                var workoutType = _context.Workout_types.Find(workoutTypeId);
                if (workoutType != null)
                {
                    var hasSchedules = workoutType.Schedule_club.Any();
                    if (hasSchedules)
                    {
                        MessageBox.Show("Невозможно удалить тип тренировки, так как он используется в расписании.",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var result = MessageBox.Show(
                        $"Вы уверены, что хотите удалить тип тренировки '{workoutType.name_workout_type}'?",
                        "Подтверждение удаления",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        try
                        {
                            _context.Workout_types.Remove(workoutType);
                            _context.SaveChanges();
                            LoadWorkoutTypes();
                            ShowStatus("Тип тренировки успешно удален", true);
                        }
                        catch (Exception ex)
                        {
                            ShowStatus($"Ошибка удаления: {ex.Message}", false);
                        }
                    }
                }
            }
        }
    }
}