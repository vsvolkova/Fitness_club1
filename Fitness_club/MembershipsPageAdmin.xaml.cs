using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Data.Entity;
using System.IO;

namespace Fitness_club
{
    public partial class MembershipsPageAdmin : Page
    {
        private fitness_club1_dbEntities _context;
        private List<Membership_types> _allMemberships;

        public MembershipsPageAdmin()
        {
            InitializeComponent();
            _context = new fitness_club1_dbEntities();
            LoadMemberships();
        }

        private void LoadMemberships()
        {
            try
            {
                _context.Membership_types
                    .Include(m => m.Client_memberships)
                    .Load();

                _allMemberships = _context.Membership_types.Local.ToList();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки абонементов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ApplyFilters()
        {
            var filteredMemberships = _allMemberships.AsQueryable();

            var searchText = SearchTextBox.Text?.ToLower();
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                filteredMemberships = filteredMemberships.Where(m =>
                    m.name_types.ToLower().Contains(searchText) ||
                    (m.description != null && m.description.ToLower().Contains(searchText)));
            }
            if (StatusFilterComboBox.SelectedIndex == 1) 
            {
                filteredMemberships = filteredMemberships.Where(m => m.is_active);
            }
            else if (StatusFilterComboBox.SelectedIndex == 2) 
            {
                filteredMemberships = filteredMemberships.Where(m => !m.is_active);
            }

            var result = filteredMemberships.ToList();

            var displayMemberships = result.Select(m => new
            {
                m.ID_type,
                m.name_types,
                m.description,
                m.price,
                m.duration_days,
                m.visit_count,
                m.is_active,
                m.with_a_coach,
                ShortDescription = m.description != null && m.description.Length > 50 ?
                    m.description.Substring(0, 47) + "..." : m.description,
                FormattedPrice = $"{m.price:C}",
                CoachText = m.with_a_coach ? "Да" : "Нет",
                StatusText = m.is_active ? "Активен" : "Неактивен",
                StatusStyle = m.is_active ?
                    (Style)FindResource("StatusActiveStyle") :
                    (Style)FindResource("StatusInactiveStyle"),
                ClientCount = m.Client_memberships.Count
            }).ToList();

            MembershipsList.ItemsSource = displayMemberships;
            NoMembershipsText.Visibility = displayMemberships.Any() ? Visibility.Collapsed : Visibility.Visible;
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
            SearchTextBox.Text = "";
            StatusFilterComboBox.SelectedIndex = 0;
            ApplyFilters();
        }

        private void AddMembership_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new MembershipEditDialog();
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    var newMembership = new Membership_types
                    {
                        name_types = dialog.MembershipName,
                        description = dialog.Description,
                        price = dialog.Price,
                        duration_days = dialog.DurationDays,
                        visit_count = dialog.VisitCount,
                        is_active = dialog.IsActiveStatus,
                        with_a_coach = dialog.WithCoach,
                        photo = dialog.SelectedPhotoFileName
                    };

                    _context.Membership_types.Add(newMembership);
                    _context.SaveChanges();
                    LoadMemberships();
                    MessageBox.Show("Абонемент успешно добавлен", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    if (!string.IsNullOrEmpty(dialog.SelectedPhotoFileName))
                    {
                        try
                        {
                            var photoPath = Path.Combine(@"D:\photo\", dialog.SelectedPhotoFileName);
                            if (File.Exists(photoPath))
                            {
                                File.Delete(photoPath);
                            }
                        }
                        catch (Exception deleteEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"Ошибка при удалении фото после ошибки сохранения: {deleteEx.Message}");
                        }
                    }

                    MessageBox.Show($"Ошибка добавления абонемента: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void EditMembership_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int membershipId)
            {
                var membership = _context.Membership_types.Find(membershipId);
                if (membership != null)
                {
                    var dialog = new MembershipEditDialog(membership);
                    if (dialog.ShowDialog() == true)
                    {
                        try
                        {
                            string oldPhotoFileName = membership.photo;

                            membership.name_types = dialog.MembershipName;
                            membership.description = dialog.Description;
                            membership.price = dialog.Price;
                            membership.duration_days = dialog.DurationDays;
                            membership.is_active = dialog.IsActiveStatus;
                            membership.with_a_coach = dialog.WithCoach;

                            if (!string.IsNullOrEmpty(dialog.SelectedPhotoFileName))
                            {
                                membership.photo = dialog.SelectedPhotoFileName;

                                if (!string.IsNullOrEmpty(oldPhotoFileName) && oldPhotoFileName != dialog.SelectedPhotoFileName)
                                {
                                    var oldPhotoPath = Path.Combine(@"D:\photo\", oldPhotoFileName);
                                    if (File.Exists(oldPhotoPath))
                                    {
                                        File.Delete(oldPhotoPath);
                                    }
                                }
                            }
                            else if (dialog.SelectedPhotoFileName == null && !string.IsNullOrEmpty(oldPhotoFileName))
                            {
                                membership.photo = null;
                                var oldPhotoPath = Path.Combine(@"D:\photo\", oldPhotoFileName);
                                if (File.Exists(oldPhotoPath))
                                {
                                    File.Delete(oldPhotoPath);
                                }
                            }

                            _context.SaveChanges();
                            LoadMemberships();
                            MessageBox.Show("Абонемент успешно обновлен", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Ошибка обновления абонемента: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
        }

        private void DeleteMembership_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int membershipId)
            {
                var membership = _context.Membership_types.Find(membershipId);
                if (membership != null)
                {
                    var hasClients = membership.Client_memberships.Any();
                    if (hasClients)
                    {
                        MessageBox.Show("Невозможно удалить абонемент, так как он используется клиентами.",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var result = MessageBox.Show(
                        $"Вы уверены, что хотите удалить абонемент '{membership.name_types}'?",
                        "Подтверждение удаления",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        try
                        {
                            if (!string.IsNullOrEmpty(membership.photo))
                            {
                                var photoPath = Path.Combine(@"D:\photo\", membership.photo);
                                if (File.Exists(photoPath))
                                {
                                    File.Delete(photoPath);
                                }
                            }

                            _context.Membership_types.Remove(membership);
                            _context.SaveChanges();
                            LoadMemberships();
                            MessageBox.Show("Абонемент успешно удален", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Ошибка удаления абонемента: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
        }
    }
}