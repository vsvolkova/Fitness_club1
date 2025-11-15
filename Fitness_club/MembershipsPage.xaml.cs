using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using Xceed.Document.NET;
using Xceed.Words.NET;
using Microsoft.Win32;

namespace Fitness_club
{
    public partial class MembershipsPage : Page
    {
        private fitness_club1_dbEntities _context;
        private List<MembershipTypeViewModel> _allMemberships;
        private const string PHOTO_BASE_PATH = @"D:\photo\";

        public MembershipsPage()
        {
            InitializeComponent();
            _context = new fitness_club1_dbEntities();
            LoadMemberships();
        }

        private void LoadMemberships()
        {
            try
            {
                var membershipTypes = _context.Membership_types
                    .AsNoTracking()
                    .ToList();

                _allMemberships = membershipTypes.Select(mt => new MembershipTypeViewModel
                {
                    ID_type = mt.ID_type,
                    name_types = mt.name_types,
                    description = mt.description,
                    price = mt.price,
                    duration_days = mt.duration_days,
                    visit_count = mt.visit_count,
                    is_active = mt.is_active,
                    with_a_coach = mt.with_a_coach, 
                    photo = mt.photo,
                    StatusText = mt.is_active ? "Активен" : "Неактивен",
                    StatusColor = mt.is_active ? "#4CAF50" : "#9E9E9E",
                    ActiveClientsCount = GetActiveClientsCount(mt.ID_type),
                    PhotoPath = GetPhotoPath(mt.photo),
                    IsUnlimited = !mt.visit_count.HasValue || mt.visit_count.Value == 0
                }).ToList();

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки абонементов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetPhotoPath(string photoFileName)
        {
            if (string.IsNullOrEmpty(photoFileName))
            {
                return null;
            }

            try
            {
                var fullPath = Path.Combine(PHOTO_BASE_PATH, photoFileName);
                return File.Exists(fullPath) ? fullPath : null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при загрузке фото {photoFileName}: {ex.Message}");
                return null;
            }
        }

        private int GetActiveClientsCount(int membershipTypeId)
        {
            try
            {
                var now = DateTime.Now.Date;

                return _context.Client_memberships
                    .AsNoTracking()
                    .Count(cm => cm.ID_types == membershipTypeId &&
                                cm.is_active &&
                                cm.start_date <= now &&
                                (!cm.end_date.HasValue || cm.end_date.Value >= now));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при подсчете активных клиентов для абонемента {membershipTypeId}: {ex.Message}");
                return 0;
            }
        }

        private (decimal totalRevenue, int totalActiveClients, int totalMembershipTypes) GetFinancialStats()
        {
            try
            {
                var now = DateTime.Now.Date;

                var totalRevenue = _context.Client_memberships
                    .Where(cm => cm.is_active && cm.start_date <= now && (!cm.end_date.HasValue || cm.end_date.Value >= now))
                    .Sum(cm => (decimal?)cm.cost) ?? 0;

                var totalActiveClients = _context.Client_memberships
                    .Where(cm => cm.is_active && cm.start_date <= now && (!cm.end_date.HasValue || cm.end_date.Value >= now))
                    .Select(cm => cm.ID_client)
                    .Distinct()
                    .Count();

                var totalMembershipTypes = _context.Membership_types.Count(mt => mt.is_active);

                return (totalRevenue, totalActiveClients, totalMembershipTypes);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при получении финансовой статистики: {ex.Message}");
                return (0, 0, 0);
            }
        }

        private void ExportReportButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var saveFileDialog = new SaveFileDialog
                {
                    Filter = "Word documents (*.docx)|*.docx",
                    Title = "Экспорт отчета по абонементам",
                    FileName = $"Отчет_по_абонементам_{DateTime.Now:ddMMyyyy_HHmmss}.docx"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    GenerateMembershipReport(saveFileDialog.FileName);
                    MessageBox.Show($"Отчет успешно экспортирован в файл: {saveFileDialog.FileName}",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при экспорте отчета: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateMembershipReport(string filePath)
        {
            using (var doc = DocX.Create(filePath))
            {
                var title = doc.InsertParagraph("ОТЧЕТ ПО АБОНЕМЕНТАМ ФИТНЕС-КЛУБА");
                title.FontSize(18).Bold().Alignment = Alignment.center;
                title.SpacingAfter(30);

                var dateInfo = doc.InsertParagraph($"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}");
                dateInfo.FontSize(12).Italic().Alignment = Alignment.center;
                dateInfo.SpacingAfter(40);

                var stats = GetFinancialStats();
                var totalStats = doc.InsertParagraph("ОБЩАЯ СТАТИСТИКА");
                totalStats.FontSize(14).Bold().SpacingAfter(15);

                var revenueInfo = doc.InsertParagraph($"• Общий доход от активных абонементов: {stats.totalRevenue:N0} ₽");
                revenueInfo.FontSize(12).SpacingAfter(5);

                var clientsInfo = doc.InsertParagraph($"• Общее количество активных клиентов: {stats.totalActiveClients}");
                clientsInfo.FontSize(12).SpacingAfter(5);

                var typesInfo = doc.InsertParagraph($"• Количество активных типов абонементов: {stats.totalMembershipTypes}");
                typesInfo.FontSize(12).SpacingAfter(20);

                var detailsTitle = doc.InsertParagraph("ДЕТАЛЬНАЯ ИНФОРМАЦИЯ ПО АБОНЕМЕНТАМ");
                detailsTitle.FontSize(14).Bold().SpacingAfter(15);

                var table = doc.InsertTable(_allMemberships.Count + 1, 7);
                table.Alignment = Alignment.center;
                table.Design = TableDesign.LightGrid;

                table.Rows[0].Cells[0].Paragraphs[0].Append("Название").Bold();
                table.Rows[0].Cells[1].Paragraphs[0].Append("Описание").Bold();
                table.Rows[0].Cells[2].Paragraphs[0].Append("Цена").Bold();
                table.Rows[0].Cells[3].Paragraphs[0].Append("Длительность").Bold();
                table.Rows[0].Cells[4].Paragraphs[0].Append("Визиты").Bold();
                table.Rows[0].Cells[5].Paragraphs[0].Append("Статус").Bold();
                table.Rows[0].Cells[6].Paragraphs[0].Append("Активных клиентов").Bold();

                int rowIndex = 1;
                foreach (var membership in _allMemberships)
                {
                    table.Rows[rowIndex].Cells[0].Paragraphs[0].Append(membership.name_types ?? "");
                    table.Rows[rowIndex].Cells[1].Paragraphs[0].Append(membership.description ?? "");
                    table.Rows[rowIndex].Cells[2].Paragraphs[0].Append(membership.FormattedPrice);
                    table.Rows[rowIndex].Cells[3].Paragraphs[0].Append(membership.DurationText);
                    table.Rows[rowIndex].Cells[4].Paragraphs[0].Append(membership.VisitCountText);
                    table.Rows[rowIndex].Cells[5].Paragraphs[0].Append(membership.StatusText);
                    table.Rows[rowIndex].Cells[6].Paragraphs[0].Append(membership.ActiveClientsCount.ToString());
                    rowIndex++;
                }

                doc.InsertTable(table);
                var spacingAfterTable = doc.InsertParagraph();
                spacingAfterTable.SpacingAfter(30);

                var popularTitle = doc.InsertParagraph("СТАТИСТИКА ПО ПОПУЛЯРНОСТИ АБОНЕМЕНТОВ");
                popularTitle.FontSize(14).Bold().SpacingAfter(15);

                var activeMemberships = _allMemberships.Where(m => m.is_active).OrderByDescending(m => m.ActiveClientsCount);
                foreach (var membership in activeMemberships)
                {
                    var membershipInfo = doc.InsertParagraph($"• {membership.name_types}: {membership.ActiveClientsCount} активных клиентов ({membership.FormattedPrice})");
                    membershipInfo.FontSize(12).SpacingAfter(3);
                }

                var spacingAfterPopular = doc.InsertParagraph();
                spacingAfterPopular.SpacingAfter(20);

                var financeTitle = doc.InsertParagraph("ФИНАНСОВАЯ АНАЛИТИКА");
                financeTitle.FontSize(14).Bold().SpacingAfter(15);

                var totalPotentialRevenue = _allMemberships.Where(m => m.is_active).Sum(m => m.price * m.ActiveClientsCount);
                var averagePrice = _allMemberships.Where(m => m.is_active && m.ActiveClientsCount > 0).Average(m => m.price);
                var mostExpensive = _allMemberships.Where(m => m.is_active).OrderByDescending(m => m.price).FirstOrDefault();
                var mostPopular = _allMemberships.Where(m => m.is_active).OrderByDescending(m => m.ActiveClientsCount).FirstOrDefault();

                var potentialRevenueInfo = doc.InsertParagraph($"• Потенциальный месячный доход: {totalPotentialRevenue:N0} ₽");
                potentialRevenueInfo.FontSize(12).SpacingAfter(5);

                var avgPriceInfo = doc.InsertParagraph($"• Средняя стоимость абонемента: {averagePrice:N0} ₽");
                avgPriceInfo.FontSize(12).SpacingAfter(5);

                if (mostExpensive != null)
                {
                    var expensiveInfo = doc.InsertParagraph($"• Самый дорогой абонемент: {mostExpensive.name_types} - {mostExpensive.FormattedPrice}");
                    expensiveInfo.FontSize(12).SpacingAfter(5);
                }

                if (mostPopular != null)
                {
                    var popularInfo = doc.InsertParagraph($"• Самый популярный абонемент: {mostPopular.name_types} - {mostPopular.ActiveClientsCount} клиентов");
                    popularInfo.FontSize(12).SpacingAfter(5);
                }

                var spacingBeforeSummary = doc.InsertParagraph();
                spacingBeforeSummary.SpacingAfter(20);

                var summaryTitle = doc.InsertParagraph("ИТОГИ");
                summaryTitle.FontSize(14).Bold().SpacingAfter(15);

                var totalMemberships = _allMemberships.Count;
                var activeCount = _allMemberships.Count(m => m.is_active);
                var inactiveCount = totalMemberships - activeCount;

                var totalInfo = doc.InsertParagraph($"• Всего типов абонементов: {totalMemberships}");
                totalInfo.FontSize(12).SpacingAfter(5);

                var activeInfo = doc.InsertParagraph($"• Активных абонементов: {activeCount}");
                activeInfo.FontSize(12).SpacingAfter(5);

                var inactiveInfo = doc.InsertParagraph($"• Неактивных абонементов: {inactiveCount}");
                inactiveInfo.FontSize(12).SpacingAfter(5);

                var clientsTotalInfo = doc.InsertParagraph($"• Общее количество активных клиентов: {stats.totalActiveClients}");
                clientsTotalInfo.FontSize(12).SpacingAfter(5);

                var revenueTotalInfo = doc.InsertParagraph($"• Общий доход: {stats.totalRevenue:N0} ₽");
                revenueTotalInfo.FontSize(12).Bold().SpacingAfter(5);

                doc.Save();
            }
        }

        private void ApplyFilters()
        {
            if (_allMemberships == null) return;

            var filteredMemberships = _allMemberships.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchTextBox.Text))
            {
                var searchText = SearchTextBox.Text.ToLower();
                filteredMemberships = filteredMemberships.Where(m =>
                    m.name_types.ToLower().Contains(searchText) ||
                    (m.description != null && m.description.ToLower().Contains(searchText)));
            }

            if (StatusFilterComboBox.SelectedIndex > 0)
            {
                var filterActive = StatusFilterComboBox.SelectedIndex == 1;
                filteredMemberships = filteredMemberships.Where(m => m.is_active == filterActive);
            }

            MembershipsList.ItemsSource = filteredMemberships.ToList();
            UpdateNoMembershipsVisibility();
        }

        private void UpdateNoMembershipsVisibility()
        {
            var items = MembershipsList.ItemsSource as List<MembershipTypeViewModel>;
            NoMembershipsText.Visibility = items == null || items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadMemberships();
        }

        private void ViewClients_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int membershipTypeId)
            {
                try
                {
                    var membershipType = _context.Membership_types.Find(membershipTypeId);
                    if (membershipType != null)
                    {
                        var clientsWindow = new MembershipClientsWindow(membershipTypeId);
                        clientsWindow.ShowDialog();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при загрузке клиентов: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void AssignClient_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int membershipTypeId)
            {
                try
                {
                    var assignWindow = new AssignMembershipWindow(membershipTypeId);
                    if (assignWindow.ShowDialog() == true)
                    {
                        MessageBox.Show("Клиент успешно записан на абонемент", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadMemberships();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при записи клиента: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void StatusFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ClearFiltersButton_Click(object sender, RoutedEventArgs e)
        {
            SearchTextBox.Text = string.Empty;
            StatusFilterComboBox.SelectedIndex = 0;
        }

        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);
            this.Unloaded += (s, args) => _context?.Dispose();
        }
    }

    public class MembershipTypeViewModel
    {
        public int ID_type { get; set; }
        public string name_types { get; set; }
        public string description { get; set; }
        public decimal price { get; set; }
        public int? duration_days { get; set; }
        public int? visit_count { get; set; }
        public bool is_active { get; set; }
        public bool? with_a_coach { get; set; }
        public string photo { get; set; }
        public int ActiveClientsCount { get; set; }
        public string PhotoPath { get; set; }
        public bool IsUnlimited { get; set; }

        public string StatusText { get; set; }
        public string StatusColor { get; set; }

        public string FormattedPrice => $"{price:N0} ₽";

        public string DurationText
        {
            get
            {
                if (!duration_days.HasValue) return "Бессрочно";

                switch (duration_days.Value)
                {
                    case 30:
                        return "1 месяц";
                    case 90:
                        return "3 месяца";
                    case 180:
                        return "6 месяцев";
                    case 365:
                        return "1 год";
                    default:
                        return $"{duration_days} дней";
                }
            }
        }

        public string VisitCountText => visit_count.HasValue ? $"{visit_count} визитов" : "Безлимитно";
    }
}