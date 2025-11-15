using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Fitness_club
{
    public partial class SelectMembershipTypeWindow : Window
    {
        private fitness_club1_dbEntities _context;
        public int SelectedMembershipTypeId { get; private set; }

        public SelectMembershipTypeWindow()
        {
            InitializeComponent();
            _context = new fitness_club1_dbEntities();
            LoadMembershipTypes();
        }

        private void LoadMembershipTypes()
        {
            try
            {
                var membershipTypes = _context.Membership_types
                    .Where(mt => mt.is_active)
                    .AsNoTracking()
                    .ToList()
                    .Select(mt => new MembershipTypeViewModel
                    {
                        ID_type = mt.ID_type,
                        name_types = mt.name_types,
                        description = mt.description,
                        price = mt.price,
                        duration_days = mt.duration_days,
                        visit_count = mt.visit_count,
                        is_active = mt.is_active,
                        StatusText = "Активен",
                        StatusColor = "#4CAF50"
                    }).ToList();

                MembershipTypesList.ItemsSource = membershipTypes;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки типов абонементов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MembershipTypeCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.Tag is int membershipTypeId)
            {
                SelectedMembershipTypeId = membershipTypeId;
                DialogResult = true;
                Close();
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