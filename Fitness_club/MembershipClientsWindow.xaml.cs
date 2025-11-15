using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;

namespace Fitness_club
{
    public partial class MembershipClientsWindow : Window
    {
        private fitness_club1_dbEntities _context;
        private int _membershipTypeId;

        public MembershipClientsWindow(int membershipTypeId)
        {
            InitializeComponent();
            _context = new fitness_club1_dbEntities();
            _membershipTypeId = membershipTypeId;
            LoadMembershipInfo();
            LoadClients();
        }

        private void LoadMembershipInfo()
        {
            try
            {
                var membershipType = _context.Membership_types.Find(_membershipTypeId);
                if (membershipType != null)
                {
                    MembershipInfoText.Text = $"{membershipType.name_types} - {membershipType.description}";
                    WindowTitle.Text = $"Клиенты с абонементом: {membershipType.name_types}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки информации об абонементе: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadClients()
        {
            try
            {
                var memberships = _context.Client_memberships
                    .Where(m => m.ID_types == _membershipTypeId)
                    .Include(m => m.Clients_club)
                    .AsNoTracking()
                    .ToList();

                var clientViewModels = memberships.Select(m => new MembershipClientViewModel
                {
                    ID_membership = m.ID_membership,
                    ClientFullName = $"{m.Clients_club.last_name} {m.Clients_club.fist_name} {m.Clients_club.patronymic}",
                    ClientPhone = m.Clients_club.phone,
                    start_date = m.start_date,
                    end_date = m.end_date,
                    remaining_visits = m.remaining_visits,
                    is_active = m.is_active,
                    with_a_coach = m.with_a_coach,
                    cost = m.cost,
                    StatusText = GetMembershipStatusText(m),
                    StatusColor = GetMembershipStatusColor(m),
                    RemainingVisitsText = GetRemainingVisitsText(m)
                }).ToList();

                ClientsList.ItemsSource = clientViewModels;
                UpdateNoClientsVisibility();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки клиентов: {ex.Message}", "Ошибка",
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
                return "#9E9E9E";

            if (membership.end_date.HasValue && membership.end_date.Value < DateTime.Now)
                return "#F44336";

            if (membership.start_date > DateTime.Now)
                return "#FF9800";

            return "#4CAF50";
        }

        private string GetRemainingVisitsText(Client_memberships membership)
        {
            if (membership.remaining_visits.HasValue)
            {
                return membership.remaining_visits.Value.ToString();
            }
            return "∞";
        }

        private void UpdateNoClientsVisibility()
        {
            var items = ClientsList.ItemsSource as List<MembershipClientViewModel>;
            NoClientsText.Visibility = items == null || items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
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

    public class MembershipClientViewModel
    {
        public int ID_membership { get; set; }
        public string ClientFullName { get; set; } 
        public string ClientPhone { get; set; }
        public DateTime start_date { get; set; }
        public DateTime? end_date { get; set; }
        public int? remaining_visits { get; set; }
        public bool is_active { get; set; }
        public bool with_a_coach { get; set; }
        public decimal? cost { get; set; }

        // Вычисляемые свойства для UI
        public string StatusText { get; set; }
        public string StatusColor { get; set; }
        public string RemainingVisitsText { get; set; }

        // Форматированные данные
        public string FormattedStartDate => start_date.ToString("dd.MM.yyyy");
        public string FormattedEndDate => end_date?.ToString("dd.MM.yyyy") ?? "Бессрочно";
        public string FormattedCost => cost?.ToString("N0") + " ₽" ?? "—";
    }
}