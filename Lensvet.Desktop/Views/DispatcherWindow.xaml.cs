using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Lensvet.Desktop.Models;
using Lensvet.Desktop.Services;

namespace Lensvet.Desktop.Views
{
    public partial class DispatcherWindow : Window
    {
        private readonly DatabaseService _db;
        private readonly User _user;
        private List<RepairRequest> _allRequests = new List<RepairRequest>();
        private RepairRequest? _selectedRequest;
        private Employee? _selectedWorker;

        public DispatcherWindow(DatabaseService db, User user)
        {
            InitializeComponent();
            _db = db;
            _user = user;

            UserNameText.Text = user.FullName;
            Title = $"ЛЕНСВЕТ - Диспетчер: {user.FullName}";

            _ = LoadDataAsync();
        }

        private async System.Threading.Tasks.Task LoadDataAsync()
        {
            await LoadDashboard();
            await LoadRequestTypes();
            await LoadDistricts();
            await LoadWorkers();
            await LoadAllRequests();

            StartDate.SelectedDate = DateTime.Now.AddDays(-30);
            EndDate.SelectedDate = DateTime.Now;

            FilterStatus.ItemsSource = new List<string> { "Все", "Новая", "Назначена", "В работе", "Завершена" };
            FilterStatus.SelectedIndex = 0;
            FilterPriority.ItemsSource = new List<string> { "Все", "Аварийный", "Высокий", "Обычный", "Низкий" };
            FilterPriority.SelectedIndex = 0;
        }

        private async System.Threading.Tasks.Task LoadDashboard()
        {
            var stats = await _db.GetStats();
            var activeRequests = await _db.GetRequests();

            StatsPanel.Children.Clear();
            StatsPanel.Children.Add(CreateStatCard(stats.Total.ToString(), "Всего заявок", "#4F46E5"));
            StatsPanel.Children.Add(CreateStatCard(stats.Active.ToString(), "Активных", "#F59E0B"));
            StatsPanel.Children.Add(CreateStatCard(stats.Completed.ToString(), "Завершено", "#10B981"));
            StatsPanel.Children.Add(CreateStatCard(stats.Emergency.ToString(), "Аварийных", "#EF4444"));
            StatsPanel.Children.Add(CreateStatCard(stats.Workers.ToString(), "Свободных", "#8B5CF6"));

            RecentGrid.ItemsSource = activeRequests.Take(15);
        }

        private async System.Threading.Tasks.Task LoadAllRequests()
        {
            _allRequests = await _db.GetRequests();
            ApplyFilters();
        }

        private async System.Threading.Tasks.Task LoadWorkers()
        {
            var workers = await _db.GetEmployees();
            WorkersGrid.ItemsSource = workers;
        }

        private async System.Threading.Tasks.Task LoadRequestTypes()
        {
            var types = await _db.GetRequestTypes();
            RequestTypeCombo.ItemsSource = types;
            if (types.Count > 0) RequestTypeCombo.SelectedIndex = 0;
        }

        private async System.Threading.Tasks.Task LoadDistricts()
        {
            var districts = await _db.GetDistricts();
            DistrictCombo.ItemsSource = districts;
            if (districts.Count > 0) DistrictCombo.SelectedIndex = 0;
        }

        private void ApplyFilters()
        {
            var filtered = _allRequests.AsEnumerable();

            var status = FilterStatus.SelectedItem as string;
            if (status != "Все" && !string.IsNullOrEmpty(status))
                filtered = filtered.Where(r => r.StatusName == status);

            var priority = FilterPriority.SelectedItem as string;
            if (priority != "Все" && !string.IsNullOrEmpty(priority))
            {
                int p = priority == "Аварийный" ? 1 : priority == "Высокий" ? 2 : priority == "Обычный" ? 3 : 4;
                filtered = filtered.Where(r => r.PriorityLevel == p);
            }

            var search = SearchBox.Text?.Trim();
            if (!string.IsNullOrEmpty(search) && search != "Поиск...")
                filtered = filtered.Where(r => r.Address.Contains(search) || r.Description.Contains(search));

            RequestsGrid.ItemsSource = filtered.ToList();
        }

