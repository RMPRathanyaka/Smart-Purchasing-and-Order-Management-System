using System;
using System.Windows;
using System.Windows.Controls;
using SmartPurchasingSystem.Models;
using SmartPurchasingSystem.Services;

namespace SmartPurchasingSystem.Views.Controls
{
    public partial class AdminProductsView : UserControl
    {
        private readonly ProductService _productService;
        private Product? _selectedProduct;

        public AdminProductsView()
        {
            InitializeComponent();
            _productService = new ProductService();
            LoadProducts();
        }

        private void LoadProducts()
        {
            AdminProductsListView.ItemsSource = _productService.GetAllProducts();
        }

        private void AdminProductsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedProduct = AdminProductsListView.SelectedItem as Product;

            if (_selectedProduct != null)
            {
                // Load details into form for editing
                TxtFormTitle.Text = $"Edit Product #{_selectedProduct.Id}";
                TxtProductName.Text = _selectedProduct.Name;
                TxtProductPrice.Text = _selectedProduct.Price.ToString("F2");
                TxtProductQuantity.Text = _selectedProduct.Quantity.ToString();
                TxtProductDescription.Text = _selectedProduct.Description;
                
                BtnSaveProduct.Content = "Update Product";
                BtnCancelEdit.Visibility = Visibility.Visible;
            }
            else
            {
                // Reset form to Add mode
                TxtFormTitle.Text = "Add New Product";
                TxtProductName.Text = string.Empty;
                TxtProductPrice.Text = string.Empty;
                TxtProductQuantity.Text = string.Empty;
                TxtProductDescription.Text = string.Empty;
                
                BtnSaveProduct.Content = "Add Product";
                BtnCancelEdit.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnSaveProduct_Click(object sender, RoutedEventArgs e)
        {
            string name = TxtProductName.Text.Trim();
            string desc = TxtProductDescription.Text.Trim();

            if (string.IsNullOrEmpty(name))
            {
                ShowFormError("Product name is required.");
                return;
            }

            if (!decimal.TryParse(TxtProductPrice.Text, out decimal price) || price < 0)
            {
                ShowFormError("Please enter a valid non-negative unit price.");
                return;
            }

            if (!int.TryParse(TxtProductQuantity.Text, out int qty) || qty < 0)
            {
                ShowFormError("Please enter a valid non-negative stock quantity.");
                return;
            }

            bool success;
            string error;

            if (_selectedProduct != null)
            {
                // Edit mode
                success = _productService.UpdateProduct(_selectedProduct.Id, name, price, qty, desc, out error);
            }
            else
            {
                // Add mode
                success = _productService.AddProduct(name, price, qty, desc, out error);
            }

            if (success)
            {
                MessageBox.Show(_selectedProduct != null ? "Product updated successfully." : "Product added successfully.", 
                    "Catalog Saved", MessageBoxButton.OK, MessageBoxImage.Information);
                
                AdminProductsListView.SelectedItem = null; // Clear selection / reset form
                LoadProducts(); // Refresh list
            }
            else
            {
                ShowFormError(error);
            }
        }

        private void BtnDeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is Product product)
            {
                var result = MessageBox.Show($"Are you sure you want to permanently delete '{product.Name}' from the catalog?", 
                    "Confirm Product Deletion", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                
                if (result == MessageBoxResult.Yes)
                {
                    if (_productService.DeleteProduct(product.Id, out string error))
                    {
                        MessageBox.Show("Product deleted from catalog.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadProducts();
                    }
                    else
                    {
                        MessageBox.Show(error, "Cannot Delete Product", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
        }

        private void BtnCancelEdit_Click(object sender, RoutedEventArgs e)
        {
            AdminProductsListView.SelectedItem = null;
        }

        private void ShowFormError(string msg)
        {
            TxtFormAlert.Text = msg;
            FormAlertBorder.Visibility = Visibility.Visible;
        }

        private void FormInput_GotFocus(object sender, RoutedEventArgs e)
        {
            FormAlertBorder.Visibility = Visibility.Collapsed;
        }
    }
}
