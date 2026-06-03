using System;
using System.Collections.Generic;
using MySqlConnector;
using SmartPurchasingSystem.Database;
using SmartPurchasingSystem.Models;

namespace SmartPurchasingSystem.Services
{
    public class ProductService
    {
        public List<Product> GetAllProducts()
        {
            var list = new List<Product>();
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    
                    // Left join to get average rating and review counts
                    string query = @"
                        SELECT p.*, 
                               COALESCE(AVG(r.rating), 0) as avg_rating, 
                               COUNT(r.id) as review_count
                        FROM products p
                        LEFT JOIN reviews r ON p.id = r.product_id
                        GROUP BY p.id
                        ORDER BY p.name ASC;";

                    using (var cmd = new MySqlCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new Product
                            {
                                Id = reader.GetInt32("id"),
                                Name = reader.GetString("name"),
                                Price = reader.GetDecimal("price"),
                                Quantity = reader.GetInt32("quantity"),
                                Description = reader.IsDBNull(reader.GetOrdinal("description")) ? string.Empty : reader.GetString("description"),
                                CreatedAt = reader.GetDateTime("created_at"),
                                AverageRating = reader.GetDouble("avg_rating"),
                                ReviewsCount = reader.GetInt32("review_count")
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting products: {ex.Message}");
            }
            return list;
        }

        public Product? GetProductById(int id)
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT * FROM products WHERE id = @id;";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new Product
                                {
                                    Id = reader.GetInt32("id"),
                                    Name = reader.GetString("name"),
                                    Price = reader.GetDecimal("price"),
                                    Quantity = reader.GetInt32("quantity"),
                                    Description = reader.IsDBNull(reader.GetOrdinal("description")) ? string.Empty : reader.GetString("description"),
                                    CreatedAt = reader.GetDateTime("created_at")
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting product: {ex.Message}");
            }
            return null;
        }

        public bool AddProduct(string name, decimal price, int quantity, string description, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                error = "Product name is required.";
                return false;
            }
            if (price < 0)
            {
                error = "Price cannot be negative.";
                return false;
            }
            if (quantity < 0)
            {
                error = "Quantity cannot be negative.";
                return false;
            }

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "INSERT INTO products (name, price, quantity, description) VALUES (@name, @price, @quantity, @desc);";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", name);
                        cmd.Parameters.AddWithValue("@price", price);
                        cmd.Parameters.AddWithValue("@quantity", quantity);
                        cmd.Parameters.AddWithValue("@desc", string.IsNullOrWhiteSpace(description) ? DBNull.Value : description);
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

        public bool UpdateProduct(int id, string name, decimal price, int quantity, string description, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                error = "Product name is required.";
                return false;
            }
            if (price < 0)
            {
                error = "Price cannot be negative.";
                return false;
            }
            if (quantity < 0)
            {
                error = "Quantity cannot be negative.";
                return false;
            }

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "UPDATE products SET name = @name, price = @price, quantity = @quantity, description = @desc WHERE id = @id;";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.Parameters.AddWithValue("@name", name);
                        cmd.Parameters.AddWithValue("@price", price);
                        cmd.Parameters.AddWithValue("@quantity", quantity);
                        cmd.Parameters.AddWithValue("@desc", string.IsNullOrWhiteSpace(description) ? DBNull.Value : description);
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

        public bool DeleteProduct(int id, out string error)
        {
            error = string.Empty;
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    
                    // Check if product is referenced in any order
                    string checkQuery = "SELECT COUNT(*) FROM order_items WHERE product_id = @id;";
                    using (var cmdCheck = new MySqlCommand(checkQuery, conn))
                    {
                        cmdCheck.Parameters.AddWithValue("@id", id);
                        long count = Convert.ToInt64(cmdCheck.ExecuteScalar());
                        if (count > 0)
                        {
                            error = "Cannot delete product. It has already been ordered by customers. Consider setting its stock quantity to 0 instead.";
                            return false;
                        }
                    }

                    string query = "DELETE FROM products WHERE id = @id;";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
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
    }
}
