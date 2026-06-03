using System;
using MySqlConnector;
using SmartPurchasingSystem.Database;
using SmartPurchasingSystem.Models;
using BCrypt.Net;

namespace SmartPurchasingSystem.Services
{
    public class AuthService
    {
        public bool Register(string username, string password, string email, string phone, string address, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                error = "Username and password cannot be empty.";
                return false;
            }

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    // Check if username already exists
                    string checkSql = "SELECT COUNT(*) FROM users WHERE username = @username;";
                    using (var cmd = new MySqlCommand(checkSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        long exists = Convert.ToInt64(cmd.ExecuteScalar());
                        if (exists > 0)
                        {
                            error = "Username already taken.";
                            return false;
                        }
                    }

                    // Hash password
                    string passwordHash = BCrypt.Net.BCrypt.HashPassword(password);

                    // Insert user
                    string insertSql = @"
                        INSERT INTO users (username, password_hash, role, email, phone, address) 
                        VALUES (@username, @hash, 'Customer', @email, @phone, @address);";
                    using (var cmd = new MySqlCommand(insertSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        cmd.Parameters.AddWithValue("@hash", passwordHash);
                        cmd.Parameters.AddWithValue("@email", string.IsNullOrWhiteSpace(email) ? DBNull.Value : email);
                        cmd.Parameters.AddWithValue("@phone", string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone);
                        cmd.Parameters.AddWithValue("@address", string.IsNullOrWhiteSpace(address) ? DBNull.Value : address);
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

        public bool Login(string username, string password, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                error = "Username and password are required.";
                return false;
            }

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    string selectSql = "SELECT id, username, password_hash, role, email, phone, address, created_at FROM users WHERE username = @username;";
                    using (var cmd = new MySqlCommand(selectSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string passwordHash = reader.GetString("password_hash");
                                
                                // Verify BCrypt password
                                if (BCrypt.Net.BCrypt.Verify(password, passwordHash))
                                {
                                    var user = new User
                                    {
                                        Id = reader.GetInt32("id"),
                                        Username = reader.GetString("username"),
                                        Role = reader.GetString("role"),
                                        Email = reader.IsDBNull(reader.GetOrdinal("email")) ? string.Empty : reader.GetString("email"),
                                        Phone = reader.IsDBNull(reader.GetOrdinal("phone")) ? string.Empty : reader.GetString("phone"),
                                        Address = reader.IsDBNull(reader.GetOrdinal("address")) ? string.Empty : reader.GetString("address"),
                                        CreatedAt = reader.GetDateTime("created_at")
                                    };
                                    
                                    SessionManager.CurrentUser = user;
                                    return true;
                                }
                            }
                        }
                    }

                    error = "Invalid username or password.";
                    return false;
                }
            }
            catch (Exception ex)
            {
                error = $"Database error: {ex.Message}";
                return false;
            }
        }

        public bool UpdateProfile(string email, string phone, string address, out string error)
        {
            error = string.Empty;
            if (SessionManager.CurrentUser == null)
            {
                error = "No user logged in.";
                return false;
            }

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    string updateSql = @"
                        UPDATE users 
                        SET email = @email, phone = @phone, address = @address 
                        WHERE id = @id;";
                    using (var cmd = new MySqlCommand(updateSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@email", string.IsNullOrWhiteSpace(email) ? DBNull.Value : email);
                        cmd.Parameters.AddWithValue("@phone", string.IsNullOrWhiteSpace(phone) ? DBNull.Value : phone);
                        cmd.Parameters.AddWithValue("@address", string.IsNullOrWhiteSpace(address) ? DBNull.Value : address);
                        cmd.Parameters.AddWithValue("@id", SessionManager.CurrentUser.Id);

                        cmd.ExecuteNonQuery();
                    }

                    // Update session user
                    SessionManager.CurrentUser.Email = email;
                    SessionManager.CurrentUser.Phone = phone;
                    SessionManager.CurrentUser.Address = address;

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
