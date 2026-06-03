using System;

namespace SmartPurchasingSystem.Models
{
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string Description { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        
        // Calculated helper properties (populated when needed)
        public double AverageRating { get; set; } = 0.0;
        public int ReviewsCount { get; set; } = 0;
        
        // Formatted display helpers
        public string PriceDisplay => $"${Price:F2}";
        public string QuantityDisplay => Quantity == 0 ? "Out of Stock" : $"{Quantity} available";
        public bool IsInStock => Quantity > 0;
    }
}
