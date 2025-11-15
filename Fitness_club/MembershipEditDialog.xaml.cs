using System;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using System.IO;

namespace Fitness_club
{
    public partial class MembershipEditDialog : Window
    {
        private Membership_types _membership;
        private const string PHOTO_BASE_PATH = @"D:\photo\";

        public string MembershipName { get; private set; }
        public string Description { get; private set; }
        public decimal Price { get; private set; }
        public int? DurationDays { get; private set; }
        public int? VisitCount { get; private set; }
        public bool IsActiveStatus { get; private set; }
        public bool WithCoach { get; private set; }
        public string SelectedPhotoFileName { get; private set; }
        public string SelectedPhotoPath { get; private set; }

        public MembershipEditDialog()
        {
            InitializeComponent();
        }

        public MembershipEditDialog(Membership_types membership) : this()
        {
            _membership = membership;
            WindowTitle.Text = "Редактирование абонемента";
            LoadMembershipData();
        }

        private void LoadMembershipData()
        {
            if (_membership == null) return;

            NameTextBox.Text = _membership.name_types;
            DescriptionTextBox.Text = _membership.description;
            PriceTextBox.Text = _membership.price.ToString();
            DurationTextBox.Text = _membership.duration_days?.ToString();
            VisitsTextBox.Text = _membership.visit_count?.ToString();
            WithCoachCheckBox.IsChecked = _membership.with_a_coach;
            IsActiveCheckBox.IsChecked = _membership.is_active;

            if (!string.IsNullOrEmpty(_membership.photo))
            {
                SelectedPhotoFileName = _membership.photo;
                SelectedPhotoPath = Path.Combine(PHOTO_BASE_PATH, _membership.photo);
                UpdatePhotoPreview();
            }
        }

        private void SelectPhotoButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var openFileDialog = new OpenFileDialog
                {
                    Filter = "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|Все файлы (*.*)|*.*",
                    Title = "Выберите фото для абонемента",
                    Multiselect = false
                };

                if (openFileDialog.ShowDialog() == true)
                {
                    var selectedFile = openFileDialog.FileName;


                    var fileInfo = new FileInfo(selectedFile);
                    if (fileInfo.Length > 5 * 1024 * 1024) 
                    {
                        MessageBox.Show("Размер файла не должен превышать 5MB", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var extension = Path.GetExtension(selectedFile);
                    var newFileName = $"{Guid.NewGuid()}{extension}";
                    var destinationPath = Path.Combine(PHOTO_BASE_PATH, newFileName);

                    File.Copy(selectedFile, destinationPath, true);

                    SelectedPhotoFileName = newFileName;
                    SelectedPhotoPath = destinationPath;
                    UpdatePhotoPreview();

                    MessageBox.Show("Фото успешно загружено", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при выборе фото: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearPhotoButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_membership != null && !string.IsNullOrEmpty(_membership.photo))
                {
                    var oldPhotoPath = Path.Combine(PHOTO_BASE_PATH, _membership.photo);
                    if (File.Exists(oldPhotoPath))
                    {
                        File.Delete(oldPhotoPath);
                    }
                }

                SelectedPhotoFileName = null;
                SelectedPhotoPath = null;
                UpdatePhotoPreview();

                MessageBox.Show("Фото удалено", "Информация",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении фото: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdatePhotoPreview()
        {
            if (!string.IsNullOrEmpty(SelectedPhotoPath) && File.Exists(SelectedPhotoPath))
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(SelectedPhotoPath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();

                    PhotoPreview.Source = bitmap;
                    SelectedFileText.Text = Path.GetFileName(SelectedPhotoPath);
                }
                catch (Exception ex)
                {
                    PhotoPreview.Source = null;
                    SelectedFileText.Text = "Ошибка загрузки фото";
                    System.Diagnostics.Debug.WriteLine($"Ошибка загрузки фото: {ex.Message}");
                }
            }
            else
            {
                PhotoPreview.Source = null;
                SelectedFileText.Text = "Фото не выбрано";
            }
        }

        private bool ValidateForm()
        {
            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                MessageBox.Show("Введите название абонемента", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                NameTextBox.Focus();
                return false;
            }

            if (!decimal.TryParse(PriceTextBox.Text, out decimal price) || price <= 0)
            {
                MessageBox.Show("Введите корректную цену", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                PriceTextBox.Focus();
                return false;
            }

            if (!string.IsNullOrWhiteSpace(DurationTextBox.Text))
            {
                if (!int.TryParse(DurationTextBox.Text, out int duration) || duration <= 0)
                {
                    MessageBox.Show("Введите корректное количество дней", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    DurationTextBox.Focus();
                    return false;
                }
            }

            if (!string.IsNullOrWhiteSpace(VisitsTextBox.Text))
            {
                if (!int.TryParse(VisitsTextBox.Text, out int visits) || visits < 0)
                {
                    MessageBox.Show("Введите корректное количество визитов", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    VisitsTextBox.Focus();
                    return false;
                }
            }

            return true;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateForm())
                return;

            try
            {
                MembershipName = NameTextBox.Text.Trim();
                Description = DescriptionTextBox.Text.Trim();
                Price = decimal.Parse(PriceTextBox.Text);
                DurationDays = string.IsNullOrWhiteSpace(DurationTextBox.Text) ?
                    null : (int?)int.Parse(DurationTextBox.Text);
                VisitCount = string.IsNullOrWhiteSpace(VisitsTextBox.Text) ?
                    null : (int?)int.Parse(VisitsTextBox.Text);
                IsActiveStatus = IsActiveCheckBox.IsChecked.GetValueOrDefault();
                WithCoach = WithCoachCheckBox.IsChecked.GetValueOrDefault();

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
            if (_membership == null && !string.IsNullOrEmpty(SelectedPhotoFileName))
            {
                try
                {
                    var photoPath = Path.Combine(PHOTO_BASE_PATH, SelectedPhotoFileName);
                    if (File.Exists(photoPath))
                    {
                        File.Delete(photoPath);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка при удалении фото при отмене: {ex.Message}");
                }
            }

            DialogResult = false;
            Close();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            CancelButton_Click(sender, e);
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);

            if (PhotoPreview.Source is BitmapImage bitmapImage)
            {
                bitmapImage.StreamSource?.Dispose();
            }
        }
    }
}