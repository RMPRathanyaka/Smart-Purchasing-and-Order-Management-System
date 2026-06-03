using System;
using System.Collections.Generic;
using MySqlConnector;
using SmartPurchasingSystem.Database;
using SmartPurchasingSystem.Models;

namespace SmartPurchasingSystem.Services
{
    public class OrderService
    {
        public bool PlaceOrder(int userId, List<OrderItem> cartItems, out string error)
        {
            error = string.Empty;
            if (cartItems == null || cartItems.Count == 0)
            {
                error = "Your cart is empty.";
                return false;
            }

            MySqlConnection? conn = null;
            MySqlTransaction? trans = null;

            try
            {
                conn = DatabaseHelper.GetConnection();
                conn.Open();
                trans = conn.BeginTransaction();

                // 1. Calculate total and verify inventory first
                decimal total = 0;
                foreach (var item in cartItems)
                {
                    // Check stock
                    string stockQuery = "SELECT name, quantity, price FROM products WHERE id = @id FOR UPDATE;";
                    using (var cmd = new MySqlCommand(stockQuery, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@id", item.ProductId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                throw new Exception($"Product ID {item.ProductId} not found.");
                            }

                            string name = reader.GetString("name");
                            int stock = reader.GetInt32("quantity");
                            decimal currentPrice = reader.GetDecimal("price");

                            if (stock < item.Quantity)
                            {
                                throw new Exception($"Insufficient stock for '{name}'. Available: {stock}, Requested: {item.Quantity}");
                            }

                            // Use the price from DB to avoid client-side tampering
                            item.Price = currentPrice; 
                            total += item.Subtotal;
                        }
                    }
                }

                // 2. Insert into orders table
                string insertOrder = "INSERT INTO orders (user_id, total_amount, status) VALUES (@userId, @total, 'Pending'); SELECT LAST_INSERT_ID();";
                int orderId = 0;
                using (var cmd = new MySqlCommand(insertOrder, conn, trans))
                {
                    cmd.Parameters.AddWithValue("@userId", userId);
                    cmd.Parameters.AddWithValue("@total", total);
                    orderId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // 3. Insert items and decrement stock
                foreach (var item in cartItems)
                {
                    // Decrement stock
                    string updateStock = "UPDATE products SET quantity = quantity - @qty WHERE id = @prodId;";
                    using (var cmd = new MySqlCommand(updateStock, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@qty", item.Quantity);
                        cmd.Parameters.AddWithValue("@prodId", item.ProductId);
                        cmd.ExecuteNonQuery();
                    }

                    // Insert order item
                    string insertItem = "INSERT INTO order_items (order_id, product_id, quantity, price) VALUES (@orderId, @prodId, @qty, @price);";
                    using (var cmd = new MySqlCommand(insertItem, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@orderId", orderId);
                        cmd.Parameters.AddWithValue("@prodId", item.ProductId);
                        cmd.Parameters.AddWithValue("@qty", item.Quantity);
                        cmd.Parameters.AddWithValue("@price", item.Price);
                        cmd.ExecuteNonQuery();
                    }
                }

                trans.Commit();
                return true;
            }
            catch (Exception ex)
            {
                try { trans?.Rollback(); } catch { }
                error = ex.Message;
                return false;
            }
            finally
            {
                conn?.Close();
            }
        }

        public List<Order> GetOrdersForUser(int userId)
        {
            var list = new List<Order>();
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT * FROM orders WHERE user_id = @userId ORDER BY created_at DESC;";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@userId", userId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var order = new Order
                                {
                                    Id = reader.GetInt32("id"),
                                    UserId = reader.GetInt32("user_id"),
                                    TotalAmount = reader.GetDecimal("total_amount"),
                                    Status = reader.GetString("status"),
                                    CreatedAt = reader.GetDateTime("created_at")
                                };
                                list.Add(order);
                            }
                        }
                    }

                    // Populate items for each order
                    foreach (var order in list)
                    {
                        order.Items = GetOrderItems(order.Id, conn);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting user orders: {ex.Message}");
            }
            return list;
        }

