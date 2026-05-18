using System.Windows;
using System.Windows.Controls;

namespace Lensvet.Desktop.Views
{
    public partial class AddUserDialog : Window
    {
        public string Username { get; private set; } = "";
        public string Role { get; private set; } = "";
        public string Password { get; private set; } = "";

        public AddUserDialog()
        {
            InitializeComponent();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UsernameBox.Text))
            {
                MessageBox.Show("Введите логин", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Username = UsernameBox.Text;
            Role = (RoleBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Worker";
            Password = PasswordBox.Password;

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