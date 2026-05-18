using Lensvet.Desktop.Models;
using System.Windows;
using System.Windows.Controls;

namespace Lensvet.Desktop.Views
{
    public partial class ReviewDialog : Window
    {
        public int Rating { get; private set; }
        public string Comment { get; private set; } = "";

        public ReviewDialog(RepairRequest request)
        {
            InitializeComponent();
            WorkerReportBox.Text = request.WorkerReport ?? "Отчет не предоставлен";
        }

        private void Complete_Click(object sender, RoutedEventArgs e)
        {
            var tag = ((ComboBoxItem)RatingBox.SelectedItem)?.Tag?.ToString();
            Rating = tag != null ? int.Parse(tag) : 3;
            Comment = CommentBox.Text;
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
    }
}