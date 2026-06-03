using System;
using System.Collections.Generic;
using MySqlConnector;
using SmartPurchasingSystem.Database;
using SmartPurchasingSystem.Models;

namespace SmartPurchasingSystem.Services
{
    public class ReviewService
    {
        public bool AddReview(int userId, int productId, int rating, string comment, out string error)
        {
            error = string.Empty;
            if (rating < 1 || rating > 5)
            {
                error = "Rating must be between 1 and 5 stars.";
                return false;
            }

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    // Check if the user has already reviewed this product to avoid duplicates
                    string checkSql = "SELECT COUNT(*) FROM reviews WHERE user_id = @userId AND product_id = @prodId;";
                    using (var cmd = new MySqlCommand(checkSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        cmd.Parameters.AddWithValue("@prodId", productId);
                        long count = Convert.ToInt64(cmd.ExecuteScalar());
                        if (count > 0)
                        {
                            error = "You have already reviewed this product.";
                            return false;
                        }
                    }

                    // Insert review
                    string insertSql = @"
                        INSERT INTO reviews (user_id, product_id, rating, comment) 
                        VALUES (@userId, @prodId, @rating, @comment);";
                    using (var cmd = new MySqlCommand(insertSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        cmd.Parameters.AddWithValue("@prodId", productId);
                        cmd.Parameters.AddWithValue("@rating", rating);
                        cmd.Parameters.AddWithValue("@comment", string.IsNullOrWhiteSpace(comment) ? DBNull.Value : comment);
                        cmd.ExecuteNonQuery();
                    }
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = $"Database error: {ex.Message}";
                return false;
            }
        }

        public List<Review> GetReviewsForProduct(int productId)
        {
            var list = new List<Review>();
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = @"
                        SELECT r.*, u.username 
                        FROM reviews r
                        INNER JOIN users u ON r.user_id = u.id
                        WHERE r.product_id = @prodId
                        ORDER BY r.created_at DESC;";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@prodId", productId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                list.Add(new Review
                                {
                                    Id = reader.GetInt32("id"),
                                    UserId = reader.GetInt32("user_id"),
                                    Username = reader.GetString("username"),
                                    ProductId = reader.GetInt32("product_id"),
                                    Rating = reader.GetInt32("rating"),
                                    Comment = reader.IsDBNull(reader.GetOrdinal("comment")) ? string.Empty : reader.GetString("comment"),
                                    CreatedAt = reader.GetDateTime("created_at")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting product reviews: {ex.Message}");
            }
            return list;
        }
    }
}
