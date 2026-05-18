using System;
using System.Threading.Tasks;
using System.Windows;
using Lensvet.Desktop.Services;
using Lensvet.Desktop.Views;

namespace Lensvet.Desktop.Views
{
    public partial class LoginWindow : Window
    {
        private readonly DatabaseService _db;

        public LoginWindow()
        {
            InitializeComponent();
            _db = new DatabaseService();

            // Enter для входа
            UsernameBox.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Enter) _ = Login(); };
            PasswordBox.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Enter) _ = Login(); };
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e) => await Login();

        private async Task Login()
        {
            try
            {
                LoginButton.IsEnabled = false;
                var user = await _db.Login(UsernameBox.Text.Trim(), PasswordBox.Password);

                if (user != null)
                {
                    if (user.Role == "Dispatcher")
                    {
                        var window = new DispatcherWindow(_db, user);
                        window.Show();
                        Close();
                    }
                    else if (user.Role == "Admin")
                    {
                        var window = new AdminWindow(_db, user);
                        window.Show();
                        Close();
                    }
                    else
                    {
                        ShowError("Недостаточно прав для входа");
                    }
                }
                else
                {
                    ShowError("Неверный логин или пароль");
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка: {ex.Message}");
            }
            finally
            {
                LoginButton.IsEnabled = true;
            }
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorBorder.Visibility = Visibility.Visible;
        }
    }
}