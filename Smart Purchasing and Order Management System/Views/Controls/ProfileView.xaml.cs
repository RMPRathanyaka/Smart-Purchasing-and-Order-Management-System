using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SmartPurchasingSystem.Services;

namespace SmartPurchasingSystem.Views.Controls
{
    public partial class ProfileView : UserControl
    {
        private readonly AuthService _authService;

        public ProfileView()
        {
            InitializeComponent();
            _authService = new AuthService();
            LoadProfile();
        }

        private void LoadProfile()
        {
            if (SessionManager.CurrentUser == null) return;

            TxtUsername.Text = SessionManager.CurrentUser.Username;
            TxtEmail.Text = SessionManager.CurrentUser.Email;
            TxtPhone.Text = SessionManager.CurrentUser.Phone;
            TxtAddress.Text = SessionManager.CurrentUser.Address;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            string email = TxtEmail.Text.Trim();
            string phone = TxtPhone.Text.Trim();
            string address = TxtAddress.Text.Trim();

            if (_authService.UpdateProfile(email, phone, address, out string error))
            {
                // Show success message
                AlertBorder.Background = new SolidColorBrush(Color.FromRgb(28, 46, 36)); // Green background
                AlertBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(16, 185, 129)); // Green border
                TxtAlert.Foreground = new SolidColorBrush(Color.FromRgb(52, 211, 153)); // Light green text
                TxtAlert.Text = "Profile updated successfully!";
                AlertBorder.Visibility = Visibility.Visible;
            }
            else
            {
                // Show error message
                AlertBorder.Background = new SolidColorBrush(Color.FromRgb(63, 34, 37)); // Red background
                AlertBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(239, 68, 68)); // Red border
                TxtAlert.Foreground = new SolidColorBrush(Color.FromRgb(248, 113, 113)); // Light red text
                TxtAlert.Text = error;
                AlertBorder.Visibility = Visibility.Visible;
            }
        }

        private void Input_GotFocus(object sender, RoutedEventArgs e)
        {
            AlertBorder.Visibility = Visibility.Collapsed;
        }
    }
}
