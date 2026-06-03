using System;
using System.Windows;
using System.Windows.Controls;
using SmartPurchasingSystem.Models;
using SmartPurchasingSystem.Services;

namespace SmartPurchasingSystem.Views.Controls
{
    public partial class CartView : UserControl
    {
        private readonly MainWindow _parentWindow;
        private readonly OrderService _orderService;

        public CartView(MainWindow parentWindow)
        {
            InitializeComponent();
            _parentWindow = parentWindow;
            _orderService = new OrderService();
            RefreshCart();
        }

        private void RefreshCart()
        {
            CartItemsListView.ItemsSource = null;
            
            if (CartManager.Items.Count == 0)
            {
                EmptyCartPanel.Visibility = Visibility.Visible;
                return;
            }
            
            EmptyCartPanel.Visibility = Visibility.Collapsed;
            CartItemsListView.ItemsSource = CartManager.Items;

            // Calculations
            decimal subtotal = CartManager.GetSubtotal();
            // Free shipping on orders over $100, otherwise $10.00
            decimal shipping = (subtotal >= 100 || subtotal == 0) ? 0 : 10.00m;
            decimal grandTotal = subtotal + shipping;

            TxtSubtotal.Text = $"${subtotal:F2}";
            TxtShipping.Text = shipping == 0 ? "Free" : $"${shipping:F2}";
            TxtShipping.Foreground = shipping == 0 ? (System.Windows.Media.Brush)FindResource("AccentGreen") : (System.Windows.Media.Brush)FindResource("TextPrimary");
            TxtGrandTotal.Text = $"${grandTotal:F2}";
        }

        private void BtnRemoveItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is OrderItem item)
            {
                CartManager.RemoveItem(item.ProductId);
                RefreshCart();
            }
        }

        private void BtnPlaceOrder_Click(object sender, RoutedEventArgs e)
        {
            if (SessionManager.CurrentUser == null) return;

            var result = MessageBox.Show("Are you sure you want to place this order?", "Confirm Order", 
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            
            if (result == MessageBoxResult.Yes)
            {
                if (_orderService.PlaceOrder(SessionManager.CurrentUser.Id, CartManager.Items, out string error))
                {
                    MessageBox.Show("Your order has been placed successfully!", "Order Placed", 
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    CartManager.Clear();
                    _parentWindow.SwitchView("Orders");
                }
                else
                {
                    MessageBox.Show($"Failed to place order: {error}", "Order Failed", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnGoToShop_Click(object sender, RoutedEventArgs e)
        {
            _parentWindow.SwitchView("Shop");
        }
    }
}
