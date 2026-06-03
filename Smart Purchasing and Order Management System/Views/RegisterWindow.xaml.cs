using System;
using System.Windows;
using System.Windows.Input;
using SmartPurchasingSystem.Services;

namespace SmartPurchasingSystem.Views
{
    public partial class RegisterWindow : Window
    {
        private readonly AuthService _authService;

        public RegisterWindow()
        {
            InitializeComponent();
            _authService = new AuthService();
        }

        private void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            string username = TxtUsername.Text.Trim();
            string password = TxtPassword.Password;
            string email = TxtEmail.Text.Trim();
            string phone = TxtPhone.Text.Trim();
            string address = TxtAddress.Text.Trim();

            if (string.IsNullOrEmpty(username))
            {
                TxtError.Text = "Username is required.";
                ErrorBorder.Visibility = Visibility.Visible;
                return;
            }

            if (string.IsNullOrEmpty(password) || password.Length < 6)
            {
                TxtError.Text = "Password must be at least 6 characters long.";
                ErrorBorder.Visibility = Visibility.Visible;
                return;
            }

            if (_authService.Register(username, password, email, phone, address, out string error))
            {
                MessageBox.Show("Registration successful! You can now log in.", "Registration Success", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
                
                var loginWindow = new LoginWindow();
                loginWindow.Show();
                this.Close();
            }
            else
            {
                TxtError.Text = error;
                ErrorBorder.Visibility = Visibility.Visible;
            }
        }

        private void TxtLogin_MouseDown(object sender, MouseButtonEventArgs e)
        {
            var loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }

        private void Input_GotFocus(object sender, RoutedEventArgs e)
        {
            ErrorBorder.Visibility = Visibility.Collapsed;
        }
    }
}
