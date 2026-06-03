using System;
using System.Collections.Generic;

namespace SmartPurchasingSystem.Models
{
    public class Order
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty; // Populated via join query
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = "Pending"; // "Pending", "Shipped", "Completed", "Cancelled"
        public DateTime CreatedAt { get; set; }
        public List<OrderItem> Items { get; set; } = new List<OrderItem>();

        // Display properties
        public string OrderTitle => $"Order #{Id}";
        public string TotalAmountDisplay => $"${TotalAmount:F2}";
        public string DateDisplay => CreatedAt.ToString("g");
        
        public bool CanCancel => Status == "Pending";
        public bool IsPending => Status == "Pending";
        public bool IsShipped => Status == "Shipped";
        public bool IsCompleted => Status == "Completed";
        public bool IsCancelled => Status == "Cancelled";
    }
}
