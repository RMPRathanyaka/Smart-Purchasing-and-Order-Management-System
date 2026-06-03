using System;

namespace SmartPurchasingSystem.Models
{
    public class Review
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty; // Populated via join query
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty; // Populated via join query
        public int Rating { get; set; } // 1 to 5 stars
        public string Comment { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        public string RatingStars => new string('★', Rating) + new string('☆', 5 - Rating);
        public string DateDisplay => CreatedAt.ToString("d");
    }
}
