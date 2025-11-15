using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Fitness_club
{
    public partial class ManageMembershipWindow : Window
    {
        private fitness_club1_dbEntities _context;
        private int _membershipId;
        private Client_memberships _currentMembership;

        public ManageMembershipWindow(int membershipId)
        {
            InitializeComponent();
            _context = new fitness_club1_dbEntities();
            _membershipId = membershipId;
            LoadMembershipData();
        }

        private void LoadMembershipData()
        {
            try
            {
                _currentMembership = _context.Client_memberships
                    .Include(m => m.Membership_types)
                    .Include(m => m.Clients_club)
                    .FirstOrDefault(m => m.ID_membership == _membershipId);

                if (_currentMembership != null)
                {
                    MembershipInfoText.Text = $"Клиент: {_currentMembership.Clients_club.last_name} {_currentMembership.Clients_club.fist_name}\n" +
                                             $"Абонемент: {_currentMembership.Membership_types.name_types}\n" +
                                             $"Дата начала: {_currentMembership.start_date:dd.MM.yyyy}\n" +
                                             $"Дата окончания: {_currentMembership.end_date?.ToString("dd.MM.yyyy") ?? "Бессрочно"}";

                    IsActiveCheckBox.IsChecked = _currentMembership.is_active;
                    WithCoachCheckBox.IsChecked = _currentMembership.with_a_coach;

                    if (_currentMembership.remaining_visits.HasValue)
                    {
                        RemainingVisitsTextBox.Text = _currentMembership.remaining_visits.Value.ToString();
                    }

                    WindowTitle.Text = $"Управление абонементом #{_membershipId}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных абонемента: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentMembership == null) return;

            try
            {
                _currentMembership.is_active = IsActiveCheckBox.IsChecked ?? false;
                _currentMembership.with_a_coach = WithCoachCheckBox.IsChecked ?? false;

                if (int.TryParse(RemainingVisitsTextBox.Text, out int visits))
                {
                    _currentMembership.remaining_visits = visits;
                }
                else if (string.IsNullOrWhiteSpace(RemainingVisitsTextBox.Text))
                {
                    _currentMembership.remaining_visits = null;
                }

                _context.SaveChanges();

                MessageBox.Show("Изменения сохранены успешно!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения изменений: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentMembership == null) return;

            var result = MessageBox.Show("Вы уверены, что хотите удалить этот абонемент?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    _context.Client_memberships.Remove(_currentMembership);
                    _context.SaveChanges();

                    MessageBox.Show("Абонемент удален успешно!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);

                    DialogResult = true;
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления абонемента: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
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