        public List<Order> GetAllOrders()
        {
            var list = new List<Order>();
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = @"
                        SELECT o.*, u.username 
                        FROM orders o
                        INNER JOIN users u ON o.user_id = u.id
                        ORDER BY o.created_at DESC;";
                    using (var cmd = new MySqlCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var order = new Order
                            {
                                Id = reader.GetInt32("id"),
                                UserId = reader.GetInt32("user_id"),
                                Username = reader.GetString("username"),
                                TotalAmount = reader.GetDecimal("total_amount"),
                                Status = reader.GetString("status"),
                                CreatedAt = reader.GetDateTime("created_at")
                            };
                            list.Add(order);
                        }
                    }

                    // Populate items for each order
                    foreach (var order in list)
                    {
                        order.Items = GetOrderItems(order.Id, conn);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting all orders: {ex.Message}");
            }
            return list;
        }

        private List<OrderItem> GetOrderItems(int orderId, MySqlConnection conn)
        {
            var list = new List<OrderItem>();
            string query = @"
                SELECT oi.*, p.name as product_name 
                FROM order_items oi
                INNER JOIN products p ON oi.product_id = p.id
                WHERE oi.order_id = @orderId;";
            using (var cmd = new MySqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@orderId", orderId);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new OrderItem
                        {
                            Id = reader.GetInt32("id"),
                            OrderId = reader.GetInt32("order_id"),
                            ProductId = reader.GetInt32("product_id"),
                            ProductName = reader.GetString("product_name"),
                            Quantity = reader.GetInt32("quantity"),
                            Price = reader.GetDecimal("price")
                        });
                    }
                }
            }
            return list;
        }

        public bool UpdateOrderStatus(int orderId, string newStatus, out string error)
        {
            error = string.Empty;
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "UPDATE orders SET status = @status WHERE id = @id;";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@status", newStatus);
                        cmd.Parameters.AddWithValue("@id", orderId);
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

        public bool CancelOrder(int orderId, out string error)
        {
            error = string.Empty;
            MySqlConnection? conn = null;
            MySqlTransaction? trans = null;
            try
            {
                conn = DatabaseHelper.GetConnection();
                conn.Open();
                trans = conn.BeginTransaction();

                // 1. Verify status is Pending
                string checkSql = "SELECT status FROM orders WHERE id = @id FOR UPDATE;";
                string status = string.Empty;
                using (var cmd = new MySqlCommand(checkSql, conn, trans))
                {
                    cmd.Parameters.AddWithValue("@id", orderId);
                    var val = cmd.ExecuteScalar();
                    if (val == null)
                    {
                        throw new Exception("Order not found.");
                    }
                    status = val.ToString()!;
                }

                if (status != "Pending")
                {
                    throw new Exception($"Cannot cancel order because its current status is '{status}'. Only 'Pending' orders can be cancelled.");
                }

                // 2. Put back stock inventory
                string getItemsSql = "SELECT product_id, quantity FROM order_items WHERE order_id = @orderId;";
                var itemsToReturn = new List<(int prodId, int qty)>();
                using (var cmd = new MySqlCommand(getItemsSql, conn, trans))
                {
                    cmd.Parameters.AddWithValue("@orderId", orderId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            itemsToReturn.Add((reader.GetInt32("product_id"), reader.GetInt32("quantity")));
                        }
                    }
                }

                foreach (var item in itemsToReturn)
                {
                    string returnStockSql = "UPDATE products SET quantity = quantity + @qty WHERE id = @prodId;";
                    using (var cmd = new MySqlCommand(returnStockSql, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@qty", item.qty);
                        cmd.Parameters.AddWithValue("@prodId", item.prodId);
                        cmd.ExecuteNonQuery();
                    }
                }

                // 3. Update order status to Cancelled
                string cancelSql = "UPDATE orders SET status = 'Cancelled' WHERE id = @id;";
                using (var cmd = new MySqlCommand(cancelSql, conn, trans))
                {
                    cmd.Parameters.AddWithValue("@id", orderId);
                    cmd.ExecuteNonQuery();
                }

                trans.Commit();
                return true;
            }
            catch (Exception ex)
            {
                try { trans?.Rollback(); } catch { }
                error = ex.Message;
                return false;
            }
            finally
            {
                conn?.Close();
            }
        }
    }
}
