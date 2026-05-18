using System.Windows;
using System.Windows.Controls;
using Lensvet.Desktop.Models;

namespace Lensvet.Desktop.Views
{
    public partial class RatingWindow : Window
    {
        public int Rating { get; private set; } = 0;
        public string Comment { get; private set; } = "";
        public bool IsConfirmed { get; private set; } = false;

        private readonly RepairRequest _request;

        public RatingWindow(RepairRequest request)
        {
            InitializeComponent();
            _request = request;

            // Используем Id вместо RequestNumber, если его нет в модели
            RequestIdText.Text = request.Id.ToString();
            AddressText.Text = request.Address;
            WorkerNameText.Text = $"Сотрудник: {request.AssignedEmployeeName}";
            WorkerReportBox.Text = request.WorkerReport ?? "Отчет не предоставлен";
        }

        private void Star_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn != null && btn.Tag != null)
            {
                Rating = int.Parse(btn.Tag.ToString());
                UpdateStars(Rating);
                SubmitBtn.IsEnabled = true;
            }
        }

        private void UpdateStars(int rating)
        {
            var stars = new[] { Star1, Star2, Star3, Star4, Star5 };
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].Content = i < rating ? "★" : "☆";
            }
        }

        private void Submit_Click(object sender, RoutedEventArgs e)
        {
            if (Rating == 0)
            {
                MessageBox.Show("Пожалуйста, поставьте оценку", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Comment = CommentBox.Text;
            IsConfirmed = true;
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            IsConfirmed = false;
            DialogResult = false;
            Close();
        }
    }
}