        private void FilterChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();
        private void ClearFilter_Click(object sender, RoutedEventArgs e)
        {
            FilterStatus.SelectedIndex = 0;
            FilterPriority.SelectedIndex = 0;
            SearchBox.Text = "";
        }

        private void RequestsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedRequest = RequestsGrid.SelectedItem as RepairRequest;

            // ВРЕМЕННО: кнопки всегда активны при выборе
            AssignBtn.IsEnabled = _selectedRequest != null;
            CompleteBtn.IsEnabled = _selectedRequest != null;
        }

        private void WorkersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedWorker = WorkersGrid.SelectedItem as Employee;
            EditWorkerBtn.IsEnabled = _selectedWorker != null;
            DeleteWorkerBtn.IsEnabled = _selectedWorker != null;
        }

        private void WorkerSearchBox_TextChanged(object sender, TextChangedEventArgs e) { }

        private async void CreateRequest_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(AddressBox.Text) || string.IsNullOrWhiteSpace(DescriptionBox.Text))
            {
                CreateError.Text = "Заполните поля";
                return;
            }

            var priority = ((ComboBoxItem)PriorityCombo.SelectedItem)?.Tag?.ToString();
            int priorityValue = priority != null ? int.Parse(priority) : 3;

            var type = RequestTypeCombo.SelectedItem as RequestType;
            var district = DistrictCombo.SelectedItem as District;

            var result = await _db.CreateRequestWithParams(AddressBox.Text, DescriptionBox.Text, priorityValue, type?.Id ?? 1, district?.Id ?? 1);
            if (result > 0)
            {
                MessageBox.Show($"Заявка #{result} создана!");
                AddressBox.Text = "";
                DescriptionBox.Text = "";
                await LoadAllRequests();
                await LoadDashboard();
            }
            else
            {
                CreateError.Text = "Ошибка создания";
            }
        }

        private async void AssignWorker_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRequest == null) return;

            var workers = await _db.GetAvailableWorkers();
            if (workers.Count == 0)
            {
                MessageBox.Show("Нет свободных сотрудников");
                return;
            }

            var dialog = new SelectWorkerDialog(workers);
            if (dialog.ShowDialog() == true && dialog.SelectedWorker != null)
            {
                if (await _db.AssignWorker(_selectedRequest.Id, dialog.SelectedWorker.Id))
                {
                    MessageBox.Show("Сотрудник назначен!");
                    await LoadAllRequests();
                    await LoadWorkers();
                }
            }
        }

        private async void CompleteRequest_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRequest == null)
            {
                MessageBox.Show("Выберите заявку");
                return;
            }

            // ВРЕМЕННО: пропускаем проверку на сотрудника
            // if (_selectedRequest.AssignedToEmployeeId == null)
            // {
            //     MessageBox.Show("На эту заявку не назначен сотрудник!");
            //     return;
            // }

            int workerId = _selectedRequest.AssignedToEmployeeId ?? 1; // Если нет - берем первого

            if (string.IsNullOrEmpty(_selectedRequest.WorkerReport))
            {
                MessageBox.Show("Нет отчета от сотрудника!");
                return;
            }

            var ratingWindow = new RatingWindow(_selectedRequest);
            if (ratingWindow.ShowDialog() == true && ratingWindow.IsConfirmed)
            {
                var success = await _db.CompleteRequest(
                    _selectedRequest.Id,
                    ratingWindow.Rating,
                    ratingWindow.Comment,
                    workerId);

                if (success)
                {
                    MessageBox.Show($"Заявка #{_selectedRequest.Id} завершена!");
                    await LoadAllRequests();
                    await LoadDashboard();
                    await LoadWorkers();
                }
            }
        }

        private void FeedbackBtn_Click(object sender, RoutedEventArgs e)
        {
            var feedbackWindow = new FeedbackWindow(_db);
            feedbackWindow.ShowDialog();

            // Обновляем данные после закрытия окна
            LoadAllRequests();
            LoadDashboard();
        }

        private async void AddWorker_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new AddWorkerDialog();
            if (dialog.ShowDialog() == true)
            {
                await _db.AddEmployee(dialog.LastName, dialog.FirstName, dialog.Position, dialog.Phone);
                MessageBox.Show("Сотрудник добавлен!");
                await LoadWorkers();
            }
        }

        private void EditWorker_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedWorker != null)
                MessageBox.Show($"Редактирование {_selectedWorker.FullName} будет позже");
        }

        private async void DeleteWorker_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedWorker == null) return;
            if (MessageBox.Show($"Удалить {_selectedWorker.FullName}?", "Да/Нет", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                await _db.DeleteEmployee(_selectedWorker.Id);
                MessageBox.Show("Удален!");
                await LoadWorkers();
            }
        }

        private async void GenerateReport_Click(object sender, RoutedEventArgs e)
        {
            var start = StartDate.SelectedDate ?? DateTime.Now.AddDays(-30);
            var end = EndDate.SelectedDate ?? DateTime.Now;
            var all = await _db.GetRequests();
            var filtered = all.Where(r => r.CreatedAt.Date >= start.Date && r.CreatedAt.Date <= end.Date).ToList();
            ReportGrid.ItemsSource = filtered;
            MessageBox.Show($"Найдено {filtered.Count} заявок");
        }

        private void ExportReport_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Экспорт будет позже");
        }

        private async void ChangePassword_Click(object sender, RoutedEventArgs e)
        {
            if (NewPasswordBox.Password != ConfirmPasswordBox.Password)
            {
                SettingsError.Text = "Пароли не совпадают";
                return;
            }

            if (await _db.ChangePassword(_user.Id, OldPasswordBox.Password, NewPasswordBox.Password))
            {
                MessageBox.Show("Пароль изменен!");
                OldPasswordBox.Password = "";
                NewPasswordBox.Password = "";
                ConfirmPasswordBox.Password = "";
                SettingsError.Text = "";
            }
            else
            {
                SettingsError.Text = "Неверный текущий пароль";
            }
        }

        private static Border CreateStatCard(string value, string label, string color)
        {
            var brush = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(color);
            return new Border
            {
                Width = 140,
                Height = 85,
                Margin = new Thickness(8),
                Background = System.Windows.Media.Brushes.White,
                BorderBrush = System.Windows.Media.Brushes.LightGray,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Child = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Children =
                    {
                        new TextBlock { Text = value, FontSize = 26, FontWeight = FontWeights.Bold, Foreground = brush },
                        new TextBlock { Text = label, FontSize = 11, Foreground = System.Windows.Media.Brushes.Gray, Margin = new Thickness(0,5,0,0) }
                    }
                }
            };
        }

        private void SwitchPanel(StackPanel panel)
        {
            DashboardPanel.Visibility = Visibility.Collapsed;
            RequestsPanel.Visibility = Visibility.Collapsed;
            CreatePanel.Visibility = Visibility.Collapsed;
            WorkersPanel.Visibility = Visibility.Collapsed;
            ReportsPanel.Visibility = Visibility.Collapsed;
            SettingsPanel.Visibility = Visibility.Collapsed;
            panel.Visibility = Visibility.Visible;
        }

        private void DashboardBtn_Click(object sender, RoutedEventArgs e) { SwitchPanel(DashboardPanel); _ = LoadDashboard(); }
        private void RequestsBtn_Click(object sender, RoutedEventArgs e) { SwitchPanel(RequestsPanel); _ = LoadAllRequests(); }
        private void CreateBtn_Click(object sender, RoutedEventArgs e) => SwitchPanel(CreatePanel);
        private void WorkersBtn_Click(object sender, RoutedEventArgs e) { SwitchPanel(WorkersPanel); _ = LoadWorkers(); }
        private void ReportsBtn_Click(object sender, RoutedEventArgs e) => SwitchPanel(ReportsPanel);
        private void SettingsBtn_Click(object sender, RoutedEventArgs e) => SwitchPanel(SettingsPanel);

        private void LogoutBtn_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }
    }
}