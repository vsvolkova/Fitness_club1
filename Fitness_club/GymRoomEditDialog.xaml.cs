using System.Windows;
using System.Text.RegularExpressions;

namespace Fitness_club
{
    public partial class GymRoomEditDialog : Window
    {
        public string RoomName { get; private set; }
        public int Capacity { get; private set; }

        public GymRoomEditDialog()
        {
            InitializeComponent();
        }

        public GymRoomEditDialog(Gym_rooms room) : this()
        {
            txtRoomName.Text = room.name;
            txtCapacity.Text = room.capacity.ToString();
        }

        private void Border_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                this.DragMove();
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtRoomName.Text))
            {
                MessageBox.Show("Введите название зала", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!int.TryParse(txtCapacity.Text, out int capacity) || capacity <= 0)
            {
                MessageBox.Show("Введите корректную вместимость", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            RoomName = txtRoomName.Text.Trim();
            Capacity = capacity;
            DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void TxtCapacity_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            if (!char.IsDigit(e.Text, 0))
            {
                e.Handled = true;
            }
        }
    }
}