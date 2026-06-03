namespace SmartPurchasingSystem.Models
{
    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty; // Populated via join query
        public int Quantity { get; set; }
        public decimal Price { get; set; }

        public decimal Subtotal => Quantity * Price;
        public string PriceDisplay => $"${Price:F2}";
        public string SubtotalDisplay => $"${Subtotal:F2}";
    }
}
