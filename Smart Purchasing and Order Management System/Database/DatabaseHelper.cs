using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using MySqlConnector;
using BCrypt.Net;

namespace SmartPurchasingSystem.Database
{
    public class DbConfig
    {
        public string Server { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 3306;
        public string Username { get; set; } = "root";
        public string Password { get; set; } = "";
        public string DatabaseName { get; set; } = "smart_purchasing";

        public string GetConnectionString(bool includeDb = true)
        {
            var builder = new MySqlConnectionStringBuilder
            {
                Server = Server,
                Port = (uint)Port,
                UserID = Username,
                Password = Password,
                AllowUserVariables = true,
                ConvertZeroDateTime = true
            };

            if (includeDb)
            {
                builder.Database = DatabaseName;
            }

            return builder.ConnectionString;
        }
    }

    public static class DatabaseHelper
    {
        private static readonly string ConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
        public static DbConfig Config { get; private set; } = new DbConfig();

        static DatabaseHelper()
        {
            LoadConfig();
        }

        public static void LoadConfig()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    var loaded = JsonSerializer.Deserialize<DbConfig>(json);
                    if (loaded != null)
                    {
                        Config = loaded;
                    }
                }
                else
                {
                    SaveConfig();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading config: {ex.Message}. Using default values.", "Database Config", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        public static void SaveConfig()
        {
            try
            {
                string json = JsonSerializer.Serialize(Config, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(ConfigPath, json);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving config: {ex.Message}", "Database Config", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public static MySqlConnection GetConnection(bool includeDb = true)
        {
            return new MySqlConnection(Config.GetConnectionString(includeDb));
        }

        public static bool TestConnection(out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                using (var conn = GetConnection(false))
                {
                    conn.Open();
                    return true;
                }
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        public static void InitializeDatabase()
        {
            try
            {
                // 1. Create database if not exists
                using (var conn = GetConnection(false))
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand($"CREATE DATABASE IF NOT EXISTS `{Config.DatabaseName}` DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci;", conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }

                // 2. Create tables
                using (var conn = GetConnection(true))
                {
                    conn.Open();

                    // Users Table
                    string createUsers = @"
                        CREATE TABLE IF NOT EXISTS users (
                            id INT AUTO_INCREMENT PRIMARY KEY,
                            username VARCHAR(50) NOT NULL UNIQUE,
                            password_hash VARCHAR(255) NOT NULL,
                            role VARCHAR(20) NOT NULL DEFAULT 'Customer',
                            email VARCHAR(100) NULL,
                            phone VARCHAR(20) NULL,
                            address TEXT NULL,
                            created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
                        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";
                    using (var cmd = new MySqlCommand(createUsers, conn)) cmd.ExecuteNonQuery();

                    // Products Table
                    string createProducts = @"
                        CREATE TABLE IF NOT EXISTS products (
                            id INT AUTO_INCREMENT PRIMARY KEY,
                            name VARCHAR(100) NOT NULL,
                            price DECIMAL(10, 2) NOT NULL,
                            quantity INT NOT NULL DEFAULT 0,
                            description TEXT NULL,
                            created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
                        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";
                    using (var cmd = new MySqlCommand(createProducts, conn)) cmd.ExecuteNonQuery();

                    // Orders Table
                    string createOrders = @"
                        CREATE TABLE IF NOT EXISTS orders (
                            id INT AUTO_INCREMENT PRIMARY KEY,
                            user_id INT NOT NULL,
                            total_amount DECIMAL(10, 2) NOT NULL,
                            status VARCHAR(20) NOT NULL DEFAULT 'Pending',
                            created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
                            FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
                        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";
                    using (var cmd = new MySqlCommand(createOrders, conn)) cmd.ExecuteNonQuery();

                    // Order Items Table
                    string createOrderItems = @"
                        CREATE TABLE IF NOT EXISTS order_items (
                            id INT AUTO_INCREMENT PRIMARY KEY,
                            order_id INT NOT NULL,
                            product_id INT NOT NULL,
                            quantity INT NOT NULL,
                            price DECIMAL(10, 2) NOT NULL,
                            FOREIGN KEY (order_id) REFERENCES orders(id) ON DELETE CASCADE,
                            FOREIGN KEY (product_id) REFERENCES products(id) ON DELETE RESTRICT
                        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";
                    using (var cmd = new MySqlCommand(createOrderItems, conn)) cmd.ExecuteNonQuery();

                    // Reviews Table
                    string createReviews = @"
                        CREATE TABLE IF NOT EXISTS reviews (
                            id INT AUTO_INCREMENT PRIMARY KEY,
                            user_id INT NOT NULL,
                            product_id INT NOT NULL,
                            rating INT NOT NULL,
                            comment TEXT NULL,
                            created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
                            FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE,
                            FOREIGN KEY (product_id) REFERENCES products(id) ON DELETE CASCADE
                        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";
                    using (var cmd = new MySqlCommand(createReviews, conn)) cmd.ExecuteNonQuery();

                    // Seed Default Admin if none exists
                    string checkAdmin = "SELECT COUNT(*) FROM users WHERE role = 'Admin';";
                    using (var cmdCheck = new MySqlCommand(checkAdmin, conn))
                    {
                        long adminCount = Convert.ToInt64(cmdCheck.ExecuteScalar());
                        if (adminCount == 0)
                        {
                            string adminPassHash = BCrypt.Net.BCrypt.HashPassword("admin123");
                            string insertAdmin = "INSERT INTO users (username, password_hash, role, email) VALUES ('admin', @hash, 'Admin', 'admin@smartpurchasing.com');";
                            using (var cmdInsert = new MySqlCommand(insertAdmin, conn))
                            {
                                cmdInsert.Parameters.AddWithValue("@hash", adminPassHash);
                                cmdInsert.ExecuteNonQuery();
                            }
                        }
                    }

                    // Seed Sample Products if none exists
                    string checkProducts = "SELECT COUNT(*) FROM products;";
                    using (var cmdCheck = new MySqlCommand(checkProducts, conn))
                    {
                        long prodCount = Convert.ToInt64(cmdCheck.ExecuteScalar());
                        if (prodCount == 0)
                        {
                            string insertProd = @"
                                INSERT INTO products (name, price, quantity, description) VALUES 
                                ('Wireless Ergonomic Mouse', 29.99, 50, 'High-precision 2.4GHz wireless mouse with custom shortcut buttons and ergonomic grip.'),
                                ('Mechanical Gaming Keyboard', 89.99, 30, 'RGB backlit mechanical keyboard with blue switches, fully programmable keys, and anti-ghosting.'),
                                ('UltraWide LED Monitor 29""', 249.99, 15, '29-inch Full HD ultrawide LED monitor, 75Hz refresh rate, IPS panel, borderless design.'),
                                ('Noise Cancelling Headphones', 120.00, 25, 'Over-ear Bluetooth headphones with active noise cancellation, deep bass, and 30-hour battery life.'),
                                ('USB-C Multi-port Hub', 39.99, 100, '8-in-1 USB-C docking station with HDMI 4K, SD card reader, ethernet, and power delivery charging.');";
                            using (var cmdInsert = new MySqlCommand(insertProd, conn))
                            {
                                cmdInsert.ExecuteNonQuery();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to initialize database: {ex.Message}\n\nPlease ensure MySQL server is running and configured correctly in config.json.", 
                    "Database Initialization Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
