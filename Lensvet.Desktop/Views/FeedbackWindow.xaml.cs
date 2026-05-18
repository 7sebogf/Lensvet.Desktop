using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Lensvet.Desktop.Models;
using Lensvet.Desktop.Services;

namespace Lensvet.Desktop.Views
{
    public partial class FeedbackWindow : Window
    {
        private readonly DatabaseService _db;
        private List<RepairRequest> _completedRequests;
        private RepairRequest _selectedRequest;
        private int _selectedRating = 0;

        public FeedbackWindow(DatabaseService db)
        {
            InitializeComponent();
            _db = db;
            LoadCompletedRequests();
        }

        private async void LoadCompletedRequests()
        {
            try
            {
                var allRequests = await _db.GetRequests();
                _completedRequests = allRequests
                    .Where(r => r.StatusId == 4 && r.Rating == null)
                    .ToList();

                RequestsCombo.ItemsSource = _completedRequests.Select(r => new
                {
                    r.Id,
                    DisplayText = $"№{r.Id} - {r.Address} - {r.AssignedEmployeeName}"
                }).ToList();

                if (_completedRequests.Count == 0)
                {
                    MessageBox.Show("Нет завершенных заявок без оценки", "Инфо", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void RequestsCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (RequestsCombo.SelectedItem == null) return;

            var selected = RequestsCombo.SelectedItem as dynamic;
            int requestId = selected.Id;

            _selectedRequest = _completedRequests.FirstOrDefault(r => r.Id == requestId);

            if (_selectedRequest != null)
            {
                RequestInfoText.Text = $"Заявка №{_selectedRequest.Id}";
                WorkerInfoText.Text = $"Сотрудник: {_selectedRequest.AssignedEmployeeName}";
                AddressInfoText.Text = $"Адрес: {_selectedRequest.Address}";
                WorkerReportBox.Text = _selectedRequest.WorkerReport ?? "Отчет не предоставлен";

                RatingForm.Visibility = Visibility.Visible;

                // Сброс звезд
                _selectedRating = 0;
                UpdateStars(0);
                SubmitBtn.IsEnabled = false;
            }
        }

        private void Star_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn != null && btn.Tag != null)
            {
                _selectedRating = int.Parse(btn.Tag.ToString());
                UpdateStars(_selectedRating);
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

        private async void Submit_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRequest == null)
            {
                MessageBox.Show("Выберите заявку");
                return;
            }

            if (_selectedRating == 0)
            {
                MessageBox.Show("Поставьте оценку");
                return;
            }

            var comment = CommentBox.Text;

            var success = await _db.CompleteRequest(
                _selectedRequest.Id,
                _selectedRating,
                comment,
                _selectedRequest.AssignedToEmployeeId ?? 1);

            if (success)
            {
                MessageBox.Show($"Оценка сохранена!\nЗаявка #{_selectedRequest.Id}\nОценка: {_selectedRating} ★\nКомментарий: {comment}",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                // Обновляем список
                LoadCompletedRequests();
                RatingForm.Visibility = Visibility.Collapsed;
                RequestsCombo.SelectedIndex = -1;
                CommentBox.Text = "Работа выполнена качественно";
            }
            else
            {
                MessageBox.Show("Ошибка при сохранении оценки");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}