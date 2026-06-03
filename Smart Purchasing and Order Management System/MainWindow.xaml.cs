using System;
using System.Windows;
using System.Windows.Controls;
using SmartPurchasingSystem.Services;
using SmartPurchasingSystem.Views.Controls;

namespace SmartPurchasingSystem
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            LoadUserDashboard();
        }

        private void LoadUserDashboard()
        {
            if (SessionManager.CurrentUser == null)
            {
                // Safety check: if no session, redirect to login
                var loginWin = new Views.LoginWindow();
                loginWin.Show();
                this.Close();
                return;
            }

            TxtUserDisplayName.Text = SessionManager.CurrentUser.Username;
            TxtUserRole.Text = SessionManager.CurrentUser.Role;

            if (SessionManager.IsAdmin)
            {
                AdminNav.Visibility = Visibility.Visible;
                CustomerNav.Visibility = Visibility.Collapsed;
                TxtUserRole.Text = "Administrator";
                // Load default Admin view
                SwitchView("AdminProducts");
            }
            else
            {
                CustomerNav.Visibility = Visibility.Visible;
                AdminNav.Visibility = Visibility.Collapsed;
                TxtUserRole.Text = "Customer";
                // Load default Customer view
                SwitchView("Shop");
            }
        }

        private void Nav_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.Tag != null)
            {
                SwitchView(rb.Tag.ToString()!);
            }
        }

        public void SwitchView(string viewTag)
        {
            if (ContentArea == null) return;

            UserControl newView;
            string title = string.Empty;
            string subtitle = string.Empty;

            switch (viewTag)
            {
                case "Shop":
                    newView = new ShopView(this);
                    title = "Shop Storefront";
                    subtitle = "Browse high-quality computer peripherals and electronics";
                    break;
                case "Cart":
                    newView = new CartView(this);
                    title = "Shopping Cart";
                    subtitle = "Review selected items and place your order";
                    break;
                case "Orders":
                    newView = new MyOrdersView();
                    title = "My Orders";
                    subtitle = "Track shipping progress and write product reviews";
                    break;
                case "Profile":
                    newView = new ProfileView();
                    title = "Account Profile";
                    subtitle = "Manage your contact info, email address, and delivery address";
                    break;
                case "AdminProducts":
                    newView = new AdminProductsView();
                    title = "Product Catalog Manager";
                    subtitle = "Add, edit, update prices, and track inventory levels";
                    break;
                case "AdminOrders":
                    newView = new AdminOrdersView();
                    title = "Customer Order Queue";
                    subtitle = "Manage customer orders, process shipping, and update statuses";
                    break;
                default:
                    return;
            }

            ContentArea.Content = newView;
            TxtHeaderTitle.Text = title;
            TxtHeaderSubtitle.Text = subtitle;
        }

        public void NavigateToCart()
        {
            RbCart.IsChecked = true;
            SwitchView("Cart");
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            SessionManager.Clear();
            var loginWin = new Views.LoginWindow();
            loginWin.Show();
            this.Close();
        }
    }
}