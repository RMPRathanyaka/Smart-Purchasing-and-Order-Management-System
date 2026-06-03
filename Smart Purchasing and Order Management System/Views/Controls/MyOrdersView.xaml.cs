using System;
using System.Windows;
using System.Windows.Controls;
using SmartPurchasingSystem.Models;
using SmartPurchasingSystem.Services;

namespace SmartPurchasingSystem.Views.Controls
{
    public partial class MyOrdersView : UserControl
    {
        private readonly OrderService _orderService;
        private readonly ReviewService _reviewService;
        private OrderItem? _reviewItem;

        public MyOrdersView()
        {
            InitializeComponent();
            _orderService = new OrderService();
            _reviewService = new ReviewService();
            LoadOrders();
        }

        private void LoadOrders()
        {
            if (SessionManager.CurrentUser == null) return;
            var orders = _orderService.GetOrdersForUser(SessionManager.CurrentUser.Id);
            OrdersListView.ItemsSource = orders;
        }

        private void OrdersListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (OrdersListView.SelectedItem is Order selectedOrder)
            {
                TxtPlaceholder.Visibility = Visibility.Collapsed;
                DetailsPanel.Visibility = Visibility.Visible;

                TxtDetailTitle.Text = $"Order #{selectedOrder.Id} Details";
                TxtDetailDate.Text = $"Placed on {selectedOrder.DateDisplay} • Total: {selectedOrder.TotalAmountDisplay}";
                DetailItemsListView.ItemsSource = selectedOrder.Items;

                // Show/hide cancel button based on status
                BtnCancelOrder.Visibility = selectedOrder.IsPending ? Visibility.Visible : Visibility.Collapsed;
                
                // Hide review form if open from previous order
                ReviewFormPanel.Visibility = Visibility.Collapsed;
                _reviewItem = null;
            }
            else
            {
                TxtPlaceholder.Visibility = Visibility.Visible;
                DetailsPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnCancelOrder_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersListView.SelectedItem is Order selectedOrder)
            {
                var result = MessageBox.Show("Are you sure you want to cancel this order? This will restock the inventory.", 
                    "Cancel Order", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                
                if (result == MessageBoxResult.Yes)
                {
                    if (_orderService.CancelOrder(selectedOrder.Id, out string error))
                    {
                        MessageBox.Show("Your order has been cancelled successfully.", "Order Cancelled", 
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadOrders(); // Refresh list
                    }
                    else
                    {
                        MessageBox.Show($"Failed to cancel order: {error}", "Error", 
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void BtnWriteReview_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is OrderItem item)
            {
                _reviewItem = item;
                TxtReviewProductName.Text = $"Write Review for: {item.ProductName}";
                ReviewFormPanel.Visibility = Visibility.Visible;
                TxtReviewComment.Text = string.Empty;
                CbRating.SelectedIndex = 4; // Default to 5 stars
            }
        }

        private void BtnCloseReview_Click(object sender, RoutedEventArgs e)
        {
            ReviewFormPanel.Visibility = Visibility.Collapsed;
            _reviewItem = null;
        }

        private void BtnSubmitReview_Click(object sender, RoutedEventArgs e)
        {
            if (SessionManager.CurrentUser == null || _reviewItem == null) return;

            int rating = CbRating.SelectedIndex + 1; // index 0 is 1 star, index 4 is 5 stars
            string comment = TxtReviewComment.Text.Trim();

            if (_reviewService.AddReview(SessionManager.CurrentUser.Id, _reviewItem.ProductId, rating, comment, out string error))
            {
                MessageBox.Show("Thank you! Your product review has been submitted.", "Review Submitted", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
                
                ReviewFormPanel.Visibility = Visibility.Collapsed;
                _reviewItem = null;
                LoadOrders(); // Reload orders to refresh reviews count in storefront later
            }
            else
            {
                MessageBox.Show($"Failed to submit review: {error}", "Review Failed", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
