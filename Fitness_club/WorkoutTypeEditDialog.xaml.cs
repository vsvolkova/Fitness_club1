using System.Windows;

namespace Fitness_club
{
    public partial class WorkoutTypeEditDialog : Window
    {
        public string WorkoutTypeName { get; private set; }

        public WorkoutTypeEditDialog()
        {
            InitializeComponent();
        }
        private void Border_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
            {
                this.DragMove();
            }
        }

        public WorkoutTypeEditDialog(Workout_types workoutType) : this()
        {
            txtWorkoutTypeName.Text = workoutType.name_workout_type;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtWorkoutTypeName.Text))
            {
                MessageBox.Show("Введите название типа тренировки", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            WorkoutTypeName = txtWorkoutTypeName.Text.Trim();
            DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}