using System;
using System.Windows;
using System.Windows.Controls;
using MySqlConnector;
using SmartPurchasingSystem.Database;
using SmartPurchasingSystem.Models;
using SmartPurchasingSystem.Services;

namespace SmartPurchasingSystem.Views.Controls
{
    public partial class AdminOrdersView : UserControl
    {
        private readonly OrderService _orderService;

        public AdminOrdersView()
        {
            InitializeComponent();
            _orderService = new OrderService();
            LoadAllOrders();
        }

        private void LoadAllOrders()
        {
            AdminOrdersListView.ItemsSource = _orderService.GetAllOrders();
        }

        private void AdminOrdersListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (AdminOrdersListView.SelectedItem is Order selectedOrder)
            {
                TxtPlaceholder.Visibility = Visibility.Collapsed;
                OrderDetailsPanel.Visibility = Visibility.Visible;

                TxtDetailTitle.Text = $"Order #{selectedOrder.Id} Manager";
                TxtDetailStatus.Text = $"Current Status: {selectedOrder.Status}";
                DetailItemsListView.ItemsSource = selectedOrder.Items;

                // Load customer info from DB
                User? customer = GetCustomerDetails(selectedOrder.UserId);
                if (customer != null)
                {
                    TxtCustName.Text = customer.Username;
                    string email = string.IsNullOrEmpty(customer.Email) ? "No Email" : customer.Email;
                    string phone = string.IsNullOrEmpty(customer.Phone) ? "No Phone" : customer.Phone;
                    TxtCustContact.Text = $"{email}  |  {phone}";
                    TxtCustAddress.Text = string.IsNullOrEmpty(customer.Address) ? "No delivery address specified." : customer.Address;
                }
                else
                {
                    TxtCustName.Text = "Unknown User";
                    TxtCustContact.Text = "N/A";
                    TxtCustAddress.Text = "N/A";
                }

                // Show action buttons based on status
                if (selectedOrder.IsPending)
                {
                    BtnShipOrder.Visibility = Visibility.Visible;
                    BtnCompleteOrder.Visibility = Visibility.Collapsed;
                }
                else if (selectedOrder.IsShipped)
                {
                    BtnShipOrder.Visibility = Visibility.Collapsed;
                    BtnCompleteOrder.Visibility = Visibility.Visible;
                }
                else
                {
                    BtnShipOrder.Visibility = Visibility.Collapsed;
                    BtnCompleteOrder.Visibility = Visibility.Collapsed;
                }
            }
            else
            {
                TxtPlaceholder.Visibility = Visibility.Visible;
                OrderDetailsPanel.Visibility = Visibility.Collapsed;
            }
        }

        private User? GetCustomerDetails(int userId)
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT username, email, phone, address FROM users WHERE id = @id;";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", userId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new User
                                {
                                    Username = reader.GetString("username"),
                                    Email = reader.IsDBNull(reader.GetOrdinal("email")) ? string.Empty : reader.GetString("email"),
                                    Phone = reader.IsDBNull(reader.GetOrdinal("phone")) ? string.Empty : reader.GetString("phone"),
                                    Address = reader.IsDBNull(reader.GetOrdinal("address")) ? string.Empty : reader.GetString("address")
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting customer details: {ex.Message}");
            }
            return null;
        }

        private void BtnShipOrder_Click(object sender, RoutedEventArgs e)
        {
            if (AdminOrdersListView.SelectedItem is Order selectedOrder)
            {
                if (_orderService.UpdateOrderStatus(selectedOrder.Id, "Shipped", out string error))
                {
                    MessageBox.Show("Order has been shipped and customer will see the status update.", 
                        "Order Shipped", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    int selectedId = selectedOrder.Id;
                    LoadAllOrders(); // Reload list
                    RestoreSelection(selectedId);
                }
                else
                {
                    MessageBox.Show($"Failed to update order: {error}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnCompleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (AdminOrdersListView.SelectedItem is Order selectedOrder)
            {
                if (_orderService.UpdateOrderStatus(selectedOrder.Id, "Completed", out string error))
                {
                    MessageBox.Show("Order marked as completed. Customer can now leave product reviews.", 
                        "Order Completed", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    int selectedId = selectedOrder.Id;
                    LoadAllOrders(); // Reload list
                    RestoreSelection(selectedId);
                }
                else
                {
                    MessageBox.Show($"Failed to update order: {error}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void RestoreSelection(int orderId)
        {
            foreach (Order order in AdminOrdersListView.Items)
            {
                if (order.Id == orderId)
                {
                    AdminOrdersListView.SelectedItem = order;
                    break;
                }
            }
        }
    }
}
