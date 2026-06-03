using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SmartPurchasingSystem.Models;
using SmartPurchasingSystem.Services;

namespace SmartPurchasingSystem.Views.Controls
{
    public partial class ShopView : UserControl
    {
        private readonly MainWindow _parentWindow;
        private readonly ProductService _productService;
        private List<Product> _allProducts = new List<Product>();

        public ShopView(MainWindow parentWindow)
        {
            InitializeComponent();
            _parentWindow = parentWindow;
            _productService = new ProductService();
            LoadProducts();
        }

        private void LoadProducts()
        {
            _allProducts = _productService.GetAllProducts();
            ProductsList.ItemsSource = _allProducts;
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string query = TxtSearch.Text.Trim();
            if (string.IsNullOrEmpty(query))
            {
                ProductsList.ItemsSource = _allProducts;
            }
            else
            {
                ProductsList.ItemsSource = _allProducts
                    .Where(p => p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || 
                                p.Description.Contains(query, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
        }

        private void BtnAddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is Product product)
            {
                // Find sibling TextBox named 'TxtQty'
                DependencyObject parent = VisualTreeHelper.GetParent(btn);
                while (parent != null && !(parent is Grid))
                {
                    parent = VisualTreeHelper.GetParent(parent);
                }

                TextBox? txtQty = null;
                if (parent is Grid grid)
                {
                    foreach (var child in grid.Children)
                    {
                        if (child is TextBox tb && tb.Name == "TxtQty")
                        {
                            txtQty = tb;
                            break;
                        }
                    }
                }

                if (txtQty != null && int.TryParse(txtQty.Text, out int qty) && qty > 0)
                {
                    // Check local catalog quantity limit
                    if (qty <= product.Quantity)
                    {
                        CartManager.AddItem(product, qty);
                        MessageBox.Show($"Successfully added {qty}x '{product.Name}' to your shopping cart.", 
                            "Item Added", MessageBoxButton.OK, MessageBoxImage.Information);
                        txtQty.Text = "1";
                    }
                    else
                    {
                        MessageBox.Show($"Only {product.Quantity} items are currently available in stock.", 
                            "Insufficient Stock", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                else
                {
                    MessageBox.Show("Please enter a valid positive number for quantity.", 
                        "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private void BtnViewCart_Click(object sender, RoutedEventArgs e)
        {
            _parentWindow.NavigateToCart();
        }
    }
}
