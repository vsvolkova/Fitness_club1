using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Fitness_club
{
    public partial class ClientMembershipsWindow : Window
    {
        private fitness_club1_dbEntities _context;
        private int _clientId;

        public ClientMembershipsWindow(int clientId)
        {
            InitializeComponent();
            _context = new fitness_club1_dbEntities();
            _clientId = clientId;
            LoadClientInfo();
            LoadMemberships();
        }

        private void LoadClientInfo()
        {
            try
            {
                var client = _context.Clients_club.Find(_clientId);
                if (client != null)
                {
                    ClientNameText.Text = $"{client.last_name} {client.fist_name} {client.patronymic}";
                    ClientPhoneText.Text = client.phone;
                    WindowTitle.Text = $"Абонементы клиента: {client.last_name} {client.fist_name}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки информации о клиенте: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadMemberships()
        {
            try
            {
                var memberships = _context.Client_memberships
                    .Where(m => m.ID_client == _clientId)
                    .Include(m => m.Membership_types)
                    .AsNoTracking()
                    .ToList();

                var membershipViewModels = memberships.Select(m => new MembershipViewModel
                {
                    ID_membership = m.ID_membership,
                    MembershipTypeName = m.Membership_types.name_types,
                    MembershipTypeDescription = m.Membership_types.description,
                    purchase_date = m.purchase_date,
                    start_date = m.start_date,
                    end_date = m.end_date,
                    remaining_visits = m.remaining_visits,
                    is_active = m.is_active,
                    with_a_coach = m.with_a_coach,
                    StatusText = GetMembershipStatusText(m),
                    StatusColor = GetMembershipStatusColor(m),
                    RemainingVisitsText = GetRemainingVisitsText(m)
                }).ToList();

                MembershipsList.ItemsSource = membershipViewModels;
                UpdateNoMembershipsVisibility();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки абонементов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetMembershipStatusText(Client_memberships membership)
        {
            if (!membership.is_active)
                return "Неактивен";

            if (membership.end_date.HasValue && membership.end_date.Value < DateTime.Now)
                return "Истек";

            if (membership.start_date > DateTime.Now)
                return "Не начат";

            return "Активен";
        }

        private string GetMembershipStatusColor(Client_memberships membership)
        {
            if (!membership.is_active)
                return "#9E9E9E"; // Серый

            if (membership.end_date.HasValue && membership.end_date.Value < DateTime.Now)
                return "#F44336"; // Красный

            if (membership.start_date > DateTime.Now)
                return "#FF9800"; // Оранжевый

            return "#4CAF50"; // Зеленый
        }

        private string GetRemainingVisitsText(Client_memberships membership)
        {
            if (membership.remaining_visits.HasValue)
            {
                return membership.remaining_visits.Value.ToString();
            }
            return "∞"; // Безлимитный
        }

        private void UpdateNoMembershipsVisibility()
        {
            var items = MembershipsList.ItemsSource as List<MembershipViewModel>;
            NoMembershipsText.Visibility = items == null || items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ManageMembership_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int membershipId)
            {
                var manageWindow = new ManageMembershipWindow(membershipId);
                if (manageWindow.ShowDialog() == true)
                {
                    LoadMemberships(); 
                }
            }
        }

        private void AddMembership_Click(object sender, RoutedEventArgs e)
        {
            var selectTypeWindow = new SelectMembershipTypeWindow();
            if (selectTypeWindow.ShowDialog() == true)
            {
                var selectedTypeId = selectTypeWindow.SelectedMembershipTypeId;
                var assignWindow = new AssignMembershipWindow(selectedTypeId, _clientId);
                if (assignWindow.ShowDialog() == true)
                {
                    MessageBox.Show("Абонемент успешно добавлен клиенту!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadMemberships(); 
                }
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _context?.Dispose();
        }
    }

    public class MembershipViewModel
    {
        public int ID_membership { get; set; }
        public string MembershipTypeName { get; set; }
        public string MembershipTypeDescription { get; set; }
        public DateTime purchase_date { get; set; }
        public DateTime start_date { get; set; }
        public DateTime? end_date { get; set; }
        public int? remaining_visits { get; set; }
        public bool is_active { get; set; }
        public bool with_a_coach { get; set; }

        // Вычисляемые свойства для UI
        public string StatusText { get; set; }
        public string StatusColor { get; set; }
        public string RemainingVisitsText { get; set; }

        // Форматированные данные
        public string FormattedPurchaseDate => purchase_date.ToString("dd.MM.yyyy");
        public string FormattedStartDate => start_date.ToString("dd.MM.yyyy");
        public string FormattedEndDate => end_date?.ToString("dd.MM.yyyy") ?? "Бессрочно";
    }
}