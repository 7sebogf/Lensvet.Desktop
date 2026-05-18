using Lensvet.Desktop.Models;
using System.Windows;
using System.Windows.Controls;

namespace Lensvet.Desktop.Views
{
    public partial class EditRequestDialog : Window
    {
        public string Address { get; private set; } = "";
        public string Description { get; private set; } = "";
        public int Priority { get; private set; } = 3;

        public EditRequestDialog(RepairRequest request)
        {
            InitializeComponent();

            AddressBox.Text = request.Address;
            DescriptionBox.Text = request.Description;

            // Устанавливаем приоритет
            int index = request.PriorityLevel == 1 ? 0 : request.PriorityLevel == 2 ? 1 : request.PriorityLevel == 3 ? 2 : 3;
            PriorityCombo.SelectedIndex = index;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(AddressBox.Text) || string.IsNullOrWhiteSpace(DescriptionBox.Text))
            {
                MessageBox.Show("Заполните адрес и описание", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Address = AddressBox.Text.Trim();
            Description = DescriptionBox.Text.Trim();
            Priority = int.Parse(((ComboBoxItem)PriorityCombo.SelectedItem)?.Tag?.ToString() ?? "3");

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