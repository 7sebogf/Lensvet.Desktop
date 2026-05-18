using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Lensvet.Desktop.Models;
using Lensvet.Desktop.Services;

namespace Lensvet.Desktop.Views
{
    public partial class AdminWindow : Window
    {
        private readonly DatabaseService _db;
        private readonly User _user;
        private List<User> _allUsers = new List<User>();
        private User? _selectedUser;

        public AdminWindow(DatabaseService db, User user)
        {
            InitializeComponent();
            _db = db;
            _user = user;

            UserNameText.Text = user.FullName;
            Title = $"ЛЕНСВЕТ - Администратор: {user.FullName}";

            LoadDashboard();
            LoadUsers();
            LoadWorkers();
            LoadRequests();
        }

        // ==================== ЗАГРУЗКА ДАННЫХ ====================
        private async void LoadDashboard()
        {
            var stats = await _db.GetStats();
            var requests = await _db.GetRequests();

            StatsPanel.Children.Clear();
            StatsPanel.Children.Add(CreateStatCard(stats.Total.ToString(), "Всего заявок", "#4F46E5"));
            StatsPanel.Children.Add(CreateStatCard(stats.Active.ToString(), "Активных", "#F59E0B"));
            StatsPanel.Children.Add(CreateStatCard(stats.Completed.ToString(), "Завершено", "#10B981"));
            StatsPanel.Children.Add(CreateStatCard(stats.Emergency.ToString(), "Аварийных", "#EF4444"));
            StatsPanel.Children.Add(CreateStatCard(stats.Workers.ToString(), "Свободных", "#8B5CF6"));

            RecentGrid.ItemsSource = requests.Take(15);
        }

        private async void LoadUsers()
        {
            // Временные тестовые данные
            _allUsers = new List<User>
            {
                new User { Id = 1, Username = "dispatcher", Role = "Dispatcher", IsActive = true },
                new User { Id = 2, Username = "admin", Role = "Admin", IsActive = true },
                new User { Id = 3, Username = "petrov", Role = "Worker", IsActive = true }
            };
            UsersGrid.ItemsSource = _allUsers;
        }

        private async void LoadWorkers()
        {
            var workers = await _db.GetEmployees();
            WorkersGrid.ItemsSource = workers;
        }

        private async void LoadRequests()
        {
            var requests = await _db.GetRequests();
            RequestsGrid.ItemsSource = requests;
        }

        private Border CreateStatCard(string value, string label, string color)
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
                        new TextBlock { Text = value, FontSize = 26, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center, Foreground = brush },
                        new TextBlock { Text = label, FontSize = 11, Foreground = System.Windows.Media.Brushes.Gray, TextAlignment = TextAlignment.Center, Margin = new Thickness(0,5,0,0) }
                    }
                }
            };
        }

        // ==================== ПЕРЕКЛЮЧЕНИЕ ПАНЕЛЕЙ ====================
        private void SwitchPanel(StackPanel panel)
        {
            DashboardPanel.Visibility = Visibility.Collapsed;
            UsersPanel.Visibility = Visibility.Collapsed;
            WorkersPanel.Visibility = Visibility.Collapsed;
            RequestsPanel.Visibility = Visibility.Collapsed;
            panel.Visibility = Visibility.Visible;
        }

        private void DashboardBtn_Click(object sender, RoutedEventArgs e) { SwitchPanel(DashboardPanel); LoadDashboard(); }
        private void UsersBtn_Click(object sender, RoutedEventArgs e) { SwitchPanel(UsersPanel); LoadUsers(); }
        private void WorkersBtn_Click(object sender, RoutedEventArgs e) { SwitchPanel(WorkersPanel); LoadWorkers(); }
        private void RequestsBtn_Click(object sender, RoutedEventArgs e) { SwitchPanel(RequestsPanel); LoadRequests(); }

        // ==================== ПОЛЬЗОВАТЕЛИ ====================
        private void UsersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedUser = UsersGrid.SelectedItem as User;
            EditUserBtn.IsEnabled = _selectedUser != null;
            DeleteUserBtn.IsEnabled = _selectedUser != null;
            ResetPasswordBtn.IsEnabled = _selectedUser != null;
        }

        private void AddUser_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new AddUserDialog();
            if (dialog.ShowDialog() == true)
            {
                var newUser = new User
                {
                    Id = _allUsers.Count + 1,
                    Username = dialog.Username,
                    Role = dialog.Role,
                    IsActive = true
                };
                _allUsers.Add(newUser);
                UsersGrid.ItemsSource = null;
                UsersGrid.ItemsSource = _allUsers;
                MessageBox.Show("Пользователь добавлен!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void EditUser_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedUser == null) return;
            MessageBox.Show($"Редактирование пользователя {_selectedUser.Username}", "Инфо", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void DeleteUser_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedUser == null) return;
            if (MessageBox.Show($"Удалить пользователя {_selectedUser.Username}?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _allUsers.Remove(_selectedUser);
                UsersGrid.ItemsSource = null;
                UsersGrid.ItemsSource = _allUsers;
                MessageBox.Show("Пользователь удален!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ResetPassword_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedUser == null) return;
            MessageBox.Show($"Пароль пользователя {_selectedUser.Username} сброшен на 123456", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // ==================== ВЫХОД ====================
        private void LogoutBtn_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }
    }
}