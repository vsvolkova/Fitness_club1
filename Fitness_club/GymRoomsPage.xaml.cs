using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Fitness_club
{
    public partial class GymRoomsPage : Page
    {
        private fitness_club1_dbEntities _context;
        private List<Gym_rooms> _allRooms;

        public GymRoomsPage()
        {
            InitializeComponent();
            _context = new fitness_club1_dbEntities();
            LoadGymRooms();
        }

        private void LoadGymRooms()
        {
            try
            {
                _context.Gym_rooms
                    .Include(g => g.Schedule_club)
                    .Load();

                _allRooms = _context.Gym_rooms.Local.ToList();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                ShowStatus($"Ошибка загрузки: {ex.Message}", false);
            }
        }

        private void ApplyFilters()
        {
            var filteredRooms = _allRooms.AsQueryable();

            var searchText = SearchTextBox.Text?.ToLower();
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                filteredRooms = filteredRooms.Where(r =>
                    r.name.ToLower().Contains(searchText));
            }

            var result = filteredRooms.ToList();

            var displayRooms = result.Select(r => new
            {
                r.ID_gym_room,
                r.name,
                r.capacity,
                ScheduleCount = r.Schedule_club.Count
            }).ToList();

            RoomsList.ItemsSource = displayRooms;
            NoRoomsText.Visibility = displayRooms.Any() ? Visibility.Collapsed : Visibility.Visible;
        }

        private void UpdateStats(List<dynamic> rooms)
        {
            var totalRooms = rooms.Count;
            var totalCapacity = rooms.Sum(r => (int)r.capacity);

            var statsText = new TextBlock
            {
                Text = $"Всего залов: {totalRooms} | Общая вместимость: {totalCapacity} человек",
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

        private void BtnAddRoom_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new GymRoomEditDialog();
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    var newRoom = new Gym_rooms
                    {
                        name = dialog.RoomName,
                        capacity = dialog.Capacity
                    };

                    _context.Gym_rooms.Add(newRoom);
                    _context.SaveChanges();
                    LoadGymRooms();
                    ShowStatus("Зал успешно добавлен", true);
                }
                catch (Exception ex)
                {
                    ShowStatus($"Ошибка добавления: {ex.Message}", false);
                }
            }
        }

        private void BtnEditRoom_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int roomId)
            {
                var room = _context.Gym_rooms.Find(roomId);
                if (room != null)
                {
                    var dialog = new GymRoomEditDialog(room);
                    if (dialog.ShowDialog() == true)
                    {
                        try
                        {
                            room.name = dialog.RoomName;
                            room.capacity = dialog.Capacity;
                            _context.SaveChanges();
                            LoadGymRooms();
                            ShowStatus("Зал успешно обновлен", true);
                        }
                        catch (Exception ex)
                        {
                            ShowStatus($"Ошибка обновления: {ex.Message}", false);
                        }
                    }
                }
            }
        }

        private void BtnDeleteRoom_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int roomId)
            {
                var room = _context.Gym_rooms.Find(roomId);
                if (room != null)
                {
                    var hasSchedules = _context.Schedule_club.Any(s => s.ID_gym_rooms == roomId);
                    if (hasSchedules)
                    {
                        MessageBox.Show("Невозможно удалить зал, так как он используется в расписании тренировок.",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var result = MessageBox.Show(
                        $"Вы уверены, что хотите удалить зал '{room.name}'?",
                        "Подтверждение удаления",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        try
                        {
                            _context.Gym_rooms.Remove(room);
                            _context.SaveChanges();
                            LoadGymRooms();
                            ShowStatus("Зал успешно удален", true);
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