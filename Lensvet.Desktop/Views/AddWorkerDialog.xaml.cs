using System.Windows;
using System.Windows.Controls;

namespace Lensvet.Desktop.Views
{
    public partial class AddWorkerDialog : Window
    {
        public string LastName { get; private set; } = "";
        public string FirstName { get; private set; } = "";
        public string Position { get; private set; } = "";
        public string Phone { get; private set; } = "";

        public AddWorkerDialog()
        {
            InitializeComponent();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LastNameBox.Text) || string.IsNullOrWhiteSpace(FirstNameBox.Text))
            {
                MessageBox.Show("Заполните фамилию и имя", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            LastName = LastNameBox.Text;
            FirstName = FirstNameBox.Text;
            Position = (PositionCombo.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Электрик";
            Phone = PhoneBox.Text;

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}