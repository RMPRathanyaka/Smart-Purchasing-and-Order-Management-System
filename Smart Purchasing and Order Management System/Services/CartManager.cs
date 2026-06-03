using System.Collections.Generic;
using System.Linq;
using SmartPurchasingSystem.Models;

namespace SmartPurchasingSystem.Services
{
    public static class CartManager
    {
        public static List<OrderItem> Items { get; } = new List<OrderItem>();

        public static void AddItem(Product product, int quantity)
        {
            var existing = Items.FirstOrDefault(i => i.ProductId == product.Id);
            if (existing != null)
            {
                // Verify we don't exceed stock
                if (existing.Quantity + quantity <= product.Quantity)
                {
                    existing.Quantity += quantity;
                }
                else
                {
                    existing.Quantity = product.Quantity; // Cap at max available
                }
            }
            else
            {
                Items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Quantity = quantity,
                    Price = product.Price
                });
            }
        }

        public static void RemoveItem(int productId)
        {
            var item = Items.FirstOrDefault(i => i.ProductId == productId);
            if (item != null)
            {
                Items.Remove(item);
            }
        }

        public static void UpdateQuantity(int productId, int quantity)
        {
            var item = Items.FirstOrDefault(i => i.ProductId == productId);
            if (item != null && quantity > 0)
            {
                item.Quantity = quantity;
            }
        }

        public static decimal GetSubtotal()
        {
            return Items.Sum(item => item.Subtotal);
        }

        public static void Clear()
        {
            Items.Clear();
        }
    }
}
